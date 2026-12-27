#pragma strict

public var thePlayer : Transform;
private var theEnemy : Transform;

var speed : float = 5.0;
var runspeed : float = 7.0;
var sprintspeed : float = 12.0;

var isOffScreen : boolean = false;
public var offscreenDotRange : float = 0.7;

var isVisible : boolean = false;
public var visibleDotRange : float = 0.8; // ** between 0.75 and 0.85 (originally 0.8172719) 

var isInRange : boolean = false;

public var followDistance : float = 3.0;
public var maxVisibleDistance : float = 25.0;

private var sightEffect : Transform;

var health : float = 100.0;
var damage : float = 20.0;

var nearbyaudio : AudioClip;
var triggerTarget : GameObject;
var replacementTex : Texture;
var originalTex : Texture; 

var blackness : Texture2D;
var scare : Texture2D;

var endgamepopup : Transform;
var ifseesobject : Transform;
var gos : GameObject[];



private var faceRenderer : Renderer;
private var faceIndex : int;

function Start()
{
    theEnemy = transform;
    // The old target pointed at a prefab. Only animate an instance in the scene.
    thePlayer = null;
    if (originalTex) {
        for (var candidate : Renderer in GetComponentsInChildren.<Renderer>()) {
            var slots = candidate.sharedMaterials;
            for (var i = 0; i < slots.Length; ++i) {
                if (slots[i] && slots[i].mainTexture == originalTex) {
                    faceRenderer = candidate;
                    faceIndex = i;
                    return;
                }
            }
        }
    }
}

private function SetFace(tex : Texture)
{
    if (faceRenderer && tex && faceRenderer.sharedMaterials[faceIndex].mainTexture != tex)
        faceRenderer.materials[faceIndex].mainTexture = tex;
}

private var contactTarget : Transform;
private var lastContact : int = -2;
function Update()
{
    if (Network.isClient || Time.deltaTime <= 0.0) return;

    if (RoundBus.Active || Network.isServer) {
        thePlayer = RoundBus.Nearest(transform.position);
        if (!thePlayer) return;
    } else if (!thePlayer) {
        var playerObject = GameObject.FindWithTag("Player");
        if (!playerObject) return;
        thePlayer = playerObject.transform.root;
    }
    if (Time.deltaTime <= 0.0) return;
    var touching : boolean = RoundBus.CanReach(transform, thePlayer);
    if (!touching || thePlayer != contactTarget || Time.frameCount != lastContact+1) health=100.0;
    if (touching) {
        contactTarget=thePlayer;
        lastContact=Time.frameCount;
    }
    CheckIfOffScreen();
    CheckIfVisible();
    if (isVisible || touching) {
        StopEnemy();
        DeductHealth();
    } else {
        MoveEnemy();
    }
}

function DeductHealth() 
{
    // deduct health
    if (lastContact == Time.frameCount)
        health -= 300.0 * Mathf.Min(0.08,Time.deltaTime);
    SetFace(replacementTex);
    if (!RoundBus.Active && ifseesobject && !sightEffect)
        sightEffect = Network.Instantiate(ifseesobject, transform.position, transform.rotation, 1) as Transform;
    
    if (GetComponent.<AudioSource>() && nearbyaudio && !GetComponent.<AudioSource>().isPlaying){
    GetComponent.<AudioSource>().clip = nearbyaudio;
    GetComponent.<AudioSource>().Play();
    }
    
    // check if no health left
    if ( health <= 0.0 && lastContact == Time.frameCount && RoundBus.CanReach(transform,thePlayer) )
    {
    if (RoundBus.Active || Network.isServer || Network.isClient) {
        if (!Network.isClient) RoundBus.CatchPlayer(thePlayer);
        health = 100.0;
        return;
    }
    Network.Instantiate(endgamepopup, transform.position, transform.rotation, 1);
    DestroyObject (gameObject);
       health = 0.0;
       Debug.Log( "YOU ARE OUT OF HEALTH !" );
          
          
       // Restart game here!
       //
    }
}


function CheckIfOffScreen() 
{
    var fwd : Vector3 = thePlayer.forward.normalized;
    var other : Vector3 = (theEnemy.position - thePlayer.position).normalized;

    var theProduct : float = Vector3.Dot( fwd, other );

    if ( theProduct < offscreenDotRange )
    {
       isOffScreen = true;
    }
    else
    {
       isOffScreen = false;
    }
}


function MoveEnemy() 
{
gos = GameObject.FindGameObjectsWithTag("Paper");
if(gos.length == 5)
{
  speed = runspeed;
}
if(gos.length == 2)
{
  speed = sprintspeed;
}
    // Check the Follow Distance
    CheckDistance();

    // if not too close, move
    if ( !isInRange )
    {
       var toward = thePlayer.position - transform.position;
       toward.y = 0.0;
       var distance = toward.magnitude;
       var body = GetComponent.<Rigidbody>();
       if (body && !body.isKinematic) {
           body.velocity = Vector3(0, body.velocity.y, 0);
           body.angularVelocity = Vector3.zero;
       }
       if (distance > 0.001) {
           transform.rotation = Quaternion.LookRotation(toward);
           var remaining = Mathf.Max(0.0, distance - 1.05);
           var step = Mathf.Min(remaining, speed * Mathf.Min(0.05, Time.deltaTime));
           transform.position += toward.normalized * step;
       }
    }
    else
    {
       StopEnemy();
    }
}


function StopEnemy() 
{
    var flat = thePlayer.position - transform.position;
    flat.y = 0.0;
    if (flat.sqrMagnitude > 0.0001) transform.rotation = Quaternion.LookRotation(flat);
    var body = GetComponent.<Rigidbody>();
    if (body && !body.isKinematic) {
        body.velocity = Vector3(0,body.velocity.y,0);
        body.angularVelocity = Vector3.zero;
    }
}


function CheckIfVisible()
{
    isVisible = false;
    var offset = theEnemy.position - thePlayer.position;
    var distanceSq = offset.sqrMagnitude;
    // At the original stopping distance, turning away must not grant immunity.
    var close = RoundBus.InReach(offset);
    if (!close && (isOffScreen || distanceSq > maxVisibleDistance * maxVisibleDistance ||
        Vector3.Dot(thePlayer.forward, offset.normalized) <= visibleDotRange)) return;

    // Check between bodies, ignoring trigger volumes such as pickups.
    var hit : RaycastHit;
    var origin = GetComponent.<Collider>().bounds.center;
    if (Physics.Linecast(origin, thePlayer.position, hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) {
        isVisible = hit.collider.transform.root == thePlayer;
    } else {
        isVisible = true;
    }
}

function CheckDistance() 
{
    var sqrDist : float = (theEnemy.position - thePlayer.position).sqrMagnitude;
    var sqrFollowDist : float = 1.05 * 1.05;

    if ( sqrDist <= sqrFollowDist )
    {
       isInRange = true;
    }
    else
    {
       isInRange = false;
       SetFace(originalTex);
    }  
}
