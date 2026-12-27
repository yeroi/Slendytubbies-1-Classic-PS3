using UnityEngine;

public static class RoundHud {
    static GUIStyle caption, value;
    static float scale;
    static void Column(float x, float width, string title, string amount){
        GUI.Label(new Rect(x*scale,24*scale,width*scale,26*scale),title,caption);
        GUI.Label(new Rect(x*scale,49*scale,width*scale,34*scale),amount,value);
    }
    public static void Draw(int n,int max,int count,string timer){
        if(ConsolePad.Blocked || Event.current.type!=EventType.Repaint)return;
        if(caption==null || !caption.font){
            caption=new GUIStyle(GUI.skin.label);
            caption.font=Resources.Load<Font>("ST3Lobby/LD SLENDER");
            caption.fontStyle=FontStyle.Normal;
            caption.alignment=TextAnchor.MiddleCenter;
            caption.padding=new RectOffset(0,0,0,0);
            caption.wordWrap=false;
            caption.normal.textColor=new Color(.87f,.88f,.9f);
            value=new GUIStyle(caption);
            value.normal.textColor=Color.white;
        }
        // Render glyphs at output resolution so 720p stays readable.
        scale=Mathf.Clamp(Screen.height/650f,.8f,3f);
        caption.fontSize=Mathf.RoundToInt(23*scale);
        value.fontSize=Mathf.RoundToInt(31*scale);
        bool timed=!string.IsNullOrEmpty(timer);
        var color=GUI.color;
        GUI.color=new Color(.016f,.017f,.02f,.76f);
        GUI.DrawTexture(new Rect(22*scale,20*scale,(timed?302:208)*scale,68*scale),Texture2D.whiteTexture);
        GUI.color=Color.white;
        Column(28,102,"CUSTARDS",n+" / "+max);
        Column(130,94,"PLAYERS",count.ToString());
        if(timed)Column(224,94,"TIME",timer.Trim());
        GUI.color=color;
    }
}
