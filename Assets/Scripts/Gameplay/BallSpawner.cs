using UnityEngine;

/// <summary>
/// Spawns cricket balls from the bowler's hand socket with dynamic Line & Length targeting,
/// automatic Right-Handed (RHB) / Left-Handed (LHB) batsman adaptation, natural human micro-variations,
/// and aerodynamic swing/seam physics.
/// </summary>
public class BallSpawner : MonoBehaviour
{
    public enum DeliveryLength
    {
        Yorker = 0,         // 1.5 - 2.5m from batting stumps
        Full = 1,           // 2.8 - 4.8m
        Good = 2,           // 5.5 - 7.5m
        Short = 3,          // 9.0 - 12.5m

        // Compatibility aliases for existing presets
        FullPitch = Full,
        GoodLength = Good,
        BackOfLength = 4,   // 7.5 - 9.2m
        ShortBouncer = Short
    }

    public enum DeliveryLine
    {
        OutsideOff,
        Stumps,
        LegSide
    }

    public enum SwingType
    {
        None,
        Outswing,   // Moves away from batsman's off-side
        Inswing,    // Moves into batsman's body/pads
        ReverseSwing
    }

    [Header("Ball Prefab & Spawn Socket")]
    [Tooltip("Ball prefab with BallPhysics, Rigidbody, and SphereCollider.")]
    public GameObject ballPrefab;
    [Tooltip("Transform socket parented to the bowler's wrist/hand bone.")]
    public Transform bowlerHandSocket;

    [Header("Batsman Stance & Handedness")]
    [Tooltip("Reference to the VR player rig for automatic RHB/LHB line mirroring.")]
    public VRCricketPlayerRig playerRig;
    [Tooltip("Fallback handedness if no VRCricketPlayerRig is found in scene.")]
    public BatHandedness fallbackHandedness = BatHandedness.RightHanded;

    [Header("Dynamic Line & Length Targeting")]
    [Tooltip("Target pitch length zone relative to the batting stumps.")]
    public DeliveryLength deliveryLength = DeliveryLength.Good;
    [Tooltip("Target line zone automatically mirrored for RHB vs LHB.")]
    public DeliveryLine deliveryLine = DeliveryLine.OutsideOff;
    [Tooltip("If enabled, varies Line and Length organically around the pitch each delivery.")]
    public bool randomizeLineAndLength = true;
    [Tooltip("Additional manual lateral offset (meters) applied after handedness mirroring.")]
    [Range(-0.5f, 0.5f)]
    public float lineOffset = 0.0f;

    [Header("Pace & Swing Tactics")]
    [Tooltip("Target delivery speed in km/h (80-150 km/h).")]
    [Range(70f, 160f)]
    public float deliverySpeedKmh = 140f;
    public SwingType swingType = SwingType.Outswing;
    [Tooltip("Aerodynamic swing intensity multiplier.")]
    [Range(0f, 2f)]
    public float swingIntensity = 1.0f;

    [Header("Natural Human Micro-Variations")]
    [Tooltip("Random lateral spread (meters) around the chosen Line.")]
    public Vector3 lineRandomnessRange = new Vector3(0.11f, 0f, 0f);
    [Tooltip("Random longitudinal spread (meters) around the chosen Length.")]
    public Vector3 lengthRandomnessRange = new Vector3(0f, 0f, 0.85f);
    [Tooltip("Random release pace variation in km/h (+/- value, ~5 km/h ≈ 3 mph).")]
    [Range(0f, 12f)]
    public float paceVariationKmh = 4.8f;
    [Tooltip("Minor release-point human error at the bowler's hand (meters).")]
    public Vector3 releasePointVariation = new Vector3(0.05f, 0.05f, 0.04f);

    [Header("Pitch Target References")]
    [Tooltip("World position of the batsman's middle stump base.")]
    public Transform battingStumpBase;

    [Header("Debug & Gizmos")]
    public bool drawTrajectoryGizmos = true;

    private GameObject _heldBallInstance;
    private Vector3 _lastTargetBouncePos;

    public bool IsLeftHandedBatsman
    {
        get
        {
            if (playerRig == null) playerRig = FindAnyObjectByType<VRCricketPlayerRig>();
            if (playerRig != null)
            {
                return playerRig.stance == VRCricketPlayerRig.BatsmanStance.LeftHanded;
            }
            return fallbackHandedness == BatHandedness.LeftHanded;
        }
    }

    private void Start()
    {
        if (bowlerHandSocket == null) bowlerHandSocket = transform;
        if (playerRig == null) playerRig = FindAnyObjectByType<VRCricketPlayerRig>();
        PrepareBallInHand();
    }

    /// <summary>
    /// Attaches an un-simulated visual ball to the bowler's hand during the run-up.
    /// </summary>
    public void PrepareBallInHand()
    {
        if (ballPrefab == null || bowlerHandSocket == null) return;

        if (_heldBallInstance != null)
        {
            Destroy(_heldBallInstance);
        }

        _heldBallInstance = Instantiate(ballPrefab, bowlerHandSocket.position, bowlerHandSocket.rotation, bowlerHandSocket);
        _heldBallInstance.SetActive(true);

        TrailRenderer trail = _heldBallInstance.GetComponent<TrailRenderer>();
        if (trail != null) trail.enabled = false;

        Rigidbody rb = _heldBallInstance.GetComponent<Rigidbody>();
        if (rb != null) rb.isKinematic = true;

        Collider col = _heldBallInstance.GetComponent<Collider>();
        if (col != null) col.enabled = false;
    }

    /// <summary>
    /// Called by Mecanim or procedural BowlerController at the exact release frame.
    /// </summary>
    public void OnBowlerReleaseEvent()
    {
        ReleaseBall();
    }

    /// <summary>
    /// Detaches the ball from the bowler's hand, applies dynamic RHB/LHB Line & Length variation,
    /// and launches it using Unity Rigidbody physics and aerodynamic swing.
    /// </summary>
    public GameObject ReleaseBall()
    {
        Physics.SyncTransforms();

        Vector3 baseSpawnPos = bowlerHandSocket != null ? bowlerHandSocket.position : transform.position;
        Vector3 releaseJitter = new Vector3(
            Random.Range(-releasePointVariation.x, releasePointVariation.x),
            Random.Range(-releasePointVariation.y, releasePointVariation.y),
            Random.Range(-releasePointVariation.z, releasePointVariation.z)
        );
        Vector3 spawnPosition = baseSpawnPos + releaseJitter;
        Quaternion spawnRotation = bowlerHandSocket != null ? bowlerHandSocket.rotation : transform.rotation;

        if (_heldBallInstance != null)
        {
            Destroy(_heldBallInstance);
            _heldBallInstance = null;
        }

        GameObject ballObj;
        if (ballPrefab != null)
        {
            ballObj = Instantiate(ballPrefab, spawnPosition, spawnRotation);
        }
        else
        {
            ballObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ballObj.transform.localScale = Vector3.one * 0.072f;
            ballObj.transform.SetPositionAndRotation(spawnPosition, spawnRotation);
        }

        ballObj.SetActive(true);
        ballObj.tag = "Ball";
        int ballLayer = LayerMask.NameToLayer("CricketBall");
        if (ballLayer != -1) ballObj.layer = ballLayer;

        BallPhysics ballPhysics = ballObj.GetComponent<BallPhysics>();
        if (ballPhysics == null) ballPhysics = ballObj.AddComponent<BallPhysics>();

        Rigidbody rb = ballObj.GetComponent<Rigidbody>();
        rb.isKinematic = false;
        rb.linearVelocity = Vector3.zero;
        ballObj.GetComponent<Collider>().enabled = true;

        // Compute varied delivery speed (km/h -> m/s)
        float actualSpeedKmh = Mathf.Clamp(
            deliverySpeedKmh + Random.Range(-paceVariationKmh, paceVariationKmh),
            70f, 162f);
        float speedMs = actualSpeedKmh / 3.6f;

        // Choose line/length (with optional per-ball tactical variation) and compute bounce target
        DeliveryLength activeLength = deliveryLength;
        DeliveryLine activeLine = deliveryLine;
        if (randomizeLineAndLength)
        {
            activeLength = PickVariedLength(deliveryLength);
            activeLine = PickVariedLine();
        }

        Vector3 targetBouncePos = CalculateBounceTargetPosition(spawnPosition, activeLength, activeLine, applyRandomness: true);
        _lastTargetBouncePos = targetBouncePos;

        Vector3 launchVelocity = CalculateLaunchVelocity(spawnPosition, targetBouncePos, speedMs);

        // Mirror lateral swing spin cleanly for RHB vs LHB
        bool isLeftHanded = IsLeftHandedBatsman;
        float handednessSign = isLeftHanded ? -1f : 1f;
        Vector3 spinAxis;
        float rpm = 1800f;

        switch (swingType)
        {
            case SwingType.Outswing:
                // Moves away from batsman's off-side (+X for RHB, -X for LHB)
                spinAxis = Vector3.down * handednessSign;
                break;
            case SwingType.Inswing:
                // Moves into batsman's body/stumps (-X for RHB, +X for LHB)
                spinAxis = Vector3.up * handednessSign;
                break;
            case SwingType.ReverseSwing:
                spinAxis = (Vector3.up * handednessSign * 0.85f + Vector3.right * 0.2f).normalized;
                break;
            case SwingType.None:
            default:
                spinAxis = Vector3.right;
                break;
        }

        ballPhysics.magnusCoefficient *= swingIntensity;
        ballPhysics.Launch(Vector3.zero, spinAxis, rpm);
        rb.AddForce(launchVelocity * rb.mass, ForceMode.Impulse);

        BallOutcomeTracker tracker = ballObj.GetComponent<BallOutcomeTracker>();
        if (tracker == null) tracker = ballObj.AddComponent<BallOutcomeTracker>();

        Vector3 center = CricketGameManager.Instance != null ? CricketGameManager.Instance.pitchCenter : new Vector3(0f, 0f, 10.06f);
        float boundaryR = CricketGameManager.Instance != null ? CricketGameManager.Instance.boundaryRadius : 58.0f;
        tracker.Initialize(center, boundaryR);

        if (CricketGameManager.Instance != null)
        {
            CricketGameManager.Instance.NotifyBallReleased(actualSpeedKmh);
        }

        if (TemporalOcclusionManager.Instance != null)
        {
            TemporalOcclusionManager.Instance.NotifyBallReleased(ballObj, activeLength, activeLine);
        }

        Debug.Log($"<color=yellow>[BallSpawner]</color> {(isLeftHanded ? "LHB" : "RHB")} | {activeLength} {activeLine} @ {actualSpeedKmh:F0} km/h");
        return ballObj;
    }

    private DeliveryLength PickVariedLength(DeliveryLength baseLength)
    {
        float roll = Random.value;
        if (roll < 0.55f) return baseLength;
        if (roll < 0.78f) return DeliveryLength.Good;
        if (roll < 0.90f) return DeliveryLength.Full;
        return roll < 0.96f ? DeliveryLength.Short : DeliveryLength.Yorker;
    }

    private DeliveryLine PickVariedLine()
    {
        float roll = Random.value;
        if (roll < 0.45f) return DeliveryLine.OutsideOff;
        if (roll < 0.82f) return DeliveryLine.Stumps;
        return DeliveryLine.LegSide;
    }

    /// <summary>
    /// Computes the pitch bounce target adapted to RHB (+X off-side) or LHB (-X off-side)
    /// with micro-randomness on both line and length.
    /// </summary>
    public Vector3 CalculateBounceTargetPosition()
    {
        Vector3 release = bowlerHandSocket != null ? bowlerHandSocket.position : transform.position;
        return CalculateBounceTargetPosition(release, deliveryLength, deliveryLine, applyRandomness: false);
    }

    public Vector3 CalculateBounceTargetPosition(
        Vector3 releaseOrigin,
        DeliveryLength targetLength,
        DeliveryLine targetLine,
        bool applyRandomness)
    {
        Vector3 batsmanBase = battingStumpBase != null ? battingStumpBase.position : new Vector3(0f, 0f, 0f);

        float distanceAheadOfStumps = targetLength switch
        {
            DeliveryLength.Yorker => Random.Range(1.6f, 2.5f),
            DeliveryLength.Full => Random.Range(3.0f, 4.7f),
            DeliveryLength.Good => Random.Range(5.6f, 7.4f),
            DeliveryLength.BackOfLength => Random.Range(7.5f, 9.2f),
            DeliveryLength.Short => Random.Range(9.4f, 12.2f),
            _ => 6.2f
        };

        // Mirror lateral Line across pitch center for RHB (+X off-side) vs LHB (-X off-side)
        float offSideSign = IsLeftHandedBatsman ? -1f : 1f;
        float baseLineX = targetLine switch
        {
            DeliveryLine.OutsideOff => 0.22f * offSideSign,
            DeliveryLine.Stumps => 0.00f,
            DeliveryLine.LegSide => -0.22f * offSideSign,
            _ => 0f
        };

        float finalLineX = baseLineX + (lineOffset * offSideSign);
        if (applyRandomness)
        {
            distanceAheadOfStumps += Random.Range(-lengthRandomnessRange.z, lengthRandomnessRange.z);
            finalLineX += Random.Range(-lineRandomnessRange.x, lineRandomnessRange.x);
        }

        // Clamp within legal, hittable corridor so random jitter doesn't force accidental wides
        finalLineX = Mathf.Clamp(finalLineX, -0.45f, 0.45f);

        Vector3 stumpTarget = batsmanBase + new Vector3(finalLineX, 0f, 0f);
        float totalDistZ = Mathf.Max(2.0f, Mathf.Abs(releaseOrigin.z - stumpTarget.z));
        float clampedAhead = Mathf.Clamp(distanceAheadOfStumps, 1.3f, totalDistZ - 1.5f);
        float fracFromRelease = (totalDistZ - clampedAhead) / totalDistZ;

        float bounceX = Mathf.Lerp(releaseOrigin.x, stumpTarget.x, fracFromRelease);
        float bounceZ = Mathf.Lerp(releaseOrigin.z, stumpTarget.z, fracFromRelease);

        return new Vector3(bounceX, 0f, bounceZ);
    }

    private Vector3 CalculateLaunchVelocity(Vector3 releasePos, Vector3 targetPos, float speed)
    {
        Vector3 displacement = targetPos - releasePos;
        Vector3 displacementXZ = new Vector3(displacement.x, 0f, displacement.z);
        float distXZ = Mathf.Max(0.5f, displacementXZ.magnitude);
        float distY = displacement.y;

        float timeOfFlight = distXZ / Mathf.Max(1f, speed);
        float g = Physics.gravity.y;
        float initialVy = (distY - 0.5f * g * timeOfFlight * timeOfFlight) / timeOfFlight;

        Vector3 velocityXZ = displacementXZ.normalized * speed;
        return new Vector3(velocityXZ.x, initialVy, velocityXZ.z);
    }

    private void OnDrawGizmosSelected()
    {
        if (!drawTrajectoryGizmos) return;

        Vector3 release = bowlerHandSocket != null ? bowlerHandSocket.position : transform.position;
        Vector3 target = Application.isPlaying && _lastTargetBouncePos != Vector3.zero
            ? _lastTargetBouncePos
            : CalculateBounceTargetPosition(release, deliveryLength, deliveryLine, applyRandomness: false);

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(release, 0.08f);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(target, 0.16f);

        Gizmos.color = Color.cyan;
        float speed = deliverySpeedKmh / 3.6f;
        Vector3 vel = CalculateLaunchVelocity(release, target, speed);
        Vector3 current = release;
        const float dt = 0.02f;
        for (int i = 0; i < 40; i++)
        {
            Vector3 next = current + vel * dt + 0.5f * Physics.gravity * dt * dt;
            vel += Physics.gravity * dt;
            Gizmos.DrawLine(current, next);
            current = next;
            if (current.y <= 0f) break;
        }
    }
}
