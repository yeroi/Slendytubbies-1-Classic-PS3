using UnityEngine;
using UnityEngine.SceneManagement;

public class ConsoleMenu : MonoBehaviour
{
    static ConsoleMenu current;
    public static bool Optimized {get;private set;}
    static readonly int[] ranges={5,10,20,32,50,75,100,150,200,0};
    static int rangeIndex=3,brightness=120;
    public static int NameRange {get{return ranges[rangeIndex];}}
    public static float LightScale {get{return Mathf.Min(1f,brightness*.01f);}}
    Color baseAmbient;
    UnityEngine.Rendering.AmbientMode baseMode;
    Camera cabin,menu;
    int cabinMask;
    bool CanManage { get {return PhotonMenu.InGame && PhotonMenu.Cloud.CanManage;} }
    void ApplyBrightness(){
        float gain=brightness*.01f;
        RenderSettings.ambientMode=brightness==100?baseMode:UnityEngine.Rendering.AmbientMode.Flat;
        float lift=Mathf.Max(0,gain-1)*.28f;
        Color ambient=baseAmbient*(gain>1?1+(gain-1)*.4f:gain);
        ambient+=new Color(lift*.91f,lift*.96f,lift,0);
        ambient.a=1;
        RenderSettings.ambientLight=ambient;
    }
    static void SwitchMenuView(Camera c,bool on){
        if(!c)return;
        c.enabled=on;
        AudioListener ears=c.GetComponent<AudioListener>();
        if(ears)ears.enabled=on;
    }
    public static UsbOptions Config;
    int page, focus;
    bool paused;
    float previousScale=1;
    FPSInputController movement;
    static readonly string[] pause={"Resume","Controls and settings","Main menu"};
    [RuntimeInitializeOnLoadMethod]
    static void Boot(){
        if(current) return; Player.ShowBeams=PlayerPrefs.GetInt("ShowOtherBeams",1)!=0;
        rangeIndex=Mathf.Clamp(PlayerPrefs.GetInt("NameRangeIndex",3),0,ranges.Length-1);
        brightness=Mathf.Clamp(PlayerPrefs.GetInt("WorldBrightness",120),50,200);
        ConsolePad.Sensitivity=Mathf.Clamp(PlayerPrefs.GetFloat("LookScale",1f),.4f,2f);
        ConsolePad.Invert=PlayerPrefs.GetInt("LookInvert",0)!=0;
#if UNITY_PS3 && !UNITY_EDITOR
        Optimized=Resources.Load<TextAsset>("SL1Optimized")!=null;
#endif
        current=new GameObject("Console controls").AddComponent<ConsoleMenu>();
        DontDestroyOnLoad(current.gameObject);
        Config=new UsbOptions();
        current.gameObject.AddComponent<PhotonMenu>();
        current.gameObject.AddComponent<SL1Diagnostics>();
        current.ResetMenu();
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-sl1FogCheck")>=0)
            current.StartCoroutine(current.FogCheck());
#endif
    }
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
    // Opt-in regression check using the actual Windows player and its packed shaders.
    System.Collections.IEnumerator FogCheck(){
        yield return null;
        SL1Diagnostics.Instance.Toggle();
        var button=GameObject.Find("Settings");
        if(button){
            button.SendMessage("OnMouseDown",SendMessageOptions.DontRequireReceiver);
            yield return null;
            Debug.Log("Cabin check: "+(page==2&&cabin&&cabin.enabled&&menu&&!menu.enabled));
            if(page==2)ExitSettings();
        }
        yield return SceneManager.LoadSceneAsync(7);
        float end=Time.realtimeSinceStartup+25;
        while(!Player.View && Time.realtimeSinceStartup<end)yield return null;
        yield return new WaitForSeconds(1);
        Debug.Log("Fog check: "+RenderSettings.fog+" / "+RenderSettings.fogMode+" / "+RenderSettings.fogDensity+" / camera="+(Player.View!=null));
        if(Player.View && SystemInfo.supportsRenderTextures){
            var cam=Player.View;
            var target=RenderTexture.GetTemporary(960,540,24);
            var prior=RenderTexture.active;
            var old=cam.targetTexture;
            cam.targetTexture=target;cam.Render();cam.targetTexture=old;
            RenderTexture.active=target;
            var capture=new Texture2D(960,540,TextureFormat.RGB24,false);
            capture.ReadPixels(new Rect(0,0,960,540),0,0);capture.Apply();
            RenderTexture.active=prior;RenderTexture.ReleaseTemporary(target);
            System.IO.File.WriteAllBytes("FogCheck.png",capture.EncodeToPNG());
            Destroy(capture);
        }
        var food=GameObject.FindGameObjectsWithTag("Paper");
        if(Player.View&&food.Length>0){
            var body=Player.View.GetComponentInParent<CharacterController>();
            if(body){
                food[0].transform.position=body.bounds.center;
                yield return new WaitForSeconds(.45f);
                Debug.Log("Custard check: "+(!food[0]||!food[0].activeSelf)+" total="+food.Length);
            }
        }
        yield return new WaitForSeconds(2);
        Application.Quit();
    }
#endif
    AsyncOperation travel;
    bool inTransit;
    Light hill;
    void OnLevelWasLoaded(int id){
        travel=null;inTransit=false;Application.backgroundLoadingPriority=ThreadPriority.Normal;
        ResetMenu();
    }
    void Travel(int level){
        if(inTransit||!Application.CanStreamedLevelBeLoaded(level))return;
        inTransit=true;StartCoroutine(LoadMap(level));
    }
    System.Collections.IEnumerator LoadMap(int level){
        yield return null;
        yield return null;
        Application.backgroundLoadingPriority=ThreadPriority.BelowNormal;
        travel=SceneManager.LoadSceneAsync(level);
        if(travel==null){inTransit=false;Application.backgroundLoadingPriority=ThreadPriority.Normal;}
    }
    void LightTitle(){
        if(hill)return;
        hill=new GameObject("Hillside fill").AddComponent<Light>();
        hill.type=LightType.Directional;
        hill.color=new Color(.89f,.96f,.86f);hill.intensity=.33f;
        hill.shadows=LightShadows.None;hill.cullingMask=~(1<<29);
        hill.transform.rotation=Quaternion.Euler(55,165,0);
        hill.enabled=false;
    }
    void ResetMenu(){
        if(paused)Time.timeScale=previousScale;
        paused=ConsolePad.Blocked=ConsolePad.MenuBusy=false;
        page=focus=0;
        mainScene=SceneManager.GetActiveScene().name=="mainmeny";
        baseAmbient=RenderSettings.ambientLight;baseMode=RenderSettings.ambientMode;
        ApplyBrightness();
        if(mainScene){RenderSettings.skybox=null;LightTitle();}
#if UNITY_PS3 && !UNITY_EDITOR
        else if(Optimized)foreach(var terrain in Terrain.activeTerrains){
            terrain.treeDistance=Mathf.Min(terrain.treeDistance,82);
            terrain.treeBillboardDistance=Mathf.Min(terrain.treeBillboardDistance,37);
            terrain.detailObjectDistance=Mathf.Min(terrain.detailObjectDistance,25);
            terrain.detailObjectDensity=Mathf.Min(terrain.detailObjectDensity,.46f);
        }
#endif
        marker=mainScene; pointer=Input.mousePosition; currentCamera=null; buttons.Clear();
        lockedCamera=null;
    }
    // Project the original 3D buttons into the active menu camera.
    // Always dispatch their existing action instead of duplicating scene logic.
    bool mainScene,marker;
    Camera currentCamera,lockedCamera;
    int mask,choice;
    Vector3 pointer;
    readonly System.Collections.Generic.List<Collider> buttons=new System.Collections.Generic.List<Collider>();
    public static void SetLobby(bool shown){
        if(!current)return;
        if(shown && current.mainScene && !current.lockedCamera){
            var cam=Camera.allCameras;
            if(cam.Length>0){
                current.lockedCamera=cam[0];current.mask=cam[0].eventMask;
                current.lockedCamera.eventMask=0;
            }
        }else if(!shown && current.lockedCamera){
            current.lockedCamera.eventMask=current.mask;current.lockedCamera=null;
        }
    }
    static int Rank(string name){
        switch(name){
            case "singleplayer":case "Day":case "Co-op":return 0;
            case "Multiplayer":case "Dusk":case "Verses":return 1;
            case "Settings":case "night":return 2;
            case "credits":return 3;
            case "Helpbutton":return 4;
            case "Back":return 5;
            default:return 99;
        }
    }
    int profileIndex=-1;
    GUIStyle profileStyle;
    Rect ProfileRect(){
        Vector3 p=currentCamera.WorldToScreenPoint(buttons[profileIndex-1].bounds.center);
        float h=Screen.height*.09f;
        return new Rect(p.x-h*2.7f,Mathf.Min(Screen.height-h*1.17f,Screen.height-p.y+h*.54f),h*5.4f,h);
    }
    void DrawProfile(){
        if(profileIndex<1||!currentCamera||!currentCamera.enabled||!buttons[profileIndex-1]||GameObject.FindGameObjectWithTag("Creditsandhelp"))return;
        if(profileStyle==null){
            profileStyle=new GUIStyle(GUI.skin.label);
            profileStyle.font=Resources.Load<Font>("ST3Lobby/LD SLENDER");
            profileStyle.alignment=TextAnchor.MiddleCenter;
            profileStyle.padding=new RectOffset(0,0,0,0);
        }
        Rect r=ProfileRect();
        profileStyle.fontSize=Mathf.RoundToInt(r.height*.85f);
        profileStyle.normal.textColor=Color.white;
        if(PadPointer.Button(r,"Customize",profileStyle)){choice=profileIndex;marker=true;PhotonMenu.OpenProfile();}
    }
    void RefreshButtons(){
        if(currentCamera&&currentCamera.enabled)return;
        currentCamera=null;
        foreach(Camera cam in Camera.allCameras)if(cam.enabled){currentCamera=cam;break;}
        buttons.Clear();profileIndex=-1;choice=0;marker=true;pointer=Input.mousePosition;
        if(!currentCamera)return;
        currentCamera.clearFlags=CameraClearFlags.SolidColor;
        currentCamera.backgroundColor=Color.black;
        foreach(Collider button in FindObjectsOfType<Collider>()){
            if(!button.enabled || Rank(button.name)>5)continue;
            Vector3 p=currentCamera.WorldToViewportPoint(button.bounds.center);
            if(p.z<=0||p.z>12||p.x<0||p.x>1||p.y<0||p.y>1)continue;
            buttons.Add(button);
        }
        buttons.Sort(delegate(Collider a,Collider b){return Rank(a.name).CompareTo(Rank(b.name));});
        for(int i=0;i<buttons.Count;i++)if(buttons[i].name=="credits"){
            profileIndex=i+1;buttons.Insert(profileIndex,null);break;
        }
    }
    void Navigate(int step,bool accept,bool back){
        RefreshButtons();
        if(buttons.Count==0)return;
        if(GameObject.FindGameObjectWithTag("Creditsandhelp")){marker=false;return;}
        if(profileIndex>0&&PhotonMenu.Square){choice=profileIndex;marker=true;PhotonMenu.OpenProfile();return;}
        if(step!=0||accept||back){
            marker=true;pointer=Input.mousePosition;
        }else if((pointer-Input.mousePosition).sqrMagnitude>9){
            pointer=Input.mousePosition;
            if(profileIndex>0&&ProfileRect().Contains(new Vector2(pointer.x,Screen.height-pointer.y))){
                choice=profileIndex;marker=true;return;
            }
            RaycastHit hit;
            if(Physics.Raycast(currentCamera.ScreenPointToRay(pointer),out hit,12)){
                int over=buttons.IndexOf(hit.collider);
                if(over>=0){choice=over;marker=true;}
            }
        }
        if(back){
            foreach(Collider go in buttons)if(go&&go.name=="Back"){go.SendMessage("OnMouseDown");break;}
            return;
        }
        choice=ConsolePad.Wrap(choice+step,buttons.Count);
        if(accept){if(choice==profileIndex)PhotonMenu.OpenProfile();else if(buttons[choice])buttons[choice].SendMessage("OnMouseDown");}
    }
    Texture2D arrow;
    void DrawMarker(){
        if(!marker||!currentCamera||!currentCamera.enabled||choice>=buttons.Count||(choice!=profileIndex&&!buttons[choice]))return;
        if(!arrow)arrow=Resources.Load<Texture2D>("ST3Lobby/Arrow");
        if(!arrow)return;
        bool profile=choice==profileIndex;
        Collider button=buttons[profile?choice-1:choice];
        bool card=button.name=="Day"||button.name=="Dusk"||button.name=="night";
        Bounds b=button.bounds;
        Vector3 mid=currentCamera.WorldToScreenPoint(b.center);
        float size=Mathf.Max(26f,Screen.height*(card?.070f:.055f));
        Vector2 center;
        if(card){
            Vector3 top=currentCamera.WorldToScreenPoint(b.center+Vector3.up*b.extents.y);
            center=new Vector2(mid.x, Screen.height-top.y-size*.68f);
        }else{
            Vector3 left=currentCamera.WorldToScreenPoint(b.center-currentCamera.transform.right*b.extents.magnitude);
            center=new Vector2(left.x-size*.64f, profile?ProfileRect().center.y:Screen.height-mid.y);
        }
        center.x=Mathf.Clamp(center.x,size*.6f,Screen.width-size*.6f);
        center.y=Mathf.Clamp(center.y,size*.6f,Screen.height-size*.6f);
        Matrix4x4 old=GUI.matrix;
        Color col=GUI.color;
        if(!card)GUIUtility.RotateAroundPivot(-90,center);
        Rect icon=new Rect(center.x-size*.5f,center.y-size*.44f,size,size*.88f);
        GUI.color=Color.black;
        float edge=Mathf.Max(2,Mathf.Round(size*.061f));
        for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++){
            if(x!=0||y!=0)GUI.DrawTexture(new Rect(icon.x+x*edge,icon.y+y*edge,icon.width,icon.height),arrow);
        }
        GUI.color=Color.white;
        GUI.DrawTexture(icon,arrow);
        GUI.color=col;GUI.matrix=old;
    }
    void OpenSettings(Camera settingsView){
        if(!mainScene || PhotonMenu.Opened || page==2)return;
        ConsolePad.MenuFrame=Time.frameCount;ConsolePad.MenuBusy=true;
        page=2;focus=0;SetLobby(true);
        menu=currentCamera?currentCamera:lockedCamera;cabin=settingsView;
        if(cabin&&menu&&menu!=cabin){
            cabinMask=cabin.eventMask;cabin.eventMask=0;
            SwitchMenuView(menu,false);SwitchMenuView(cabin,true);
        }
    }
    void ExitSettings(){
        PlayerPrefs.Save();
        focus=0;
        if(!mainScene){page=3;return;}
        ConsolePad.MenuFrame=Time.frameCount;ConsolePad.MenuBusy=false;
        if(cabin&&menu&&menu!=cabin){
            SwitchMenuView(cabin,false);cabin.eventMask=cabinMask;SwitchMenuView(menu,true);
        }
        cabin=menu=null;SetLobby(false);page=0;marker=true;
    }
    static int OptionsCount(){
#if UNITY_PS3 && !UNITY_EDITOR
        return 8;
#else
        return 9;
#endif
    }
    void Adjust(int index,int amount){
        if(index==OptionsCount()-4){
            brightness=amount==0?100:Mathf.Clamp(brightness+amount*10,50,200);
            ApplyBrightness();PlayerPrefs.SetInt("WorldBrightness",brightness);return;
        }
        if(index==OptionsCount()-3){
            rangeIndex=ConsolePad.Wrap(rangeIndex+(amount==0?1:amount),ranges.Length);
            PlayerPrefs.SetInt("NameRangeIndex",rangeIndex);return;
        }
        if(index==OptionsCount()-2){Player.ToggleBeams();return;}
        switch(index){
        case 0:ConsolePad.Sensitivity=amount==0?1:Mathf.Clamp(ConsolePad.Sensitivity+amount*.1f,.4f,2f);PlayerPrefs.SetFloat("LookScale",ConsolePad.Sensitivity);break;
        case 1:ConsolePad.Invert=!ConsolePad.Invert;PlayerPrefs.SetInt("LookInvert",ConsolePad.Invert?1:0);break;
        case 2:ConsolePad.FieldOfView=amount==0?ConsolePad.DefaultFov:Mathf.Clamp(ConsolePad.FieldOfView+amount*5,55,85);break;
        case 3:AudioListener.volume=amount==0?1:Mathf.Clamp01(AudioListener.volume+amount*.1f);break;
#if !UNITY_PS3 || UNITY_EDITOR
        case 4:
            if(QualitySettings.names.Length>0)QualitySettings.SetQualityLevel(ConsolePad.Wrap(QualitySettings.GetQualityLevel()+(amount==0?1:amount),QualitySettings.names.Length),false);
            break;
#endif
        }
    }
    void Pause(bool on){
        if(on){
            previousScale=Time.timeScale;
            if(SceneManager.GetActiveScene().buildIndex>=7)Time.timeScale=0;
            foreach(var controller in FindObjectsOfType<FPSInputController>()){
                var view=controller.GetComponent<NetworkView>();
                if(RoundBus.Active||!view||view.isMine){movement=controller;break;}
            }
            if(movement){
                movement.enabled=false;
                CharacterMotor motor=movement.GetComponent<CharacterMotor>();
                motor.inputJump=false; motor.inputMoveDirection=Vector3.zero;
            }
        }else{
            Time.timeScale=previousScale;
            if(movement)movement.enabled=true;
        }
        ConsolePad.Blocked=paused=on;
        ConsolePad.ResetLook();
        page=on?3:0;focus=0;
    }
    public static void Leave(){
        PhotonMenu.Shutdown();
        if(current&&current.paused)current.Pause(false);
        if(Network.peerType!=NetworkPeerType.Disconnected)Network.Disconnect();
        SceneManager.LoadScene("mainmeny");
    }
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
    bool hasFocus=true; void OnApplicationFocus(bool state){hasFocus=state;}
    void LateUpdate(){
        bool locked=hasFocus && !paused && !mainScene && !PhotonMenu.Opened && !ConsolePad.MenuBusy && !ConsolePad.Blocked && !RoomLobby.Busy && Player.View && Player.View.enabled;
        CursorLockMode mode=locked?CursorLockMode.Locked:CursorLockMode.None;
        if(Cursor.lockState!=mode)Cursor.lockState=mode;
        if(Cursor.visible==locked)Cursor.visible=!locked;
    }
#endif
    void Update(){
        if(hill)hill.enabled=mainScene&&currentCamera&&currentCamera.enabled&&currentCamera.name=="CameraMenu"&&!PhotonMenu.Opened;
        if(inTransit||ConsolePad.Loading)return;
        if(PhotonMenu.Opened || PhotonMenu.LastFrame==Time.frameCount||ConsolePad.MenuFrame==Time.frameCount)return;
        string scene=SceneManager.GetActiveScene().name;
        if(mainScene && page!=2){
            int step=ConsolePad.Y!=0?ConsolePad.Y:ConsolePad.X;
            Navigate(step,ConsolePad.Accept,ConsolePad.Back||Input.GetKeyDown(KeyCode.Escape));
            return;
        }
        if(!paused && !mainScene){
            if(scene=="youwonscene"){
                if(ConsolePad.Accept||ConsolePad.Back||ConsolePad.Start)Leave();
            }else if((ConsolePad.Start||Input.GetKeyDown(KeyCode.Escape)) && !RoomLobby.Busy && (scene.StartsWith("Singleplayer")||scene.StartsWith("Multiplayer")))Pause(true);
            return;
        }
        if(ConsolePad.Start && !mainScene){if(page==2)ExitSettings();Pause(false);return;}
        if(ConsolePad.Back||Input.GetKeyDown(KeyCode.Escape)){
            if(page==2)ExitSettings();
            else Pause(false);
            return;
        }
        focus=ConsolePad.Wrap(focus+ConsolePad.Y,page==2?OptionsCount():CanManage?4:3);
        if(page==2 && ConsolePad.X!=0 && focus<OptionsCount()-1)Adjust(focus,ConsolePad.X);
        if(ConsolePad.Accept)Choose(focus);
    }
    void Choose(int i){
        if(page==2){
            if(i==OptionsCount()-1)ExitSettings();
            else Adjust(i,0);
            return;
        }
        if(!paused)return;
        if(i==0)Pause(false);
        if(i==1)page=2;
        if(i==2&&CanManage){PhotonMenu.Cloud.ToggleLateJoin();return;}
        if(i==(CanManage?3:2))Leave();
        focus=0;
    }
    public static int Panel(string title,string[] rows,int selection,string hint,string details){
        GUI.depth=-150;
        Matrix4x4 old=GUI.matrix;
        Color initial=GUI.color;
        float scale=Mathf.Min(Screen.width/960f,Screen.height/540f);
        GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-960*scale)*.5f,(Screen.height-540*scale)*.5f,0),Quaternion.identity,Vector3.one*scale);
        GUI.color=new Color(.025f,.04f,.05f,.97f);
        GUI.DrawTexture(new Rect(150,28,660,484),Texture2D.whiteTexture);
        GUI.color=new Color(.48f,.94f,.73f);
        GUI.DrawTexture(new Rect(182,51,48,4),Texture2D.whiteTexture);
        GUIStyle style=new GUIStyle(GUI.skin.label);
        style.fontSize=26;style.fontStyle=FontStyle.Bold;
        style.normal.textColor=Color.white;
        GUI.Label(new Rect(180,63,610,44),title,style);
        int hit=-1;
        style.fontSize=20;
        for(int i=0;i<rows.Length;i++){
            Rect r=new Rect(180,118+46*i,600,41);
            GUI.color=i==selection?new Color(.48f,.94f,.73f):new Color(.12f,.16f,.18f);
            GUI.DrawTexture(r,Texture2D.whiteTexture);
            GUI.color=i==selection?Color.black:Color.white;
            GUI.Label(new Rect(r.x+14,r.y+4,575,34),rows[i],style);
            if(PadPointer.Button(r,"",GUIStyle.none))hit=i;
        }
        GUI.color=Color.white;style.fontStyle=FontStyle.Normal;style.fontSize=17;
        GUI.Label(new Rect(180,Mathf.Max(270,120+46*rows.Length),604,160),details,style);
        GUI.color=new Color(.68f,.84f,.83f);
        DS3Hints.Row(new Rect(180,462,610,42),hint,16,style.font,false);
        GUI.color=initial;GUI.matrix=old;
        return hit;
    }
    public static void Restore(){SetLobby(false);}
    void OnGUI(){
        if(inTransit){
            GUI.depth=-650;
            GUI.Box(new Rect(Screen.width*.5f-112,Screen.height*.82f,224,34),travel==null?"Loading...":"Loading    "+Mathf.Clamp(Mathf.RoundToInt(travel.progress*100f/.9f),0,100)+"%");
            return;
        }
        if(PhotonMenu.Opened||ConsolePad.Loading)return;
        if(mainScene&&page!=2){
            DrawProfile();DrawMarker();
#if UNITY_PS3 && !UNITY_EDITOR
            if(currentCamera&&currentCamera.name=="CameraMenu"&&profileStyle!=null&&profileIndex>0)
                DS3Hints.Row(new Rect(Screen.width*.06f,Screen.height*.045f,Screen.width*.245f,Screen.height*.057f),"Cross:SELECT|Square:CUSTOMIZE",Mathf.RoundToInt(Screen.height*.034f),profileStyle.font,false);
#endif
            return;
        }
        if(!paused && page!=2)return;
        string[] labels=CanManage?new string[]{pause[0],pause[1],"Late join    "+(PhotonMenu.Cloud.LateJoin?"On":"Off"),pause[2]}:pause;
        if(page==2){
            labels=new string[OptionsCount()];
            labels[0]="Sensitivity     "+(ConsolePad.Sensitivity*100).ToString("0")+"%";
            labels[1]="Invert Y axis     "+(ConsolePad.Invert?"Yes":"No");
            labels[2]="Field of view     "+ConsolePad.FieldOfView;
            labels[3]="Volume     "+(AudioListener.volume*100).ToString("0")+"%";
#if !UNITY_PS3 || UNITY_EDITOR
            string[] levels=QualitySettings.names;
            labels[4]="Quality     "+(levels.Length==0?"Auto":levels[Mathf.Clamp(QualitySettings.GetQualityLevel(),0,levels.Length-1)]);
#endif
            labels[labels.Length-4]="Brightness    "+brightness+"%";
            labels[labels.Length-3]="Player names    "+(NameRange==0?"Unlimited":NameRange+" m");
            labels[labels.Length-2]="Team flashlights    "+(Player.ShowBeams?"On":"Off");
            labels[labels.Length-1]="Back";
        }
        int change;
        int hit=PhotonMenu.DrawPause(labels,focus,page==2,mainScene,out change);
        if(hit>=0){
            focus=hit;
            if(change!=0)Adjust(hit,change);
            else Choose(hit);
        }
    }
}

