import struct, re, tkinter as tk
from tkinter import ttk, filedialog, messagebox
from pathlib import Path
import xml.etree.ElementTree as ET

def sfo(fields):
    keys=bytearray(); data=bytearray(); entries=[]
    for key,value in sorted(fields.items()):
        fmt,raw,maximum=value
        if len(raw)>maximum: raise ValueError('Campo demasiado largo: '+key)
        entries.append(struct.pack('<HHIII',len(keys),fmt,len(raw),maximum,len(data)))
        keys.extend(key.encode('ascii')+b'\0'); data.extend(raw+b'\0'*(maximum-len(raw)))
        while len(data)%4: data.append(0)
    ko=20+16*len(entries)
    while (ko+len(keys))%4: keys.append(0)
    return struct.pack('<4sIIII',b'\0PSF',0x101,ko,ko+len(keys),len(entries))+b''.join(entries)+keys+data

def read_sfo(blob):
    magic,version,ko,do,n=struct.unpack_from('<4sIIII',blob)
    if magic!=b'\0PSF': raise ValueError('No es PARAM.SFO')
    fields={}
    for i in range(n):
        k,f,l,m,d=struct.unpack_from('<HHIII',blob,20+i*16)
        name=blob[ko+k:blob.index(b'\0',ko+k)].decode('ascii')
        if l>m or do+d+l>len(blob): raise ValueError('SFO invalido')
        fields[name]=(f,blob[do+d:do+d+l],m)
    return fields

def string(v,m): return (0x204,v.encode('utf-8')+b'\0',m)
def integer(v): return (0x404,struct.pack('<I',v),4)

def main():
    root=tk.Tk(); root.title('PS3 Metadata Generator'); root.geometry('570x400')
    frame=ttk.Frame(root,padding=18); frame.pack(fill='both',expand=True)
    vars={}; template={}
    for i,(k,v) in enumerate([('TITLE','Slendytubbies'),('TITLE_ID','SLTB00001'),('APP_VER','01.00'),('VERSION','01.00'),('CATEGORY','HG')]):
        ttk.Label(frame,text=k).grid(row=i,column=0,sticky='w',pady=5)
        vars[k]=tk.StringVar(value=v)
        if k=='CATEGORY': ttk.Combobox(frame,textvariable=vars[k],values=['HG','DG'],state='readonly').grid(row=i,column=1,sticky='ew')
        else: ttk.Entry(frame,textvariable=vars[k]).grid(row=i,column=1,sticky='ew')
    frame.columnconfigure(1,weight=1)
    status=tk.StringVar(value='Sin plantilla SFO: se generaran campos basicos.')
    def load():
        p=filedialog.askopenfilename(filetypes=[('PARAM.SFO','*.SFO *.sfo'),('Todos','*.*')])
        if not p:return
        try:
            fields=read_sfo(Path(p).read_bytes()); template.clear(); template.update(fields)
            for k,v in vars.items():
                if k in fields: v.set(fields[k][1].rstrip(b'\0').decode('utf-8'))
            status.set('Plantilla cargada: se conservan los demas campos.')
        except Exception as e: messagebox.showerror('Error',str(e))
    def save(kind):
        try:
            v={k:x.get().strip() for k,x in vars.items()}
            if not v['TITLE'] or len(v['TITLE'].encode())>127: raise ValueError('Titulo: 1 a 127 bytes UTF-8')
            if not re.fullmatch('[A-Z]{4}[0-9]{5}',v['TITLE_ID']): raise ValueError('Title ID: 4 letras y 5 numeros')
            if any(not re.fullmatch(r'[0-9]{2}\.[0-9]{2}',v[k]) for k in ('APP_VER','VERSION')): raise ValueError('Version: NN.NN')
            if v['CATEGORY'] not in ('HG','DG'): raise ValueError('Categoria no admitida')
            if kind=='xml':
                if not messagebox.askyesno('Experimental','XML inventado para pruebas. No se conoce el esquema de Sony y Unity puede rechazarlo. Continuar?'):return
                node=ET.Element('title_config')
                for k,x in v.items(): ET.SubElement(node,k).text=x
                blob=ET.tostring(node,encoding='utf-8',xml_declaration=True); name='title_config.xml'
            else:
                fields=dict(template) if template else {'ATTRIBUTE':integer(0),'BOOTABLE':integer(1),'PARENTAL_LEVEL':integer(0),'PS3_SYSTEM_VER':string('04.7500',8),'RESOLUTION':integer(8),'SOUND_FORMAT':integer(1)}
                for k,m in [('TITLE',128),('TITLE_ID',16),('APP_VER',8),('VERSION',8),('CATEGORY',4)]: fields[k]=string(v[k],max(m,fields.get(k,(0,b'',0))[2]))
                blob=sfo(fields); name='PARAM.SFO'
            p=filedialog.asksaveasfilename(initialfile=name,defaultextension=Path(name).suffix)
            if p: Path(p).write_bytes(blob); messagebox.showinfo('Guardado',p)
        except Exception as e: messagebox.showerror('Error',str(e))
    ttk.Button(frame,text='Cargar PARAM.SFO original',command=load).grid(row=5,column=0,columnspan=2,sticky='ew',pady=6)
    ttk.Button(frame,text='Guardar PARAM.SFO',command=lambda:save('sfo')).grid(row=6,column=0,columnspan=2,sticky='ew',pady=4)
    ttk.Button(frame,text='Guardar XML experimental',command=lambda:save('xml')).grid(row=7,column=0,columnspan=2,sticky='ew',pady=4)
    ttk.Label(frame,textvariable=status,wraplength=510).grid(row=8,column=0,columnspan=2,pady=8)
    root.mainloop()
if __name__=='__main__': main()
