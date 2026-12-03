using System;
using UnityEngine;

/// <summary>
/// Handedness mode for the VR batsman.
/// </summary>
public enum BatHandedness
{
    RightHanded,
    LeftHanded
}

/// <summary>
/// Lifecycle states for a single VR cricket bat swing.
/// </summary>
public enum SwingLifecycleState
{
    Idle,
    Backlift,
    ActiveSwing,
    FollowThrough,
    Cooldown
}

/// <summary>
/// Classified cricket shot type relative to batsman handedness and swing plane.
/// </summary>
public enum CricketShotType
{
    None,
    Block,
    StraightDrive,
    CoverDrive,
    OnDrive,
    SquareCut,
    PullShot,
    SweepShot,
    LoftedDrive
}

/// <summary>
/// Represents a single, disposable VR bat swing lifecycle instance with per-swing
/// kinematics, timing offset, handedness-aware shot classification, and single-hit lock.
/// </summary>
public sealed class BatSwingInstance : IDisposable
{
    public string InstanceId { get; }
    public BatHandedness Handedness { get; }
    public string HandednessTag => Handedness == BatHandedness.RightHanded ? "RHB" : "LHB";
    public SwingLifecycleState State { get; private set; }

    public float StartTime { get; }
    public float PeakBatHeadSpeedMs { get; private set; }
    public float SwingPlaneAngleDeg { get; private set; }
    public Vector3 DominantSwingDirection { get; private set; }
    public CricketShotType ClassifiedShot { get; private set; } = CricketShotType.None;
    public float TimingOffsetSeconds { get; private set; }

    private GameObject _hitBallObject;
    private bool _disposed;

    public BatSwingInstance(BatHandedness handedness, float startTime)
    {
        InstanceId = Guid.NewGuid().ToString("N").Substring(0, 8);
        Handedness = handedness;
        StartTime = startTime;
        State = SwingLifecycleState.Backlift;
    }

    public void TransitionTo(SwingLifecycleState nextState)
    {
        if (_disposed) return;
        State = nextState;
    }

    /// <summary>
    /// Updates peak bat-head kinematics and swing plane during ActiveSwing.
    /// </summary>
    public void SampleKinematics(Vector3 batHeadVelocity, Vector3 batForwardAxis)
    {
        if (_disposed) return;

        float speed = batHeadVelocity.magnitude;
        if (speed > PeakBatHeadSpeedMs)
        {
            PeakBatHeadSpeedMs = speed;
            if (speed > 0.25f)
            {
                DominantSwingDirection = batHeadVelocity.normalized;
                SwingPlaneAngleDeg = Vector3.SignedAngle(Vector3.forward, new Vector3(batHeadVelocity.x, 0f, batHeadVelocity.z).normalized, Vector3.up);
            }
        }
    }

    /// <summary>
    /// Checks whether this swing instance may register a collision on the given ball
    /// (prevents multi-hit double triggers on a single ball).
    /// </summary>
    public bool CanRegisterHit(GameObject ballObj)
    {
        if (_disposed || ballObj == null) return false;
        return _hitBallObject != ballObj;
    }

    /// <summary>
    /// Locks this swing instance to the struck ball, computes timing offset relative to
    /// the batting crease, and classifies the shot cleanly for RHB or LHB.
    /// </summary>
    public void RegisterHit(GameObject ballObj, Vector3 impactVelocity, float ballArrivalEtaAtCrease)
    {
        if (_disposed || ballObj == null) return;

        _hitBallObject = ballObj;
        TimingOffsetSeconds = Time.time - ballArrivalEtaAtCrease;
        ClassifiedShot = ClassifyShot(impactVelocity, Handedness);
    }

    /// <summary>
    /// Classifies shot type in world space (+Z = toward bowler), inverting off/leg-side
    /// geometry cleanly between Right-Handed (+X = off-side) and Left-Handed (-X = off-side).
    /// </summary>
    public static CricketShotType ClassifyShot(Vector3 exitVelocity, BatHandedness handedness)
    {
        float speed = exitVelocity.magnitude;
        if (speed < 6.0f) return CricketShotType.Block;

        Vector3 horiz = new Vector3(exitVelocity.x, 0f, exitVelocity.z);
        if (horiz.sqrMagnitude < 0.01f) return CricketShotType.Block;
        horiz.Normalize();

        // Normalize lateral coordinate so +1 = Off-Side, -1 = Leg-Side regardless of RHB/LHB
        float offSideSign = handedness == BatHandedness.RightHanded ? 1f : -1f;
        float offSideComp = horiz.x * offSideSign;
        float forwardComp = horiz.z; // +1 = down the ground toward bowler
        float loftAngle = Mathf.Asin(Mathf.Clamp(exitVelocity.normalized.y, -1f, 1f)) * Mathf.Rad2Deg;

        if (loftAngle > 24f && forwardComp > 0.35f && speed > 18f)
        {
            return CricketShotType.LoftedDrive;
        }

        if (forwardComp >= 0.65f)
        {
            if (offSideComp > 0.25f) return CricketShotType.CoverDrive;
            if (offSideComp < -0.25f) return CricketShotType.OnDrive;
            return CricketShotType.StraightDrive;
        }

        if (offSideComp > 0.45f)
        {
            return CricketShotType.SquareCut;
        }

        if (offSideComp < -0.45f)
        {
            return loftAngle < 8f && exitVelocity.y < 1.5f
                ? CricketShotType.SweepShot
                : CricketShotType.PullShot;
        }

        return CricketShotType.StraightDrive;
    }

    public void Dispose()
    {
        _disposed = true;
        _hitBallObject = null;
        State = SwingLifecycleState.Cooldown;
    }
}
