var popup1: Transform;
function Update () {
if(!RoundBus.Active && !this.GetComponent.<NetworkView>().isMine) return;
Checkbutton ();
}

function Checkbutton (){
if (Input.GetKeyDown("1") || ConsolePad.Vision){
if(RoundBus.Active) Instantiate(popup1, transform.position, transform.rotation);
else Network.Instantiate(popup1, transform.position, transform.rotation, 1);
}
}