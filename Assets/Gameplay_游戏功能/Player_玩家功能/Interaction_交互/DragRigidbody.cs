using StarterAssets;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Drag a rigidbody with the mouse using a spring joint like Dani did in KARLSON. By Boxply
// https://youtube.com/c/Boxply
// Extended for Third-Person Aim Mode: left-click drag is gated by Aim Mode, supports scroll depth control
// and renders a curved telekinetic tether from the right hand.

public class DragRigidbody : MonoBehaviour
{
	[Header("Grab Physics")]
	public float force = 600f;
	public float damping = 6f;
	public float distance = 15f;
	public float minDragDistance = 1.6f;
	public float scrollDepthSpeed = 3.0f;
	[Tooltip("可抓取的 Layer 多选下拉框（推荐，可同时勾选多个 Layer，如 Interactive 与 SpecialObjectOutline）。")]
	public LayerMask interactiveLayers = 0;
	[Tooltip("兼容旧配置：单个或多个逗号分隔的 Layer 名称（如 Interactive, SpecialObjectOutline），会与上方的 Interactive Layers 合并生效。")]
	public string interactiveLayerName = "Interactive";
	public bool pauseCameraLookWhileUnlockedDrag = true;

	[Header("Aim Mode Gating")]
	public bool requireAimMode = true;
	public ThirdPersonAimController aimController;

	[Header("Telekinetic Tether Visual")]
	public LineRenderer lr;
	public Transform lineRenderLocation;
	[Range(2, 24)] public int beamSegments = 12;
	public float beamCurveStrength = 0.25f;

	Transform jointTrans;
	Transform grabbedTransform;
	Vector3 grabbedLocalAnchor;
	float dragDepth;
	StarterAssetsInputs starterInputs;
	bool pausedLookInput;
	bool prevCursorInputForLook;

	public bool IsDragging => jointTrans != null && grabbedTransform != null;
	public Transform GrabbedTransform => grabbedTransform;
	public Vector3 CurrentGrabWorldPoint => grabbedTransform != null
		? grabbedTransform.TransformPoint (grabbedLocalAnchor)
		: (jointTrans != null ? jointTrans.position : Vector3.zero);
	public Vector3 CurrentJointWorldPosition => jointTrans != null ? jointTrans.position : CurrentGrabWorldPoint;

	void Awake ()
	{
		starterInputs = GetComponent<StarterAssetsInputs> ();
		if (aimController == null)
			aimController = GetComponent<ThirdPersonAimController> ();
	}

	void Update ()
	{
		bool canDrag = !requireAimMode || (aimController != null && aimController.IsAiming);
		if (!canDrag)
		{
			if (IsDragging || (lr != null && lr.positionCount > 0))
				ReleaseDrag ();
			return;
		}

		Vector3 pointerPos = GetPointerPosition ();
		if (GetPrimaryDown ())
		{
			HandleInputBegin (pointerPos);
		}
		else if (GetPrimaryHeld ())
		{
			HandleInput (pointerPos);
		}
		else if (GetPrimaryUp ())
		{
			HandleInputEnd (pointerPos);
		}
	}

	void OnDisable ()
	{
		ReleaseDrag ();
	}

	private bool GetPrimaryDown ()
	{
#if ENABLE_LEGACY_INPUT_MANAGER
		return Input.GetMouseButtonDown (0);
#elif ENABLE_INPUT_SYSTEM
		return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#else
		return false;
#endif
	}

	private bool GetPrimaryHeld ()
	{
#if ENABLE_LEGACY_INPUT_MANAGER
		return Input.GetMouseButton (0);
#elif ENABLE_INPUT_SYSTEM
		return Mouse.current != null && Mouse.current.leftButton.isPressed;
#else
		return false;
#endif
	}

	private bool GetPrimaryUp ()
	{
#if ENABLE_LEGACY_INPUT_MANAGER
		return Input.GetMouseButtonUp (0);
#elif ENABLE_INPUT_SYSTEM
		return Mouse.current != null && Mouse.current.leftButton.wasReleasedThisFrame;
#else
		return false;
#endif
	}

	private float GetScrollDelta ()
	{
#if ENABLE_LEGACY_INPUT_MANAGER
		return Input.mouseScrollDelta.y;
#elif ENABLE_INPUT_SYSTEM
		return Mouse.current != null ? Mouse.current.scroll.ReadValue ().y / 120f : 0f;
#else
		return 0f;
#endif
	}

	private Vector3 GetPointerPosition ()
	{
		if (aimController != null)
			return aimController.GetAimScreenPosition ();

		if (Cursor.lockState == CursorLockMode.Locked)
			return new Vector3 (Screen.width * 0.5f, Screen.height * 0.5f, 0f);
		return Input.mousePosition;
	}

	private int GetEffectiveInteractiveLayerMask ()
	{
		int mask = interactiveLayers.value;
		if (!string.IsNullOrWhiteSpace (interactiveLayerName))
		{
			string[] names = interactiveLayerName.Split (new[] { ',', ';', '|' }, System.StringSplitOptions.RemoveEmptyEntries);
			for (int i = 0; i < names.Length; i++)
			{
				int layer = LayerMask.NameToLayer (names[i].Trim ());
				if (layer >= 0)
					mask |= (1 << layer);
			}
		}
		return mask;
	}

	public void HandleInputBegin (Vector3 screenPosition)
	{
		ReleaseDrag ();

		var camera = Camera.main;
		if (camera == null)
			return;

		int interactiveMask = GetEffectiveInteractiveLayerMask ();
		if (interactiveMask == 0)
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

		bool isInteractive = ((interactiveMask & (1 << validHit.collider.gameObject.layer)) != 0) ||
			((interactiveMask & (1 << validHit.rigidbody.gameObject.layer)) != 0);
		if (!isInteractive)
			return;

		grabbedTransform = validHit.rigidbody.transform;
		grabbedLocalAnchor = grabbedTransform.InverseTransformPoint (validHit.point);
		dragDepth = Mathf.Clamp (CameraPlane.CameraToPointDepth (camera, validHit.point), minDragDistance, distance);
		jointTrans = AttachJoint (validHit.rigidbody, validHit.point);
		PauseLookIfNeeded ();
		RefreshRopeVisual ();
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

		float scroll = GetScrollDelta ();
		if (Mathf.Abs (scroll) > 0.001f)
		{
			dragDepth = Mathf.Clamp (dragDepth + scroll * scrollDepthSpeed, minDragDistance, distance);
		}

		jointTrans.position = CameraPlane.ScreenToWorldPlanePoint (camera, dragDepth, screenPosition);
		RefreshRopeVisual ();
	}

	public void HandleInputEnd (Vector3 screenPosition)
	{
		ReleaseDrag ();
	}

	public void ForceRelease ()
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

	/// <summary>
	/// Updates the telekinetic beam visual. Called from ThirdPersonAimController.LateUpdate
	/// after the right-arm bone aiming pass so there is zero 1-frame lag at the hand origin.
	/// </summary>
	public void RefreshRopeVisual ()
	{
		if (lr == null)
			return;

		if (lineRenderLocation == null || grabbedTransform == null || jointTrans == null)
		{
			if (lr.positionCount != 0)
				lr.positionCount = 0;
			return;
		}

		Vector3 start = lineRenderLocation.position;
		Vector3 end = CurrentGrabWorldPoint;
		Vector3 target = jointTrans.position;

		int segments = Mathf.Max (2, beamSegments);
		if (lr.positionCount != segments)
			lr.positionCount = segments;

		// Subtle quadratic Bezier curve biased toward the target joint so the beam flexes naturally when swinging objects
		Vector3 midStraight = (start + end) * 0.5f;
		Vector3 pullOffset = Vector3.ClampMagnitude (target - end, 1.5f) * beamCurveStrength;
		Vector3 control = midStraight + pullOffset;

		for (int i = 0; i < segments; i++)
		{
			float t = i / (float)(segments - 1);
			float inv = 1f - t;
			Vector3 pt = (inv * inv) * start + (2f * inv * t) * control + (t * t) * end;
			lr.SetPosition (i, pt);
		}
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
		grabbedLocalAnchor = Vector3.zero;
		RestoreLookIfNeeded ();
	}
}
