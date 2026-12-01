using StarterAssets;
using Unity.Cinemachine;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Orchestrates Third-Person Aim Mode (right-click):
/// 1. Smooth over-the-shoulder Cinemachine camera zoom, shoulder framing, and FOV blend.
/// 2. Switches ThirdPersonController into 4-way strafe locomotion facing aim direction.
/// 3. Computes 3D world aim point from crosshair / mouse cursor and detects interactive grab hover.
/// 4. Runs after Animator and RobotArmPoseGuard in LateUpdate to aim upper chest, head,
///    clavicle, and keep the entire right arm extended straight pointing at the aim direction.
/// </summary>
[DefaultExecutionOrder(1100)]
public class ThirdPersonAimController : MonoBehaviour
{
    [Header("References")]
    public Animator animator;
    public ThirdPersonController thirdPersonController;
    public StarterAssetsInputs starterInputs;
    public DragRigidbody dragRigidbody;
    public CinemachineCamera followCamera;
    public Transform aimOriginPoint;

    [Header("Aim Mode Blending")]
    [Tooltip("How fast aim weight blends in when holding Right Mouse Button")]
    public float aimEnterSpeed = 10f;
    [Tooltip("How fast aim weight blends out when releasing Right Mouse Button")]
    public float aimExitSpeed = 8f;
    [Tooltip("If cursorLocked is enabled, clicking in Game View re-locks cursor after Escape")]
    public bool relockCursorOnMousePress = true;

    [Header("Over-the-Shoulder Aim Camera")]
    public bool enableCameraBlend = true;
    public float aimCameraDistance = 2.4f;
    public Vector3 aimShoulderOffset = new Vector3(0.85f, 0.22f, 0f);
    [Range(0f, 1f)] public float aimCameraSide = 0.85f;
    public float aimFieldOfView = 32f;

    [Header("Aim Ray & Target")]
    public float aimRaycastMaxDistance = 40f;
    public float aimFallbackDistance = 22f;
    public float minAimTargetDistance = 1.1f;
    public float aimPointSmoothSpeed = 24f;
    public string interactiveLayerName = "Interactive";

    [Header("Upper Body & Straight Right Arm Rig")]
    [Range(0f, 0.5f)] public float upperChestPitchWeight = 0.18f;
    [Range(0f, 0.6f)] public float headTrackWeight = 0.35f;
    [Range(0f, 0.5f)] public float clavicleAssistWeight = 0.22f;
    [Tooltip("Wrist roll offset in degrees around the arm axis (0 = thumb up, palm inward)")]
    public float handRollDegrees = 0f;
    public float minLocalAimYaw = -65f;
    public float maxLocalAimYaw = 80f;
    public float minLocalAimPitch = -65f;
    public float maxLocalAimPitch = 72f;

    // Public read-only state for DragRigidbody, Crosshair UI, and diagnostics
    public bool IsAiming { get; private set; }
    public float AimWeight { get; private set; }
    public Vector3 CurrentAimWorldPoint { get; private set; }
    public bool HasInteractiveHover { get; private set; }
    public Rigidbody HoveredInteractiveBody { get; private set; }

    // Optional external override for automated verification/scripting
    private bool? _externalAimOverride;
    private Vector3? _externalScreenPosOverride;

    // Cached camera normal settings
    private CinemachineThirdPersonFollow _thirdPersonFollow;
    private float _normalCameraDistance;
    private Vector3 _normalShoulderOffset;
    private float _normalCameraSide;
    private float _normalFieldOfView;
    private bool _cachedCameraDefaults;

    // Cached humanoid bones
    private Transform _upperChest;
    private Transform _head;
    private Transform _rightShoulder;
    private Transform _rightUpperArm;
    private Transform _rightLowerArm;
    private Transform _rightHand;
    private bool _bonesBound;

    private int _interactiveLayer = -1;
    private bool _aimPointInitialized;

    public void SetExternalAimOverride(bool? forceAim, Vector3? screenPosition = null)
    {
        _externalAimOverride = forceAim;
        _externalScreenPosOverride = screenPosition;
    }

    private void Awake()
    {
        if (animator == null) animator = GetComponent<Animator>();
        if (thirdPersonController == null) thirdPersonController = GetComponent<ThirdPersonController>();
        if (starterInputs == null) starterInputs = GetComponent<StarterAssetsInputs>();
        if (dragRigidbody == null) dragRigidbody = GetComponent<DragRigidbody>();

        if (followCamera == null)
        {
            followCamera = FindFirstObjectByType<CinemachineCamera>();
        }

        _interactiveLayer = LayerMask.NameToLayer(interactiveLayerName);
        BindBones();
        CacheCameraDefaults();
    }

    private void Start()
    {
        CacheCameraDefaults();
        BindBones();
    }

    private void OnDisable()
    {
        IsAiming = false;
        AimWeight = 0f;
        HasInteractiveHover = false;
        HoveredInteractiveBody = null;

        if (thirdPersonController != null)
        {
            thirdPersonController.SetAiming(false);
            thirdPersonController.SetAimYawOverride(false, 0f);
        }

        RestoreCameraDefaults();
    }

    private bool BindBones()
    {
        if (_bonesBound && _rightUpperArm != null && _rightLowerArm != null && _rightHand != null)
            return true;

        if (animator == null || !animator.isHuman)
            return false;

        _upperChest = animator.GetBoneTransform(HumanBodyBones.UpperChest);
        if (_upperChest == null)
            _upperChest = animator.GetBoneTransform(HumanBodyBones.Chest);

        _head = animator.GetBoneTransform(HumanBodyBones.Head);
        _rightShoulder = animator.GetBoneTransform(HumanBodyBones.RightShoulder);
        _rightUpperArm = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
        _rightLowerArm = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
        _rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);

        _bonesBound = _rightUpperArm != null && _rightLowerArm != null && _rightHand != null;
        return _bonesBound;
    }

    private void CacheCameraDefaults()
    {
        if (_cachedCameraDefaults || followCamera == null)
            return;

        _thirdPersonFollow = followCamera.GetComponent<CinemachineThirdPersonFollow>();
        _normalFieldOfView = followCamera.Lens.FieldOfView;
        if (_thirdPersonFollow != null)
        {
            _normalCameraDistance = _thirdPersonFollow.CameraDistance;
            _normalShoulderOffset = _thirdPersonFollow.ShoulderOffset;
            _normalCameraSide = _thirdPersonFollow.CameraSide;
        }
        _cachedCameraDefaults = true;
    }

    private void RestoreCameraDefaults()
    {
        if (!_cachedCameraDefaults || followCamera == null)
            return;

        var lens = followCamera.Lens;
        lens.FieldOfView = _normalFieldOfView;
        followCamera.Lens = lens;

        if (_thirdPersonFollow != null)
        {
            _thirdPersonFollow.CameraDistance = _normalCameraDistance;
            _thirdPersonFollow.ShoulderOffset = _normalShoulderOffset;
            _thirdPersonFollow.CameraSide = _normalCameraSide;
        }
    }

    private bool ReadAimButtonHeld()
    {
        if (_externalAimOverride.HasValue)
            return _externalAimOverride.Value;

#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetMouseButton(1);
#elif ENABLE_INPUT_SYSTEM
        return Mouse.current != null && Mouse.current.rightButton.isPressed;
#else
        return false;
#endif
    }

    public Vector3 GetAimScreenPosition()
    {
        if (_externalScreenPosOverride.HasValue)
            return _externalScreenPosOverride.Value;

        if (Cursor.lockState == CursorLockMode.Locked)
            return new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, 0f);

#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.mousePosition;
#elif ENABLE_INPUT_SYSTEM
        if (Mouse.current != null)
        {
            Vector2 p = Mouse.current.position.ReadValue();
            return new Vector3(p.x, p.y, 0f);
        }
        return new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, 0f);
#else
        return new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, 0f);
#endif
    }

    private void Update()
    {
        // Re-lock cursor on mouse press if the player previously pressed Escape while cursorLocked is configured
        if (relockCursorOnMousePress && starterInputs != null && starterInputs.cursorLocked &&
            Cursor.lockState != CursorLockMode.Locked && !_externalAimOverride.HasValue)
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1))
            {
                starterInputs.SetCursorState(true);
            }
#endif
        }

        IsAiming = ReadAimButtonHeld();

        float targetWeight = IsAiming ? 1f : 0f;
        float rate = IsAiming ? aimEnterSpeed : aimExitSpeed;
        AimWeight = Mathf.MoveTowards(AimWeight, targetWeight, rate * Time.deltaTime);

        if (thirdPersonController != null)
        {
            thirdPersonController.SetAiming(IsAiming);
        }

        UpdateCameraBlend();
        UpdateAimTargetAndHover();
    }

    private void UpdateCameraBlend()
    {
        if (!enableCameraBlend || !_cachedCameraDefaults || followCamera == null)
            return;

        float smooth = Mathf.SmoothStep(0f, 1f, AimWeight);

        var lens = followCamera.Lens;
        lens.FieldOfView = Mathf.Lerp(_normalFieldOfView, aimFieldOfView, smooth);
        followCamera.Lens = lens;

        if (_thirdPersonFollow != null)
        {
            _thirdPersonFollow.CameraDistance = Mathf.Lerp(_normalCameraDistance, aimCameraDistance, smooth);
            _thirdPersonFollow.ShoulderOffset = Vector3.Lerp(_normalShoulderOffset, aimShoulderOffset, smooth);
            _thirdPersonFollow.CameraSide = Mathf.Lerp(_normalCameraSide, aimCameraSide, smooth);
        }
    }

    private void UpdateAimTargetAndHover()
    {
        HasInteractiveHover = false;
        HoveredInteractiveBody = null;

        Camera cam = Camera.main;
        if (cam == null)
            return;

        Vector3 screenPos = GetAimScreenPosition();
        Ray ray = cam.ScreenPointToRay(screenPos);
        Vector3 rawTarget = ray.GetPoint(aimFallbackDistance);

        float maxRayDist = Mathf.Max(aimRaycastMaxDistance, dragRigidbody != null ? dragRigidbody.distance : 15f);
        RaycastHit[] hits = Physics.RaycastAll(ray, maxRayDist, ~0, QueryTriggerInteraction.Ignore);
        if (hits != null && hits.Length > 0)
        {
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            Transform selfRoot = transform.root;

            for (int i = 0; i < hits.Length; i++)
            {
                var h = hits[i];
                if (h.collider == null || h.collider.transform.IsChildOf(selfRoot))
                    continue;

                // Ensure hit point is in front of the player plane, not behind the character between camera & player
                Vector3 shoulderAnchor = _rightUpperArm != null
                    ? _rightUpperArm.position
                    : transform.position + Vector3.up * 1.45f;
                float camToPlayer = Vector3.Dot(shoulderAnchor - cam.transform.position, cam.transform.forward);
                float camToHit = Vector3.Dot(h.point - cam.transform.position, cam.transform.forward);

                if (camToHit > camToPlayer + 0.35f)
                {
                    rawTarget = h.point;
                }

                // Check if this closest non-self hit is a grabbable interactive object within drag range
                float dragMaxDist = dragRigidbody != null ? dragRigidbody.distance : 15f;
                if (h.distance <= dragMaxDist && h.rigidbody != null && _interactiveLayer >= 0)
                {
                    bool isInteractive = h.collider.gameObject.layer == _interactiveLayer ||
                                         h.rigidbody.gameObject.layer == _interactiveLayer;
                    if (isInteractive)
                    {
                        HasInteractiveHover = true;
                        HoveredInteractiveBody = h.rigidbody;
                    }
                }
                break;
            }
        }

        // While actively dragging an object, point directly at the grabbed anchor on the object
        if (IsAiming && dragRigidbody != null && dragRigidbody.IsDragging)
        {
            rawTarget = dragRigidbody.CurrentGrabWorldPoint;
        }

        if (!_aimPointInitialized)
        {
            CurrentAimWorldPoint = rawTarget;
            _aimPointInitialized = true;
        }
        else
        {
            float t = 1f - Mathf.Exp(-aimPointSmoothSpeed * Time.deltaTime);
            CurrentAimWorldPoint = Vector3.Lerp(CurrentAimWorldPoint, rawTarget, t);
        }
    }

    private void LateUpdate()
    {
        if (AimWeight > 0.001f && BindBones())
        {
            ApplyUpperBodyAndStraightRightArmAim(Mathf.SmoothStep(0f, 1f, AimWeight));
        }

        if (dragRigidbody != null)
        {
            dragRigidbody.RefreshRopeVisual();
        }
    }

    private void ApplyUpperBodyAndStraightRightArmAim(float blend)
    {
        // 1. Compute anatomically clamped aim direction in player space
        Vector3 shoulderPos = _rightUpperArm.position;
        Vector3 rawDir = CurrentAimWorldPoint - shoulderPos;
        if (rawDir.sqrMagnitude < 0.0001f)
            rawDir = transform.forward;
        else
            rawDir.Normalize();

        Vector3 localDir = transform.InverseTransformDirection(rawDir);
        float localYaw = Mathf.Atan2(localDir.x, localDir.z) * Mathf.Rad2Deg;
        float horizMag = Mathf.Sqrt(localDir.x * localDir.x + localDir.z * localDir.z);
        float localPitch = Mathf.Atan2(localDir.y, Mathf.Max(0.0001f, horizMag)) * Mathf.Rad2Deg;

        float clampedYaw = Mathf.Clamp(localYaw, minLocalAimYaw, maxLocalAimYaw);
        float clampedPitch = Mathf.Clamp(localPitch, minLocalAimPitch, maxLocalAimPitch);

        float yawRad = clampedYaw * Mathf.Deg2Rad;
        float pitchRad = clampedPitch * Mathf.Deg2Rad;
        Vector3 clampedLocalDir = new Vector3(
            Mathf.Sin(yawRad) * Mathf.Cos(pitchRad),
            Mathf.Sin(pitchRad),
            Mathf.Cos(yawRad) * Mathf.Cos(pitchRad));
        Vector3 clampedWorldDir = transform.TransformDirection(clampedLocalDir).normalized;

        // 2. Subtle upper-chest pitch so aiming high/low feels grounded and natural
        if (_upperChest != null && upperChestPitchWeight > 0.001f)
        {
            float chestPitch = -clampedPitch * upperChestPitchWeight * blend;
            Quaternion pitchDelta = Quaternion.AngleAxis(chestPitch, transform.right);
            _upperChest.rotation = pitchDelta * _upperChest.rotation;
        }

        // 3. Subtle head tracking toward aim direction
        if (_head != null && headTrackWeight > 0.001f)
        {
            float headYaw = clampedYaw * headTrackWeight * blend;
            float headPitch = -clampedPitch * headTrackWeight * blend;
            Quaternion headDelta = Quaternion.AngleAxis(headYaw, transform.up) *
                                   Quaternion.AngleAxis(headPitch, transform.right);
            _head.rotation = headDelta * _head.rotation;
        }

        // 4. Gentle clavicle/shoulder assist toward the aim direction
        if (_rightShoulder != null && clavicleAssistWeight > 0.001f)
        {
            Vector3 currentClavicleDir = (_rightUpperArm.position - _rightShoulder.position).normalized;
            if (currentClavicleDir.sqrMagnitude > 0.001f)
            {
                Quaternion clavDelta = Quaternion.FromToRotation(currentClavicleDir, clampedWorldDir);
                _rightShoulder.rotation = Quaternion.Slerp(
                    _rightShoulder.rotation,
                    clavDelta * _rightShoulder.rotation,
                    clavicleAssistWeight * blend);
            }
        }

        // 5. Recompute final world aim direction after torso/clavicle adjustment for pinpoint accuracy
        Vector3 finalShoulderPos = _rightUpperArm.position;
        Vector3 toTarget = CurrentAimWorldPoint - finalShoulderPos;
        Vector3 finalAimDir = clampedWorldDir;
        if (toTarget.magnitude >= minAimTargetDistance)
        {
            Vector3 finalLocal = transform.InverseTransformDirection(toTarget.normalized);
            float fYaw = Mathf.Clamp(Mathf.Atan2(finalLocal.x, finalLocal.z) * Mathf.Rad2Deg, minLocalAimYaw, maxLocalAimYaw);
            float fPitch = Mathf.Clamp(
                Mathf.Atan2(finalLocal.y, Mathf.Max(0.0001f, Mathf.Sqrt(finalLocal.x * finalLocal.x + finalLocal.z * finalLocal.z))) * Mathf.Rad2Deg,
                minLocalAimPitch, maxLocalAimPitch);
            float fy = fYaw * Mathf.Deg2Rad;
            float fp = fPitch * Mathf.Deg2Rad;
            finalAimDir = transform.TransformDirection(new Vector3(
                Mathf.Sin(fy) * Mathf.Cos(fp),
                Mathf.Sin(fp),
                Mathf.Cos(fy) * Mathf.Cos(fp))).normalized;
        }

        // 6. Twist-free straight arm orientation for Mixamo right arm (+Y = bone axis, +Z = top of arm)
        Vector3 refUp = Vector3.up;
        if (Mathf.Abs(Vector3.Dot(finalAimDir, refUp)) > 0.98f)
            refUp = -transform.forward;

        Vector3 topOfArm = Vector3.ProjectOnPlane(refUp, finalAimDir).normalized;
        Quaternion straightArmRot = Quaternion.LookRotation(topOfArm, finalAimDir);

        // Straighten BOTH upper arm and lower arm along finalAimDir
        _rightUpperArm.rotation = Quaternion.Slerp(_rightUpperArm.rotation, straightArmRot, blend);
        _rightLowerArm.rotation = Quaternion.Slerp(_rightLowerArm.rotation, straightArmRot, blend);

        // Align right hand along finalAimDir with clean wrist roll
        Quaternion handTargetRot = straightArmRot * Quaternion.Euler(0f, handRollDegrees, 0f);
        _rightHand.rotation = Quaternion.Slerp(_rightHand.rotation, handTargetRot, blend);
    }
}
