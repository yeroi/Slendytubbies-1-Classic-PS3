var clicked : boolean = false;

function OnMouseDown() {
    clicked = !clicked;
var controls = GameObject.Find("Console controls");
    if (controls) controls.SendMessage("Travel", 1);
    else Application.LoadLevelAsync(1);
    Debug.Log("clicked credits" + (clicked? "" : " off"));
}