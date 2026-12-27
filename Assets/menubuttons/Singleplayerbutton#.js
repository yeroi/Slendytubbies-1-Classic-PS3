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
    CameraSingleplayer.enabled = true;
    CameraMultiplayer.enabled = false;
    CameraCoop.enabled = false;
    CameraVerses.enabled = false;
    Gamequit.SyncListeners();
}