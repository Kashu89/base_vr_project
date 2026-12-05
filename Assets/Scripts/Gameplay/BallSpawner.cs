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
        None = 0,
        Outswing = 1,       // Fast: Drifts away from RHB
        Inswing = 2,        // Fast: Volleys inward toward RHB
        ReverseSwing = 3,   // Fast: Late, sharp aerodynamic swing
        Incutter = 4,       // Fast: Moves sharply inward only after hitting pitch
        Outcutter = 5,      // Fast: Deviates outward only after hitting pitch
        SeamStraight = 6,   // Fast: Hit-the-deck straight seam
        OffSpin = 7,        // Spin: Sharp turn from off-side into RHB
        LegSpin = 8,        // Spin: Turns away from RHB toward off-side
        Googly = 9,         // Spin: Looks like leg-spin, turns inward like off-break
        Flipper = 10,       // Spin: Backspin skids low and faster off pitch
        TopSpin = 11        // Spin: Dips in flight and bounces higher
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
    [Tooltip("Restricts all deliveries to the Wicket-to-Offside corridor (middle stump to outside-off) for both RHB and LHB.")]
    public bool restrictToWicketOffsideCorridor = true;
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

        // Compute varied delivery speed (km/h -> m/s) while enforcing Fast (>=100) vs Spin (<=100) constraints
        bool isSpinClass = IsSpinDelivery(swingType);
        float minAllowedKmh = isSpinClass ? 75f : 105f;
        float maxAllowedKmh = isSpinClass ? 98f : 158f;
        float actualSpeedKmh = Mathf.Clamp(
            deliverySpeedKmh + Random.Range(-paceVariationKmh, paceVariationKmh),
            minAllowedKmh, maxAllowedKmh);
        float speedMs = actualSpeedKmh / 3.6f;

        // Choose line/length (when AI explicitly sets target, randomizeLineAndLength can be false or subtle)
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

        // Configure aerodynamic flight swing AND post-bounce seam/spin deviation (mirrored for RHB vs LHB)
        bool isLeftHanded = IsLeftHandedBatsman;
        float handednessSign = isLeftHanded ? -1f : 1f; // +1 for RHB (+X = Off-Side, -X = Leg-Side), -1 for LHB
        ConfigureDeliveryPhysics(ballPhysics, swingType, handednessSign);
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

        Debug.Log($"<color=yellow>[BallSpawner]</color> {(isLeftHanded ? "LHB" : "RHB")} | {swingType} | {activeLength} {activeLine} @ {actualSpeedKmh:F1} km/h");
        return ballObj;
    }

    public static bool IsSpinDelivery(SwingType type)
    {
        return type == SwingType.OffSpin ||
               type == SwingType.LegSpin ||
               type == SwingType.Googly ||
               type == SwingType.Flipper ||
               type == SwingType.TopSpin;
    }

    /// <summary>
    /// Applies exact parameters chosen by BowlerAIAgent (parsed from JSON) onto this spawner.
    /// </summary>
    public void ApplyAIDeliveryParameters(
        SwingType type,
        float targetSpeedKmh,
        DeliveryLength length,
        DeliveryLine line,
        float customLineOffset = 0f)
    {
        swingType = type;
        bool isSpin = IsSpinDelivery(type);
        deliverySpeedKmh = isSpin
            ? Mathf.Clamp(targetSpeedKmh, 75f, 98f)
            : Mathf.Clamp(targetSpeedKmh, 130f, 155f);

        deliveryLength = length;
        deliveryLine = line;
        lineOffset = customLineOffset;
        randomizeLineAndLength = false; // Follow AI's chosen tactical line & length (with natural micro-jitter)
    }

    private void ConfigureDeliveryPhysics(BallPhysics bp, SwingType type, float handednessSign)
    {
        Vector3 spinAxis = Vector3.right;
        float rpm = 1800f;
        bp.enableSwingPhysics = true;
        bp.lateSwingOnly = false;
        bp.postBounceLateralVelocity = 0f;
        bp.postBounceVerticalMultiplier = 1.0f;
        bp.postBounceForwardMultiplier = 1.0f;

        // Note: For -Z ball travel, Cross(Vector3.down, -Z) = +X (Off-Side for RHB), Cross(Vector3.up, -Z) = -X (Leg/Inward for RHB)
        switch (type)
        {
            case SwingType.Outswing:
                spinAxis = Vector3.down * handednessSign;
                rpm = 1850f;
                break;

            case SwingType.Inswing:
                spinAxis = Vector3.up * handednessSign;
                rpm = 1850f;
                break;

            case SwingType.ReverseSwing:
                // Late sharp swing inward (or away) in the final 11m of flight
                spinAxis = Vector3.up * handednessSign;
                rpm = 2100f;
                bp.lateSwingOnly = true;
                break;

            case SwingType.Incutter:
                // Straight in air, nips sharply inward (-X for RHB) off the seam after pitching
                bp.enableSwingPhysics = false;
                bp.postBounceLateralVelocity = -1.65f * handednessSign * swingIntensity;
                break;

            case SwingType.Outcutter:
                // Straight in air, deviates outward (+X for RHB) off the seam after pitching
                bp.enableSwingPhysics = false;
                bp.postBounceLateralVelocity = 1.65f * handednessSign * swingIntensity;
                break;

            case SwingType.SeamStraight:
                // Hit-the-deck straight seam with crisp carry
                bp.enableSwingPhysics = false;
                bp.postBounceVerticalMultiplier = 1.08f;
                break;

            case SwingType.OffSpin:
                // Subtle drift away in air, sharp turn inward (-X for RHB) off the pitch
                spinAxis = Vector3.down * handednessSign;
                rpm = 2200f;
                bp.magnusCoefficient *= 0.45f;
                bp.postBounceLateralVelocity = -2.15f * handednessSign * swingIntensity;
                break;

            case SwingType.LegSpin:
                // Subtle drift in air, classic leg-break turning away (+X for RHB) toward off-side
                spinAxis = Vector3.up * handednessSign;
                rpm = 2400f;
                bp.magnusCoefficient *= 0.50f;
                bp.postBounceLateralVelocity = 2.40f * handednessSign * swingIntensity;
                break;

            case SwingType.Googly:
                // Disguised leg-spinner that turns sharply inward (-X for RHB) like an off-break
                spinAxis = Vector3.down * handednessSign;
                rpm = 2300f;
                bp.magnusCoefficient *= 0.40f;
                bp.postBounceLateralVelocity = -2.25f * handednessSign * swingIntensity;
                break;

            case SwingType.Flipper:
                // Heavy backspin that floats slightly and skids low & fast off the pitch
                spinAxis = Vector3.right;
                rpm = 2300f;
                bp.magnusCoefficient *= 0.35f;
                bp.postBounceVerticalMultiplier = 0.70f;
                bp.postBounceForwardMultiplier = 1.09f;
                break;

            case SwingType.TopSpin:
                // Heavy overspin (Vector3.left -> Cross(left, -Z) = -Y downward Magnus dip!) + high bounce
                spinAxis = Vector3.left;
                rpm = 2350f;
                bp.magnusCoefficient *= 0.85f;
                bp.postBounceVerticalMultiplier = 1.25f;
                break;

            case SwingType.None:
            default:
                bp.enableSwingPhysics = false;
                break;
        }

        bp.magnusCoefficient *= swingIntensity;
        bp.Launch(Vector3.zero, spinAxis, rpm);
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
        if (restrictToWicketOffsideCorridor)
        {
            return roll < 0.55f ? DeliveryLine.OutsideOff : DeliveryLine.Stumps;
        }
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
            DeliveryLine.OutsideOff => 0.24f * offSideSign,
            DeliveryLine.Stumps => 0.06f * offSideSign,
            DeliveryLine.LegSide => restrictToWicketOffsideCorridor ? 0.02f * offSideSign : -0.22f * offSideSign,
            _ => 0.06f * offSideSign
        };

        float finalLineX = baseLineX + (lineOffset * offSideSign);
        if (applyRandomness)
        {
            distanceAheadOfStumps += Random.Range(-lengthRandomnessRange.z, lengthRandomnessRange.z);
            finalLineX += Random.Range(-lineRandomnessRange.x, lineRandomnessRange.x);
        }

        if (restrictToWicketOffsideCorridor)
        {
            // Strictly keep ball in Wicket-to-Offside corridor: [0.00m .. +0.36m] for RHB, [-0.36m .. 0.00m] for LHB
            float offSideDist = Mathf.Clamp(finalLineX * offSideSign, 0.00f, 0.36f);
            finalLineX = offSideDist * offSideSign;
        }
        else
        {
            finalLineX = Mathf.Clamp(finalLineX, -0.45f, 0.45f);
        }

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
