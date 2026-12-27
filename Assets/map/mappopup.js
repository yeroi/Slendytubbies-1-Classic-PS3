var ifseesobject: Transform;

function Update () {
var owner = transform.root.GetComponent.<NetworkView>();
if (!RoundBus.Active && owner && !owner.isMine) return;
if (!ConsolePad.Blocked && (Input.GetKeyDown("m") || ConsolePad.MapDown)) {
Instantiate(ifseesobject, transform.position, transform.rotation);
}
}