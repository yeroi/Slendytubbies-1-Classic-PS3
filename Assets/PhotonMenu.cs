using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public class PhotonMenu : MonoBehaviour {
    public static DirectPhoton Cloud;
    static PhotonMenu self;
    public static bool Opened;
    public static int LastFrame=-1;
    public static bool InGame {get{return Cloud!=null&&Cloud.State==DirectPhoton.Phase.Playing;}}
    enum Page { Browser, Create, Code, Room, LAN, Setup }
    Page page;
    int selected, filter, start, mode, lighting, max=4, access;
    int timer,goal=10;
    static readonly int[] limits={0,5,10,15,20,30,45,60};
    int field=-1, cursor;
    static string sessionTitle;
    static string DefaultTitle(){
        if(sessionTitle==null){
            const string key="SL1PreviousRoomNumber";
            int previous=PlayerPrefs.GetInt(key,-1);
            int number=UnityEngine.Random.Range(100,1000);
            if(number==previous)number=number==999?100:number+1;
            sessionTitle="Room "+number;
            PlayerPrefs.SetInt(key,number);
            PlayerPrefs.Save();
        }
        return sessionTitle;
    }
    string title="", password="", digits="", draft="", notice="";
    bool launch, lost, loading;
    readonly Wardrobe wardrobe=new Wardrobe();
    public static bool Square {get{return Input.GetKeyDown(KeyCode.Joystick1Button2)||Input.GetKeyDown(KeyCode.E);}}
    string manualId="";
    readonly List<DirectPhoton.Listing> listed=new List<DirectPhoton.Listing>();
    static readonly string[] filters={"All","Co-op","Versus"};
    static readonly string[] privacy={"Public","Code only","Code and password"};
    const string chars="ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789 -_.";
    public static void Open(bool local){
        if(!self||Opened||InGame||self.loading)return;
        Opened=ConsolePad.MenuBusy=true;LastFrame=ConsolePad.MenuFrame=Time.frameCount;
        ConsoleMenu.SetLobby(true);
        SL1Profile.AllowLookup=true;
        if(local)Cloud.SetAlias(SL1Profile.DisplayName());
        self.Go(local?Page.LAN:Page.Browser);
        if(!local)self.StartCoroutine(self.AfterDraw());
    }
    System.Collections.IEnumerator AfterDraw(){
        yield return null;yield return null;
        if(Opened&&page==Page.Browser&&!wardrobe.Active&&Cloud.State==DirectPhoton.Phase.Offline)Reload();
    }
    UnityEngine.Object[] warm=new UnityEngine.Object[8];
    System.Collections.IEnumerator Start(){
        if(SceneManager.GetActiveScene().name!="mainmeny")yield break;
        yield return null;yield return null;
        string[] names={"Arrow","acid","LD SLENDER","menuButton1","menuButton2","menuButton4","window_0","Window_2"};
        for(int i=0;i<names.Length;i++){
            if(Opened||loading||SceneManager.GetActiveScene().name!="mainmeny")yield break;
            var request=Resources.LoadAsync("ST3Lobby/"+names[i]);
            yield return request;warm[i]=request.asset;
        }
    }
    void OpenBrowser(){Open(false);}
    bool fromTitle;
    public static void OpenProfile(){
        if(!self||Opened||InGame||self.loading)return;
        Opened=ConsolePad.MenuBusy=true;
        LastFrame=ConsolePad.MenuFrame=Time.frameCount;
        ConsoleMenu.SetLobby(true);
        self.fromTitle=true;
        self.wardrobe.Open();
    }
    void FinishProfile(){
        if(!fromTitle||wardrobe.Active)return;
        fromTitle=false;
        Opened=ConsolePad.MenuBusy=false;
        LastFrame=ConsolePad.MenuFrame=Time.frameCount;
        ConsoleMenu.Restore();
    }
    void Awake(){
        self=this;title=DefaultTitle();BetaSkin.Read();Cloud=new DirectPhoton();Cloud.SetAlias(SL1Profile.DisplayName());
        Cloud.Started=delegate{launch=true;};
        Cloud.Dropped=delegate{lost=true;};
    }
    public static void Shutdown(){
        if(Cloud!=null)Cloud.Close();
        ConsolePad.Loading=false;
        Application.backgroundLoadingPriority=ThreadPriority.Normal;
        Opened=ConsolePad.MenuBusy=false;LastFrame=ConsolePad.MenuFrame=Time.frameCount;ConsoleMenu.SetLobby(false);
        if(self){self.fromTitle=false;self.wardrobe.Close();self.loading=false;self.launch=self.lost=false; self.password=self.draft="";self.field=-1;}
    }
    void OnApplicationQuit(){Shutdown();}
    void OnLevelWasLoaded(int id){
        if(loading){
            Application.backgroundLoadingPriority=ThreadPriority.Normal;
            ConsolePad.Loading=false;ConsolePad.ResetLook();Input.ResetInputAxes();
            LastFrame=ConsolePad.MenuFrame=Time.frameCount;
        }
        loading=false;
        if((id==0||id==10)&&InGame)Shutdown();
    }
    void Reload(){
        ConsoleMenu.Config=UsbOptions.Read();
        if(manualId!="")ConsoleMenu.Config.AppId=manualId;
        SL1Profile.ConfigName=ConsoleMenu.Config.PlayerName;
        filter=0;
        Cloud.Connect(ConsoleMenu.Config.AppId);
        if(!ConsoleMenu.Config.Ready)Cloud.Message=ConsoleMenu.Config.Status;
        notice="";start=0;
    }
    readonly LobbyFocus focusGrid=new LobbyFocus();
    void Go(Page p){
        if(p==Page.Browser)focusGrid.Reset();
        page=p;selected=p==Page.Browser?3:0;field=-1;draft=notice=password="";
        if(p==Page.Code)digits="";
    }
    void Back(){
        if(field>=0){field=-1;draft="";return;}
        if(page==Page.Browser){Shutdown();ConsoleMenu.Restore();return;}
        bool reconnect=page==Page.Room||Cloud.State==DirectPhoton.Phase.Entering;
        Go(Page.Browser);
        if(reconnect)Reload();
    }
    void Filter(){
        listed.Clear();
        foreach(DirectPhoton.Listing row in Cloud.Rooms.Values)
            if(filter==0||filter==(row.Level<=3?1:2))listed.Add(row);
        start=Mathf.Clamp(start,0,Mathf.Max(0,listed.Count-6));
    }
    static readonly int[] createOrder={0,4,5,2,1,3,6,7,8};
    int NextSelection(int direction){
        if(page==Page.Create)return createOrder[ConsolePad.Wrap(Array.IndexOf(createOrder,selected)+direction,createOrder.Length)];
        return ConsolePad.Wrap(selected+direction,Count());
    }
    int Count(){
        if(page==Page.Browser)return 7+Mathf.Min(listed.Count,6);
        if(page==Page.Create)return 9;
        if(page==Page.Setup)return 3;
        if(page==Page.LAN||page==Page.Code)return 3;
        return Cloud.Host?3:1;
    }
    void Update(){
        Cloud.Tick();
        if(loading){Input.ResetInputAxes();return;}
        if(lost){Debug.LogWarning("Game closed / "+Cloud.Message);ConsoleMenu.Leave();return;}
        if(launch){
            launch=false;Opened=false;LastFrame=ConsolePad.MenuFrame=Time.frameCount;
            password=draft="";
            int level=Cloud.Room.Level;
            if(level<1||level>6||!Application.CanStreamedLevelBeLoaded(level)){
                Shutdown();Open(false);notice="The selected scene is missing.";return;
            }
            loading=ConsolePad.Loading=ConsolePad.MenuBusy=true;
            ConsolePad.ResetLook();ConsoleMenu.SetLobby(true);
            Application.backgroundLoadingPriority=ThreadPriority.BelowNormal;
            try{if(SceneManager.LoadSceneAsync(level)!=null)return;}
            catch(Exception err){Debug.LogError("Match load "+err.GetType().Name);}
            Shutdown();Open(false);notice="Could not load the match.";return;
        }
        if(!Opened||LastFrame==Time.frameCount)return;
        LastFrame=Time.frameCount;
        if(wardrobe.Active){wardrobe.Tick();FinishProfile();return;}
        if(Cloud.State==DirectPhoton.Phase.Room && page!=Page.Room)Go(Page.Room);
        if(page==Page.Room&&Cloud.State==DirectPhoton.Phase.Offline)Go(Page.Browser);
        if(field>=0&&Input.GetKeyDown(KeyCode.Backspace)){Key(Alphabet().Length);return;}
        if(ConsolePad.Back||Input.GetKeyDown(KeyCode.Escape)){Back();return;}
        if(field>=0){InputField();return;}
        if(Cloud.State==DirectPhoton.Phase.Entering)return;
        if(page==Page.Room&&Square){if(Cloud.Host)Cloud.StartRound();return;}
        if(page==Page.Browser){
            if(Square){selected=14;wardrobe.Open();return;}
            Filter();
            if(Input.GetKeyDown(KeyCode.Joystick1Button4)||Input.GetKeyDown(KeyCode.PageUp))start=Mathf.Max(0,start-6);
            if(Input.GetKeyDown(KeyCode.Joystick1Button5)||Input.GetKeyDown(KeyCode.PageDown))start=Mathf.Min(Mathf.Max(0,listed.Count-6),start+6);
        }
        if(page==Page.Browser){
            if(selected>=7&&selected<=12&&selected>=Count())selected=15;
            int x=ConsolePad.X,y=ConsolePad.Y;
            if(y!=0||x!=0)selected=focusGrid.Move(selected,x,y,listed.Count,ref start);
            else if(ConsolePad.Accept)SelectRow(selected,0);
            return;
        }
        if(selected>=Count())selected=0;
        if(ConsolePad.Y!=0)selected=NextSelection(ConsolePad.Y);
        else if(ConsolePad.X!=0)SelectRow(selected,ConsolePad.X);
        else if(ConsolePad.Accept)SelectRow(selected,0);
    }
    void Edit(int slot,string initial){
        field=slot;draft=initial;cursor=0;notice="";
    }
    void SelectRow(int i,int delta){
        int step=delta==0?1:delta;
        notice="";
        if(page==Page.Browser){
            if(i==1){filter=ConsolePad.Wrap(filter+step,3);start=0;Filter();return;}
            if(delta!=0)return;
            if(i==14){wardrobe.Open();return;}
            if(i==13){Edit(4,SL1Profile.IsGuest(Cloud.LocalName)?"":Cloud.LocalName);return;}
            if(i==0){Reload();return;}
            if(i==2||i==15){Go(Page.Code);return;}
            if(i==3){Go(Page.Create);return;}
            if(i==4){Go(Page.LAN);return;}
            if(i==5){Go(Page.Setup);return;}
            if(i==6){Back();return;}
            if(i>=7 && start+i-7<listed.Count){
                var r=listed[start+i-7];
                if(r.Count>=r.Capacity){notice="Room full.";return;}
                Cloud.EnterCode(r.Code,"");
            }
            return;
        }
        if(page==Page.Setup){
            if(delta!=0)return;
            if(i==0){manualId="";Reload();Go(Page.Browser);}
            else if(i==1)Edit(3,"");
            else {manualId=UsbOptions.DefaultId;Reload();Go(Page.Browser);}
            return;
        }
        if(page==Page.Room){
            if(i==1&&Cloud.Host)Cloud.ToggleLateJoin();
            else if(delta==0){if(i==0&&Cloud.Host)Cloud.StartRound();else Back();}
            return;
        }
        if(page==Page.Code){
            if(delta!=0)return;
            if(i==0)Edit(1,digits);
            if(i==1)Edit(2,password);
            if(i==2){
                string resolved=digits.Trim();
                if(!UsbOptions.Digits(resolved,6)){
                    string match=null;
                    foreach(var r in Cloud.Rooms.Values)if(string.Equals(resolved,r.Name,StringComparison.OrdinalIgnoreCase)){
                        if(match!=null){notice="Multiple rooms with that name. Use the code.";return;}
                        match=r.Code;
                    }
                    if(match==null){notice="Room not found. Use a code for private rooms.";return;}
                    resolved=match;
                }
                if(Cloud.State!=DirectPhoton.Phase.Lobby){notice="Waiting for Photon. Press Refresh to retry.";return;}
                Cloud.EnterCode(resolved,password);
            }
            return;
        }
        int index=page==Page.LAN?i+1:i;
        if(index==1){mode=1-mode;return;}
        if(index==2){lighting=ConsolePad.Wrap(lighting+step,3);return;}
        int level=1+3*mode+lighting;
        if(page==Page.LAN){
            if(delta==0){Shutdown();GetComponent<ConsoleMenu>().SendMessage("Travel",level);}return;
        }
        if(i==0&&delta==0)Edit(0,title);
        if(i==3)max=2+ConsolePad.Wrap(max-2+step,7);
        if(i==4){access=ConsolePad.Wrap(access+step,3);if(access!=2)password="";}
        if(i==5&&delta==0){access=2;Edit(2,password);}
        if(i==6)timer=ConsolePad.Wrap(timer+step,limits.Length);
        if(i==7)goal=1+ConsolePad.Wrap(goal-1+step,10);
        if(i==8&&delta==0){
            if(DirectPhoton.Clean(title)==""){notice="Enter a name.";return;}
            if(access==2&&password.Length<4){notice="Use a password of 4 to 16 characters.";return;}
            if(Cloud.State!=DirectPhoton.Phase.Lobby){notice="Waiting for Photon. Press Refresh to retry.";return;}
            Cloud.Make(title,level,max,access!=0,password,limits[timer],goal);
        }
    }
    string Alphabet(){return field==3?"0123456789ABCDEF":chars;}
    int Limit(){return field==3?32:(field==2||field==4)?16:20;}
    void Key(int k){
        string keys=Alphabet();
        if(k==keys.Length){if(draft.Length>0)draft=draft.Substring(0,draft.Length-1);}
        else if(k==keys.Length+1){
            if(field==3){
                if(draft.Length!=32||draft==new string('0',32)){notice="Enter the 32-character App ID without dashes.";return;}
                manualId=new Guid(draft).ToString("D");Reload();Go(Page.Browser);
            }
            if(field==4){
                if(draft!=""&&!SL1Profile.Valid(draft)){notice="Use letters, numbers, hyphens or underscores.";return;}
                PlayerPrefs.SetString("BetaDisplayName",draft);PlayerPrefs.Save();
                Cloud.SetAlias(SL1Profile.DisplayName());
            }
            if(field==0)title=DirectPhoton.Clean(draft);
            if(field==1)digits=draft;
            if(field==2)password=draft;
            field=-1;draft="";
        }else if(draft.Length<Limit())draft+=keys[k];
    }
    void Paste(string value){
        if(string.IsNullOrEmpty(value)||value.Length>1024)return;
        value=value.Trim().ToUpperInvariant();
        if(field==3){
            if(value.StartsWith("PHOTON_APP_ID="))value=value.Substring(14).Trim();
            value=value.Trim('{','}').Replace("-","");
            if(value.Length!=32){notice="App ID must have 32 characters without dashes.";return;}
        }
        if(value.Length>Limit()){notice="Text too long.";return;}
        string keys=Alphabet();
        foreach(char ch in value)if(keys.IndexOf(ch)<0){notice="Unsupported characters.";return;}
        draft=value;notice="";
    }
    void InputField(){
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
        if(Input.GetKey(KeyCode.LeftControl)||Input.GetKey(KeyCode.RightControl)){
            if(Input.GetKeyDown(KeyCode.V))Paste(GUIUtility.systemCopyBuffer);
            return;
        }
#endif
        string keys=Alphabet();
        cursor=ConsolePad.Wrap(cursor+ConsolePad.X+ConsolePad.Y*10,keys.Length+2);
        if(Input.GetKeyDown(KeyCode.Joystick1Button2))Key(keys.Length);
        else if(ConsolePad.Start||Input.GetKeyDown(KeyCode.Return))Key(keys.Length+1);
        else if(Input.GetKeyDown(KeyCode.Joystick1Button0))Key(cursor);
        else foreach(char ch in Input.inputString.ToUpperInvariant()){
            int k=keys.IndexOf(ch);if(k>=0)Key(k);
        }
    }
    static readonly Color paper=Color.white, faint=new Color(.83f,.83f,.83f);
    // ST3 2.2 LobbySkin uses LD Slender on buttons, Acid for labels.
    // Keep the original IMGUI events, with hover also applied to the pad selection.
    static GUIStyle normalButton, selectedButton, label, box;
    static Texture2D panel, scroll, refresh;
    static Texture2D Art(string name){return Resources.Load<Texture2D>("ST3Lobby/"+name);}
    static void LoadStyle(){
        if(normalButton!=null && panel && normalButton.normal.background)return;
        panel=Art("window_0");scroll=Art("Window_2");refresh=Art("RefreshButton");
        box=new GUIStyle(GUIStyle.none);
        box.normal.background=panel;
        box.border=new RectOffset(6,6,6,6);
        label=new GUIStyle(GUIStyle.none);
        label.font=Resources.Load<Font>("ST3Lobby/acid");
        label.richText=false;label.wordWrap=false;label.clipping=TextClipping.Clip;
        normalButton=new GUIStyle(label);
        normalButton.font=Resources.Load<Font>("ST3Lobby/LD SLENDER");
        normalButton.border=new RectOffset(6,6,6,4);
        normalButton.padding=new RectOffset(4,4,0,3);
        normalButton.alignment=TextAnchor.MiddleCenter;
        normalButton.normal.background=Art("menuButton1");
        normalButton.hover.background=normalButton.focused.background=Art("menuButton4");
        normalButton.active.background=Art("menuButton2");
        normalButton.normal.textColor=normalButton.hover.textColor=normalButton.active.textColor=normalButton.focused.textColor=Color.white;
        selectedButton=new GUIStyle(normalButton);
        selectedButton.normal.background=normalButton.hover.background;
    }
    static void Fill(Rect r,Color color){
        GUI.color=color;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=Color.white;
    }
    static void Text(float x,float y,float width,string s,int size,Color color,bool center=false){
        label.fontSize=size+3;label.normal.textColor=color;
        label.alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
        GUI.Label(new Rect(x,y,width,32),s,label);
    }
    static bool Button(float x,float y,float w,string s,bool active,bool reload=false){
        var style=active?selectedButton:normalButton;
        var rect=new Rect(x,y,w,32);
        if(!active)Fill(rect,new Color(.22f,.22f,.22f));
        style.fontSize=24;
        if(reload&&refresh){
            bool hit=PadPointer.Button(rect,"",style);
            GUI.DrawTexture(new Rect(x+8,y+7,18,18),refresh);
            Text(x+30,y,w-31,s,15,paper,true);
            return hit;
        }
        GUIContent content=new GUIContent(s);
        while(style.fontSize>15 && style.CalcSize(content).x>w-2)style.fontSize--;
        return PadPointer.Button(rect,content,style);
    }
    static string Short(string value,int maxChars){
        return value.Length<=maxChars?value:value.Substring(0,maxChars-2)+"..";
    }
    int Browser(){
        int hit=-1,total=0;
        foreach(var room in Cloud.Rooms.Values)total+=room.Count;
        Text(60,40,76,SL1Profile.Source,15,faint);
        if(Button(138,40,172,Cloud.LocalName??"Profile",selected==13))hit=13;
        Text(317,39,326,Cloud.Channel??DirectPhoton.Version,16,paper,true);
        if(Button(662,40,115,filters[filter],selected==1))hit=1;
        if(Button(784,40,115,"Refresh",selected==0,true))hit=0;
        Text(61,88,232,"Room name",15,faint);
        Text(294,88,166,"Game mode",15,faint);
        Text(454,88,120,"Players",15,faint);
        Text(575,88,208,"Map",15,faint);
        GUI.DrawTexture(new Rect(59,121,840,250),scroll);
        Fill(new Rect(60,121,837,1),new Color(.42f,.44f,.47f));
        for(int i=0;i<6&&start+i<listed.Count;i++){
            var r=listed[start+i];int y=129+36*i;
            if(selected==7+i)Fill(new Rect(59,y,839,32),new Color(.22f,.04f,.035f,.66f));
            Text(61,y,228,Short(r.Name,19),16,paper);
            Text(294,y,150,r.Mode,16,paper);
            Text(470,y,84,r.Count+" / "+r.Capacity,16,paper);
            Text(575,y,208,r.Map,16,paper);
            if(Button(784,y,115,r.Count>=r.Capacity?"Full":"Join",selected==7+i))hit=7+i;
        }
        if(listed.Count==0){
            string info=Cloud.State==DirectPhoton.Phase.Lobby?(filter==0?"No public rooms on this channel. Compare the code above on both devices.":"No rooms match this filter."):Cloud.State==DirectPhoton.Phase.Offline?"Offline. Refresh the list or select LAN.":"Connecting...";
            Text(80,210,800,info,18,paper,true);
        }
        if(listed.Count>6)Text(62,344,310,"L1 / R1    "+(start+1)+" - "+Mathf.Min(start+6,listed.Count)+" of "+listed.Count,14,faint);
        Text(62,376,235,"Public or private room",16,paper);
        if(Button(288,376,484,"Enter name or code",selected==2))hit=2;
        if(Button(784,376,115,"Join",selected==15))hit=15;
        Text(59,414,660,notice==""?Cloud.Message:notice,15,faint);
        Text(712,414,184,total+" in public rooms",14,faint,true);
        if(Button(60,457,120,"Back",selected==6))hit=6;
        if(Button(201,457,133,"LAN",selected==4))hit=4;
        if(Button(349,457,125,"App ID",selected==5))hit=5;
        if(Button(485,457,188,"Customize",selected==14))hit=14;
        if(Button(692,457,207,"Create game",selected==3))hit=3;
        DS3Hints.Row(new Rect(60,498,840,31),"Dpad:Move|Cross:Select|Square:Customize|L1:Prev|R1:Next|Circle:Back",16,label.font);
        return hit;
    }
    // From Anniversary's ConnectMenu: map previews, choices and red active selection.
    Texture2D[] previews;
    void ChooseMap(){
        if(previews==null)previews=new Texture2D[]{
            Resources.Load<Texture2D>("Anniversary/Day"),
            Resources.Load<Texture2D>("Anniversary/duskbutton"),
            Resources.Load<Texture2D>("Anniversary/night")};
        for(int i=0;i<3;i++){
            int x=62+i*112;
            Rect card=new Rect(x,291,104,94);
            if(i==lighting)Fill(new Rect(x-3,288,110,100),selected==2?Color.white:new Color(.83f,.05f,.04f));
            if(PadPointer.Button(card,GUIContent.none,GUIStyle.none)){selected=2;lighting=i;}
            if(previews[i]) GUI.DrawTexture(card,previews[i]);
            else Text(x,319,104,DirectPhoton.Times[i],15,paper,true);
            if(i!=lighting)Fill(card,new Color(0,0,0,.39f));
        }
    }
    int Form(){
        int hit=-1;
        string key=password.Length==0?"No password":new string('*',password.Length);
        string a=filters[mode+1],b="Forest / "+DirectPhoton.Times[lighting];
        if(page==Page.Create){
            Text(62,88,330,"Room name",16,faint);
            if(Button(62,121,328,title,selected==0))hit=0;
            Text(62,161,330,"Access",16,faint);
            if(Button(62,194,182,"<   "+privacy[access]+"   >",selected==4))hit=4;
            if(Button(252,194,138,access==2?key:"Add password",selected==5))hit=5;
            Text(62,247,330,selected==2?"<   "+b+"   >":b,17,paper,true);
            ChooseMap();
            GUI.DrawTexture(new Rect(414,88,486,308),scroll);
            Text(438,101,432,"Game mode",16,faint);
            for(int j=0;j<2;j++){
                if(selected==1&&mode==j)Fill(new Rect(436+222*j,138,217,36),Color.white);
                if(Button(438+222*j,140,213,filters[j+1],mode==j)){mode=j;selected=1;}
            }
            string[] labels={"Players","Timer","Custards"};
            string[] values={max.ToString(),timer==0?"No limit":limits[timer]+" min",goal.ToString()};
            int[] order={3,6,7};
            for(int i=0;i<3;i++){
                Text(438,209+i*60,185,labels[i],17,faint);
                if(Button(624,209+i*60,250,"<   "+values[i]+"   >",selected==order[i]))hit=order[i];
            }
            if(Button(692,457,207,"Create room",selected==8))hit=8;
        }else if(page==Page.Room&&Cloud.Room!=null){
            var r=Cloud.Room;
            Text(62,95,825,r.Name+"    /    "+r.Mode+"    /    "+r.Map,20,paper);
            Text(62,165,825,Cloud.Channel+(r.Hidden?"   /   Private · Join by code":"   /   Public"),15,faint);
            Text(62,140,825,"Code   "+r.Code+"       "+Cloud.Actors.Count+" / "+r.Capacity+" players       "+r.Goal+" custards       "+(r.Minutes==0?"No limit":r.Minutes+" min"),18,faint);
            int i=0;
            foreach(int number in Cloud.Actors){
                float x=62+(i/4)*420,y=194+(i%4)*44;
                Fill(new Rect(x,y,403,37),new Color(.11f,.115f,.135f,.78f));
                Text(x+10,y+2,386,Cloud.NameOf(number)+(number==1?"   /   Host":"")+(number==Cloud.Actor?"   (you)":""),17,paper);
                i++;
            }
            if(Cloud.Host&&Button(692,457,207,"Start game",selected==0))hit=0;
            if(Cloud.Host&&Button(692,396,207,"Late join    "+(Cloud.LateJoin?"On":"Off"),selected==1))hit=1;
            if(Button(60,457,170,"Leave room",!Cloud.Host||selected==2))hit=2;
        }else{
            string[] lines=page==Page.Code?new string[]{"Name or code      "+digits,"Password      "+key,"Join"}:
                page==Page.LAN?new string[]{"Mode     <  "+a+"  >","Map     <  "+b+"  >","Continue to LAN     /     UDP "+(25001+3*mode+lighting)}:
                new string[]{"Read SL1.CFG","Type App ID","Use default"};
            for(int i=0;i<lines.Length;i++)if(Button(194,167+i*56,572,lines[i],selected==i))hit=i;
            if(page==Page.Setup){
                Text(80,322,800,manualId==UsbOptions.DefaultId?"Default Photon":manualId!=""?"Custom App ID":ConsoleMenu.Config.Status,17,paper,true);
                Text(80,350,800,"All players must use the same Photon Realtime App ID.",16,faint,true);
            }
        }
        if(page!=Page.Room&&Button(60,457,120,"Back",false))hit=-2;
        Text(60,410,844,notice!=""?notice:page==Page.LAN?"Match the host’s mode, map and UDP port.":Cloud.Message,16,faint);
        DS3Hints.Row(new Rect(225,456,462,34),page==Page.Room?(Cloud.Host?"Square:Start / E|Circle:Exit":"Circle:Exit"):"Cross:Select|Dpad:Change|Circle:Back",15,label.font);
        return hit;
    }
    public static int DrawPause(string[] rows,int focus,bool settings,bool atMenu,out int change){
        GUI.depth=-300;LoadStyle();
        Matrix4x4 old=GUI.matrix;Color col=GUI.color;
        change=0;int hit=-1;
        Fill(new Rect(0,0,Screen.width,Screen.height),new Color(0,0,0,atMenu?.26f:.64f));
        float z=Mathf.Min(Screen.width/960f,Screen.height/540f);
        GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-z*960)/2,(Screen.height-z*540)/2,0),Quaternion.identity,Vector3.one*z);
        bool online=InGame && Cloud.Room!=null;
        bool lan=!atMenu&&!online&&SceneManager.GetActiveScene().name.StartsWith("Multiplayer");
        Rect window=new Rect(68,45,824,450);
        if(atMenu)Fill(window,new Color(.012f,.018f,.016f,.64f));
        else {Fill(window,new Color(.33f,.33f,.33f));GUI.Box(window,GUIContent.none,box);}
        Text(101,76,455,settings?"SETTINGS":online||lan?"MULTIPLAYER":"PAUSED",25,paper);
        Fill(new Rect(104,120,751,1),new Color(.44f,.44f,.44f));
        for(int i=0;i<rows.Length;i++){
            float y=settings?129+i*34:168+i*63;
            bool tune=settings && i<rows.Length-1;
            if(tune&&Button(102,y,47,"<",focus==i)){hit=i;change=-1;}
            if(Button(tune?155:102,y,tune?249:355,rows[i],focus==i))hit=i;
            if(tune&&Button(410,y,47,">",focus==i)){hit=i;change=1;}
        }
        GUI.DrawTexture(new Rect(485,141,372,278),scroll);
        if(online&&!settings){
            Text(502,146,340,Cloud.Room.Name+"    /    "+Cloud.Room.Code,18,paper);
            Text(502,175,340,Cloud.Channel+"    ·    "+Cloud.Actors.Count+" / "+Cloud.Room.Capacity,15,faint);
            int i=0;
            foreach(int id in Cloud.Actors){
                string nick=Cloud.NameOf(id)+(id==Cloud.Actor?"  (you)":"");
                Text(502,204+i*25,243,nick,16,paper);
                if(id==1)Text(744,204+i*25,105,"Host",14,faint,true);
                ++i;
            }
        }else if(lan&&!settings){
            Text(502,146,340,"LAN   /   "+(Network.connections.Length+1)+" players",18,paper);
            Text(502,184,340,Network.isServer?"Host (you)":"Local player (you)",16,paper);
            int i=0;
            foreach(var p in Network.connections){
                Text(502,213+i*25,340,Network.isClient?"Host":"Guest "+(i+1),16,faint);i++;
            }
        }else{
#if UNITY_STANDALONE || UNITY_EDITOR
            Text(508,155,314,"KEYBOARD & MOUSE",20,paper);
            string[] keys={"WASD    Move       Mouse    Look","Space    Jump       C    Crouch","Shift    Sprint        V    Camera","F / Right click    Flashlight","Esc    Pause / resume","Enter    Confirm       E    Customize"};
            for(int j=0;j<keys.Length;j++)Text(508,195+j*32,328,keys[j],16,paper);
#else
            Text(508,155,314,"CONTROLLER",20,paper);
        string[] hints={"LS:Move","RS:Look|R3:Camera","Cross:Jump|Circle:Crouch","L1:Sprint|L3:Sprint|Triangle:Light|R1:Light","Select:Map|Square:Vision","Start:Pause menu"};
        for(int i=0;i<hints.Length;i++)DS3Hints.Row(new Rect(508,195+i*33,328,31),hints[i],16,label.font,false);
#endif
        }
        DS3Hints.Row(new Rect(101,442,755,36),settings?"Dpad:Adjust|Cross:Select or reset|Circle:Back / Esc":online||lan?"Start:Resume / Esc    (match still running)":"Start:Resume / Esc|Cross:Select",16,label.font);
        GUI.color=col;GUI.matrix=old;
        return hit;
    }

    void OnGUI(){
        if(loading){GUI.depth=-650;GUI.Box(new Rect(Screen.width*.5f-105,Screen.height*.82f,210,34),"Loading match...");return;}
        if(!Opened)return;
        GUI.depth=-300;if(wardrobe.Active){wardrobe.Draw(Cloud.LocalName);FinishProfile();return;}LoadStyle();
        Matrix4x4 old=GUI.matrix;Color col=GUI.color;
        Fill(new Rect(0,0,Screen.width,Screen.height),new Color(.018f,.018f,.018f));
        float z=Mathf.Min(Screen.width/960f,Screen.height/540f);
        GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-z*960)/2,(Screen.height-z*540)/2,0),Quaternion.identity,Vector3.one*z);
        Rect window=new Rect(36,24,888,482);
        Fill(window,new Color(.36f,.36f,.36f));
        GUI.Box(window,GUIContent.none,box);
        int hit=-1;
        if(field>=0){
            string keys=Alphabet();
            string prompt=field==0?"Room name":field==1?"Name or code":field==3?"App ID without dashes":field==4?"Player name   /   Blank uses PSN or profile":"Password";
            string shown=field==2?new string('*',draft.Length):field==3&&draft.Length>4?new string('*',draft.Length-4)+draft.Substring(draft.Length-4):draft;
            Text(80,62,798,prompt,22,paper);
            Text(80,113,798,shown+"_",22,paper);
            for(int j=0;j<keys.Length;j++)
                if(Button(80+(j%10)*80,170+(j/10)*46,74,keys[j]==' '?"Space":keys[j].ToString(),cursor==j))hit=j;
            if(Button(80,370,392,"Delete",cursor==keys.Length))hit=keys.Length;
            if(Button(479,370,396,"Done",cursor==keys.Length+1))hit=keys.Length+1;
            Text(80,413,798,notice,16,paper);
            #if UNITY_STANDALONE_WIN || UNITY_EDITOR
        DS3Hints.Row(new Rect(80,455,798,35),"Cross:Type|Square:Delete|Start:Done / Enter|Circle:Cancel / Esc     Ctrl + V   Paste",16,label.font);
#else
        DS3Hints.Row(new Rect(80,455,798,35),"Cross:Type|Square:Delete|Start:Done|Circle:Cancel",16,label.font);
#endif
        }else if(page==Page.Browser)hit=Browser();
        else{
            string heading=page==Page.Room?"Waiting room":page==Page.Code?"Join a room":page==Page.LAN?"LAN":page==Page.Setup?"Photon Realtime":"Create game";
            Text(61,48,805,heading.ToUpperInvariant(),23,paper);
            hit=Form();
        }
        GUI.matrix=old;GUI.color=col;
        if(hit==-2)Back();
        else if(hit>=0){if(field>=0)Key(hit);else if(Cloud.State!=DirectPhoton.Phase.Entering)SelectRow(hit,0);}
    }
}


// Preserve the horizontal anchor as the cursor crosses rows of different widths.
internal sealed class LobbyFocus {
    static readonly int[] footer={6,4,5,14,3};
    static readonly int[] header={13,1,0};
    static readonly int[] codeRow={2,15};
    int column=4;
    public void Reset(){column=4;}
    public int Move(int id,int dx,int dy,int rooms,ref int start){
        int total=Math.Min(6,rooms);
        int h=Array.IndexOf(header,id),f=Array.IndexOf(footer,id),c=Array.IndexOf(codeRow,id);
        int room=id>=7&&id<=12?id-7:-1;
        if(f>=0)column=f;
        if(dx!=0){
            if(f>=0){column=(f+dx+5)%5;return footer[column];}
            if(h>=0){h=(h+dx+3)%3;column=h==0?0:h+2;return header[h];}
            if(c>=0){column=c==0?4:2;return codeRow[1-c];}
            return id;
        }
        if(dy==0)return id;
        int top=column<3?13:column==3?1:0;
        int code=column==4?15:2;
        if(f>=0)return dy<0?code:top;
        if(h>=0)return dy<0?footer[column]:total==0?code:7;
        if(c>=0)return dy>0?footer[column]:total==0?top:6+total;
        if(room<0||room>=total)return code;
        if(dy<0){
            if(room>0)return id-1;
            if(start>0){start--;return id;}
            return top;
        }
        if(room+1<total)return id+1;
        if(start+total<rooms){start++;return id;}
        return code;
    }
}
