var NoFog : Transform;
var switchsound : AudioClip;
function Update()
{
    if (ConsolePad.Blocked) return;
    var owner = transform.root.GetComponent.<NetworkView>();
    if (!RoundBus.Active && owner && !owner.isMine) return;
              if (Input.GetKeyDown("f") || ConsolePad.Flash)
{
if (switchsound && GetComponent.<AudioSource>()) GetComponent.<AudioSource>().PlayOneShot(switchsound);
Instantiate(NoFog, transform.position, transform.rotation);
     }
     if (Input.GetMouseButtonDown(1))
{
if (switchsound && GetComponent.<AudioSource>()) GetComponent.<AudioSource>().PlayOneShot(switchsound);
Instantiate(NoFog, transform.position, transform.rotation);
}
}