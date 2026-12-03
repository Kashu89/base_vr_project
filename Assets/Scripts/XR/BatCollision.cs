using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Handles realistic bat-ball collision physics with both PhysX OnCollisionEnter
/// and swept continuous FixedUpdate detection (preventing tunneling during fast VR swings),
/// sweet spot calculation, dynamic sound/VFX, and multi-controller VR haptics.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class BatCollision : MonoBehaviour
{
    public enum BatHitZone
    {
        SweetSpot,
        BladeEdge,
        Toe,
        Handle
    }

    [Header("Bat Physics Configuration")]
    [Tooltip("Total bat mass in kg (~1.15 to 1.25 kg)")]
    public float batMass = 1.2f;
    [Tooltip("Coefficient of Restitution (COR) on Middle Sweet Spot")]
    [Range(0.4f, 0.95f)]
    public float sweetSpotRestitution = 0.80f;
    [Tooltip("COR on bat edges")]
    [Range(0.1f, 0.5f)]
    public float edgeRestitution = 0.40f;
    [Tooltip("COR on bat handle/toe")]
    [Range(0.1f, 0.4f)]
    public float misHitRestitution = 0.25f;

    [Header("Sweet Spot Bounds (Local Offset from Bat Base/Toe)")]
    public Vector3 sweetSpotCenter = new Vector3(0f, 0.26f, 0.01f);
    public Vector3 sweetSpotSize = new Vector3(0.135f, 0.30f, 0.09f);

    [Header("XR Interactor Reference")]
    public XRGrabInteractable grabInteractable;

    [Header("Audio Feedback")]
    public AudioClip sweetSpotHitClip;
    public AudioClip edgeHitClip;
    public AudioClip handleHitClip;
    private AudioSource _audioSource;

    [Header("VFX")]
    public ParticleSystem impactSparks;

    private Rigidbody _batRb;
    private Vector3 _prevPosition;
    private Quaternion _prevRotation;
    private Vector3 _frameLinearVelocity;
    private Vector3 _frameAngularVelocity;

    private GameObject _lastHitBall;
    private float _lastHitTime = -10f;
    private BatSwingController _swingController;
    private readonly System.Collections.Generic.Dictionary<GameObject, Vector3> _prevBallPositions =
        new System.Collections.Generic.Dictionary<GameObject, Vector3>();

    private void Awake()
    {
        _batRb = GetComponent<Rigidbody>();
        _audioSource = GetComponent<AudioSource>();

        if (_audioSource == null)
        {
            _audioSource = gameObject.AddComponent<AudioSource>();
            _audioSource.spatialBlend = 1.0f;
            _audioSource.playOnAwake = false;
        }

        if (grabInteractable == null)
        {
            grabInteractable = GetComponentInParent<XRGrabInteractable>();
        }

        ConfigureBatRigidbody();
        CricketBatVisualBuilder.ApplyRealisticBatVisuals(transform);

        _swingController = GetComponent<BatSwingController>();
        if (_swingController == null)
        {
            _swingController = gameObject.AddComponent<BatSwingController>();
        }

        _prevPosition = transform.position;
        _prevRotation = transform.rotation;
    }

    private void FixedUpdate()
    {
        if (Time.fixedDeltaTime > 0f)
        {
            _frameLinearVelocity = (transform.position - _prevPosition) / Time.fixedDeltaTime;

            Quaternion deltaRot = transform.rotation * Quaternion.Inverse(_prevRotation);
            deltaRot.ToAngleAxis(out float angleDeg, out Vector3 axis);
            if (angleDeg > 180f) angleDeg -= 360f;
            if (Mathf.Abs(angleDeg) > 0.01f && axis.sqrMagnitude > 0.001f)
            {
                _frameAngularVelocity = axis.normalized * (angleDeg * Mathf.Deg2Rad / Time.fixedDeltaTime);
            }
            else
            {
                _frameAngularVelocity = Vector3.zero;
            }
        }

        if (_swingController != null)
        {
            Vector3 sweetSpotWorldOffset = transform.TransformVector(sweetSpotCenter);
            Vector3 batHeadVel = _frameLinearVelocity + Vector3.Cross(_frameAngularVelocity, sweetSpotWorldOffset);
            _swingController.UpdateSwingKinematics(batHeadVel, _frameAngularVelocity, transform.forward);
        }

        PerformSweptBallHitCheck();

        _prevPosition = transform.position;
        _prevRotation = transform.rotation;
    }

    private void ConfigureBatRigidbody()
    {
        _batRb.mass = batMass;
        _batRb.interpolation = RigidbodyInterpolation.Interpolate;
        _batRb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
    }

    /// <summary>
    /// Swept continuous check against active cricket balls so fast VR swings or high-pace
    /// deliveries never tunnel through the kinematic bat blade between physics steps.
    /// </summary>
    private void PerformSweptBallHitCheck()
    {
        BallPhysics[] balls = FindObjectsByType<BallPhysics>(FindObjectsSortMode.None);
        if (balls == null || balls.Length == 0)
        {
            _prevBallPositions.Clear();
            return;
        }

        // Blade local bounds: width 0.144m (halfW 0.072), height 0.60m (y 0..0.60), depth ~0.075m
        Vector3 bladeHalfExtents = new Vector3(0.076f, 0.31f, 0.048f);
        Vector3 bladeCenterLocal = new Vector3(0f, 0.30f, 0.01f);
        const float ballRadius = 0.042f; // 0.036m ball + 6mm generous VR feel margin

        foreach (BallPhysics ball in balls)
        {
            if (ball == null || !ball.gameObject.activeInHierarchy) continue;
            Rigidbody ballRb = ball.Rb;
            if (ballRb == null || ballRb.isKinematic) continue;

            GameObject ballObj = ball.gameObject;
            Vector3 currBallWorld = ballRb.position;
            Vector3 prevBallWorld = _prevBallPositions.TryGetValue(ballObj, out Vector3 prev) ? prev : currBallWorld;
            _prevBallPositions[ballObj] = currBallWorld;

            if (ballObj == _lastHitBall && (Time.time - _lastHitTime) < 0.18f) continue;
            if (_swingController != null && !_swingController.CanHitBall(ballObj)) continue;

            // Sample along the relative motion segment between previous and current FixedUpdate
            Vector3 localPrev = transform.InverseTransformPoint(prevBallWorld) - bladeCenterLocal;
            Vector3 localCurr = transform.InverseTransformPoint(currBallWorld) - bladeCenterLocal;

            const int steps = 5;
            for (int s = 0; s <= steps; s++)
            {
                Vector3 sampleLocal = Vector3.Lerp(localPrev, localCurr, s / (float)steps);
                Vector3 clamped = new Vector3(
                    Mathf.Clamp(sampleLocal.x, -bladeHalfExtents.x, bladeHalfExtents.x),
                    Mathf.Clamp(sampleLocal.y, -bladeHalfExtents.y, bladeHalfExtents.y),
                    Mathf.Clamp(sampleLocal.z, -bladeHalfExtents.z, bladeHalfExtents.z)
                );

                Vector3 diff = sampleLocal - clamped;
                if (diff.sqrMagnitude <= ballRadius * ballRadius)
                {
                    Vector3 worldContact = transform.TransformPoint(clamped + bladeCenterLocal);
                    Vector3 outNormalLocal = diff.sqrMagnitude > 0.00001f
                        ? diff.normalized
                        : (sampleLocal.z <= 0f ? Vector3.back : Vector3.forward);
                    Vector3 worldNormal = transform.TransformDirection(outNormalLocal).normalized;

                    // Push ball outside the blade immediately so it never sticks inside
                    ballRb.position = worldContact + worldNormal * (ballRadius + 0.01f);
                    ApplyBatImpact(ball.gameObject, ballRb, worldContact, worldNormal);
                    break;
                }
            }
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!collision.gameObject.CompareTag("Ball") && collision.gameObject.GetComponent<BallPhysics>() == null)
        {
            return;
        }

        Rigidbody ballRb = collision.rigidbody;
        if (ballRb == null) return;

        if (collision.gameObject == _lastHitBall && (Time.time - _lastHitTime) < 0.18f) return;
        if (_swingController != null && !_swingController.CanHitBall(collision.gameObject)) return;

        ContactPoint contact = collision.GetContact(0);
        Vector3 normalOutward = contact.normal;
        // Guarantee normal points away from the bat toward the ball
        if (Vector3.Dot(normalOutward, ballRb.position - contact.point) < 0f)
        {
            normalOutward = -normalOutward;
        }

        ApplyBatImpact(collision.gameObject, ballRb, contact.point, normalOutward.normalized);
    }

    private void ApplyBatImpact(GameObject ballObj, Rigidbody ballRb, Vector3 contactPoint, Vector3 normalFromBatToBall)
    {
        _lastHitBall = ballObj;
        _lastHitTime = Time.time;
        if (CricketLBWManager.Instance != null) CricketLBWManager.Instance.NotifyBatHit();

        BatHitZone hitZone = ClassifyHitZone(contactPoint);

        float restitution = sweetSpotRestitution;
        float hapticAmplitude = 0.85f;
        float hapticDuration = 0.10f;
        AudioClip soundToPlay = sweetSpotHitClip;

        switch (hitZone)
        {
            case BatHitZone.SweetSpot:
                restitution = sweetSpotRestitution;
                hapticAmplitude = 0.95f;
                hapticDuration = 0.09f;
                soundToPlay = sweetSpotHitClip;
                break;

            case BatHitZone.BladeEdge:
                restitution = edgeRestitution;
                hapticAmplitude = 0.65f;
                hapticDuration = 0.14f;
                soundToPlay = edgeHitClip;
                break;

            case BatHitZone.Toe:
                restitution = misHitRestitution;
                hapticAmplitude = 0.80f;
                hapticDuration = 0.15f;
                soundToPlay = handleHitClip;
                break;

            case BatHitZone.Handle:
                restitution = misHitRestitution;
                hapticAmplitude = 0.50f;
                hapticDuration = 0.20f;
                soundToPlay = handleHitClip;
                break;
        }

        Vector3 effectiveBatCenterVel = _batRb.linearVelocity.sqrMagnitude >= _frameLinearVelocity.sqrMagnitude
            ? _batRb.linearVelocity
            : _frameLinearVelocity;

        Vector3 effectiveBatAngVel = _batRb.angularVelocity.sqrMagnitude >= _frameAngularVelocity.sqrMagnitude
            ? _batRb.angularVelocity
            : _frameAngularVelocity;

        Vector3 contactLocalToBat = contactPoint - transform.position;
        Vector3 batVelocityAtPoint = effectiveBatCenterVel + Vector3.Cross(effectiveBatAngVel, contactLocalToBat);

        Vector3 ballVelocity = ballRb.linearVelocity;
        Vector3 relativeVelocity = ballVelocity - batVelocityAtPoint;
        float normalRelVel = Vector3.Dot(relativeVelocity, normalFromBatToBall);

        // Reflect incoming ball velocity away from the bat + add swing momentum
        Vector3 outVel = ballVelocity;
        if (normalRelVel < 0f)
        {
            outVel -= (1.0f + restitution) * normalRelVel * normalFromBatToBall;
        }
        else
        {
            outVel += normalFromBatToBall * (Mathf.Max(6f, batVelocityAtPoint.magnitude) * (0.5f + restitution * 0.5f));
        }

        // Transfer crisp bat swing momentum
        outVel += batVelocityAtPoint * 0.72f;

        // Ensure minimum rebound off the bat face so even a gentle block pops cleanly forward
        if (Vector3.Dot(outVel, normalFromBatToBall) < 4.5f)
        {
            outVel += normalFromBatToBall * 5.0f;
        }

        ballRb.linearVelocity = outVel;

        Vector3 tangentialVel = relativeVelocity - (normalRelVel * normalFromBatToBall);
        ballRb.angularVelocity = Vector3.Cross(normalFromBatToBall, tangentialVel) * 12f;

        BallOutcomeTracker tracker = ballObj.GetComponent<BallOutcomeTracker>();
        if (tracker != null)
        {
            tracker.MarkHitByBat(contactPoint, ballRb.linearVelocity.magnitude);
        }

        if (_swingController != null)
        {
            float etaAtCrease = Time.time + (ballRb.position.z - 1.22f) / Mathf.Max(1f, -ballVelocity.z);
            BatSwingInstance swing = _swingController.RegisterBallStruck(ballObj, outVel, batVelocityAtPoint, etaAtCrease);
            if (swing != null)
            {
                Debug.Log($"<color=cyan>[BatSwing]</color> [{swing.HandednessTag}] {swing.ClassifiedShot} | Peak: {swing.PeakBatHeadSpeedMs:F1} m/s | Timing: {swing.TimingOffsetSeconds:+0.000;-0.000;0.000}s");
                if (TemporalOcclusionManager.Instance != null)
                {
                    TemporalOcclusionManager.Instance.NotifyPerceptionActionOutcome(
                        true,
                        swing.TimingOffsetSeconds * 1000f,
                        swing.ClassifiedShot.ToString());
                }
            }
        }

        float impactScale = Mathf.Clamp01(relativeVelocity.magnitude / 32f);
        TriggerHapticFeedback(Mathf.Clamp01(hapticAmplitude * (0.5f + 0.5f * impactScale)), hapticDuration);
        PlayImpactAudio(soundToPlay, relativeVelocity.magnitude);
        SpawnImpactVFX(contactPoint, normalFromBatToBall);
    }

    public BatHitZone ClassifyHitZone(Vector3 worldContactPoint)
    {
        Vector3 localPoint = transform.InverseTransformPoint(worldContactPoint);

        if (localPoint.y > 0.57f) return BatHitZone.Handle;
        if (localPoint.y < 0.05f) return BatHitZone.Toe;
        if (Mathf.Abs(localPoint.x) > (sweetSpotSize.x * 0.5f)) return BatHitZone.BladeEdge;

        Vector3 diffFromSweetSpot = localPoint - sweetSpotCenter;
        if (Mathf.Abs(diffFromSweetSpot.x) <= sweetSpotSize.x * 0.5f &&
            Mathf.Abs(diffFromSweetSpot.y) <= sweetSpotSize.y * 0.5f &&
            Mathf.Abs(diffFromSweetSpot.z) <= sweetSpotSize.z * 0.5f)
        {
            return BatHitZone.SweetSpot;
        }

        return BatHitZone.BladeEdge;
    }

    public void TriggerHapticFeedback(float amplitude, float duration)
    {
        if (grabInteractable == null) return;

        foreach (var interactor in grabInteractable.interactorsSelecting)
        {
            if (interactor is XRBaseInputInteractor inputInteractor)
            {
                inputInteractor.SendHapticImpulse(amplitude, duration);
            }
            else if (interactor is Component comp)
            {
                HapticImpulsePlayer player = comp.GetComponentInParent<HapticImpulsePlayer>();
                if (player != null)
                {
                    player.SendHapticImpulse(amplitude, duration);
                }
            }
        }
    }

    private void PlayImpactAudio(AudioClip clip, float impactSpeed)
    {
        if (_audioSource == null || clip == null) return;

        float volume = Mathf.Clamp01(impactSpeed / 30f);
        _audioSource.pitch = Random.Range(0.95f, 1.05f);
        _audioSource.PlayOneShot(clip, Mathf.Max(0.35f, volume));
    }

    private void SpawnImpactVFX(Vector3 point, Vector3 normal)
    {
        if (impactSparks == null) return;

        impactSparks.transform.position = point;
        impactSparks.transform.rotation = Quaternion.LookRotation(normal);
        impactSparks.Play();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(0f, 1f, 0f, 0.4f);
        Gizmos.DrawCube(sweetSpotCenter, sweetSpotSize);
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(sweetSpotCenter, sweetSpotSize);
    }
}
