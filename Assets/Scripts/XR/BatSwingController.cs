using System;
using UnityEngine;

/// <summary>
/// Manages the BatSwingInstance lifecycle state machine (Idle -> Backlift -> ActiveSwing -> FollowThrough -> Cooldown),
/// handedness configuration (manual or auto-detected from top-hand VR grip), and per-swing telemetry events.
/// </summary>
public class BatSwingController : MonoBehaviour
{
    [Header("Handedness Configuration")]
    public BatHandedness handedness = BatHandedness.RightHanded;
    [Tooltip("Automatically sets RHB/LHB based on which controller holds the top of the bat handle")]
    public bool autoDetectHandednessFromGrip = false;

    [Header("Swing Thresholds")]
    [Tooltip("Minimum bat-head speed (m/s) to activate an ActiveSwing instance")]
    public float minSwingSpeedThreshold = 2.0f;
    [Tooltip("Minimum bat angular speed (rad/s) to activate an ActiveSwing instance")]
    public float minAngularSpeedThreshold = 3.2f;
    [Tooltip("Speed below which ActiveSwing transitions into FollowThrough")]
    public float followThroughDropSpeed = 1.4f;
    [Tooltip("Cooldown duration after FollowThrough before disposing instance and returning to Idle")]
    public float cooldownDuration = 0.14f;

    public SwingLifecycleState CurrentState => _activeInstance != null ? _activeInstance.State : SwingLifecycleState.Idle;
    public BatSwingInstance ActiveInstance => _activeInstance;

    public event Action<BatSwingInstance> OnSwingActivated;
    public event Action<BatSwingInstance> OnShotClassified;
    public event Action<BatSwingInstance> OnSwingDisposed;

    private BatSwingInstance _activeInstance;
    private float _stateEnterTime;
    private TwoHandedVRBat _vrBat;
    private VRCricketPlayerRig _playerRig;

    private void Awake()
    {
        _vrBat = GetComponent<TwoHandedVRBat>();
        _playerRig = FindAnyObjectByType<VRCricketPlayerRig>();
        SyncHandednessFromRig();
    }

    public void SyncHandednessFromRig()
    {
        if (_playerRig == null) _playerRig = FindAnyObjectByType<VRCricketPlayerRig>();
        if (_playerRig != null)
        {
            handedness = _playerRig.stance == VRCricketPlayerRig.BatsmanStance.LeftHanded
                ? BatHandedness.LeftHanded
                : BatHandedness.RightHanded;
        }
    }

    public void SetHandedness(BatHandedness newHandedness, bool syncRig = true)
    {
        if (handedness == newHandedness) return;
        handedness = newHandedness;

        if (syncRig)
        {
            if (_playerRig == null) _playerRig = FindAnyObjectByType<VRCricketPlayerRig>();
            if (_playerRig != null)
            {
                _playerRig.SetStance(newHandedness == BatHandedness.LeftHanded
                    ? VRCricketPlayerRig.BatsmanStance.LeftHanded
                    : VRCricketPlayerRig.BatsmanStance.RightHanded);
            }
        }
    }

    public void NotifyTopHandGripDetected(bool isLeftController)
    {
        if (!autoDetectHandednessFromGrip) return;
        // Left controller on top of handle = Right-Handed batsman; Right controller on top = Left-Handed batsman
        SetHandedness(isLeftController ? BatHandedness.RightHanded : BatHandedness.LeftHanded, true);
    }

    /// <summary>
    /// Advances the swing instance state machine using current bat-head kinematics.
    /// Called every FixedUpdate from BatCollision.
    /// </summary>
    public void UpdateSwingKinematics(Vector3 batHeadVelocity, Vector3 batAngularVelocity, Vector3 batForwardAxis)
    {
        if (_vrBat != null && !_vrBat.IsHeld)
        {
            if (_activeInstance != null) DisposeActiveInstance();
            return;
        }

        float linearSpeed = batHeadVelocity.magnitude;
        float angularSpeed = batAngularVelocity.magnitude;
        bool aboveSwingThreshold = linearSpeed >= minSwingSpeedThreshold || angularSpeed >= minAngularSpeedThreshold;
        bool isBackliftMotion = batHeadVelocity.z < -0.65f || batHeadVelocity.y > 0.75f;

        if (_activeInstance == null)
        {
            if (aboveSwingThreshold && !isBackliftMotion)
            {
                ActivateNewInstance(SwingLifecycleState.ActiveSwing);
                _activeInstance.SampleKinematics(batHeadVelocity, batForwardAxis);
            }
            else if (isBackliftMotion)
            {
                ActivateNewInstance(SwingLifecycleState.Backlift);
            }
            return;
        }

        switch (_activeInstance.State)
        {
            case SwingLifecycleState.Backlift:
                if (aboveSwingThreshold && batHeadVelocity.z >= -0.2f)
                {
                    _activeInstance.TransitionTo(SwingLifecycleState.ActiveSwing);
                    _stateEnterTime = Time.time;
                    OnSwingActivated?.Invoke(_activeInstance);
                }
                else if (!isBackliftMotion && (Time.time - _stateEnterTime) > 1.2f)
                {
                    DisposeActiveInstance();
                }
                break;

            case SwingLifecycleState.ActiveSwing:
                _activeInstance.SampleKinematics(batHeadVelocity, batForwardAxis);
                if (linearSpeed < followThroughDropSpeed && angularSpeed < 2.0f && (Time.time - _stateEnterTime) > 0.08f)
                {
                    _activeInstance.TransitionTo(SwingLifecycleState.FollowThrough);
                    _stateEnterTime = Time.time;
                }
                else if ((Time.time - _stateEnterTime) > 1.0f)
                {
                    _activeInstance.TransitionTo(SwingLifecycleState.FollowThrough);
                    _stateEnterTime = Time.time;
                }
                break;

            case SwingLifecycleState.FollowThrough:
                if ((Time.time - _stateEnterTime) >= 0.12f)
                {
                    _activeInstance.TransitionTo(SwingLifecycleState.Cooldown);
                    _stateEnterTime = Time.time;
                }
                break;

            case SwingLifecycleState.Cooldown:
                if ((Time.time - _stateEnterTime) >= cooldownDuration)
                {
                    DisposeActiveInstance();
                }
                break;
        }
    }

    public bool CanHitBall(GameObject ballObj)
    {
        if (_activeInstance == null) return true;
        return _activeInstance.CanRegisterHit(ballObj);
    }

    public BatSwingInstance RegisterBallStruck(GameObject ballObj, Vector3 exitVelocity, Vector3 batHeadVelocity, float ballEtaAtCrease)
    {
        if (_activeInstance == null)
        {
            ActivateNewInstance(SwingLifecycleState.ActiveSwing);
        }

        _activeInstance.SampleKinematics(batHeadVelocity, transform.forward);
        _activeInstance.RegisterHit(ballObj, exitVelocity, ballEtaAtCrease);
        OnShotClassified?.Invoke(_activeInstance);
        return _activeInstance;
    }

    private void ActivateNewInstance(SwingLifecycleState initialState)
    {
        SyncHandednessFromRig();
        _activeInstance = new BatSwingInstance(handedness, Time.time);
        _activeInstance.TransitionTo(initialState);
        _stateEnterTime = Time.time;

        if (initialState == SwingLifecycleState.ActiveSwing)
        {
            OnSwingActivated?.Invoke(_activeInstance);
        }
    }

    private void DisposeActiveInstance()
    {
        if (_activeInstance == null) return;
        BatSwingInstance finished = _activeInstance;
        _activeInstance.Dispose();
        _activeInstance = null;
        OnSwingDisposed?.Invoke(finished);
    }
}
