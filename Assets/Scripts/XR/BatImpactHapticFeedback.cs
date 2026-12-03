using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Simulates realistic, body-level cricket bat-ball impact sensations by synchronizing
/// 3D spatialized audio, frequency-modulated OpenXR controller haptics, and
/// wearable haptic vest/arm SDK hooks based on sweet-spot proximity and impact velocity.
/// </summary>
[DisallowMultipleComponent]
public class BatImpactHapticFeedback : MonoBehaviour
{
    [Header("Sweet Spot Geometry")]
    [Tooltip("Transform marking the center of the bat's sweet spot.")]
    [SerializeField] private Transform sweetSpotCenter;
    [Tooltip("Radius (meters) around sweetSpotCenter that counts as a middled shot.")]
    [SerializeField] private float sweetSpotRadius = 0.11f;

    [Header("Impact Velocity Scaling")]
    [Tooltip("Relative collision speed (m/s) considered a maximum-power impact.")]
    [SerializeField] private float maxReferenceImpactSpeed = 38f;
    [Tooltip("Minimum relative speed (m/s) required to trigger impact feedback.")]
    [SerializeField] private float minImpactSpeed = 1.5f;
    [Tooltip("Minimum cooldown (seconds) between feedback triggers to prevent double-firing.")]
    [SerializeField] private float triggerCooldown = 0.12f;

    [Header("Middled Shot Haptic Profile (Low-Frequency Rumble)")]
    [Range(0f, 1f)] [SerializeField] private float middledBaseAmplitude = 0.45f;
    [Range(0f, 1f)] [SerializeField] private float middledMaxAmplitude = 1.0f;
    [SerializeField] private float middledDuration = 0.11f;
    [Tooltip("Low-frequency rumble in Hz for OpenXR haptic channels.")]
    [SerializeField] private float middledFrequencyHz = 75f;

    [Header("Edge / Mis-Hit Haptic Profile (High-Frequency Sting)")]
    [Range(0f, 1f)] [SerializeField] private float edgeBaseAmplitude = 0.35f;
    [Range(0f, 1f)] [SerializeField] private float edgeMaxAmplitude = 0.85f;
    [Tooltip("Short, sharp duration for stinging edge feedback.")]
    [SerializeField] private float edgeDuration = 0.055f;
    [Tooltip("High-frequency sting in Hz for OpenXR haptic channels.")]
    [SerializeField] private float edgeFrequencyHz = 260f;

    [Header("Audio-Haptic Synchronization")]
    [Tooltip("Spatialized 3D AudioSource moved to exact contact point on impact.")]
    [SerializeField] private AudioSource impactAudioSource;
    [Tooltip("Deep, solid willow 'THWACK' clip for middled sweet-spot shots.")]
    [SerializeField] private AudioClip thwackClip;
    [Tooltip("Sharp, thin, high-pitched 'SNICK/CLICK' clip for edge/handle hits.")]
    [SerializeField] private AudioClip snickClip;

    private IXRSelectInteractable _interactable;
    private float _lastTriggerTime = -10f;

    private void Awake()
    {
        _interactable = GetComponentInParent<IXRSelectInteractable>();

        if (impactAudioSource == null)
        {
            GameObject audioEmitter = new GameObject("BatImpact_AudioEmitter");
            audioEmitter.transform.SetParent(transform, false);
            impactAudioSource = audioEmitter.AddComponent<AudioSource>();
            impactAudioSource.playOnAwake = false;
            impactAudioSource.spatialBlend = 1.0f; // Full 3D spatialization
            impactAudioSource.rolloffMode = AudioRolloffMode.Logarithmic;
            impactAudioSource.minDistance = 0.4f;
            impactAudioSource.maxDistance = 35f;
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!collision.gameObject.CompareTag("Ball") && collision.gameObject.GetComponent<BallPhysics>() == null)
        {
            return;
        }

        float relativeSpeed = collision.relativeVelocity.magnitude;
        if (relativeSpeed < minImpactSpeed || (Time.time - _lastTriggerTime) < triggerCooldown)
        {
            return;
        }

        _lastTriggerTime = Time.time;

        Vector3 contactPoint = collision.contactCount > 0
            ? collision.GetContact(0).point
            : collision.transform.position;

        ProcessImpactFeedback(contactPoint, relativeSpeed);
    }

    /// <summary>
    /// Evaluates sweet-spot distance and dispatches synchronized audio, controller haptics,
    /// and body-level wearable feedback. Can also be invoked by swept collision detectors.
    /// </summary>
    public void ProcessImpactFeedback(Vector3 contactPoint, float relativeSpeed)
    {
        float normalizedForce = Mathf.Clamp01(relativeSpeed / Mathf.Max(0.1f, maxReferenceImpactSpeed));
        Vector3 centerPos = sweetSpotCenter != null ? sweetSpotCenter.position : transform.TransformPoint(new Vector3(0f, 0.26f, 0f));
        float distanceToSweetSpot = Vector3.Distance(contactPoint, centerPos);
        bool isMiddledShot = distanceToSweetSpot <= sweetSpotRadius;

        if (isMiddledShot)
        {
            float amplitude = Mathf.Lerp(middledBaseAmplitude, middledMaxAmplitude, normalizedForce);
            float duration = middledDuration * Mathf.Lerp(0.85f, 1.25f, normalizedForce);

            // Synchronize audio and haptics in the same frame at the exact contact point
            PlaySynchronizedImpactAudio(thwackClip, contactPoint, normalizedForce, isMiddled: true);
            SendHapticsToActiveGrabbers(amplitude, duration, middledFrequencyHz);
            TriggerDeepChestTorsoThump(normalizedForce);
        }
        else
        {
            float amplitude = Mathf.Lerp(edgeBaseAmplitude, edgeMaxAmplitude, normalizedForce);
            float duration = edgeDuration * Mathf.Lerp(0.75f, 1.05f, normalizedForce);

            PlaySynchronizedImpactAudio(snickClip, contactPoint, normalizedForce, isMiddled: false);
            SendHapticsToActiveGrabbers(amplitude, duration, edgeFrequencyHz);
            TriggerArmShoulderSting(normalizedForce);
        }
    }

    private void PlaySynchronizedImpactAudio(AudioClip clip, Vector3 worldContactPoint, float normalizedForce, bool isMiddled)
    {
        if (impactAudioSource == null || clip == null) return;

        impactAudioSource.transform.position = worldContactPoint;
        impactAudioSource.pitch = isMiddled
            ? Random.Range(0.94f, 1.03f)
            : Random.Range(1.04f, 1.14f);

        float volume = Mathf.Lerp(0.35f, 1.0f, normalizedForce);
        impactAudioSource.PlayOneShot(clip, volume);
    }

    private void SendHapticsToActiveGrabbers(float amplitude, float duration, float frequencyHz)
    {
        if (_interactable == null)
        {
            _interactable = GetComponentInParent<IXRSelectInteractable>();
            if (_interactable == null) return;
        }

        var interactors = _interactable.interactorsSelecting;
        for (int i = 0; i < interactors.Count; i++)
        {
            IXRSelectInteractor interactor = interactors[i];
            if (interactor is Component interactorComp)
            {
                // Prefer HapticImpulsePlayer on the controller rig (supports OpenXR frequency parameter)
                HapticImpulsePlayer hapticPlayer = interactorComp.GetComponentInParent<HapticImpulsePlayer>();
                if (hapticPlayer != null)
                {
                    hapticPlayer.SendHapticImpulse(amplitude, duration, frequencyHz);
                    continue;
                }
            }

            if (interactor is XRBaseInputInteractor inputInteractor)
            {
                inputInteractor.SendHapticImpulse(amplitude, duration);
            }
        }
    }

    /// <summary>
    /// Placeholder hook for Haptic Vest SDK (e.g., bHaptics TactSuit).
    /// Simulates deep shockwaves traveling up the bat into the batsman's chest/torso.
    /// </summary>
    protected virtual void TriggerDeepChestTorsoThump(float intensity)
    {
        // Example bHaptics integration:
        // BhapticsLibrary.Play("cricket_middled_chest_thump", 0, intensity, 1.0f, 0f, 0f);
    }

    /// <summary>
    /// Placeholder hook for Haptic Arm/Vest SDK (e.g., bHaptics Tactosy / TactSuit).
    /// Simulates sharp stinging vibration up the forearms and shoulders on an edge/handle hit.
    /// </summary>
    protected virtual void TriggerArmShoulderSting(float intensity)
    {
        // Example bHaptics integration:
        // BhapticsLibrary.Play("cricket_edge_arm_sting", 0, intensity, 1.2f, 0f, 0f);
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 center = sweetSpotCenter != null
            ? sweetSpotCenter.position
            : transform.TransformPoint(new Vector3(0f, 0.26f, 0f));

        Gizmos.color = new Color(0.15f, 0.95f, 0.35f, 0.30f);
        Gizmos.DrawSphere(center, sweetSpotRadius);

        Gizmos.color = new Color(0.15f, 0.95f, 0.35f, 1.0f);
        Gizmos.DrawWireSphere(center, sweetSpotRadius);
    }
}
