var yourtexture : Texture2D;
var popupsound: AudioClip;

function Start(){
    if (!popupsound || !GetComponent.<AudioSource>()) return;
    GetComponent.<AudioSource>().clip = popupsound;
    GetComponent.<AudioSource>().Play();
    }
function OnGUI(){
     if (yourtexture && !ConsolePad.MenuBusy) GUI.DrawTexture (Rect (0, 0, Screen.width, Screen.height), yourtexture);
}