var clicked : boolean = false;

function OnMouseDown() {
    clicked = !clicked;
var controls = GameObject.Find("Console controls");
    if (controls) controls.SendMessage("Travel", 2);
    else Application.LoadLevelAsync(2);
    Debug.Log("clicked credits" + (clicked? "" : " off"));
}