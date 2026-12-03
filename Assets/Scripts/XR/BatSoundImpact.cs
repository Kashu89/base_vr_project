using UnityEngine;

/// <summary>
/// Triggers instantaneous, 3D-spatialized cricket bat impact audio based on
/// sweet-spot proximity (middled "THWACK" vs. edge "SNICK") and collision velocity.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(AudioSource))]
public class BatSoundImpact : MonoBehaviour
{
    [Header("Impact Audio Clips")]
    [Tooltip("Deep, solid willow 'THWACK' sound for middled sweet-spot shots.")]
    public AudioClip middledShotClip;

    [Tooltip("Thin, sharp, high-pitched 'SNICK/CLICK' sound for mis-timed or edge hits.")]
    public AudioClip edgeShotClip;

    [Header("Sweet-Spot Configuration")]
    [Tooltip("Transform marking the center of the bat blade's sweet spot.")]
    public Transform sweetSpotCenter;

    [Tooltip("Radius (meters) around sweetSpotCenter that counts as a middled shot.")]
    public float sweetSpotRadius = 0.11f;

    [Header("3D Spatial Audio Settings")]
    [SerializeField] private float minAudioDistance = 0.4f;
    [SerializeField] private float maxAudioDistance = 40f;

    [Header("Velocity Volume Scaling")]
    [Tooltip("Relative impact speed (m/s) at which volume reaches 1.0.")]
    [SerializeField] private float maxReferenceSpeed = 35f;
    [SerializeField] private float impactCooldown = 0.08f;

    private AudioSource _audioSource;
    private float _lastPlayTime = -10f;

    private void Awake()
    {
        _audioSource = GetComponent<AudioSource>();
        _audioSource.playOnAwake = false;
        _audioSource.spatialBlend = 1.0f; // Full 3D spatial audio from the bat blade
        _audioSource.rolloffMode = AudioRolloffMode.Logarithmic;
        _audioSource.minDistance = minAudioDistance;
        _audioSource.maxDistance = maxAudioDistance;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!collision.gameObject.CompareTag("CricketBall"))
        {
            return;
        }

        if ((Time.time - _lastPlayTime) < impactCooldown || collision.contactCount == 0)
        {
            return;
        }

        _lastPlayTime = Time.time;

        Vector3 contactPoint = collision.GetContact(0).point;
        Vector3 centerPos = sweetSpotCenter != null
            ? sweetSpotCenter.position
            : transform.TransformPoint(new Vector3(0f, 0.26f, 0f));

        float distanceToSweetSpot = Vector3.Distance(contactPoint, centerPos);
        bool isMiddled = distanceToSweetSpot <= sweetSpotRadius;

        AudioClip clipToPlay = isMiddled ? middledShotClip : edgeShotClip;
        if (clipToPlay == null)
        {
            return;
        }

        float impactSpeed = collision.relativeVelocity.magnitude;
        float volume = Mathf.Clamp(impactSpeed / Mathf.Max(0.1f, maxReferenceSpeed), 0.1f, 1.0f);

        _audioSource.pitch = isMiddled
            ? Random.Range(0.95f, 1.03f)
            : Random.Range(1.04f, 1.12f);

        _audioSource.PlayOneShot(clipToPlay, volume);
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 center = sweetSpotCenter != null
            ? sweetSpotCenter.position
            : transform.TransformPoint(new Vector3(0f, 0.26f, 0f));

        Gizmos.color = new Color(0.2f, 0.9f, 0.35f, 0.28f);
        Gizmos.DrawSphere(center, sweetSpotRadius);

        Gizmos.color = new Color(0.2f, 0.9f, 0.35f, 1.0f);
        Gizmos.DrawWireSphere(center, sweetSpotRadius);
    }
}
