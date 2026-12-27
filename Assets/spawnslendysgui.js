var guis: Transform;
var protect: Transform;

function Start () {
if (guis) Instantiate(guis, transform.position, transform.rotation);
if (protect) Instantiate(protect, transform.position, transform.rotation);
}
