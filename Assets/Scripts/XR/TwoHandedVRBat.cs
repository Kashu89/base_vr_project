using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Two-Handed VR Cricket Bat controller that coordinates primary (top hand)
/// and secondary (bottom hand) grips with lag-free Instantaneous tracking,
/// automatic left/right hand ordering (never flips upside down),
/// two-handed sticky-hold support, and crease rest pose.
/// </summary>
[RequireComponent(typeof(XRGrabInteractable), typeof(Rigidbody))]
public class TwoHandedVRBat : MonoBehaviour
{
    [Header("Attach Transforms on Handle")]
    [Tooltip("Primary grab attach point (Top hand on handle)")]
    public Transform primaryAttachTop;
    [Tooltip("Secondary grab attach point (Bottom hand on handle)")]
    public Transform secondaryAttachBottom;

    [Header("Ergonomic Grip & Swing Settings")]
    [Tooltip("Natural forward tilt angle (degrees) when holding a VR controller in a batting stance")]
    public float ergonomicAttachPitch = 35f;
    public Vector3 handleLocalAxis = Vector3.up;

    [Header("Crease Stand Pose (When Not Held)")]
    public Vector3 creaseRestPosition = new Vector3(0.18f, 0.82f, 1.38f);
    public Vector3 creaseRestEuler = new Vector3(12f, 0f, -8f);
    public bool floatAtCreaseWhenReleased = true;

    private XRGrabInteractable _grabInteractable;
    private Rigidbody _rb;
    private IXRSelectInteractor _primaryInteractor;
    private IXRSelectInteractor _secondaryInteractor;
    private Transform _stickyTopHand;
    private Transform _stickyBottomHand;
    private GameObject _topGloveRH;
    private GameObject _bottomGloveRH;
    private GameObject _topGloveLH;
    private GameObject _bottomGloveLH;

    public bool IsHeld => _primaryInteractor != null || _stickyTopHand != null;
    public bool IsTwoHanded => (_primaryInteractor != null && _secondaryInteractor != null) ||
                               (_stickyTopHand != null && _stickyBottomHand != null);

    private void Awake()
    {
        _grabInteractable = GetComponent<XRGrabInteractable>();
        _rb = GetComponent<Rigidbody>();

        // Physics-based VelocityTracking prevents bat twisting/glitching on high-speed ball impacts
        _rb.mass = 1.25f;
        _rb.centerOfMass = new Vector3(0f, 0.34f, 0.008f);
        _rb.maxAngularVelocity = 50f;
        _rb.linearDamping = 0.08f;
        _rb.angularDamping = 0.12f;
        _rb.interpolation = RigidbodyInterpolation.Interpolate;
        _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        _grabInteractable.selectMode = InteractableSelectMode.Multiple;
        _grabInteractable.movementType = XRBaseInteractable.MovementType.VelocityTracking;
        _grabInteractable.trackPosition = true;
        _grabInteractable.trackRotation = true;
        _grabInteractable.throwOnDetach = false;
        _grabInteractable.retainTransformParent = false;
        _grabInteractable.useDynamicAttach = false;

        ConfigureErgonomicAttachPoints();

        _grabInteractable.selectEntered.AddListener(OnSelectEntered);
        _grabInteractable.selectExited.AddListener(OnSelectExited);

        ApplyRestingState();
    }

    private void Start()
    {
        UpdateGloveHandsVisibility();
    }

    private void ConfigureErgonomicAttachPoints()
    {
        Quaternion gripRot = Quaternion.Euler(ergonomicAttachPitch, 0f, 0f);
        if (primaryAttachTop != null)
        {
            primaryAttachTop.localPosition = new Vector3(0f, 0.80f, 0f);
            primaryAttachTop.localRotation = gripRot;
        }
        if (secondaryAttachBottom != null)
        {
            secondaryAttachBottom.localPosition = new Vector3(0f, 0.65f, 0f);
            secondaryAttachBottom.localRotation = gripRot;
        }
    }

    private void OnDestroy()
    {
        if (_grabInteractable != null)
        {
            _grabInteractable.selectEntered.RemoveListener(OnSelectEntered);
            _grabInteractable.selectExited.RemoveListener(OnSelectExited);
        }
    }

    private void OnSelectEntered(SelectEnterEventArgs args)
    {
        _stickyTopHand = null;
        _stickyBottomHand = null;

        if (_primaryInteractor == null)
        {
            _primaryInteractor = args.interactorObject;
            if (primaryAttachTop != null)
            {
                _grabInteractable.attachTransform = primaryAttachTop;
            }
            _grabInteractable.trackPosition = true;
            _grabInteractable.trackRotation = true;
            _rb.useGravity = false;

            var swingCtrl = GetComponent<BatSwingController>();
            if (swingCtrl != null)
            {
                swingCtrl.NotifyTopHandGripDetected(IsLeftHandTransform(args.interactorObject.transform));
            }
        }
        else if (_secondaryInteractor == null && args.interactorObject != _primaryInteractor)
        {
            _secondaryInteractor = args.interactorObject;
            // Full two-handed pose is solved in LateUpdate with zero fighting
            _grabInteractable.trackPosition = false;
            _grabInteractable.trackRotation = false;
        }

        UpdateGloveHandsVisibility();
    }

    private void OnSelectExited(SelectExitEventArgs args)
    {
        if (args.interactorObject == _primaryInteractor)
        {
            _primaryInteractor = _secondaryInteractor;
            _secondaryInteractor = null;
            if (_primaryInteractor != null && secondaryAttachBottom != null)
            {
                _grabInteractable.attachTransform = secondaryAttachBottom;
            }
            _grabInteractable.trackPosition = true;
            _grabInteractable.trackRotation = true;
        }
        else if (args.interactorObject == _secondaryInteractor)
        {
            _secondaryInteractor = null;
            if (primaryAttachTop != null)
            {
                _grabInteractable.attachTransform = primaryAttachTop;
            }
            _grabInteractable.trackPosition = true;
            _grabInteractable.trackRotation = true;
        }

        if (!IsHeld)
        {
            ApplyRestingState();
        }
        UpdateGloveHandsVisibility();
    }

    private void UpdateGloveHandsVisibility()
    {
        if (_topGloveRH == null)
        {
            Transform tr = transform.Find("Bat_RealVisuals/TopGlove_RH");
            if (tr != null) _topGloveRH = tr.gameObject;
        }
        if (_bottomGloveRH == null)
        {
            Transform tr = transform.Find("Bat_RealVisuals/BottomGlove_RH");
            if (tr != null) _bottomGloveRH = tr.gameObject;
        }
        if (_topGloveLH == null)
        {
            Transform tr = transform.Find("Bat_RealVisuals/TopGlove_LH");
            if (tr != null) _topGloveLH = tr.gameObject;
        }
        if (_bottomGloveLH == null)
        {
            Transform tr = transform.Find("Bat_RealVisuals/BottomGlove_LH");
            if (tr != null) _bottomGloveLH = tr.gameObject;
        }

        var rig = FindAnyObjectByType<VRCricketPlayerRig>();
        bool leftHanded = rig != null && rig.stance == VRCricketPlayerRig.BatsmanStance.LeftHanded;

        if (_topGloveRH != null) _topGloveRH.SetActive(IsHeld && !leftHanded);
        if (_bottomGloveRH != null) _bottomGloveRH.SetActive(IsTwoHanded && !leftHanded);
        if (_topGloveLH != null) _topGloveLH.SetActive(IsHeld && leftHanded);
        if (_bottomGloveLH != null) _bottomGloveLH.SetActive(IsTwoHanded && leftHanded);
    }

    public void OnStanceChanged(bool leftHanded)
    {
        creaseRestPosition.x = leftHanded ? -0.18f : 0.18f;

        var swingCtrl = GetComponent<BatSwingController>();
        if (swingCtrl != null)
        {
            swingCtrl.SetHandedness(leftHanded ? BatHandedness.LeftHanded : BatHandedness.RightHanded, false);
        }

        if (_stickyTopHand != null && _stickyBottomHand != null)
        {
            Transform leftHand = FindControllerTransform("Left");
            Transform rightHand = FindControllerTransform("Right");
            if (leftHand != null && rightHand != null)
            {
                _stickyTopHand = leftHanded ? rightHand : leftHand;
                _stickyBottomHand = leftHanded ? leftHand : rightHand;
            }
        }
        else if (!IsHeld)
        {
            ApplyRestingState();
        }

        UpdateGloveHandsVisibility();
    }

    private void ApplyRestingState()
    {
        if (floatAtCreaseWhenReleased)
        {
            _rb.useGravity = false;
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
            _rb.isKinematic = true;
            transform.position = creaseRestPosition;
            transform.rotation = Quaternion.Euler(creaseRestEuler);
        }
        UpdateGloveHandsVisibility();
    }

    private void FixedUpdate()
    {
        if (_primaryInteractor != null && _secondaryInteractor != null)
        {
            if (_rb.isKinematic) _rb.isKinematic = false;
            _rb.useGravity = false;
            ResolveTopAndBottomHands(_primaryInteractor.transform, _secondaryInteractor.transform,
                out Transform topHand, out Transform bottomHand);
            ApplyTwoHandedPoseVelocity(topHand, bottomHand);
        }
        else if (_stickyTopHand != null)
        {
            if (_rb.isKinematic) _rb.isKinematic = false;
            _rb.useGravity = false;

            if (_stickyBottomHand != null)
            {
                ApplyTwoHandedPoseVelocity(_stickyTopHand, _stickyBottomHand);
            }
            else
            {
                Quaternion targetRot = _stickyTopHand.rotation * Quaternion.Euler(-ergonomicAttachPitch, 0f, 0f);
                Vector3 attachOffset = primaryAttachTop != null ? primaryAttachTop.localPosition : new Vector3(0f, 0.80f, 0f);
                Vector3 targetPos = _stickyTopHand.position - (targetRot * attachOffset);
                DriveRigidbodyTowardTarget(targetPos, targetRot, Time.fixedDeltaTime);
            }
        }
    }

    private void ApplyTwoHandedPoseVelocity(Transform topHand, Transform bottomHand)
    {
        Vector3 span = topHand.position - bottomHand.position;
        if (span.sqrMagnitude < 0.0004f) return;

        Vector3 handleUp = span.normalized;
        Quaternion baseRot = topHand.rotation * Quaternion.Euler(-ergonomicAttachPitch, 0f, 0f);
        Vector3 baseUp = baseRot * handleLocalAxis.normalized;

        Quaternion targetRot = Quaternion.FromToRotation(baseUp, handleUp) * baseRot;
        Vector3 midHandPos = (topHand.position + bottomHand.position) * 0.5f;

        float midHandleY = 0.725f;
        if (primaryAttachTop != null && secondaryAttachBottom != null)
        {
            midHandleY = (primaryAttachTop.localPosition.y + secondaryAttachBottom.localPosition.y) * 0.5f;
        }

        Vector3 targetPos = midHandPos - (targetRot * (handleLocalAxis.normalized * midHandleY));
        DriveRigidbodyTowardTarget(targetPos, targetRot, Time.fixedDeltaTime);
    }

    private void DriveRigidbodyTowardTarget(Vector3 targetPos, Quaternion targetRot, float fixedDt)
    {
        if (fixedDt <= 0f) return;

        Vector3 desiredVel = (targetPos - _rb.position) * 35f;
        if (desiredVel.magnitude > 30f) desiredVel = desiredVel.normalized * 30f;
        _rb.linearVelocity = desiredVel;

        Quaternion rotDelta = targetRot * Quaternion.Inverse(_rb.rotation);
        if (rotDelta.w < 0f)
        {
            rotDelta.x = -rotDelta.x;
            rotDelta.y = -rotDelta.y;
            rotDelta.z = -rotDelta.z;
            rotDelta.w = -rotDelta.w;
        }

        rotDelta.ToAngleAxis(out float angleDeg, out Vector3 axis);
        if (angleDeg > 0.05f && axis.sqrMagnitude > 0.0001f)
        {
            Vector3 desiredAngVel = axis.normalized * (angleDeg * Mathf.Deg2Rad * 32f);
            _rb.angularVelocity = Vector3.ClampMagnitude(desiredAngVel, 50f);
        }
        else
        {
            _rb.angularVelocity = Vector3.zero;
        }
    }

    private void ResolveTopAndBottomHands(Transform handA, Transform handB, out Transform topHand, out Transform bottomHand)
    {
        bool aIsLeft = IsLeftHandTransform(handA);
        bool bIsLeft = IsLeftHandTransform(handB);

        // In right-handed batting stance: Left hand is Top, Right hand is Bottom (reversed if left-handed)
        var rig = FindAnyObjectByType<VRCricketPlayerRig>();
        bool leftHandedStance = rig != null && rig.stance == VRCricketPlayerRig.BatsmanStance.LeftHanded;

        if (aIsLeft != bIsLeft)
        {
            bool aShouldBeTop = leftHandedStance ? !aIsLeft : aIsLeft;
            topHand = aShouldBeTop ? handA : handB;
            bottomHand = aShouldBeTop ? handB : handA;
            return;
        }

        // Fallback: whichever hand is physically higher is the top hand
        if (handA.position.y >= handB.position.y)
        {
            topHand = handA;
            bottomHand = handB;
        }
        else
        {
            topHand = handB;
            bottomHand = handA;
        }
    }

    private bool IsLeftHandTransform(Transform t)
    {
        Transform cur = t;
        while (cur != null)
        {
            if (cur.name.Contains("Left")) return true;
            if (cur.name.Contains("Right")) return false;
            cur = cur.parent;
        }
        return false;
    }

    /// <summary>
    /// Summons the bat to BOTH hands in comfortable two-handed sticky-hold mode
    /// (or toggles back to crease stand if already sticky-held).
    /// </summary>
    public void EquipOrSummonBat()
    {
        if (_stickyTopHand != null)
        {
            _stickyTopHand = null;
            _stickyBottomHand = null;
            ApplyRestingState();
            return;
        }

        if (_primaryInteractor == null)
        {
            Transform leftHand = FindControllerTransform("Left");
            Transform rightHand = FindControllerTransform("Right");

            if (leftHand != null && rightHand != null)
            {
                var rig = FindAnyObjectByType<VRCricketPlayerRig>();
                bool leftHandedStance = rig != null && rig.stance == VRCricketPlayerRig.BatsmanStance.LeftHanded;
                _stickyTopHand = leftHandedStance ? rightHand : leftHand;
                _stickyBottomHand = leftHandedStance ? leftHand : rightHand;
                _rb.isKinematic = false;
                _rb.useGravity = false;
                UpdateGloveHandsVisibility();
                return;
            }

            Transform singleHand = rightHand != null ? rightHand : leftHand;
            if (singleHand != null)
            {
                _stickyTopHand = singleHand;
                _stickyBottomHand = null;
                _rb.isKinematic = false;
                _rb.useGravity = false;
                UpdateGloveHandsVisibility();
                return;
            }
        }

        ApplyRestingState();
        UpdateGloveHandsVisibility();
    }

    private Transform FindControllerTransform(string sideKeyword)
    {
        NearFarInteractor[] nearFar = FindObjectsByType<NearFarInteractor>(FindObjectsSortMode.None);
        foreach (var nfi in nearFar)
        {
            Transform cur = nfi.transform;
            while (cur != null)
            {
                if (cur.name.Contains(sideKeyword)) return nfi.transform;
                cur = cur.parent;
            }
        }
        return null;
    }
}
