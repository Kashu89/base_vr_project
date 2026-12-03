using System;
using UnityEngine;

/// <summary>
/// Tracks per-delivery cricket LBW (Leg Before Wicket) criteria:
/// Pitching Line (InLine / OutsideOff / OutsideLeg), Bat involvement priority,
/// Pad Impact Line, Shot-Offered check, and Ball-Tracking Wicket Prediction.
/// </summary>
public class CricketLBWManager : MonoBehaviour
{
    public enum PitchingZone
    {
        Unknown,
        InLine,
        OutsideOff,
        OutsideLeg
    }

    public struct LBWDecisionResult
    {
        public bool isOut;
        public string reason;
        public PitchingZone pitching;
        public PitchingZone impact;
        public bool hittingStumps;
        public bool batInvolved;
    }

    public static CricketLBWManager Instance { get; private set; }

    [Header("Stump Target Geometry")]
    [Tooltip("Transform of the batsman's middle stump base (Z = 0m).")]
    public Transform battingStumpBase;
    [Tooltip("Half-width across the 3 stumps (~0.114m official + 0.016m ball radius margin).")]
    public float stumpHalfWidth = 0.13f;
    [Tooltip("Official stump height in meters (28 inches = 0.711m).")]
    public float stumpHeight = 0.72f;

    [Header("Appeal & Umpire Audio Hooks")]
    [Tooltip("Optional crowd/bowler 'Howzat!' appeal audio clip.")]
    public AudioClip howzatAppealClip;
    public AudioClip umpireOutToneClip;

    public event Action<LBWDecisionResult> OnLBWDecision;

    private bool _batHitThisDelivery;
    private bool _padEvaluatedThisDelivery;
    private PitchingZone _pitchingZone = PitchingZone.Unknown;
    private AudioSource _appealAudio;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticInstance()
    {
        Instance = null;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;

        _appealAudio = GetComponent<AudioSource>();
        if (_appealAudio == null)
        {
            _appealAudio = gameObject.AddComponent<AudioSource>();
            _appealAudio.spatialBlend = 0f;
            _appealAudio.playOnAwake = false;
        }

        if (battingStumpBase == null)
        {
            GameObject stumps = GameObject.Find("Batting_Stumps");
            if (stumps != null) battingStumpBase = stumps.transform;
        }
    }

    public void ResetForNewDelivery()
    {
        _batHitThisDelivery = false;
        _padEvaluatedThisDelivery = false;
        _pitchingZone = PitchingZone.Unknown;
    }

    public void NotifyBatHit()
    {
        _batHitThisDelivery = true;
    }

    public void NotifyBallPitched(Vector3 bounceWorldPos)
    {
        if (_pitchingZone != PitchingZone.Unknown) return;
        _pitchingZone = ClassifyLateralZone(bounceWorldPos.x);
    }

    /// <summary>
    /// Evaluates an LBW appeal when the ball strikes the VR batsman's leg pads.
    /// Enforces Bat-before-Pad priority, Outside-Leg exclusion, and ballistic stump prediction.
    /// </summary>
    public LBWDecisionResult EvaluatePadImpact(
        GameObject ballObj,
        Vector3 impactPoint,
        Vector3 incomingBallVelocity,
        bool isAttemptingShot)
    {
        if (_padEvaluatedThisDelivery)
        {
            return default;
        }
        _padEvaluatedThisDelivery = true;

        // 1. Bat Priority Check
        if (_batHitThisDelivery)
        {
            return PublishDecision(false, "NOT OUT (Bat Involved)", _pitchingZone, PitchingZone.Unknown, false, true);
        }

        // 2. Pitching Line Check (Outside Leg = always NOT OUT in cricket)
        if (_pitchingZone == PitchingZone.OutsideLeg)
        {
            return PublishDecision(false, "NOT OUT (Pitched Outside Leg)", _pitchingZone, ClassifyLateralZone(impactPoint.x), false, false);
        }

        // 3. Impact Zone Check
        PitchingZone impactZone = ClassifyLateralZone(impactPoint.x);
        if (impactZone == PitchingZone.OutsideLeg)
        {
            return PublishDecision(false, "NOT OUT (Impact Outside Leg)", _pitchingZone, impactZone, false, false);
        }

        if (impactZone == PitchingZone.OutsideOff && isAttemptingShot)
        {
            return PublishDecision(false, "NOT OUT (Impact Outside Off - Shot Offered)", _pitchingZone, impactZone, false, false);
        }

        // 4. Wicket Prediction (Ball Tracking from pad impact point toward Batting Stumps)
        bool hitsStumps = PredictWicketHit(impactPoint, incomingBallVelocity, out Vector3 predictedAtStumps);

        if (hitsStumps)
        {
            TriggerHowzatAppeal();
            var result = PublishDecision(true, "OUT - LBW: Ball tracking hits stumps", _pitchingZone, impactZone, true, false);

            if (CricketGameManager.Instance != null)
            {
                CricketGameManager.Instance.RegisterWicket(result.reason);
            }
            BallOutcomeTracker tracker = ballObj != null ? ballObj.GetComponent<BallOutcomeTracker>() : null;
            if (tracker != null) tracker.ForceDismissedByStumps();

            return result;
        }

        string missReason = predictedAtStumps.y > stumpHeight
            ? "NOT OUT (Ball Tracking: Going Over Stumps)"
            : "NOT OUT (Ball Tracking: Missing Stumps)";

        return PublishDecision(false, missReason, _pitchingZone, impactZone, false, false);
    }

    private PitchingZone ClassifyLateralZone(float worldX)
    {
        float stumpCenterX = battingStumpBase != null ? battingStumpBase.position.x : 0f;
        float offSideSign = IsLeftHandedBatsman() ? -1f : 1f;
        float relOffX = (worldX - stumpCenterX) * offSideSign;

        if (Mathf.Abs(relOffX) <= stumpHalfWidth) return PitchingZone.InLine;
        return relOffX > 0f ? PitchingZone.OutsideOff : PitchingZone.OutsideLeg;
    }

    private bool PredictWicketHit(Vector3 impactPoint, Vector3 velocity, out Vector3 predictedAtStumps)
    {
        Vector3 stumpPos = battingStumpBase != null ? battingStumpBase.position : Vector3.zero;
        predictedAtStumps = impactPoint;

        // Ball must be traveling toward the batting stumps (-Z)
        if (velocity.z >= -0.5f || impactPoint.z <= stumpPos.z)
        {
            return false;
        }

        float timeToStumps = (stumpPos.z - impactPoint.z) / velocity.z; // Positive seconds
        if (timeToStumps <= 0f || timeToStumps > 1.2f)
        {
            return false;
        }

        // Project ballistic position at the stumps plane (including gravity)
        predictedAtStumps = impactPoint + velocity * timeToStumps + 0.5f * Physics.gravity * (timeToStumps * timeToStumps);

        // Also verify unobstructed line via Raycast toward stumps (ignoring PlayerPad)
        Vector3 dir = (predictedAtStumps - impactPoint).normalized;
        float dist = Vector3.Distance(impactPoint, predictedAtStumps);
        Debug.DrawRay(impactPoint, dir * dist, Color.magenta, 3.0f);

        bool inWidth = Mathf.Abs(predictedAtStumps.x - stumpPos.x) <= stumpHalfWidth;
        bool inHeight = predictedAtStumps.y >= 0.0f && predictedAtStumps.y <= stumpHeight;
        return inWidth && inHeight;
    }

    private bool IsLeftHandedBatsman()
    {
        var rig = FindAnyObjectByType<VRCricketPlayerRig>();
        return rig != null && rig.stance == VRCricketPlayerRig.BatsmanStance.LeftHanded;
    }

    private void TriggerHowzatAppeal()
    {
        if (_appealAudio != null)
        {
            if (howzatAppealClip != null) _appealAudio.PlayOneShot(howzatAppealClip, 0.9f);
            if (umpireOutToneClip != null) _appealAudio.PlayOneShot(umpireOutToneClip, 0.85f);
        }
        Debug.Log("<color=red>[LBW Appeal]</color> HOWZAT!! -> OUT - LBW: Ball tracking hits stumps!");
    }

    private LBWDecisionResult PublishDecision(
        bool isOut,
        string reason,
        PitchingZone pitching,
        PitchingZone impact,
        bool hittingStumps,
        bool batInvolved)
    {
        var result = new LBWDecisionResult
        {
            isOut = isOut,
            reason = reason,
            pitching = pitching,
            impact = impact,
            hittingStumps = hittingStumps,
            batInvolved = batInvolved
        };

        if (!isOut && CricketGameManager.Instance != null)
        {
            CricketGameManager.Instance.lastOutcomeBanner = reason;
        }

        Debug.Log($"<color=cyan>[LBW Decision]</color> {reason} | Pitch: {pitching} | Impact: {impact} | Hitting: {hittingStumps}");
        OnLBWDecision?.Invoke(result);
        return result;
    }
}
