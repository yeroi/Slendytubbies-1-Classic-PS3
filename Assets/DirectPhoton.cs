using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using ExitGames.Client.Photon;
using Table=ExitGames.Client.Photon.Hashtable;
using Args=System.Collections.Generic.Dictionary<byte,object>;

// Photon Realtime operations, using the managed client for the Unity 3.5 runtime.
public sealed class DirectPhoton : IPhotonPeerListener {
    public enum Phase { Offline, Connecting, Lobby, Entering, Room, Playing }
    public sealed class Listing {
        public string Name,Code;
        public int Level,Capacity,Count;
        public bool Hidden;
        public int Minutes,Goal=10;
        public string Mode {get{return Level<=3?"Co-op":"Versus";}}
        public string Map {get{return "Forest / "+Times[(Level-1)%3];}}
    }
    public static readonly string[] Times={"Day","Dusk","Night"};
    public readonly SortedDictionary<string,Listing> Rooms=new SortedDictionary<string,Listing>();
    public readonly List<int> Actors=new List<int>();
    readonly Dictionary<int,string> names=new Dictionary<int,string>();
    readonly Dictionary<int,int> looks=new Dictionary<int,int>();
    public int LookOf(int id){int n;return looks.TryGetValue(id,out n)?n:117623;}
    public string LocalName {get; private set;}
    public string NameOf(int id){
        string alias;
        return names.TryGetValue(id,out alias)?alias:"Guest "+id;
    }
    void ReadName(int id,Table player){
        if(id<=0||id==Actor)return;
        object look=Field(player,"look");
        if(look is int && (int)look>=0 && (int)look<BetaSkin.CodeLimit)looks[id]=(int)look;
        string alias=Field(player,(byte)255) as string;
        if(SL1Profile.Valid(alias))names[id]=alias;
    }
    public Phase State {get;private set;}
    public Listing Room {get;private set;}
    public int Actor {get;private set;}
    public bool Host {get{return Actor==1;}}
    public string Message="Offline";
    public Action<int,byte,object> Receive;
    public Action<int> Departed;
    public Action Started;
    public Action Dropped;
    const byte Auth=230,Lobby=229,Create=227,Join=226,Raise=253,SetProps=252;
    const byte Launch=10,Profile=16;
    float nextProfile;
    public const string Version="sl1-classic-101";
    enum Server {Name,Master,Game}
    Server server;
    // A previous peer can still report Disconnect while Service is dispatching
    // the response that moves us from Name to Master or from Master to Game.
    sealed class LinkListener : IPhotonPeerListener {
        readonly DirectPhoton owner;
        public LinkListener(DirectPhoton client){owner=client;}
        public void DebugReturn(DebugLevel level,string text){}
        public void OnEvent(EventData e){if(owner.listener==this)owner.OnEvent(e);}
        public void OnOperationResponse(OperationResponse r){if(owner.listener==this)owner.OnOperationResponse(r);}
        public void OnStatusChanged(StatusCode s){if(owner.listener==this)owner.OnStatusChanged(s);}
    }
    LinkListener listener;
    PhotonPeer peer;
    bool useTcp,tryTcp;
    // Fall back once when the first UDP handshake cannot reach the name server.
    void RetryOrFail(string reason){
        if(server==Server.Name && State==Phase.Connecting && !useTcp && token==null){
            tryTcp=true;return;
        }
        Fail(reason);
    }
    string appId,roomKey,code;
    object token;
    bool creating,starting,sealedRoom;
    public bool LateJoin {get;private set;}
    public bool CanManage {get{return Host && !sealedRoom && Room!=null && (State==Phase.Room||State==Phase.Playing);}}
    public void ToggleLateJoin(){
        if(!CanManage||starting)return;
        bool next=!LateJoin;
        if(State==Phase.Playing){
            Table flags=new Table();flags[(byte)253]=next;flags[(byte)254]=next&&!Room.Hidden;
            Args args=new Args();args[251]=flags;args[250]=true;
            if(!Send(SetProps,args,true,true)){Message="Could not change late join.";return;}
        }
        LateJoin=next;
    }
    float deadline;
    public static string Key(string code,string password){
        if(password.Length==0)return "S1-"+code;
        // Password never goes into lobby properties or a message to another player.
        using(var sha=new SHA256Managed()){
            byte[] digest=sha.ComputeHash(Encoding.UTF8.GetBytes(Version+"|"+code+"|"+password));
            return "P1-"+BitConverter.ToString(digest).Replace("-","");
        }
    }
    public static string NewCode(){
        byte[] bytes=Guid.NewGuid().ToByteArray();
        return ((BitConverter.ToUInt32(bytes,0)%900000)+100000).ToString();
    }
    public static string Clean(string raw){
        if(raw==null)return "";
        StringBuilder text=new StringBuilder();
        foreach(char c in raw){
            if(text.Length==20)break;
            if(char.IsLetterOrDigit(c)||" -_.".IndexOf(c)>=0)text.Append(c);
        }
        return text.ToString().Trim();
    }
    public void SetAlias(string name){
        LocalName=SL1Profile.Valid(name)?name:SL1Profile.DisplayName();
    }
    float checkNameAt;
    public string Channel {get; private set;}
    public void Connect(string id){
        Close();
        Channel=UsbOptions.Channel(Version,id);
        LocalName=SL1Profile.DisplayName();
        if(string.IsNullOrEmpty(id)){Message="Missing App ID. Check SL1.CFG and choose Read ID.";return;}
        appId=id;useTcp=tryTcp=false;State=Phase.Connecting;
        Link(Server.Name,"ns.photonengine.io:5058");
    }
    void Link(Server to,string address){
        if(string.IsNullOrEmpty(address)){Fail("No server returned.");return;}
        DisposePeer();server=to;
        Message=to==Server.Game?"Joining room...":useTcp?"Connecting to Photon / TCP...":"Connecting to Photon / Europe...";
        deadline=Time.realtimeSinceStartup+(to==Server.Name?9:18);
        try{
            listener=new LinkListener(this);
            peer=new PhotonPeer(listener,useTcp?ConnectionProtocol.Tcp:ConnectionProtocol.Udp);
            peer.DisconnectTimeout=to==Server.Game?45000:15000;
            if(!peer.Connect(address,to==Server.Name?"NameServer":to==Server.Master?"Master":"Game"))RetryOrFail("Could not connect to server.");
        }catch(Exception e){Fail("Photon client / "+e.GetType().Name);}
    }
    void DisposePeer(){
        listener=null;PhotonPeer p=peer;peer=null;
        if(p!=null)try{p.Disconnect();}catch(Exception){}
    }
    public void Close(){
        State=Phase.Offline;tryTcp=false;starting=false;Actor=0;token=null;Room=null;
        deadline=0;Rooms.Clear();Actors.Clear();names.Clear();looks.Clear();DisposePeer();
    }
    void Fail(string reason){
        bool running=State==Phase.Playing;
        Close();Message=reason;
        if(running&&Dropped!=null)Dropped();
    }
    public void Tick(){
        if(peer==null)return;
        if((State==Phase.Connecting || State==Phase.Lobby || State==Phase.Room || State==Phase.Playing) && (SL1Profile.IsGuest(LocalName)||SL1Profile.Source=="Config") && Time.realtimeSinceStartup>=checkNameAt){
            checkNameAt=Time.realtimeSinceStartup+4;
            LocalName=SL1Profile.DisplayName();
            if(Actor>0)names[Actor]=LocalName;
            if(State==Phase.Room)Event(Profile,new object[]{BetaSkin.Code,LocalName},true);
        }
        var current=peer;
        try{current.Service();}catch(Exception e){if(peer==current)Fail("Transport error / "+e.GetType().Name);}
        if(current==peer&&State==Phase.Playing&&Time.realtimeSinceStartup>=nextProfile){
            nextProfile=Time.realtimeSinceStartup+4;
            Event(Profile,new object[]{BetaSkin.Code,LocalName??SL1Profile.DisplayName()},false);
        }
        if(deadline>0&&Time.realtimeSinceStartup>deadline)RetryOrFail("Photon did not respond. Check your connection.");
        if(tryTcp){
            tryTcp=false;useTcp=true;
            Link(Server.Name,"ns.photonengine.io:4533");
        }
    }
    bool Send(byte op,Args args,bool reliable,bool encrypted){
        if(peer==null)return false;
        return peer.OpCustom(op,args,reliable,0,encrypted);
    }
    public void DebugReturn(DebugLevel level,string text){} // Avoid logging credentials.
    public void OnStatusChanged(StatusCode status){
        if(peer==null)return;
        switch(status){
        case StatusCode.Connect:
            if(!peer.EstablishEncryption())Fail("Encryption failed.");break;
        case StatusCode.EncryptionEstablished:
            Args a=new Args();
            if(token!=null)a[221]=token;
            else{
                a[224]=appId;a[220]=Version;a[210]="eu";a[225]=Guid.NewGuid().ToString("N");
            }
            if(!Send(Auth,a,true,true))Fail("Authentication failed.");break;
        case StatusCode.Disconnect:case StatusCode.TimeoutDisconnect:case StatusCode.Exception:
        case StatusCode.ExceptionOnConnect:case StatusCode.ExceptionOnReceive:case StatusCode.SecurityExceptionOnConnect:
        case StatusCode.DisconnectByServer:case StatusCode.DisconnectByServerLogic:case StatusCode.DisconnectByServerUserLimit:
            RetryOrFail("Photon "+server+" / "+(useTcp?"TCP":"UDP")+" / "+status+". Press Refresh.");break;
        case StatusCode.EncryptionFailedToEstablish:
            Fail("Could not secure the Photon connection.");break;
        }
    }
    static object Value(Args p,byte key){object result;return p!=null&&p.TryGetValue(key,out result)?result:null;}
    static int Number(object x){return x is byte?(int)(byte)x:x is int?(int)x:x is short?(int)(short)x:0;}
    static object Field(Table t,object key){return t!=null&&t.ContainsKey(key)?t[key]:null;}
    static bool Is(object field,bool v){return field is bool && (bool)field==v;}
    public void Make(string name,int level,int capacity,bool hidden,string password,int minutes,int goal){
        if(State!=Phase.Lobby||level<1||level>6||capacity<2||capacity>8||Clean(name)=="")return;
        sealedRoom=false;LateJoin=true;
        Room=new Listing{Name=Clean(name),Level=level,Capacity=capacity,Minutes=minutes,Goal=goal,Hidden=hidden||password!="",Code=NewCode(),Count=1};
        code=Room.Code;roomKey=Key(code,password);creating=true;Enter();
    }
    public void EnterCode(string digits,string password){
        if(State!=Phase.Lobby||!UsbOptions.Digits(digits,6))return;
        Room=null;creating=false;code=digits;roomKey=Key(digits,password);Enter();
    }
    void Enter(){
        State=Phase.Entering;deadline=Time.realtimeSinceStartup+18;Message="Searching for room...";
        Args args=new Args();args[255]=roomKey;
        if(creating){
            Table properties=new Table();
            properties[(byte)255]=(byte)Room.Capacity;properties[(byte)254]=!Room.Hidden;
            properties[(byte)253]=true;properties[(byte)250]=new string[]{"title","level","goal","minutes"};
            properties["title"]=Room.Name;properties["level"]=Room.Level;
            properties["minutes"]=Room.Minutes;properties["goal"]=Room.Goal;
            args[248]=properties;
        }
        if(server==Server.Game){
            var player=new Table();
            player[(byte)255]=LocalName;player["look"]=BetaSkin.Code;
            args[250]=true;args[249]=player;
        }
        if(!Send(creating?Create:Join,args,true,true))Fail("Could not request room.");
    }
    public void OnOperationResponse(OperationResponse response){
        byte op=response.OperationCode; Args p=response.Parameters;
        if(response.ReturnCode!=0){
            string reason=response.ReturnCode==32738?"Photon switched servers. Rejoin the room.":op==Auth?"Access denied. Check the App ID and EU region.":
                op==Join?"Room unavailable, full, closed or wrong password.":
                op==Create?"Could not create room. Try a different code.":"Request rejected";
            reason+=" ("+response.ReturnCode+")";
            if(server==Server.Master&&(op==Create||op==Join)){
                deadline=0;State=Phase.Lobby;Message=reason;Room=null;
            }else Fail(reason);
            return;
        }
        if(op==Auth){
            if(Value(p,221)!=null)token=Value(p,221);
            if(server==Server.Name){
                if(token==null){Fail("No token received.");return;}
                Link(Server.Master,Value(p,230) as string);
            }else if(server==Server.Master){
                if(!Send(Lobby,new Args(),true,true))Fail("Could not open room list.");
            }else Enter();
        }else if(op==Lobby){
            State=Phase.Lobby;deadline=0;Message="Connected / EU";
        }else if(op==Create||op==Join){
            if(server==Server.Master){
                // Photon issues a new ticket tied to the selected game server.
                if(Value(p,221)!=null)token=Value(p,221);
                Link(Server.Game,Value(p,230) as string);return;
            }
            Actor=Number(Value(p,254));
            if(!creating)Room=ReadRoom(Value(p,248) as Table,code);
            if(Actor<1||Room==null||(creating&&Actor!=1)){Fail("Incompatible room.");return;}
            Actors.Clear();names.Clear();looks.Clear();Add(Actor);names[Actor]=LocalName??SL1Profile.DisplayName();
            int[] others=Value(p,252) as int[];
            if(others!=null)foreach(int player in others)Add(player);
            Table details=Value(p,249) as Table;
            if(details!=null)foreach(object player in details.Keys){Add(Number(player));ReadName(Number(player),details[player] as Table);}
            State=Phase.Room;deadline=0;Message="In room";
            // Returning from Game Server includes the current room properties.
            if(!creating && Is(Field(Value(p,248) as Table,"live"),true))Begin();
        }
    }
    void Add(int id){if(id>0&&!Actors.Contains(id))Actors.Add(id);}
    static Listing ReadRoom(Table p,string key){
        int level=Number(Field(p,"level")),capacity=Number(Field(p,(byte)255));
        string name=Clean(Field(p,"title") as string);
        if(level<1||level>6||capacity<2||capacity>8||name.Length==0)return null;
        int minutes=Number(Field(p,"minutes")),goal=Number(Field(p,"goal"));
        if(minutes<0||minutes>60)minutes=0;
        if(goal<1||goal>10)goal=10;
        return new Listing{Minutes=minutes,Goal=goal,Name=name,Code=key,Level=level,Capacity=capacity,Count=Number(Field(p,(byte)252)),Hidden=Is(Field(p,(byte)254),false)};
    }
    public void OnEvent(EventData ev){
        Args p=ev.Parameters;
        if(ev.Code==223&&Value(p,221)!=null){token=Value(p,221);return;}
        if((ev.Code==230||ev.Code==229)&&server==Server.Master){
            if(ev.Code==230)Rooms.Clear();
            Table list=Value(p,222) as Table;
            if(list==null)return;
            foreach(object item in list.Keys){
                string id=item as string;
                if(id==null||!id.StartsWith("S1-")||!UsbOptions.Digits(id.Substring(3),6))continue;
                string digits=id.Substring(3);
                Table properties=list[item] as Table;
                // A lobby delta may only carry a player count. Keep the known
                // properties when the server omits them, honour explicit removal.
                Listing old;
                if(properties!=null && ev.Code==229 && Rooms.TryGetValue(digits,out old)){
                    Table merged=new Table();
                    merged["title"]=old.Name;merged["level"]=old.Level;
                    merged["goal"]=old.Goal;merged["minutes"]=old.Minutes;
                    merged[(byte)255]=(byte)old.Capacity;merged[(byte)252]=(byte)old.Count;
                    foreach(object key in properties.Keys)merged[key]=properties[key];
                    properties=merged;
                }
                Listing row=ReadRoom(properties,digits);
                if(row==null||row.Hidden||Is(Field(properties,(byte)251),true)||Is(Field(properties,(byte)253),false))Rooms.Remove(digits);
                else Rooms[digits]=row;
            }
            return;
        }
        if(State!=Phase.Room&&State!=Phase.Playing)return;
        int sender=Number(Value(p,254));
        if(ev.Code==255){
            Add(sender);ReadName(sender,Value(p,249) as Table);
            // Cover clients that entered while the host was starting the level.
            if(Host && State==Phase.Playing && sender!=Actor)Event(Launch,Room.Level,true);
            return;
        }
        if(ev.Code==253){
            int target=Number(Value(p,253));
            if(target>0&&Actors.Contains(target)&&(sender==target||sender==0))ReadName(target,Value(p,251) as Table);
            return;
        }
        if(ev.Code==254){
            Actors.Remove(sender);names.Remove(sender);looks.Remove(sender);
            if(sender==1){Fail("The host left the room.");return;}
            if(Departed!=null)Departed(sender);
            return;
        }
        if(sender<=0||sender==Actor)return;
        object data=Value(p,245);
        if(ev.Code==Profile&&Actors.Contains(sender)){
            object[] fields=data as object[];
            if(fields!=null&&fields.Length==2&&fields[0] is int&&SL1Profile.Valid(fields[1] as string)){
                int code=(int)fields[0];if(code>=0&&code<BetaSkin.CodeLimit){
                    names[sender]=(string)fields[1];looks[sender]=code;
                    if(Receive!=null)Receive(sender,Profile,null);
                }
            }
            return;
        }
        if(ev.Code==Launch&&sender==1&&State==Phase.Room&&Number(data)==Room.Level){Begin();return;}
        if(State==Phase.Playing&&Actors.Contains(sender)&&Receive!=null)Receive(sender,ev.Code,data);
    }
    public bool Event(byte type,object data,bool reliable){
        Args args=new Args();args[244]=type;args[245]=data;
        return Send(Raise,args,reliable,false);
    }
    public void SealRoom(){
        if(!Host||State!=Phase.Playing)return;
        sealedRoom=true;LateJoin=false;
        Table props=new Table();props[(byte)253]=false;props[(byte)254]=false;
        Args p=new Args();p[251]=props;p[250]=true;
        Send(SetProps,p,true,true);
    }
    public void StartRound(){
        if(!Host||State!=Phase.Room||starting)return;
        Table change=new Table();change["live"]=true;
        change[(byte)253]=LateJoin;change[(byte)254]=LateJoin&&!Room.Hidden;
        Args p=new Args();p[251]=change;p[250]=true;
        starting=true;
        if(!Send(SetProps,p,true,true)||!Event(Launch,Room.Level,true)){
            starting=false;Message="Could not start. Try again.";return;
        }
        Begin();
    }
    void Begin(){
        if(State!=Phase.Room)return;
        State=Phase.Playing;starting=false;deadline=0;nextProfile=0;
        if(peer!=null)peer.SendOutgoingCommands();
        if(Started!=null)Started();
    }
}

