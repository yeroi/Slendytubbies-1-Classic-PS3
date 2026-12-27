function Update(){
if(Input.GetKeyDown(KeyCode.Space) || ConsolePad.Back){
    var creditsobject = GameObject.FindWithTag("Creditsandhelp");
    if (creditsobject) Destroy(creditsobject);
}
}
