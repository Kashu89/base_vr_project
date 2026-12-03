using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Solves VR bat twisting, glitching, and tracking-vs-physics desync on high-velocity ball impacts.
/// Uses a non-kinematic Rigidbody driven purely by linearVelocity and angularVelocity in FixedUpdate
/// toward the XR controller grip pivot, with realistic mass, blade center-of-mass, and boosted maxAngularVelocity.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody), typeof(XRGrabInteractable))]
public class PhysicsBasedVRBatTracker : MonoBehaviour
{
    [Header("Mass & Inertia Matrix")]
    [Tooltip("Realistic English Willow cricket bat mass in kg (1.2 - 1.4 kg).")]
    [Range(1.0f, 1.6f)]
    [SerializeField] private float batMassKg = 1.25f;

    [Tooltip("Local center of mass offset along the blade (Y) for natural rotational resistance.")]
    [SerializeField] private Vector3 bladeCenterOfMass = new Vector3(0f, 0.34f, 0.008f);

    [Tooltip("Boosted angular velocity cap (rad/s) so fast human swings never lag behind the hands.")]
    [SerializeField] private float maxAngularVelocityRad = 50f;

    [Header("Physics Velocity-Tracking Gains")]
    [Tooltip("Stiffness factor for linear velocity matching (1/s).")]
    [Range(10f, 60f)]
    [SerializeField] private float linearTrackingGain = 35f;

    [Tooltip("Stiffness factor for angular velocity matching (1/s).")]
    [Range(10f, 55f)]
    [SerializeField] private float angularTrackingGain = 32f;

    [Tooltip("Maximum linear follow speed (m/s) to prevent solver explosions.")]
    [SerializeField] private float maxLinearFollowSpeed = 30f;

    [Tooltip("Impact recoil damping applied right after heavy ball contact.")]
    [Range(0f, 0.95f)]
    [SerializeField] private float linearVelocityDamping = 0.08f;

    [Header("Handle Attach Pivots")]
    [SerializeField] private Transform primaryAttachTop;
    [SerializeField] private Transform secondaryAttachBottom;
    [SerializeField] private float ergonomicAttachPitch = 35f;

    private Rigidbody _rb;
    private XRGrabInteractable _grabInteractable;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _grabInteractable = GetComponent<XRGrabInteractable>();

        ConfigureRigidbodyMatrix();
        ConfigureXRGrabVelocityTracking();
    }

    /// <summary>
    /// Configures realistic bat mass, center of mass along the blade, and high maxAngularVelocity.
    /// </summary>
    private void ConfigureRigidbodyMatrix()
    {
        _rb.mass = batMassKg;
        _rb.centerOfMass = bladeCenterOfMass;
        _rb.maxAngularVelocity = maxAngularVelocityRad;
        _rb.linearDamping = linearVelocityDamping;
        _rb.angularDamping = 0.12f;
        _rb.interpolation = RigidbodyInterpolation.Interpolate;
        _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
    }

    /// <summary>
    /// Enforces VelocityTracking on XRGrabInteractable and locks the attach pivot on the handle.
    /// </summary>
    private void ConfigureXRGrabVelocityTracking()
    {
        _grabInteractable.selectMode = InteractableSelectMode.Multiple;
        _grabInteractable.movementType = XRBaseInteractable.MovementType.VelocityTracking;
        _grabInteractable.throwOnDetach = false;
        _grabInteractable.retainTransformParent = false;
        _grabInteractable.useDynamicAttach = false;

        // Disable raw XRIT transform overrides when our FixedUpdate two-hand/velocity solver drives the RB
        _grabInteractable.trackPosition = true;
        _grabInteractable.trackRotation = true;

        if (primaryAttachTop != null)
        {
            _grabInteractable.attachTransform = primaryAttachTop;
        }
        if (secondaryAttachBottom != null)
        {
            _grabInteractable.secondaryAttachTransform = secondaryAttachBottom;
        }
    }

    private void FixedUpdate()
    {
        if (!_grabInteractable.isSelected) return;

        var interactors = _grabInteractable.interactorsSelecting;
        if (interactors == null || interactors.Count == 0) return;

        // Ensure Rigidbody remains non-kinematic while actively held so ball impacts give natural recoil
        if (_rb.isKinematic) _rb.isKinematic = false;
        _rb.useGravity = false;

        if (interactors.Count >= 2)
        {
            // Two-handed mode: take over rotation & position via pure velocity tracking (zero transform fighting)
            _grabInteractable.trackPosition = false;
            _grabInteractable.trackRotation = false;

            Transform handA = interactors[0].transform;
            Transform handB = interactors[1].transform;
            ResolveTwoHandedTargetPose(handA, handB, out Vector3 targetPos, out Quaternion targetRot);
            DriveRigidbodyTowardTarget(targetPos, targetRot, Time.fixedDeltaTime);
        }
        else
        {
            // Single-handed mode: XRGrabInteractable VelocityTracking handles primary attach,
            // while we enforce maxAngularVelocity and locked handle pivot stability
            _grabInteractable.trackPosition = true;
            _grabInteractable.trackRotation = true;
        }
    }

    /// <summary>
    /// Computes the two-handed target world position and rotation anchored at the handle midpoint.
    /// </summary>
    private void ResolveTwoHandedTargetPose(
        Transform handA,
        Transform handB,
        out Vector3 targetBatPosition,
        out Quaternion targetBatRotation)
    {
        Transform topHand = handA.position.y >= handB.position.y ? handA : handB;
        Transform bottomHand = topHand == handA ? handB : handA;

        Vector3 span = topHand.position - bottomHand.position;
        Vector3 handleUp = span.sqrMagnitude > 0.0004f ? span.normalized : transform.up;

        Quaternion baseRot = topHand.rotation * Quaternion.Euler(-ergonomicAttachPitch, 0f, 0f);
        Vector3 baseUp = baseRot * Vector3.up;

        targetBatRotation = Quaternion.FromToRotation(baseUp, handleUp) * baseRot;

        float midHandleY = (primaryAttachTop != null && secondaryAttachBottom != null)
            ? (primaryAttachTop.localPosition.y + secondaryAttachBottom.localPosition.y) * 0.5f
            : 0.725f;

        Vector3 midHandsWorld = (topHand.position + bottomHand.position) * 0.5f;
        targetBatPosition = midHandsWorld - (targetBatRotation * (Vector3.up * midHandleY));
    }

    /// <summary>
    /// Moves the non-kinematic Rigidbody toward targetPos and targetRot using linearVelocity and angularVelocity,
    /// avoiding transform overrides that break collision matrices on high-speed ball impacts.
    /// </summary>
    public void DriveRigidbodyTowardTarget(Vector3 targetPos, Quaternion targetRot, float fixedDt)
    {
        if (fixedDt <= 0f) return;

        // 1. Linear velocity tracking
        Vector3 posDelta = targetPos - _rb.position;
        Vector3 desiredVel = posDelta * linearTrackingGain;
        if (desiredVel.magnitude > maxLinearFollowSpeed)
        {
            desiredVel = desiredVel.normalized * maxLinearFollowSpeed;
        }
        _rb.linearVelocity = desiredVel;

        // 2. Angular velocity tracking via shortest-arc quaternion delta
        Quaternion rotDelta = targetRot * Quaternion.Inverse(_rb.rotation);
        if (rotDelta.w < 0f)
        {
            // Ensure shortest rotation path (avoid 360-degree flip)
            rotDelta.x = -rotDelta.x;
            rotDelta.y = -rotDelta.y;
            rotDelta.z = -rotDelta.z;
            rotDelta.w = -rotDelta.w;
        }

        rotDelta.ToAngleAxis(out float angleDeg, out Vector3 axis);
        if (angleDeg > 0.05f && axis.sqrMagnitude > 0.0001f)
        {
            float angleRad = angleDeg * Mathf.Deg2Rad;
            Vector3 desiredAngVel = axis.normalized * (angleRad * angularTrackingGain);
            _rb.angularVelocity = Vector3.ClampMagnitude(desiredAngVel, maxAngularVelocityRad);
        }
        else
        {
            _rb.angularVelocity = Vector3.zero;
        }
    }
}
