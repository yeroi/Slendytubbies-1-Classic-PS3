var walkingsound : AudioClip;

public var walkAnimation : AnimationClip;

private var source : AudioSource;
private var owner : NetworkView;
private var body : CharacterController;
function Start() {
    body = GetComponentInParent.<CharacterController>();
    source = GetComponent.<AudioSource>();
    owner = GetComponent.<NetworkView>();
    if (!source || !walkingsound || (!RoundBus.Active && owner && !owner.isMine)) {
        enabled = false;
        return;
    }
    source.clip = walkingsound;
    source.loop = true;
}
function Update() {
    var moving = (!body || (body.isGrounded && body.velocity.sqrMagnitude > 0.02)) && !ConsolePad.Blocked && (Mathf.Abs(Input.GetAxis("Horizontal")) > 0.1 || Mathf.Abs(Input.GetAxis("Vertical")) > 0.1);
    if (moving && !source.isPlaying) source.Play();
    if (!moving && source.isPlaying) source.Stop();
}

