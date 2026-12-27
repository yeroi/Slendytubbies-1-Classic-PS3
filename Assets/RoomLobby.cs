using UnityEngine;
using UnityEngine.SceneManagement;
using System;
using System.Collections;
using System.Text;

// Lobby handles matchmaking. The original GameMenu components own avatar spawning.
public class RoomLobby : MonoBehaviour
{
    static RoomLobby instance;
    public static bool Busy { get {return instance && !instance.playing;} }
    int focus=1, cursor, level, port;
    float deadline;
    bool returning;
    bool edit, host, pending, playing;
    string status="";
    int[] ip=new int[4];
    void Awake(){
        instance=this;
        level=SceneManager.GetActiveScene().buildIndex;
        port=25000+level;
        Reload();
    }
    void Reload(){
        string[] fields=UsbOptions.Read().Address.Split('.');
        for(int i=0;i<4;i++)ip[i]=int.Parse(fields[i]);
        status="Your IP   "+Network.player.ipAddress+"    /    UDP "+port+"    /    Use the same map and port";
    }
    string Address(){return string.Format("{0}.{1}.{2}.{3}",ip[0],ip[1],ip[2],ip[3]);}
    void Update(){
        if(playing||returning||ConsolePad.Blocked)return;
        if(pending&&Time.realtimeSinceStartup>=deadline){
            ResetRoom("Time up. Check map, port and IP.");
            return;
        }
        if(ConsolePad.Back) {
            if(edit){edit=false;return;}
            if(pending){ResetRoom("Cancelled");return;}
            ConsoleMenu.Leave();return;
        }
        if(pending)return;
        if(!edit&&PhotonMenu.Square){Action(focus==2?2:1);return;}
        if(edit){
            cursor=ConsolePad.Wrap(cursor+ConsolePad.X,4);
            ip[cursor]=ConsolePad.Wrap(ip[cursor]-ConsolePad.Y*(Input.GetKey(KeyCode.Joystick1Button4)?10:1),256);
            if(ConsolePad.Accept)edit=false;
            return;
        }
        focus=ConsolePad.Wrap(focus+ConsolePad.Y,5);
        if(ConsolePad.Accept)Action(focus);
    }
    void Action(int i){
        if(i==4){ConsoleMenu.Leave();return;}
        if(i==3){Reload();return;}
        if(i==0){edit=true;cursor=0;return;}
        host=i==1;
        if(host)StartMatch();
        else Connect(Address());
    }
    void Connect(string address){
        if(!UsbOptions.PrivateIP(address)){ResetRoom("Enter a valid local IP.");return;}
        pending=true;deadline=Time.realtimeSinceStartup+18;status="Connecting to "+address;
        NetworkConnectionError err=Network.Connect(address,port);
        if(err!=NetworkConnectionError.NoError)ResetRoom("Connection failed  /  "+err);
    }
    void StartMatch(){
        if(pending||playing)return;
        pending=true;deadline=Time.realtimeSinceStartup+18;status="Opening game...";
        NetworkConnectionError err=Network.InitializeServer(7,port,false);
        if(err!=NetworkConnectionError.NoError)ResetRoom("Server error  /  "+err);
    }
    void OnServerInitialized(){pending=false;playing=true;Debug.Log("LAN abierta en UDP "+port);}
    void OnConnectedToServer(){pending=false;playing=true;Debug.Log("LAN conectada en UDP "+port);}
    void OnFailedToConnect(NetworkConnectionError reason){ResetRoom("No response on UDP "+port+". Check IP, map and host. "+reason);}
    void OnDisconnectedFromServer(NetworkDisconnection info){
        if(returning)return;
        if(playing){returning=true;Debug.LogWarning("LAN desconectada / "+info);ConsoleMenu.Leave();}
        else if(pending)ResetRoom("Disconnected");
    }
    void ResetRoom(string message){
        pending=false;status=message;
        if(Network.peerType!=NetworkPeerType.Disconnected)Network.Disconnect();
    }
    void OnGUI(){
        if(playing)return;
        string title=(level<=3?"Co-op":"Versus")+"    /    "+DirectPhoton.Times[(level-1)%3];
        string field="Host IP     ";
        if(!edit)field+=Address();
        else for(int i=0;i<4;i++)field+=(i==cursor?"[ "+ip[i]+" ]":ip[i].ToString())+(i<3?".":"");
        if(pending){
            int pressed=ConsoleMenu.Panel(title,new string[]{"Cancel"},0,"Circle:Cancel","Local IP   "+Network.player.ipAddress+"   UDP "+port+"\n"+status);
            if(pressed>=0)ResetRoom("Room cancelled");
            return;
        }
        string[] options={field,"Crear e iniciar LAN","Join host","Reload USB","Main menu"};
        int hit=ConsoleMenu.Panel(title,options,edit?0:focus,edit?"Dpad:Position / Value|Cross:Done":focus==2?"Square:Join / E|Circle:Back":"Cross:Select|Square:Host / E|Circle:Back",status);
        if(hit>=0&&!edit)Action(hit);
    }
}

