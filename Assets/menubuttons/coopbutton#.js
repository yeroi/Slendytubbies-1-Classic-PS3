var clicked : boolean = false;
var CameraMenu : Camera;
var CameraSettings : Camera;
var CameraSingleplayer : Camera;
var CameraMultiplayer : Camera;
var CameraCoop : Camera;
var CameraVerses : Camera;



function OnMouseDown() {
    clicked = !clicked;
    CameraMenu.enabled = false;
    CameraSettings.enabled = false;
    CameraSingleplayer.enabled = false;
    CameraMultiplayer.enabled = false;
    CameraCoop.enabled = true;
    CameraVerses.enabled = false;
    Gamequit.SyncListeners();
}