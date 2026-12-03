using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Simulates the heavy 5.5-5.75 oz (0.16 kg) leather cricket ball impact on a 1.3 kg willow bat:
/// calculates kinetic shockwave & momentum transfer, applies off-center rotational kickback torque,
/// sends asymmetric top/bottom controller haptics, and triggers a brief impact micro-freeze.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody), typeof(XRGrabInteractable))]
public class HeavyBallImpactFeel : MonoBehaviour
{
    [Header("Official Mass & Sweet Spot Calibration")]
    [Tooltip("Official cricket bat mass in kg (1.2 - 1.4 kg).")]
    [SerializeField] private float batMassKg = 1.3f;
    [Tooltip("Reference official leather ball mass in kg (5.64 oz = 0.16 kg).")]
    [SerializeField] private float defaultLeatherBallMassKg = 0.16f;
    [Tooltip("Transform at the center of the bat's sweet spot.")]
    [SerializeField] private Transform sweetSpotCenter;
    [Tooltip("Radius (meters) around sweetSpotCenter for a middled shot.")]
    [SerializeField] private float sweetSpotRadius = 0.11f;

    [Header("Kinetic Force & Rotational Kickback")]
    [Tooltip("Impact force (Newtons) corresponding to maximum haptic intensity (e.g., 90 mph delivery).")]
    [SerializeField] private float maxReferenceImpactForceN = 450f;
    [Tooltip("Minimum impact force (Newtons) required to trigger shockwave feedback.")]
    [SerializeField] private float minTriggerImpactForceN = 20f;
    [Tooltip("Torque multiplier applied on off-center edge/handle hits to twist the bat in hand.")]
    [Range(0f, 3f)]
    [SerializeField] private float offCenterTorqueMultiplier = 1.15f;
    [Tooltip("Maximum kickback angular impulse clamp (N*m*s) to prevent solver instability.")]
    [SerializeField] private float maxKickbackTorqueImpulse = 1.8f;

    [Header("Asymmetric Dual-Controller Haptics")]
    [Tooltip("Sweet-spot sustained low-frequency thump duration (0.18s - 0.25s).")]
    [Range(0.18f, 0.25f)]
    [SerializeField] private float sweetSpotPulseDuration = 0.21f;
    [SerializeField] private float sweetSpotFrequencyHz = 70f;
    [SerializeField] private float edgeShockFrequencyHz = 240f;
    [SerializeField] private float edgeShockDuration = 0.08f;
    [Range(0.2f, 1f)]
    [SerializeField] private float topHandPivotScale = 0.65f;
    [Range(0.5f, 1.2f)]
    [SerializeField] private float bottomHandPowerScale = 1.0f;

    [Header("Impact Frame Micro-Freeze (Leather-on-Willow Compression)")]
    [SerializeField] private bool enableImpactMicroFreeze = true;
    [Tooltip("Minimum impact force (N) to trigger the 1-2 frame micro-freeze.")]
    [SerializeField] private float heavyFreezeForceThresholdN = 180f;
    [Range(0.05f, 0.45f)]
    [SerializeField] private float freezeTimeScale = 0.18f;
    [Tooltip("Real-time seconds for the momentary compression freeze (~0.020s = 1-2 frames).")]
    [Range(0.01f, 0.045f)]
    [SerializeField] private float freezeRealDuration = 0.022f;
    [Range(0f, 0.5f)]
    [SerializeField] private float batImpactVelocityDamp = 0.22f;

    private Rigidbody _batRb;
    private XRGrabInteractable _grabInteractable;
    private Coroutine _freezeCoroutine;
    private float _defaultFixedDeltaTime;
    private float _lastImpactTime = -10f;

    private void Awake()
    {
        _batRb = GetComponent<Rigidbody>();
        _grabInteractable = GetComponent<XRGrabInteractable>();
        _defaultFixedDeltaTime = Time.fixedDeltaTime;

        _batRb.mass = batMassKg;
        _batRb.centerOfMass = new Vector3(0f, 0.34f, 0.008f);
        _batRb.maxAngularVelocity = 50f;
    }

    private void OnDisable()
    {
        RestoreTimeScale();
    }

    private void OnDestroy()
    {
        RestoreTimeScale();
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!collision.gameObject.CompareTag("Ball") && collision.gameObject.GetComponent<BallPhysics>() == null)
        {
            return;
        }

        if ((Time.time - _lastImpactTime) < 0.12f) return;
        _lastImpactTime = Time.time;

        Rigidbody ballRb = collision.rigidbody;
        float ballMass = ballRb != null ? ballRb.mass : defaultLeatherBallMassKg;
        if (ballRb != null && ballRb.mass < 0.1f)
        {
            ballRb.mass = defaultLeatherBallMassKg;
            ballMass = defaultLeatherBallMassKg;
        }

        float dt = Mathf.Max(Time.deltaTime, 0.001f);
        Vector3 relativeVel = collision.relativeVelocity;
        Vector3 momentumTransfer = ballMass * relativeVel;
        float impactForceN = momentumTransfer.magnitude / dt;

        if (impactForceN < minTriggerImpactForceN) return;

        float normalizedForce = Mathf.Clamp01(impactForceN / Mathf.Max(1f, maxReferenceImpactForceN));
        Vector3 contactPoint = collision.contactCount > 0 ? collision.GetContact(0).point : collision.transform.position;
        Vector3 sweetSpotWorld = sweetSpotCenter != null
            ? sweetSpotCenter.position
            : transform.TransformPoint(new Vector3(0f, 0.26f, 0f));

        bool isMiddled = Vector3.Distance(contactPoint, sweetSpotWorld) <= sweetSpotRadius;

        // 1. Apply rotational kickback torque on off-center edge/handle impacts
        if (!isMiddled && !_batRb.isKinematic)
        {
            Vector3 leverArm = contactPoint - _batRb.worldCenterOfMass;
            Vector3 kickbackTorque = Vector3.Cross(leverArm, -momentumTransfer) * offCenterTorqueMultiplier;
            kickbackTorque = Vector3.ClampMagnitude(kickbackTorque, maxKickbackTorqueImpulse);
            _batRb.AddTorque(kickbackTorque, ForceMode.Impulse);
        }

        // 2. Dispatch asymmetric dual-controller haptics scaled by impact force
        DispatchAsymmetricHaptics(normalizedForce, isMiddled);

        // 3. Momentary physics micro-freeze to sell heavy leather-on-willow compression
        if (enableImpactMicroFreeze && impactForceN >= heavyFreezeForceThresholdN)
        {
            if (!_batRb.isKinematic)
            {
                _batRb.linearVelocity *= (1f - batImpactVelocityDamp);
            }

            if (_freezeCoroutine != null) StopCoroutine(_freezeCoroutine);
            _freezeCoroutine = StartCoroutine(ImpactMicroFreezeRoutine());
        }
    }

    private void DispatchAsymmetricHaptics(float normalizedForce, bool isMiddled)
    {
        if (_grabInteractable == null) return;
        var interactors = _grabInteractable.interactorsSelecting;
        if (interactors == null || interactors.Count == 0) return;

        float baseAmp = Mathf.Lerp(0.28f, 1.0f, normalizedForce);
        float duration = isMiddled ? sweetSpotPulseDuration : edgeShockDuration;
        float frequency = isMiddled ? sweetSpotFrequencyHz : edgeShockFrequencyHz;

        // Identify top hand (pivot) vs bottom hand (power driver)
        IXRSelectInteractor topHand = interactors[0];
        IXRSelectInteractor bottomHand = interactors.Count > 1 ? interactors[1] : null;

        if (bottomHand != null && bottomHand.transform.position.y > topHand.transform.position.y)
        {
            (topHand, bottomHand) = (bottomHand, topHand);
        }

        // Top hand receives steady holding pivot impulse; bottom hand receives sharper shockwave pulse
        SendHapticToInteractor(topHand, Mathf.Clamp01(baseAmp * topHandPivotScale), duration * 1.1f, frequency * 0.85f);
        if (bottomHand != null)
        {
            SendHapticToInteractor(bottomHand, Mathf.Clamp01(baseAmp * bottomHandPowerScale), duration, frequency);
        }
    }

    private void SendHapticToInteractor(IXRSelectInteractor interactor, float amplitude, float duration, float frequencyHz)
    {
        if (interactor is Component comp)
        {
            HapticImpulsePlayer player = comp.GetComponentInParent<HapticImpulsePlayer>();
            if (player != null)
            {
                player.SendHapticImpulse(amplitude, duration, frequencyHz);
                return;
            }
        }

        if (interactor is XRBaseInputInteractor inputInteractor)
        {
            inputInteractor.SendHapticImpulse(amplitude, duration);
        }
    }

    private IEnumerator ImpactMicroFreezeRoutine()
    {
        Time.timeScale = freezeTimeScale;
        Time.fixedDeltaTime = _defaultFixedDeltaTime * freezeTimeScale;

        yield return new WaitForSecondsRealtime(freezeRealDuration);

        RestoreTimeScale();
        _freezeCoroutine = null;
    }

    private void RestoreTimeScale()
    {
        if (Time.timeScale != 1f)
        {
            Time.timeScale = 1f;
        }
        if (_defaultFixedDeltaTime > 0f && Mathf.Abs(Time.fixedDeltaTime - _defaultFixedDeltaTime) > 0.0001f)
        {
            Time.fixedDeltaTime = _defaultFixedDeltaTime;
        }
    }
}
