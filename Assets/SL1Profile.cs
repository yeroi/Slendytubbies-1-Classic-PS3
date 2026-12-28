using System;
using System.Runtime.InteropServices;

// The public online ID is only a display name. Photon authentication uses an unrelated random ID.
public static class SL1Profile {
    static string guest,online;
    public static bool AllowLookup;
    static float retry;
    public static string Source="Profile";
    public static string ConfigName="";
    public static bool IsGuest(string name){return guest!=null && guest==name;}
#if UNITY_PS3 && !UNITY_EDITOR
    [DllImport("SL1Profile",EntryPoint="SL1ReadName")]
    static extern int ReadName(IntPtr buffer,int capacity);
#endif
    public static string DisplayName(){
        string chosen=UnityEngine.PlayerPrefs.GetString("BetaDisplayName","");
        if(Valid(chosen)){Source="Custom";return chosen;}
        Source="Guest";
#if UNITY_PS3 && !UNITY_EDITOR
        if(AllowLookup && !string.IsNullOrEmpty(online)){Source="PSN";return online;}
        if(AllowLookup && UnityEngine.Time.realtimeSinceStartup>=retry){
        retry=UnityEngine.Time.realtimeSinceStartup+8f;
        IntPtr data=IntPtr.Zero;
        try{
            data=Marshal.AllocHGlobal(17);
            int size=ReadName(data,17);
            if(size>0&&size<=16){
                string name=Marshal.PtrToStringAnsi(data,size);
                if(Valid(name)){Source="PSN";online=name;return name;}
            }
        }catch(DllNotFoundException){}catch(EntryPointNotFoundException){}catch(NotSupportedException){}
        finally{if(data!=IntPtr.Zero)Marshal.FreeHGlobal(data);}
        }
#endif
        if(Valid(ConfigName)){Source="Config";return ConfigName;}
        if(guest==null)guest="Guest-"+Guid.NewGuid().ToString("N").Substring(0,4).ToUpperInvariant();
        return guest;
    }
    public static bool Valid(string s){
        if(string.IsNullOrEmpty(s)||s.Length>16)return false;
        foreach(char c in s)if(!(c>='a'&&c<='z'||c>='A'&&c<='Z'||c>='0'&&c<='9'||c=='-'||c=='_'))return false;
        return true;
    }
}
