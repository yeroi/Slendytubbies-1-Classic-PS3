using UnityEngine;
using System.Collections.Generic;

// Gamepad Prompt Asset Pack, Al. Lopez (MIT). Each pair is icon:caption.
public static class DS3Hints {
    static readonly Dictionary<string,Texture2D> art=new Dictionary<string,Texture2D>();
    static readonly Dictionary<string,string[]> rows=new Dictionary<string,string[]>();
    static readonly GUIContent content=new GUIContent();
    static GUIStyle style;
    static Texture2D Icon(string key){
        Texture2D t;
        if(!art.TryGetValue(key,out t)||!t)art[key]=t=Resources.Load<Texture2D>("DS3/"+key);
        return t;
    }
    public static void Row(Rect r,string spec,int fontSize=15,Font font=null,bool center=true){
        if(Event.current.type!=EventType.Repaint||string.IsNullOrEmpty(spec))return;
#if UNITY_STANDALONE || UNITY_EDITOR
        if(spec.StartsWith("LS:Move")||spec.StartsWith("RS:Look")||spec.StartsWith("Cross:Jump")||spec.StartsWith("L1:Sprint")||spec.StartsWith("Select:Map")||spec.StartsWith("Start:Pause"))return;
        if(spec.StartsWith("Cross:Type"))spec="Enter:Done|Backspace:Delete|Esc:Cancel|Ctrl + V:Paste";
        else spec=spec.Replace(" / Esc","").Replace(" / E","").Replace("Cross:","Enter:").Replace("Circle:","Esc:").Replace("Square:","E:").Replace("Dpad:","Arrows:").Replace("Start:","Esc:").Replace("L1:","PgUp:").Replace("R1:","PgDn:").Replace("RS:","Drag:");
#endif
        if(style==null){style=new GUIStyle();style.alignment=TextAnchor.MiddleLeft;style.normal.textColor=Color.white;style.wordWrap=false;}
        style.font=font?font:GUI.skin.font;style.fontSize=fontSize;
        string[] fields;
        if(!rows.TryGetValue(spec,out fields))rows[spec]=fields=spec.Split('|',':');
        float h=Mathf.Min(r.height-2,Mathf.Max(22,fontSize+9)),gap=h*.75f;
        float width=-gap;
        for(int i=0;i+1<fields.Length;i+=2){
            content.text=fields[i+1];
            float key=h;
#if UNITY_STANDALONE || UNITY_EDITOR
            key=style.CalcSize(new GUIContent(fields[i])).x+4;
#endif
            width+=key+6+Mathf.Ceil(style.CalcSize(content).x)+gap;
        }
        float scale=Mathf.Min(1,r.width/Mathf.Max(1,width));
        float x=r.x+(center?(r.width-width*scale)*.5f:0);
        Matrix4x4 orig=GUI.matrix;var col=GUI.color;GUI.color=Color.white;
        GUI.matrix=orig*Matrix4x4.TRS(new Vector3(x,r.center.y,0),Quaternion.identity,new Vector3(scale,scale,1));
        x=0;
        for(int i=0;i+1<fields.Length;i+=2){
#if UNITY_STANDALONE || UNITY_EDITOR
            Texture2D t=null;
#else
            var t=Icon(fields[i]);
#endif
            float key=h;
#if UNITY_STANDALONE || UNITY_EDITOR
            key=style.CalcSize(new GUIContent(fields[i])).x+4;
#endif
            Rect tile=new Rect(x,-h*.5f,key,h);
            if(t)GUI.DrawTexture(tile,t,ScaleMode.ScaleToFit,true);
            else {GUI.color=new Color(.97f,.78f,.29f);GUI.Label(tile,fields[i],style);GUI.color=Color.white;}
            x+=key+6;content.text=fields[i+1];
            float w=Mathf.Ceil(style.CalcSize(content).x);
            var label=new Rect(x,-r.height*.5f,w+2,r.height);
            GUI.Label(label,content,style);
            x+=w+gap;
        }
        GUI.matrix=orig;GUI.color=col;
    }
}