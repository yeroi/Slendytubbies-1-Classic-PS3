var clicked : boolean = false;

function OnMouseDown() {
    clicked = !clicked;
var controls = GameObject.Find("Console controls");
    if (controls) controls.SendMessage("Travel", 9);
    else Application.LoadLevelAsync(9);
    Debug.Log("clicked credits" + (clicked? "" : " off"));
}