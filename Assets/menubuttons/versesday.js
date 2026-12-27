var clicked : boolean = false;

function OnMouseDown() {
    clicked = !clicked;
var controls = GameObject.Find("Console controls");
    if (controls) controls.SendMessage("Travel", 4);
    else Application.LoadLevelAsync(4);
    Debug.Log("clicked credits" + (clicked? "" : " off"));
}