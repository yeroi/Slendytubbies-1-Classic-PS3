using UnityEngine;
using System;
using System.Collections.Generic;

// Cross-console
// state in this mode travels as typed Photon events, never as direct IP connections.
public class PhotonRound : MonoBehaviour {
    public static GameObject Local;
    const byte Pose=11, Pickup=12, Snapshot=13, Outcome=14;
    DirectPhoton cloud;
    GameObject victimPrefab,monsterPrefab,npc;
    GameObject[] items;
    bool versus,finished,won;
    int mask, collected, goal;
    float deadline;
    bool expired;
    float nextPose, nextState, exit;
    class Remote {
        public GameObject Root;
        public Vector3 Pos;
        public Quaternion Rot;
    }
    readonly Dictionary<int,Remote> avatars=new Dictionary<int,Remote>();
    void Awake(){
        RoundBus.ResetSafe();Local=null;cloud=PhotonMenu.Cloud;versus=cloud.Room.Level>3;
        if(versus){var gm=GetComponent<GameMenuVerses>();victimPrefab=gm.PlayerPrefab;monsterPrefab=gm.TinkyPrefab;}
        else victimPrefab=GetComponent<GameMenu>().PlayerPrefab;
        items=GameObject.FindGameObjectsWithTag("Paper");
        Array.Sort(items,delegate(GameObject a,GameObject b){
            Vector3 x=a.transform.position,y=b.transform.position;
            int k=x.x.CompareTo(y.x);if(k!=0)return k;
            k=x.z.CompareTo(y.z);return k!=0?k:x.y.CompareTo(y.y);
        });
        goal=Mathf.Clamp(cloud.Room.Goal,1,items.Length);
        if(cloud.Room.Minutes>0)deadline=Time.realtimeSinceStartup+cloud.Room.Minutes*60;
        if(!versus){
            foreach(var b in FindObjectsOfType<MonoBehaviour>())if(b.GetType().Name=="EnemyScript"){
                npc=b.gameObject;
                if(!cloud.Host){b.enabled=false;var body=npc.GetComponent<Rigidbody>();if(body)body.isKinematic=true;}
                break;
            }
        }
        cloud.Receive=OnPacket;cloud.Departed=RemovePlayer;
        RoundBus.Collect=Collect;RoundBus.Defeat=Lose;RoundBus.Caught=CatchPlayer;
    }
    void Start(){
        if(!versus)GetComponent<GameMenu>().CreatePlayer();
        else if(cloud.Host)GetComponent<GameMenuVerses>().CreateTinkyPlayer();
        else GetComponent<GameMenuVerses>().CreatePlayer();
    }
    void OnDestroy(){
        RoundBus.Collect=null;RoundBus.Defeat=null;RoundBus.Caught=null;
        if(cloud!=null){cloud.Receive=null;cloud.Departed=null;}
        Local=null;RoundBus.ResetSafe();
    }
    void RemovePlayer(int id){
        Remote r;if(avatars.TryGetValue(id,out r)){Destroy(r.Root);avatars.Remove(id);}

    }
    void CatchPlayer(Transform target){
        if(!target||cloud==null||!cloud.Host||finished||!Local)return;
        if(target==Local.transform){if(versus)return;var player=Local.GetComponent<Player>();if(player)player.Revive();return;}
        foreach(var pair in avatars)if(pair.Value.Root&&pair.Value.Root.transform==target){cloud.Event(18,pair.Key,true);break;}
    }
    void Lose(){if(cloud.Host)Finish(false);}
    void Finish(bool victory){
        if(finished)return;
        finished=true;won=victory;exit=Time.realtimeSinceStartup+4;
        if(cloud.Host){cloud.SealRoom();cloud.Event(Outcome,victory,true);}
    }
    void Collect(GameObject item){
        if(finished||!Local||(versus&&cloud.Host))return;
        int i=Array.IndexOf(items,item);
        if(i<0||i>=30)return;
        if(cloud.Host)Take(i);
        else cloud.Event(Pickup,i,true);
    }
    void Take(int i){
        if(i<0||i>=items.Length||i>=30||(mask&(1<<i))!=0)return;
        ApplyMask(mask|(1<<i));
        cloud.Event(Snapshot,mask,true);
        if(collected>=goal)Finish(true);
    }
    void ApplyMask(int state){
        for(int i=0;i<items.Length&&i<30;i++)if((state&(1<<i))!=0&&(mask&(1<<i))==0){
            if(items[i])items[i].SetActive(false);
            collected++;mask|=1<<i;
        }
    }
    static bool Valid(float[] v){
        if(v==null||(v.Length!=4&&v.Length!=8))return false;
        foreach(float f in v)if(float.IsNaN(f)||float.IsInfinity(f)||Mathf.Abs(f)>100000)return false;
        return true;
    }
    Remote SpawnRemote(int id,Vector3 position){
        bool monster=versus&&id==1;
        GameObject prefab=monster?monsterPrefab:victimPrefab;
        var root=new GameObject("Participante "+id);
        root.transform.position=position;
        if(!monster){
            root.tag="Player";
            var hit=root.AddComponent<CapsuleCollider>();
            var source=prefab.GetComponent<CharacterController>();
            if(source){hit.height=source.height;hit.radius=source.radius;hit.center=source.center;}
        }
        root.transform.localScale=prefab.transform.localScale;
        if(!monster)Player.SeparateActors(root);
        BetaSkin.CopyModel(prefab,monster,root.transform);
        BetaSkin.Apply(root,cloud.LookOf(id),cloud.NameOf(id),false);
        var result=new Remote{Root=root,Pos=position,Rot=Quaternion.identity};
        avatars[id]=result;return result;
    }
    void OnPacket(int id,byte type,object data){
        if(finished)return;
        if(type==18&&id==1&&data is int&&(int)data==cloud.Actor&&Local){var player=Local.GetComponent<Player>();if(player)player.Revive();return;}
        if(type==15&&id==1&&data is int&&deadline>0){deadline=Time.realtimeSinceStartup+Mathf.Clamp((int)data,0,3600);return;}
        if(type==Outcome&&id==1&&data is bool){Finish((bool)data);return;}
        if(type==Snapshot&&id==1&&data is int){ApplyMask((int)data);return;}
        Remote r;
        if(type==16){if(avatars.TryGetValue(id,out r)&&r.Root)BetaSkin.Apply(r.Root,cloud.LookOf(id),cloud.NameOf(id),false);return;}
        if(type==Pickup&&cloud.Host&&data is int&&avatars.TryGetValue(id,out r)){
            int i=(int)data;
            if(i>=0&&i<items.Length&&items[i]&&(items[i].transform.position-r.Pos).sqrMagnitude<100)Take(i);
            return;
        }
        if(type==17){
            var v=data as float[];
            if(!Valid(v)||v.Length!=4||!avatars.TryGetValue(id,out r)||!r.Root)return;
            var direction=new Vector3(v[0],v[1],v[2]);
            if(Mathf.Abs(direction.sqrMagnitude-1f)>.05f)return;
            var beam=r.Root.GetComponent<TeamVisuals>();
            if(beam)beam.SetBeam(v[3]>.5f,Quaternion.LookRotation(direction));
            return;
        }
        if(type!=Pose)return;
        float[] p=data as float[];
        if(!Valid(p))return;
        Vector3 position=new Vector3(p[0],p[1],p[2]);
        if(!avatars.TryGetValue(id,out r))r=SpawnRemote(id,position);
        // A respawn is a teleport, not a high-speed sweep through other players.
        if((position-r.Pos).sqrMagnitude>64f)r.Root.transform.position=position;
        r.Pos=position;r.Rot=Quaternion.Euler(0,p[3],0);
        if(id==1&&npc&&p.Length==8){
            npc.transform.position=new Vector3(p[4],p[5],p[6]);npc.transform.rotation=Quaternion.Euler(0,p[7],0);
        }
    }
    void Update(){
        if(finished){
            if(Time.realtimeSinceStartup>exit)ConsoleMenu.Leave();
            return;
        }
        if(!Local||!PhotonMenu.InGame)return;
        if(cloud.Host&&deadline>0&&Time.realtimeSinceStartup>=deadline){
            expired=true;Finish(false);return;
        }
        foreach(var pair in avatars){
            Remote r=pair.Value;
            r.Root.transform.position=Vector3.Lerp(r.Root.transform.position,r.Pos,Time.deltaTime*14);
            r.Root.transform.rotation=Quaternion.Slerp(r.Root.transform.rotation,r.Rot,Time.deltaTime*14);
        }
        if(Time.realtimeSinceStartup>=nextPose){
            nextPose=Time.realtimeSinceStartup+.1f;
            Vector3 p=Local.transform.position;float y=Local.transform.eulerAngles.y;
            if(cloud.Host&&npc){
                Vector3 v=npc.transform.position;
                cloud.Event(Pose,new float[]{p.x,p.y,p.z,y,v.x,v.y,v.z,npc.transform.eulerAngles.y},false);
            }else cloud.Event(Pose,new float[]{p.x,p.y,p.z,y},false);
        }
        if(cloud.Host&&Time.realtimeSinceStartup>=nextState){
            nextState=Time.realtimeSinceStartup+2;cloud.Event(Snapshot,mask,true);
            if(deadline>0)cloud.Event(15,Mathf.CeilToInt(deadline-Time.realtimeSinceStartup),false);
        }
    }
    void OnGUI(){
        GUI.depth=-110;
        int seconds=Mathf.Max(0,Mathf.CeilToInt(deadline-Time.realtimeSinceStartup));
        string timer=deadline>0?"      "+(seconds/60)+":"+(seconds%60).ToString("00"):"";
        RoundHud.Draw(collected,goal,cloud.Actors.Count,timer);
        if(finished)GUI.Box(new Rect(Screen.width/2-160,Screen.height/2-30,320,60),won?"Objective complete":expired||deadline>0&&seconds==0?"Time up":"The enemy won");
    }
}

