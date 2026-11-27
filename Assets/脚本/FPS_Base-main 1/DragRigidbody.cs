using StarterAssets;
using UnityEngine;

// Drag a rigidbody with the mouse using a spring joint like Dani did in KARLSON. By Boxply
// https://youtube.com/c/Boxply

public class DragRigidbody : MonoBehaviour
{
    public float force = 600;
	public float damping = 6;
	public float distance = 15;
	public string interactiveLayerName = "Interactive";
	public bool pauseCameraLookWhileUnlockedDrag = true;

	public LineRenderer lr;
	public Transform lineRenderLocation;

    Transform jointTrans;
	Transform grabbedTransform;
	float dragDepth;
	StarterAssetsInputs starterInputs;
	bool pausedLookInput;
	bool prevCursorInputForLook;

	void Awake ()
	{
		starterInputs = GetComponent<StarterAssetsInputs> ();
	}

	void Update ()
	{
		Vector3 pointerPos = GetPointerPosition ();
		if (Input.GetMouseButtonDown (0))
		{
			HandleInputBegin (pointerPos);
		}
		else if (Input.GetMouseButton (0))
		{
			HandleInput (pointerPos);
		}
		else if (Input.GetMouseButtonUp (0))
		{
			HandleInputEnd (pointerPos);
		}
	}

	void OnDisable ()
	{
		ReleaseDrag ();
	}

	private Vector3 GetPointerPosition ()
	{
		if (Cursor.lockState == CursorLockMode.Locked)
			return new Vector3 (Screen.width * 0.5f, Screen.height * 0.5f, 0f);
		return Input.mousePosition;
	}
	
	public void HandleInputBegin (Vector3 screenPosition)
	{
		ReleaseDrag ();

		var camera = Camera.main;
		if (camera == null)
			return;

		int interactiveLayer = LayerMask.NameToLayer (interactiveLayerName);
		if (interactiveLayer < 0)
			return;

		var ray = camera.ScreenPointToRay (screenPosition);
		var hits = Physics.RaycastAll (ray, distance, ~0, QueryTriggerInteraction.Ignore);
		if (hits == null || hits.Length == 0)
			return;

		System.Array.Sort (hits, (a, b) => a.distance.CompareTo (b.distance));

		RaycastHit validHit = default;
		bool found = false;
		Transform selfRoot = transform.root;
		for (int i = 0; i < hits.Length; i++)
		{
			var h = hits[i];
			if (h.collider == null || h.collider.transform.IsChildOf (selfRoot))
				continue;

			validHit = h;
			found = true;
			break;
		}

		if (!found || validHit.rigidbody == null)
			return;

		bool isInteractive = validHit.collider.gameObject.layer == interactiveLayer ||
			validHit.rigidbody.gameObject.layer == interactiveLayer;
		if (!isInteractive)
			return;

		grabbedTransform = validHit.rigidbody.transform;
		dragDepth = CameraPlane.CameraToPointDepth (camera, validHit.point);
		jointTrans = AttachJoint (validHit.rigidbody, validHit.point);
		PauseLookIfNeeded ();
		DrawRope ();
	}
	
	public void HandleInput (Vector3 screenPosition)
	{
		if (jointTrans == null)
			return;
		if (grabbedTransform == null)
		{
			ReleaseDrag ();
			return;
		}
		var camera = Camera.main;
		if (camera == null)
			return;

		jointTrans.position = CameraPlane.ScreenToWorldPlanePoint (camera, dragDepth, screenPosition);
		DrawRope ();
	}
	
	public void HandleInputEnd (Vector3 screenPosition)
	{
		ReleaseDrag ();
	}
	
	Transform AttachJoint (Rigidbody rb, Vector3 attachmentPosition)
	{
		GameObject go = new GameObject ("Attachment Point");
		go.hideFlags = HideFlags.HideInHierarchy; 
		go.transform.position = attachmentPosition;
		
		var newRb = go.AddComponent<Rigidbody> ();
		newRb.isKinematic = true;
		
		var joint = go.AddComponent<ConfigurableJoint> ();
		joint.connectedBody = rb;
		joint.configuredInWorldSpace = true;
		joint.xDrive = NewJointDrive (force, damping);
		joint.yDrive = NewJointDrive (force, damping);
		joint.zDrive = NewJointDrive (force, damping);
		joint.slerpDrive = NewJointDrive (force, damping);
		joint.rotationDriveMode = RotationDriveMode.Slerp;
		
		return go.transform;
	}
	
	private JointDrive NewJointDrive (float force, float damping)
	{
		JointDrive drive = new JointDrive ();
		drive.positionSpring = force;
		drive.positionDamper = damping;
		drive.maximumForce = Mathf.Infinity;
		return drive;
	}

	private void DrawRope()
	{
		if (lr == null || lineRenderLocation == null || grabbedTransform == null)
			return;

		lr.positionCount = 2;
		lr.SetPosition(0, lineRenderLocation.position);
		lr.SetPosition(1, grabbedTransform.position);
    }

	private void PauseLookIfNeeded ()
	{
		if (!pauseCameraLookWhileUnlockedDrag || Cursor.lockState == CursorLockMode.Locked || starterInputs == null || pausedLookInput)
			return;

		prevCursorInputForLook = starterInputs.cursorInputForLook;
		starterInputs.cursorInputForLook = false;
		starterInputs.look = Vector2.zero;
		pausedLookInput = true;
	}

	private void RestoreLookIfNeeded ()
	{
		if (!pausedLookInput || starterInputs == null)
			return;

		starterInputs.cursorInputForLook = prevCursorInputForLook;
		pausedLookInput = false;
	}

	private void ReleaseDrag ()
	{
		if (lr != null)
			lr.positionCount = 0;

		if (jointTrans != null)
			Destroy (jointTrans.gameObject);
		jointTrans = null;
		grabbedTransform = null;
		RestoreLookIfNeeded ();
	}
}
