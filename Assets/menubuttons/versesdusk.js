var clicked : boolean = false;

function OnMouseDown() {
    clicked = !clicked;
var controls = GameObject.Find("Console controls");
    if (controls) controls.SendMessage("Travel", 5);
    else Application.LoadLevelAsync(5);
    Debug.Log("clicked credits" + (clicked? "" : " off"));
}