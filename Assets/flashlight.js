var flashlight : GameObject;
var switchsound : AudioClip;

private var myLight : Light;
function Start() {
    if (flashlight) myLight = flashlight.GetComponent.<Light>();
    if (!myLight || myLight.type == LightType.Point) enabled = false;
}
function Update()
{
    if (ConsolePad.Blocked) return;
    var owner = transform.root.GetComponent.<NetworkView>();
    if (!RoundBus.Active && owner && !owner.isMine) return;

    if (Input.GetKeyDown("f") || ConsolePad.Flash || Input.GetMouseButtonDown(1)) {
        myLight.enabled = !myLight.enabled;
        if (switchsound && GetComponent.<AudioSource>()) GetComponent.<AudioSource>().PlayOneShot(switchsound);
    }
}
