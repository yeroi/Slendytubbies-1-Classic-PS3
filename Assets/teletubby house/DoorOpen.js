static var leverswitch: int;
var trigger: int=1;
var Player: Transform;
//var AnimationFile: AnimationClip;
var animated : GameObject;
var dooractivater : Transform;

function OnTriggerEnter (other: Collider)
{
      leverswitch =trigger;
      if (Player && Player.gameObject.scene.IsValid()) Player.parent = null;
      if (animated) {
          var motion = animated.GetComponent.<Animation>();
          // The same house animation has a different imported name in Beta.
          if (motion && motion.clip) motion.Play();
      }
      // This object is a one-shot trigger. Never turn it into a solid wall.
      var zone = GetComponent.<Collider>();
      if (zone) zone.enabled = false;
   }
   
 function OnTriggerExit (other: Collider)
 {
 Destroy(gameObject);
 }
