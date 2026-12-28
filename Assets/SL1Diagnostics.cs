using System;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.SceneManagement;

// Opt-in sampling. Never write chat, account, room, address or configuration data.
public sealed class SL1Diagnostics : MonoBehaviour {
    const string edition="Classic";
    bool active;
    float last,begin,peak,more,previousWrite;
    int frames,spikes,gc,errors,warnings;
    string fileName,status="",line="",details="",scene="",session;
    public static SL1Diagnostics Instance;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
    [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
    [DllImport("kernel32.dll")] static extern bool GetProcessTimes(IntPtr process,out long created,out long ended,out long kernel,out long user);
    long cpuLast;
#endif
    void Awake(){
        Instance=this;
        session=DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N").Substring(0,6);
    }
    void Count(string text,string stack,LogType kind){
        if(kind==LogType.Warning)warnings++;
        if(kind==LogType.Error||kind==LogType.Assert||kind==LogType.Exception)errors++;
    }
#if UNITY_PS3 && !UNITY_EDITOR
    [DllImport("LocalTrace")] static extern int TraceBegin(int edition,int day,int clock);
    [DllImport("LocalTrace")] static extern int TraceLine(IntPtr p,int size);
#endif
    string OpenPath(){
        string folder="";
#if UNITY_PS3 && !UNITY_EDITOR
        DateTime t=DateTime.UtcNow;
        int port=TraceBegin(edition=="Classic"?0:1,t.Year*10000+t.Month*100+t.Day,t.Hour*10000+t.Minute*100+t.Second);
        if(port<0){status="Log unavailable";return null;}
        string filename="Test-"+edition+"-"+t.ToString("yyyyMMdd-HHmmss")+".txt";
        status=(port==8?"HDD tmp":"USB 00"+port)+" / "+filename;
        return filename;
#else
        folder=Path.Combine(Path.Combine(Application.persistentDataPath,"Slendytubbies"),edition);
        Directory.CreateDirectory(folder);
        status="Local log / "+session+".txt";
        return Path.Combine(folder,session+".txt");
#endif
    }
    void Record(string text){
        if(string.IsNullOrEmpty(fileName))return;
        try{
            float now=Time.realtimeSinceStartup;
#if UNITY_PS3 && !UNITY_EDITOR
            byte[] buf=System.Text.Encoding.UTF8.GetBytes(now.ToString("0.000")+"s "+text+"\n");
            IntPtr mem=Marshal.AllocHGlobal(buf.Length);
            try{
                Marshal.Copy(buf,0,mem,buf.Length);
                if(TraceLine(mem,buf.Length)!=0){status="Write failed - toggle to retry";fileName=null;}
            }finally{Marshal.FreeHGlobal(mem);}
#else
            using(var output=new StreamWriter(fileName,true)){
                output.WriteLine(now.ToString("0.000")+"s "+text);
            }
#endif
            previousWrite=(Time.realtimeSinceStartup-now)*1000;
        }catch(Exception){status="Write failed - toggle to retry";fileName=null;}
    }
    string Cpu(float interval){
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        long created,ended,kernel,user;
        if(GetProcessTimes(GetCurrentProcess(),out created,out ended,out kernel,out user)){
            long prev=cpuLast;cpuLast=kernel+user;
            if(prev!=0&&interval>0)return "CPU "+Mathf.Clamp((cpuLast-prev)/100000f/interval/Mathf.Max(1,SystemInfo.processorCount),0,100).ToString("0.0")+"%";
        }
#endif
        return "CPU n/a";
    }
    static string MB(long n){return n<0?"n/a":(n/1048576f).ToString("0.0")+" MiB";}
    void Sample(float now){
        float dt=now-begin;
        if(dt<=0||frames==0)return;
        int collections=GC.CollectionCount(0);
        string hint=collections>gc?"GC occurred":peak>50?"Slow frame":"";
        line=(frames/dt).ToString("0.0")+" FPS    "+Cpu(dt)+"    Avg "+(dt*1000/frames).ToString("0.0")+" ms    Peak "+peak.ToString("0.0")+" ms    >50ms "+spikes;
        details="Managed "+MB(GC.GetTotalMemory(false));
        long allocated=Profiler.GetTotalAllocatedMemory();
        details+="    Unity allocated "+MB(allocated>0?allocated:-1L);
        details+="    "+hint;
        string net=PhotonMenu.Cloud==null?"-":PhotonMenu.Cloud.State.ToString();
        Record(scene+" "+net+" "+line+" "+details+" GC="+(collections-gc)+" warnings="+warnings+" errors="+errors+" lastWriteMs="+previousWrite.ToString("0.0"));
        begin=now;frames=spikes=0;peak=0;gc=collections;
    }
    public void Toggle(){
        if(active){StopLog();return;}
        active=true;Application.logMessageReceived+=Count;
        try{fileName=OpenPath();}catch(Exception){fileName=null;status="Log unavailable";}
        scene=SceneManager.GetActiveScene().name;
        Record("BEGIN Slendytubbies "+edition+" 1.0.2 "+(ConsoleMenu.Optimized?"Optimized":"Standard")+" UTC "+DateTime.UtcNow.ToString("s")+" "+scene+" "+Screen.width+"x"+Screen.height+"; CPU n/a means unavailable; frame times include rendering and waits.");
        begin=last=Time.realtimeSinceStartup;peak=0;frames=spikes=0;gc=GC.CollectionCount(0);Cpu(0);
    }
    void StopLog(){
        if(!active)return;
        active=false;Application.logMessageReceived-=Count;
        Sample(Time.realtimeSinceStartup);Record("END "+scene);fileName=null;
    }
    void OnDestroy(){StopLog();}
    void OnApplicationQuit(){StopLog();}
    void OnLevelWasLoaded(int id){
        if(!active)return;
        scene=SceneManager.GetActiveScene().name;Record("SCENE "+scene);
    }
    void Update(){
        if(ConsolePad.Diagnostics||Input.GetKeyDown(KeyCode.F10))Toggle();
        if(!active)return;
        float now=Time.realtimeSinceStartup,ms=(now-last)*1000;last=now;
        if(ms<=0)return;
        frames++;peak=Mathf.Max(peak,ms);if(ms>50){spikes++;more=now+1.5f;}
        if(now-begin>=1)Sample(now);
    }
    GUIStyle style;
    void OnGUI(){
        if(!active||Event.current.type!=EventType.Repaint)return;
        if(style==null){style=new GUIStyle(GUI.skin.label);style.alignment=TextAnchor.MiddleLeft;}
        int size=Mathf.Clamp(Screen.width/66,12,24);
        style.fontSize=size;
        GUI.depth=-1100;
        Color old=GUI.color;
        float y=Screen.height*.05f;
        GUI.color=new Color(.01f,.018f,.02f,.9f);
        GUI.DrawTexture(new Rect(Screen.width*.04f,y,Screen.width*.92f,size*5.7f),Texture2D.whiteTexture);
        GUI.color=Color.white;
        style.normal.textColor=Time.realtimeSinceStartup<more?new Color(1,.66f,.28f):new Color(.52f,1,.85f);
        GUI.Label(new Rect(Screen.width*.05f,y,Screen.width*.9f,size*5.7f),edition+" / "+(ConsoleMenu.Optimized?"Optimized":"Standard")+" / "+scene+"    "+line+"\n"+details+"\n"+status,style);
        GUI.color=old;
    }
}