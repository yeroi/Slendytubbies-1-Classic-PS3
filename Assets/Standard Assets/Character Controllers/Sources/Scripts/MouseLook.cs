using UnityEngine;
using System.Collections;

/// MouseLook rotates the transform based on the mouse delta.
/// Minimum and Maximum values can be used to constrain the possible rotation

/// To make an FPS style character:
/// - Create a capsule.
/// - Add the MouseLook script to the capsule.
///   -> Set the mouse look to use LookX. (You want to only turn character but not tilt it)
/// - Add FPSInputController script to the capsule
///   -> A CharacterMotor and a CharacterController component will be automatically added.

/// - Create a camera. Make the camera a child of the capsule. Reset it's transform.
/// - Add a MouseLook script to the camera.
///   -> Set the mouse look to use LookY. (You want the camera to tilt up and down like a head. The character already turns.)
[AddComponentMenu("Camera-Control/Mouse Look")]
public class MouseLook : MonoBehaviour {

	public enum RotationAxes { MouseXAndY = 0, MouseX = 1, MouseY = 2 }
	public RotationAxes axes = RotationAxes.MouseXAndY;
	public float sensitivityX = 15F;
	public float sensitivityY = 15F;

	public float minimumX = -360F;
	public float maximumX = 360F;

	public float minimumY = -60F;
	public float maximumY = 60F;

	float rotationY = 0F;
    Transform eye;
    float mousePitch;

    public void BindPlayerView(Transform cameraTransform,float verticalSensitivity){
        eye=cameraTransform;
        mousePitch=verticalSensitivity;
        rotationY=0;
        eye.localRotation=Quaternion.identity;
        ConsolePad.ResetLook();
    }

    // One controller for a local player. The body turns with movement and the
    // view only pitches, so walking forward always follows the centre of view.
    void ApplyPlayerLook(Vector2 delta){
        if(ConsolePad.Blocked)return;
        if(delta.x!=0f)transform.Rotate(0,delta.x,0,Space.World);
        rotationY=Mathf.Clamp(rotationY+delta.y,-80f,80f);
        eye.localRotation=Quaternion.Euler(-rotationY,0,0);
    }
    void OnApplicationFocus(bool focused){
        if(eye)ConsolePad.ResetLook();
    }

	void Update ()
	{
		if(ConsolePad.Blocked || (!RoundBus.Active && GetComponent<NetworkView>() && !GetComponent<NetworkView>().isMine))
			return;

		if(eye){
            if(Time.deltaTime<=0)return;
            Vector2 change=ConsolePad.Look;
#if !UNITY_PS3 || UNITY_EDITOR
            change.x+=Input.GetAxis("Mouse X")*sensitivityX;
            change.y+=Input.GetAxis("Mouse Y")*mousePitch;
#endif
            ApplyPlayerLook(change);
            return;
        }

        if (axes == RotationAxes.MouseXAndY)
		{
			float rotationX = transform.localEulerAngles.y + (Input.GetAxis("Mouse X") * sensitivityX + ConsolePad.Pan);
			
			rotationY += (Input.GetAxis("Mouse Y") * sensitivityY + ConsolePad.Tilt);
			rotationY = Mathf.Clamp (rotationY, minimumY, maximumY);
			
			transform.localEulerAngles = new Vector3(-rotationY, rotationX, 0);
		}
		else if (axes == RotationAxes.MouseX)
		{
			transform.Rotate(0, (Input.GetAxis("Mouse X") * sensitivityX + ConsolePad.Pan), 0);
		}
		else
		{
			rotationY += (Input.GetAxis("Mouse Y") * sensitivityY + ConsolePad.Tilt);
			rotationY = Mathf.Clamp (rotationY, minimumY, maximumY);
			
			transform.localEulerAngles = new Vector3(-rotationY, transform.localEulerAngles.y, 0);
		}
	}
	
	void Start ()
	{
		if(ConsolePad.Blocked || (!RoundBus.Active && GetComponent<NetworkView>() && !GetComponent<NetworkView>().isMine))
			return;

		// Make the rigid body not change rotation
		if (GetComponent<Rigidbody>())
			GetComponent<Rigidbody>().freezeRotation = true;
	}
}