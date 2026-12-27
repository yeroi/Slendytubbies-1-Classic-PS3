var clicked : boolean = false;
var CameraMenu : Camera;
var CameraSettings : Camera;
var CameraSingleplayer : Camera;
var CameraMultiplayer : Camera;
var CameraCoop : Camera;
var CameraVerses : Camera;

function OnMouseDown() {
    clicked = !clicked;
    var settingsobject = GameObject.FindWithTag("Settings");
    if (settingsobject) Destroy(settingsobject);
    CameraMenu.enabled = true;
    CameraSettings.enabled = false;
    CameraSingleplayer.enabled = false;
    CameraMultiplayer.enabled = false;
    CameraCoop.enabled = false;
    CameraVerses.enabled = false;
    Gamequit.SyncListeners();
}