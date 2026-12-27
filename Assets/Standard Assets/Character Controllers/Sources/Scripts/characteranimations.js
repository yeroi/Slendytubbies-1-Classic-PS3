var Player : GameObject;

function Update(){
   if(Network.peerType == NetworkPeerType.Disconnected)return;
   if(Input.GetAxis("Vertical") != 0){
   
     GetComponent.<NetworkView>().RPC("walking",RPCMode.All,  Player.name);
  }
     else{  
       GetComponent.<NetworkView>().RPC("idle", RPCMode.All, Player.name);
    }
    }