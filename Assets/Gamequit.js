#pragma strict
function Awake() { SyncListeners(); }
static function SyncListeners() {
    // Each menu camera came with an active listener, even when disabled.
    for (var listener : AudioListener in FindObjectsOfType.<AudioListener>()) {
        var cam = listener.GetComponent.<Camera>();
        if (cam) listener.enabled = cam.enabled;
    }
}

    function Update() {
       if (Input.GetKeyDown("escape") && !ConsolePad.MenuBusy && ConsolePad.MenuFrame != Time.frameCount) Application.Quit();
    }