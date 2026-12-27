var clicked : boolean = false;

function OnMouseDown() {
    clicked = !clicked;
var controls = GameObject.Find("Console controls");
    if (controls) controls.SendMessage("Travel", 7);
    else Application.LoadLevelAsync(7);
    Debug.Log("clicked credits" + (clicked? "" : " off"));
}