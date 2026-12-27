var flashlight : GameObject;
var switchsound : AudioClip;

private var myLight : Light;
function Start() {
    if (flashlight) myLight = flashlight.GetComponent.<Light>();
    if (!myLight) enabled = false;
}
function Update()
{
    if (ConsolePad.Blocked) return;
    var owner = transform.root.GetComponent.<NetworkView>();
    if (!RoundBus.Active && owner && !owner.isMine) return;

if(RoundBus.Active || !owner || owner.isMine){
if (Input.GetKeyDown("n") || ConsolePad.Vision)
{
   myLight.enabled = !myLight.enabled;
   if (switchsound && GetComponent.<AudioSource>()) GetComponent.<AudioSource>().PlayOneShot(switchsound);

}
}
}