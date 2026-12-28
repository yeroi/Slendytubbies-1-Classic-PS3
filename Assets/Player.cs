using UnityEngine;


public class Player : MonoBehaviour
{
    public static Camera View;
    BetaAppearance look;
    Camera localView;
    [RPC]
    void ShareSkin(int code,string alias,NetworkMessageInfo info){
        var view=GetComponent<NetworkView>();
        if(!view||view.isMine||view.owner!=info.sender||code<0||code>=BetaSkin.CodeLimit)return;
        BetaSkin.Apply(gameObject,code,SL1Profile.Valid(alias)?alias:"Guest",false);
    }
    Light lamp;
    float beamPower;
    AudioSource lampSource;
    AudioClip lampSound;
    Vector3 eyes;
    Renderer[] localHead;
    bool external;
    Transform costume;
    Vector3 originalPose;
    readonly RaycastHit[] obstacles=new RaycastHit[16];

    void Awake()
    {
        // Auxiliary and remote views must never process local input.
        foreach (MouseLook look in GetComponentsInChildren<MouseLook>(true))
            look.enabled=false;
        foreach (Camera cam in GetComponentsInChildren<Camera>(true))
            cam.enabled=false;
        foreach (AudioListener listener in GetComponentsInChildren<AudioListener>(true))
            listener.enabled = false;
    }

    // Catching is determined by range and visibility, never by pushing a controller.
    public static void SeparateActors(GameObject actor){
        var body=actor.GetComponent<Collider>();
        if(!body || !body.enabled)return;
        foreach(var other in FindObjectsOfType<Player>()){
            if(other.gameObject==actor)continue;
            var cc=other.GetComponent<CharacterController>();
            if(cc&&cc.enabled)Physics.IgnoreCollision(body,cc,true);
        }
        foreach(var monster in FindObjectsOfType<MonoBehaviour>()){
            if(!monster || monster.GetType().Name!="EnemyScript")continue;
            if(monster.gameObject==actor)continue;
            foreach(var solid in monster.GetComponentsInChildren<Collider>())
                if(solid.enabled && !solid.isTrigger)Physics.IgnoreCollision(body,solid,true);
        }
    }

    public static void ActivateCamera(GameObject actor, Camera spawn)
    {
        if (PhotonMenu.InGame) PhotonRound.Local = actor;
        Camera view = actor.transform.Find("Camera").GetComponent<Camera>();
        var player=actor.GetComponent<Player>();
        if(!PhotonMenu.InGame&&(Network.isClient||Network.isServer))player.StartCounter();
        SeparateActors(actor);player.home=actor.transform.position; RoundBus.ResetSafe(); player.localView=View=view;
        BetaSkin.Apply(actor,BetaSkin.Code,null,false);
        player.look=actor.GetComponent<BetaAppearance>();
        player.look.ShowHat(false);
        var bodyLook=actor.GetComponent<MouseLook>();
        var eyeLook=view.GetComponent<MouseLook>();
        bodyLook.BindPlayerView(view.transform,eyeLook ? eyeLook.sensitivityY : 15f);
        bodyLook.enabled=true;
        // Original body, hands and torch stay visible below the eyes.
        player.eyes=view.transform.localPosition;
        player.costume=actor.transform.Find("multiplayertubby");
        if(player.costume)player.originalPose=player.costume.localPosition;
        view.nearClipPlane=.10f;
        view.fieldOfView=ConsolePad.FieldOfView;
        var hidden=new System.Collections.Generic.List<Renderer>();
        foreach(var mesh in actor.GetComponentsInChildren<Renderer>(true)){
            // Only cosmetic children use this layer. Do not change the controller or hitboxes.
            if(mesh.transform!=actor.transform && !mesh.GetComponent<Collider>())mesh.gameObject.layer=30;
            if(mesh.name=="headmesh" || mesh.name=="Cylinder002" || mesh.name=="Tinkywinky"){
                if(mesh.enabled)hidden.Add(mesh);
                mesh.enabled=false;
            }
        }
        player.localHead=hidden.ToArray();
        foreach(MonoBehaviour b in actor.GetComponentsInChildren<MonoBehaviour>(true)){
            if(!b||b.GetType().Name!="flashlight")continue;
            var field=b.GetType().GetField("switchsound");
            if(field!=null)player.lampSound=field.GetValue(b) as AudioClip;
            if(!player.lampSource)player.lampSource=b.GetComponent<AudioSource>();
            b.enabled=false;
        }
        player.ApplySky();
        if(!view.GetComponent<SL1Mist>())view.gameObject.AddComponent<SL1Mist>();
        foreach(var light in actor.GetComponentsInChildren<Light>(true)){
            if(light.type==LightType.Spot && light.transform.IsChildOf(view.transform)){
                if(player.lamp){light.enabled=false;continue;}
                player.lamp=light;
                // Keep the original cookie, limit overexposure on the terrain.
                player.beamPower=light.intensity=Mathf.Clamp(light.intensity*.78f,.62f,.96f);
                light.spotAngle=Mathf.Clamp(light.spotAngle,38f,55f);
                light.range=Mathf.Clamp(light.range,20f,34f);
                light.shadows=LightShadows.None;
                if(!player.lampSource)player.lampSource=light.GetComponent<AudioSource>();
                light.cullingMask &= ~(1<<30);
                light.renderMode=LightRenderMode.ForcePixel;
                light.transform.localRotation=Quaternion.identity;
            }else if(light.type==LightType.Point)light.enabled=false;
        }
        // The level's LookAt object also has a full-screen camera. Keep its
        // tracking behaviour, but don't render the world a second time.
        foreach (var other in Camera.allCameras)
            if (other.name=="LookAt" && !other.targetTexture) other.enabled=false;
        view.enabled = true;
        spawn.enabled = false;
        AudioListener oldListener = spawn.GetComponent<AudioListener>();
        if (oldListener) oldListener.enabled = false;
        AudioListener listener = view.GetComponent<AudioListener>();
        if (listener) listener.enabled = true;
        else view.gameObject.AddComponent<AudioListener>();
    }

    void ApplySky(){
        Material original=RenderSettings.skybox;
        Skybox current=localView.GetComponent<Skybox>();
        if(current&&current.material)original=current.material;
        if(!original || !original.HasProperty("_FrontTex") || !original.GetTexture("_FrontTex"))return;
        Shader shader=Resources.Load<Shader>("SL1DaySky");
        if(!shader || !shader.isSupported)return;
        // Preserve the six original faces, bypass the legacy HDR decoder on LDR clouds.
        daySky=new Material(shader);
        foreach(string face in new string[]{"_FrontTex","_BackTex","_LeftTex","_RightTex","_UpTex","_DownTex"})
            daySky.SetTexture(face,original.GetTexture(face));
        Skybox sky=localView.GetComponent<Skybox>();
        if(!sky)sky=localView.gameObject.AddComponent<Skybox>();
        sky.material=daySky;
    }
    Material daySky;
    void OnDestroy(){if(counter==this){counter=null;RoundBus.Lan=null;}if(daySky)Destroy(daySky);}
    void SwitchView(){external=!external;}
    void LateUpdate(){
        if(!localView || !localView.enabled)return;
        GroundGuard();SyncCounter();SendChase();
        if(ConsolePad.ChangeView)SwitchView();
        if(localView.fieldOfView!=ConsolePad.FieldOfView)localView.fieldOfView=ConsolePad.FieldOfView;
        Transform t=localView.transform;
        Vector3 pivot=transform.TransformPoint(eyes);
        float distance=0;
        if(external){
            Vector3 offset=-t.forward*3.1f+transform.right*.54f-Vector3.up*.12f;
            Vector3 dir=offset.normalized;
            distance=offset.magnitude;
            int count=Physics.SphereCastNonAlloc(pivot,.17f,dir,obstacles,distance,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            for(int i=0;i<count;i++){
                if(!obstacles[i].collider.transform.IsChildOf(transform))
                    distance=Mathf.Min(distance,Mathf.Max(0,obstacles[i].distance-.06f));
            }
            t.position=distance>.78f ? pivot+dir*distance : pivot;
        }else t.localPosition=eyes;
        foreach(var part in localHead)if(part)part.enabled=distance>.78f;
        if(look)look.ShowHat(distance>.78f);
        if(costume){
            float down=distance>.78f ? 0f : Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.2f,.94f,-t.forward.y));
            costume.localPosition=originalPose-Vector3.forward*(down*.32f);
        }
        if(lamp){
            if(!ConsolePad.Blocked&&!ConsolePad.MenuBusy&&(ConsolePad.Flash||Input.GetKeyDown(KeyCode.F)||Input.GetMouseButtonDown(1)))ToggleLamp();
            Vector3 aim=t.forward;
            if(distance>.78f){
                RaycastHit target;
                if(Physics.Raycast(t.position,t.forward,out target,lamp.range+distance,~(1<<30),QueryTriggerInteraction.Ignore)&&target.distance>distance+.5f)
                    aim=(target.point-pivot).normalized;
            }
            // Soften the hot spot on nearby trunks and players without reducing range.
            if(lamp.enabled){
                RaycastHit surface;
                float scale=1f;
                if(Physics.Raycast(pivot,aim,out surface,4f,~(1<<30),QueryTriggerInteraction.Ignore))
                    scale=Mathf.SmoothStep(.58f,1f,Mathf.InverseLerp(.6f,4f,surface.distance));
                lamp.intensity=Mathf.MoveTowards(lamp.intensity,beamPower*scale*ConsoleMenu.LightScale,Time.unscaledDeltaTime*3.5f);
            }
            lamp.transform.position=pivot+aim*.08f;
            lamp.transform.rotation=Quaternion.LookRotation(aim,t.up);
            SendBeam();
        }
    }
    static Player counter;
    GameObject[] pickups;
    int bits,numTaken,teamSize;
    float nextRefresh,complete;
    void StartCounter(){
        counter=this;
        pickups=GameObject.FindGameObjectsWithTag("Paper");
        System.Array.Sort(pickups,delegate(GameObject a,GameObject b){
            var x=a.transform.position;var y=b.transform.position;
            int k=x.x.CompareTo(y.x);if(k!=0)return k;
            k=x.z.CompareTo(y.z);return k!=0?k:x.y.CompareTo(y.y);
        });
        if(pickups.Length>0&&pickups.Length<=30)RoundBus.Lan=RequestItem;
        Debug.Log("LAN custards total="+pickups.Length);
    }
    void RequestItem(GameObject item){
        if(!item||!item.activeSelf||returning>Time.time)return;
        int n=System.Array.IndexOf(pickups,item);if(n<0)return;
        if(Network.isServer){
            int scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex;
            if(scene<=3||(scene>=7&&scene<=9))UpdateCounter(bits|(1<<n));
        }else GetComponent<NetworkView>().RPC("RequestCustard",RPCMode.Server,n);
    }
    [RPC] void RequestCustard(int n,NetworkMessageInfo info){
        if(!Network.isServer||!counter||n<0||n>=counter.pickups.Length)return;
        var view=GetComponent<NetworkView>();var item=counter.pickups[n];
        if(!view||view.owner!=info.sender||!item||!item.activeSelf||(item.transform.position-transform.position).sqrMagnitude>64)return;
        counter.UpdateCounter(counter.bits|(1<<n));
    }
    [RPC] void Custards(int state,int players,NetworkMessageInfo info){
        if(!Network.isClient||Network.connections.Length<1||info.sender!=Network.connections[0]||!counter)return;
        counter.teamSize=Mathf.Clamp(players,1,8);
        counter.UpdateCounter(state);
    }
    void UpdateCounter(int state){
        for(int i=0;i<pickups.Length;i++){
            int flag=1<<i;
            if((bits&flag)!=0||(state&flag)==0)continue;
            bits|=flag;numTaken++;if(pickups[i])pickups[i].SetActive(false);
            Debug.Log("LAN team total="+numTaken);
        }
        if(numTaken==pickups.Length&&complete==0&&numTaken>0)complete=Time.time+5;
        if(Network.isServer)nextRefresh=0;
    }
    void SyncCounter(){
        if(counter!=this)return;
        if(Network.isServer&&Time.time>=nextRefresh){
            teamSize=Network.connections.Length+1;
            if(teamSize>1)GetComponent<NetworkView>().RPC("Custards",RPCMode.Others,bits,teamSize);
            nextRefresh=Time.time+.75f;
        }
        if(complete>0&&Time.time>=complete){complete=0;ConsoleMenu.Leave();}
    }
    Vector3 home;
    Texture2D captured;
    float returning;
    void CaughtHere(){
        if(!Network.isServer)return;
        var net=GetComponent<NetworkView>();
        if(!net)return;
        if(net.isMine)Revive();else net.RPC("ServerCaught",net.owner);
    }
    [RPC] void ServerCaught(NetworkMessageInfo info){
        if(Network.isClient&&Network.connections.Length>0&&info.sender==Network.connections[0]&&GetComponent<NetworkView>().isMine)Revive();
    }
    bool respawning;
    public void Revive(){
        if(!localView||respawning||returning>Time.time)return;
        respawning=true;
        if(!captured)captured=Resources.Load<Texture2D>("Perfil/Caught");
        returning=Time.time+2.5f;
        StartCoroutine(ReturnToSpawn());
    }
    System.Collections.IEnumerator ReturnToSpawn(){
        var motor=GetComponent<CharacterMotor>();var drive=GetComponent<FPSInputController>();
        bool run=motor&&motor.enabled,walk=drive&&drive.enabled;
        if(drive)drive.enabled=false;if(motor)motor.enabled=false;
        yield return new WaitForSeconds(2.5f);
        var cc=GetComponent<CharacterController>();bool active=cc&&cc.enabled;
        if(active)cc.enabled=false;
        transform.position=home;checkpoint=home;groundedOnce=false;
        if(active)cc.enabled=true;
        SeparateActors(gameObject);
        if(motor){
            motor.movement.velocity=Vector3.zero;motor.movement.frameVelocity=Vector3.zero;
            motor.movingPlatform.activePlatform=null;motor.movingPlatform.hitPlatform=null;
            motor.movingPlatform.platformVelocity=Vector3.zero;
            motor.inputJump=false;motor.jumping.jumping=false;
            motor.jumping.holdingJumpButton=false;motor.jumping.lastButtonDownTime=-100;
            motor.enabled=run;
        }
        if(drive)drive.enabled=walk;
        respawning=false;Debug.Log("Respawned in current room");
    }
    void OnGUI(){
        if(counter==this&&pickups!=null&&pickups.Length>0){
            RoundHud.Draw(numTaken,pickups.Length,Mathf.Max(teamSize,1),"");
            if(complete>0)GUI.Box(new Rect(Screen.width/2-145,Screen.height/2-24,290,48),"All custards collected");
        }
        if(returning<=Time.time||!localView)return;
        if(ConsolePad.MenuBusy)return;
        var color=GUI.color;GUI.depth=-50;
        float left=returning-Time.time;
        GUI.color=new Color(0,0,0,Mathf.Clamp01(left*2.7f)*.92f);
        Rect full=new Rect(0,0,Screen.width,Screen.height);
        GUI.DrawTexture(full,Texture2D.whiteTexture);
        GUI.color=new Color(1,1,1,Mathf.Clamp01(left*3));
        if(captured)GUI.DrawTexture(full,captured,ScaleMode.ScaleToFit,true);
        var label=new GUIStyle(GUI.skin.label);
        label.font=Resources.Load<Font>("ST3Lobby/LD SLENDER");label.fontSize=Mathf.RoundToInt(Screen.height*.046f);
        label.alignment=TextAnchor.MiddleCenter;label.normal.textColor=Color.white;
        GUI.Label(new Rect(0,Screen.height*.61f,Screen.width,Screen.height*.1f),"RESPAWNING IN "+Mathf.CeilToInt(left),label);
        GUI.color=color;
    }
    public static bool ShowBeams=true;
    public static void ToggleBeams(){
        ShowBeams=!ShowBeams;
        PlayerPrefs.SetInt("ShowOtherBeams",ShowBeams?1:0); PlayerPrefs.Save();
    }
    public static Vector3 SpawnPoint(Transform start){
        int id=0;
        if(PhotonMenu.InGame)id=Mathf.Max(0,PhotonMenu.Cloud.Actor-1);
        else if(Network.isClient){if(!int.TryParse(Network.player.ToString(),out id)||id<1)id=1;}
        Vector3 home=start.position;
        if(id==0)return home;
        for(int i=0;i<24;i++){
            int seat=(id-1+i)%24;
            Vector3 p=home+Quaternion.Euler(0,45*(seat%8),0)*start.right*(2.5f+2*(seat/8));
            RaycastHit h;
            if(!Physics.Raycast(p+Vector3.up*3,Vector3.down,out h,12,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)||h.normal.y<.56f)continue;
            if(Physics.CheckCapsule(h.point+Vector3.up*.49f,h.point+Vector3.up*1.6f,.37f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
            p.y=Mathf.Max(home.y,h.point.y+1);
            if(!Physics.Linecast(home+Vector3.up*.4f,p+Vector3.up*.4f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))return p;
        }
        return home+start.right*2.15f;
    }
    float sendAt;
    bool lastPower;
    Quaternion lastAim=Quaternion.identity;
    [RPC] void BeamState(bool power,Quaternion aim,NetworkMessageInfo info){
        var v=GetComponent<NetworkView>();
        if(!v || v.isMine || v.owner!=info.sender)return;
        var remote=GetComponent<TeamVisuals>();
        if(!remote)remote=gameObject.AddComponent<TeamVisuals>();
        remote.SetBeam(power,aim);
    }
    float chaseTime;
    void SendChase(){
        if(!Network.isServer||!GameMenu.Enemy||Time.time<chaseTime||Network.connections.Length==0)return;
        var v=GetComponent<NetworkView>();if(!v||!v.isMine)return;
        var t=GameMenu.Enemy.transform;
        v.RPC("Chase",RPCMode.Others,t.position,t.eulerAngles.y);
        chaseTime=Time.time+.1f;
    }
    [RPC] void Chase(Vector3 p,float yaw,NetworkMessageInfo info){
        if(!Network.isClient || Network.connections.Length==0 || info.sender!=Network.connections[0] || !GameMenu.Enemy)return;
        if(!(p.sqrMagnitude<10000000000f)||!(Mathf.Abs(yaw)<361))return;
        GameMenu.Enemy.transform.position=p;GameMenu.Enemy.transform.rotation=Quaternion.Euler(0,yaw,0);
    }
    void SendBeam(){
        if(!lamp || (!PhotonMenu.InGame&&!Network.isClient&&!Network.isServer))return;
        if(!UnityEngine.SceneManagement.SceneManager.GetActiveScene().name.StartsWith("Multiplayer"))return;
        var rot=lamp.transform.rotation;float now=Time.realtimeSinceStartup;
        if(lastPower==lamp.enabled && (now<sendAt || (now<sendAt+.55f&&Quaternion.Angle(lastAim,rot)<1.25f)))return;
        sendAt=now+.10f;lastPower=lamp.enabled;lastAim=rot;
        if(PhotonMenu.InGame){
            Vector3 forward=rot*Vector3.forward;
            PhotonMenu.Cloud.Event(17,new float[]{forward.x,forward.y,forward.z,lastPower?1f:0f},false);
        }else{
            var v=GetComponent<NetworkView>();
            if(v && v.isMine && Network.connections.Length>0)v.RPC("BeamState",RPCMode.Others,lastPower,rot);
        }
    }
    Vector3 checkpoint;
    bool groundedOnce;
    float nextGround;
    void GroundGuard(){
        var cc=GetComponent<CharacterController>();if(!cc||!cc.enabled)return;
        Vector3 p=transform.position;
        if(groundedOnce && p.y<checkpoint.y-7){
            cc.enabled=false; transform.position=checkpoint+Vector3.up*.35f;cc.enabled=true;SeparateActors(gameObject);nextGround=Time.time+.5f;return;
        }
        if(Time.time<nextGround)return;
        nextGround=Time.time+.2f;
        Vector3 sole=transform.TransformPoint(cc.center-Vector3.up*cc.height*.5f);
        RaycastHit hit;
        if(Physics.Raycast(sole+Vector3.up*.32f,Vector3.down,out hit,.6f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)&&hit.normal.y>.65f&&!hit.transform.IsChildOf(transform)){
            checkpoint=p;groundedOnce=true;
        }
        var ground=Terrain.activeTerrain;
        if(!ground)return;
        var pos=p-ground.transform.position; var size=ground.terrainData.size;
        if(pos.x<0||pos.z<0||pos.x>size.x||pos.z>size.z)return;
        float height=ground.SampleHeight(p)+ground.transform.position.y;
        if(sole.y<height-1.6f && !Physics.Raycast(sole+Vector3.up*.25f,Vector3.down,.75f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)){
            cc.enabled=false;
            transform.position=groundedOnce?checkpoint+Vector3.up*.45f:p+Vector3.up*(height-sole.y+.22f);
            cc.enabled=true;SeparateActors(gameObject);
        }
    }
    void ToggleLamp(){
        if(!lamp)return;
        lamp.enabled=!lamp.enabled;
        if(lampSource&&lampSound)lampSource.PlayOneShot(lampSound);
    }

    void Start()
    {
		// destroy all character controller components if this player does not belong to the host
		// otherwise user input will be trying to controll all players
		var net=GetComponent<NetworkView>();
        if(RoundBus.Active||!net)return;
        if(net.isMine&&(Network.isServer||Network.isClient)&&UnityEngine.SceneManagement.SceneManager.GetActiveScene().name.StartsWith("Multiplayer"))
            net.RPC("ShareSkin",RPCMode.OthersBuffered,BetaSkin.Code,SL1Profile.DisplayName());
        if(!net.isMine)
		{
            foreach(var l in GetComponentsInChildren<Light>(true))if(l.name!="Teammate beam")l.enabled=false;
			Destroy(this.GetComponent<FPSInputController>());
			Destroy(this.GetComponent<CharacterMotor>());
			Destroy(this.GetComponent<CharacterController>());
			Destroy(this.GetComponent<MouseLook>());
		}
    }
}


