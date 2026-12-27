var clicked : boolean = false;

function OnMouseDown() {
    clicked = !clicked;
var controls = GameObject.Find("Console controls");
    if (controls) controls.SendMessage("Travel", 8);
    else Application.LoadLevelAsync(8);
    Debug.Log("clicked credits" + (clicked? "" : " off"));
}