var clicked : boolean = false;
var CameraMenu : Camera;
var CameraSettings : Camera;
var CameraSingleplayer : Camera;
var CameraMultiplayer : Camera;
var CameraCoop : Camera;
var CameraVerses : Camera;
var settingsobject : Transform;



function OnMouseDown() {
    var control = GameObject.Find("Console controls");
    if (control) control.SendMessage("OpenSettings", CameraSettings);
}
