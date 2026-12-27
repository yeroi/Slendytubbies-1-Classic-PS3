var clicked : boolean = false;

function OnMouseDown() {
    clicked = !clicked;
var controls = GameObject.Find("Console controls");
    if (controls) controls.SendMessage("Travel", 6);
    else Application.LoadLevelAsync(6);
    Debug.Log("clicked credits" + (clicked? "" : " off"));
}