using UnityEngine;
public sealed class Wardrobe {
    GameObject stage,model;
    int row;
    GUIStyle text;
    string[] labels={"Body","Head","Belly","Accessory","Accessory color","Face","Screen","Preset","Back"};
    static Color gold=new Color(1,.77f,.24f), soft=new Color(.69f,.7f,.73f);
    public bool Active{get{return stage!=null;}}
    public void Open(){
        if(Active)return;
        stage=new GameObject("Profile");stage.transform.position=new Vector3(3000,3000,3000);
        var cam=stage.AddComponent<Camera>();cam.clearFlags=CameraClearFlags.SolidColor;
        cam.backgroundColor=Color.black;cam.depth=100;cam.cullingMask=1<<29;
        cam.nearClipPlane=.1f;cam.farClipPlane=12;cam.fieldOfView=40;cam.eventMask=0;
        var light=new GameObject("Retrato").AddComponent<Light>();
        light.transform.SetParent(stage.transform,false);light.type=LightType.Directional;
        light.transform.localRotation=Quaternion.Euler(25,-25,0);light.cullingMask=1<<29;light.intensity=.70f;
        model=new GameObject("Avatar");model.transform.SetParent(stage.transform,false);
        float aspect=Screen.width/(float)Screen.height;
        float scale=Mathf.Max(1f,16f/(9*aspect));
        cam.fieldOfView=2*Mathf.Atan(Mathf.Tan(20*Mathf.Deg2Rad)*scale)*Mathf.Rad2Deg;
        model.transform.localPosition=new Vector3(1.59f,.14f,5.13f);model.transform.localRotation=Quaternion.Euler(0,187,0);
        BetaSkin.CopyModel(Resources.Load<GameObject>("Perfil/Modelo"),false,model.transform);
        foreach(var tr in model.GetComponentsInChildren<Transform>(true))tr.gameObject.layer=29;
        BetaSkin.Apply(model,BetaSkin.Code,null,true);row=0;
    }
    public void Close(){
        if(!stage)return;
        PlayerPrefs.SetInt("BetaAppearance",BetaSkin.Code);PlayerPrefs.Save();
        stage.SetActive(false);Object.Destroy(stage);stage=null;text=null;
    }
    void Change(int step){
        if(row==8){Close();return;}
        BetaSkin.Step(row,step);BetaSkin.Apply(model,BetaSkin.Code,null,true);
    }
    public void Tick(){
        if(ConsolePad.Back||Input.GetKeyDown(KeyCode.Escape)){Close();return;}
        row=ConsolePad.Wrap(row+ConsolePad.Y,9);
        if(ConsolePad.X!=0&&row!=8)Change(ConsolePad.X);
        else if(ConsolePad.Accept)Change(1);
        if(Active&&model){
            float turn=ConsolePad.Pan*110*Mathf.Min(Time.unscaledDeltaTime,.05f);
#if UNITY_STANDALONE || UNITY_EDITOR
            if(Input.GetMouseButton(0)&&Input.mousePosition.x>Screen.width*.56f)turn-=Input.GetAxis("Mouse X")*5;
#endif
            model.transform.Rotate(0,turn,0);
        }
    }
    static void Box(float x,float y,float w,float h,Color c){
        GUI.color=c;GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=Color.white;
    }
    void Label(float x,float y,float w,string value,Color color,int size,bool center=false){
        text.fontSize=size;text.normal.textColor=color;text.alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
        GUI.Label(new Rect(x,y,w,42),value,text);
    }
    public void Draw(string alias){
        if(text==null){text=new GUIStyle(GUI.skin.label);text.font=Resources.Load<Font>("ST3Lobby/LD SLENDER");text.richText=false;text.wordWrap=false;}
        var old=GUI.matrix;var tint=GUI.color;
        float z=Mathf.Min(Screen.width/960f,Screen.height/540f);
        GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-z*960)/2,(Screen.height-z*540)/2,0),Quaternion.identity,Vector3.one*z);
        GUI.color=Color.white;
        Label(65,32,400,"CUSTOMIZE",gold,38);
        for(int i=0;i<9;i++){
            int y=93+i*40;bool sel=i==row;Color ink=sel?Color.white:soft;
            if(sel)Box(43,y+7,4,27,new Color(.85f,.1f,.08f));
            Label(65,y,240,labels[i].ToUpperInvariant(),ink,29);
            if(i<8){
                bool swatch=BetaSkin.Limits[i]==16;
                if(swatch)Box(326,y+10,22,22,BetaSkin.Palette[BetaSkin.values[i]]);
                Label(swatch?359:324,y,179,BetaSkin.Value(i).ToUpperInvariant(),ink,28);
                if(sel){Label(294,y,30,"<",gold,26);Label(499,y,30,">",gold,26);}
            }
            if(Event.current.type==EventType.MouseDown&&new Rect(40,y,492,40).Contains(Event.current.mousePosition)){
                row=i;Change(Event.current.mousePosition.x<324?-1:1);Event.current.Use();break;
            }
        }
        if(Active){
            Label(540,416,350,alias,gold,27,true);
            for(int i=0;i<16;i++){
                int x=506+i*26;
                if(row<8&&BetaSkin.Limits[row]==16&&BetaSkin.values[row]==i)Box(x-3,462,29,25,Color.white);
                Box(x,465,23,19,BetaSkin.Palette[i]);
                if(row<8&&BetaSkin.Limits[row]==16&&Event.current.type==EventType.MouseDown&&new Rect(x,465,23,19).Contains(Event.current.mousePosition)){
                    BetaSkin.ChooseColor(row,i);BetaSkin.Apply(model,BetaSkin.Code,null,true);Event.current.Use();
                }
            }
            DS3Hints.Row(new Rect(49,473,416,36),"Cross:CHANGE|Circle:BACK|Dpad:MOVE",21,text.font,false);
            DS3Hints.Row(new Rect(540,493,350,34),"RS:ROTATE",19,text.font);

        }
        GUI.matrix=old;GUI.color=tint;
    }
}

