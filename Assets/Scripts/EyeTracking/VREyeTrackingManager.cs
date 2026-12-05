using System;
using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR;

/// <summary>
/// Core VR Eye Tracking provider implementing OpenXR Eye Gaze (XR_EXT_eye_gaze_interaction),
/// XR EyesData (Left, Right, Combined/Cyclopean gaze origin & direction vectors),
/// Pupil-based IPD estimation, Foveated Rendering hook, Gaze-based UI dwell selection,
/// and automatic Head-Gaze fallback for headsets without hardware eye tracking (e.g. Quest 3S / Desktop).
/// </summary>
public class VREyeTrackingManager : MonoBehaviour
{
    public enum TrackingSource
    {
        HeadGazeFallback,
        OpenXREyeGazePose,
        XREyesDataBinocular
    }

    public enum VisionCorrectionType
    {
        Uncorrected,
        Glasses,
        ContactLenses
    }

    [Serializable]
    public struct EyeGazeSample
    {
        public double timestamp;
        public int frameIndex;
        public TrackingSource source;

        public Vector3 leftOrigin;
        public Vector3 leftDirection;
        public bool leftValid;
        public float leftOpenness;

        public Vector3 rightOrigin;
        public Vector3 rightDirection;
        public bool rightValid;
        public float rightOpenness;

        public Vector3 combinedOrigin;
        public Vector3 combinedDirection;
        public bool combinedValid;

        public Vector3 headLocalDirection;
        public Vector3 fixationPointWorld;
        public float estimatedIpdMm;
        public bool isRepeatedSample;
    }

    public static VREyeTrackingManager Instance { get; private set; }

    [Header("Participant & Session Metadata (Schuetz & Fiehler, 2022)")]
    public string participantId = "P01";
    public int sessionNumber = 1;
    public VisionCorrectionType visionCorrection = VisionCorrectionType.Uncorrected;

    [Header("Eye Tracking Settings")]
    [Tooltip("Applies session calibration rotation offset from 5-point calibration.")]
    public bool applyCalibrationOffset = true;
    public Quaternion calibrationOffset = Quaternion.identity;

    [Header("Foveated Rendering (OpenXR / URP)")]
    public bool enableFoveatedRendering = false;
    [Range(0f, 1f)]
    public float foveatedRenderingLevel = 0.5f;

    [Header("Gaze-Based UI Pointing & Dwell Selection")]
    [Tooltip("Enables selecting World-Space UI buttons via eye gaze dwell (recommended minimum 3.5-7.1 deg target size).")]
    public bool enableGazeUISelection = false;
    public float gazeDwellSeconds = 0.9f;
    public float gazeMaxRayDistance = 160f;
    [Tooltip("Paper recommendation: reliable gaze UI targets should span at least 3.5 to 7.1 degrees of visual angle.")]
    public float recommendedMinUiTargetDegrees = 3.5f;

    [Header("Live Telemetry (Read-Only)")]
    public TrackingSource activeSource = TrackingSource.HeadGazeFallback;
    public float meanEstimatedIpdMm = 63.0f;
    public float ipdStandardDeviationMm = 0f;
    public float repeatedSampleRatio = 0f;
    public float lastUiTargetAngularSizeDeg = 0f;
    public bool lastUiTargetMeetsSizeGuideline = true;

    public EyeGazeSample CurrentSample { get; private set; }
    public event Action<EyeGazeSample> OnGazeSampleUpdated;

    private Camera _vrCamera;
    private XROrigin _xrOrigin;

    // OpenXR Eye Gaze InputAction (<EyeGaze>/pose)
    private InputAction _openXrEyePoseAction;
    private InputAction _openXrEyeTrackedAction;

    // XR InputDevice fallback for binocular EyesData (Left/Right eye positions & rotations)
    private readonly List<UnityEngine.XR.InputDevice> _eyeDevices = new List<UnityEngine.XR.InputDevice>();
    private readonly List<XRDisplaySubsystem> _displaySubsystems = new List<XRDisplaySubsystem>();

    // Repeated sample detection
    private Vector3 _previousRawCombinedDir = Vector3.zero;
    private int _recentSampleCount;
    private int _recentRepeatedCount;

    // Running IPD statistics (Welford's online algorithm)
    private int _ipdSampleCount;
    private double _ipdMean;
    private double _ipdM2;

    // Gaze UI dwell state
    private Button _currentGazeButton;
    private float _gazeDwellTimer;
    private GameObject _gazeReticleObj;
    private Renderer _gazeReticleRenderer;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        SetupOpenXREyeGazeActions();
    }

    private void Start()
    {
        ResolveVRCamera();
        ApplyFoveatedRenderingSettings();
    }

    private void OnDestroy()
    {
        if (_openXrEyePoseAction != null)
        {
            _openXrEyePoseAction.Disable();
            _openXrEyePoseAction.Dispose();
        }
        if (_openXrEyeTrackedAction != null)
        {
            _openXrEyeTrackedAction.Disable();
            _openXrEyeTrackedAction.Dispose();
        }
        if (_gazeReticleObj != null)
        {
            Destroy(_gazeReticleObj);
        }
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void SetupOpenXREyeGazeActions()
    {
        try
        {
            _openXrEyePoseAction = new InputAction("OpenXREyeGazePose", InputActionType.Value, "<EyeGaze>/pose");
            _openXrEyeTrackedAction = new InputAction("OpenXREyeGazeTracked", InputActionType.Value, "<EyeGaze>/pose/isTracked");
            _openXrEyePoseAction.Enable();
            _openXrEyeTrackedAction.Enable();
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[VREyeTracking] OpenXR EyeGaze InputAction init skipped: {ex.Message}");
        }
    }

    private void ResolveVRCamera()
    {
        if (_xrOrigin == null) _xrOrigin = FindAnyObjectByType<XROrigin>();
        if (_xrOrigin != null && _xrOrigin.Camera != null)
        {
            _vrCamera = _xrOrigin.Camera;
        }
        else if (_vrCamera == null)
        {
            _vrCamera = Camera.main;
        }
    }

    public Camera GetVRCamera()
    {
        if (_vrCamera == null) ResolveVRCamera();
        return _vrCamera;
    }

    private void Update()
    {
        if (_vrCamera == null)
        {
            ResolveVRCamera();
            if (_vrCamera == null) return;
        }

        EyeGazeSample sample = SampleEyeTracking();
        CurrentSample = sample;
        activeSource = sample.source;

        OnGazeSampleUpdated?.Invoke(sample);

        if (enableGazeUISelection)
        {
            UpdateGazeUISelection(sample);
        }
        else if (_gazeReticleObj != null && _gazeReticleObj.activeSelf)
        {
            _gazeReticleObj.SetActive(false);
        }
    }

    private EyeGazeSample SampleEyeTracking()
    {
        EyeGazeSample sample = new EyeGazeSample
        {
            timestamp = Time.realtimeSinceStartupAsDouble,
            frameIndex = Time.frameCount,
            source = TrackingSource.HeadGazeFallback,
            leftOpenness = 1f,
            rightOpenness = 1f,
            estimatedIpdMm = meanEstimatedIpdMm
        };

        Transform camT = _vrCamera.transform;
        Transform originT = (_xrOrigin != null && _xrOrigin.CameraFloorOffsetObject != null)
            ? _xrOrigin.CameraFloorOffsetObject.transform
            : camT.parent;

        bool gotHardwareEyeData = false;

        // 1. Try binocular XR EyesData (Vive Pro Eye / Quest Pro / OpenXR binocular)
        _eyeDevices.Clear();
        InputDevices.GetDevicesWithCharacteristics(InputDeviceCharacteristics.EyeTracking, _eyeDevices);
        if (_eyeDevices.Count == 0)
        {
            InputDevices.GetDevicesAtXRNode(XRNode.CenterEye, _eyeDevices);
        }

        for (int i = 0; i < _eyeDevices.Count; i++)
        {
            var dev = _eyeDevices[i];
            if (dev.isValid && dev.TryGetFeatureValue(UnityEngine.XR.CommonUsages.eyesData, out Eyes eyes))
            {
                bool hasLeftPos = eyes.TryGetLeftEyePosition(out Vector3 lPosLocal);
                bool hasLeftRot = eyes.TryGetLeftEyeRotation(out Quaternion lRotLocal);
                bool hasRightPos = eyes.TryGetRightEyePosition(out Vector3 rPosLocal);
                bool hasRightRot = eyes.TryGetRightEyeRotation(out Quaternion rRotLocal);

                if (hasLeftRot || hasRightRot)
                {
                    gotHardwareEyeData = true;
                    sample.source = TrackingSource.XREyesDataBinocular;

                    Vector3 lOriginW = originT != null ? originT.TransformPoint(lPosLocal) : lPosLocal;
                    Vector3 rOriginW = originT != null ? originT.TransformPoint(rPosLocal) : rPosLocal;
                    Vector3 lDirW = originT != null ? originT.TransformDirection(lRotLocal * Vector3.forward) : (lRotLocal * Vector3.forward);
                    Vector3 rDirW = originT != null ? originT.TransformDirection(rRotLocal * Vector3.forward) : (rRotLocal * Vector3.forward);

                    sample.leftOrigin = hasLeftPos ? lOriginW : camT.position - camT.right * 0.0315f;
                    sample.leftDirection = hasLeftRot ? lDirW.normalized : camT.forward;
                    sample.leftValid = hasLeftRot;

                    sample.rightOrigin = hasRightPos ? rOriginW : camT.position + camT.right * 0.0315f;
                    sample.rightDirection = hasRightRot ? rDirW.normalized : camT.forward;
                    sample.rightValid = hasRightRot;

                    if (eyes.TryGetLeftEyeOpenAmount(out float lOpen)) sample.leftOpenness = lOpen;
                    if (eyes.TryGetRightEyeOpenAmount(out float rOpen)) sample.rightOpenness = rOpen;

                    if (hasLeftPos && hasRightPos)
                    {
                        float ipdMm = Vector3.Distance(lPosLocal, rPosLocal) * 1000f;
                        if (ipdMm >= 48f && ipdMm <= 80f)
                        {
                            sample.estimatedIpdMm = ipdMm;
                            RecordIpdSample(ipdMm);
                        }
                    }

                    // Combined / Cyclopean gaze ray
                    sample.combinedOrigin = (sample.leftOrigin + sample.rightOrigin) * 0.5f;
                    Vector3 avgDir = ((sample.leftValid ? sample.leftDirection : Vector3.zero) +
                                      (sample.rightValid ? sample.rightDirection : Vector3.zero)).normalized;
                    sample.combinedDirection = avgDir.sqrMagnitude > 0.0001f ? avgDir : camT.forward;
                    sample.combinedValid = sample.leftValid || sample.rightValid;

                    if (eyes.TryGetFixationPoint(out Vector3 fixLocal) && fixLocal.sqrMagnitude > 0.0001f)
                    {
                        sample.fixationPointWorld = originT != null ? originT.TransformPoint(fixLocal) : fixLocal;
                    }
                    else
                    {
                        sample.fixationPointWorld = sample.combinedOrigin + sample.combinedDirection * 6.0f;
                    }
                    break;
                }
            }
        }

        // 2. Try OpenXR Eye Gaze Interaction Profile (<EyeGaze>/pose)
        if (!gotHardwareEyeData && _openXrEyePoseAction != null)
        {
            bool isTracked = false;
            try
            {
                if (_openXrEyeTrackedAction != null)
                {
                    isTracked = _openXrEyeTrackedAction.ReadValue<float>() > 0.5f;
                }
            }
            catch { isTracked = false; }

            if (isTracked)
            {
                try
                {
                    UnityEngine.InputSystem.XR.PoseState pose = _openXrEyePoseAction.ReadValue<UnityEngine.InputSystem.XR.PoseState>();
                    Vector3 originW = originT != null ? originT.TransformPoint(pose.position) : pose.position;
                    Vector3 dirW = (originT != null ? originT.TransformDirection(pose.rotation * Vector3.forward) : (pose.rotation * Vector3.forward)).normalized;

                    if (dirW.sqrMagnitude > 0.001f)
                    {
                        gotHardwareEyeData = true;
                        sample.source = TrackingSource.OpenXREyeGazePose;

                        float halfIpd = (_vrCamera.stereoSeparation > 0.04f ? _vrCamera.stereoSeparation : 0.063f) * 0.5f;
                        sample.combinedOrigin = originW;
                        sample.combinedDirection = dirW;
                        sample.combinedValid = true;

                        sample.leftOrigin = originW - camT.right * halfIpd;
                        sample.rightOrigin = originW + camT.right * halfIpd;
                        sample.leftDirection = dirW;
                        sample.rightDirection = dirW;
                        sample.leftValid = true;
                        sample.rightValid = true;
                        sample.fixationPointWorld = originW + dirW * 6.0f;

                        float stereoIpdMm = halfIpd * 2000f;
                        sample.estimatedIpdMm = stereoIpdMm;
                        RecordIpdSample(stereoIpdMm);
                    }
                }
                catch { /* Fallback below */ }
            }
        }

        // 3. Automatic Head-Gaze Fallback (Quest 3S / Desktop Simulator)
        if (!gotHardwareEyeData)
        {
            sample.source = TrackingSource.HeadGazeFallback;
            float halfIpd = (_vrCamera.stereoSeparation > 0.04f ? _vrCamera.stereoSeparation : 0.063f) * 0.5f;

            sample.combinedOrigin = camT.position;
            sample.combinedDirection = camT.forward;
            sample.combinedValid = true;

            sample.leftOrigin = camT.position - camT.right * halfIpd;
            sample.rightOrigin = camT.position + camT.right * halfIpd;
            sample.leftDirection = camT.forward;
            sample.rightDirection = camT.forward;
            sample.leftValid = true;
            sample.rightValid = true;
            sample.fixationPointWorld = camT.position + camT.forward * 6.0f;
            sample.estimatedIpdMm = halfIpd * 2000f;
            RecordIpdSample(sample.estimatedIpdMm);
        }

        // Check for repeated identical raw sample (Schuetz & Fiehler >90% repeated sample check)
        if (_previousRawCombinedDir.sqrMagnitude > 0.5f &&
            (sample.combinedDirection - _previousRawCombinedDir).sqrMagnitude < 1e-10f)
        {
            sample.isRepeatedSample = true;
            _recentRepeatedCount++;
        }
        _previousRawCombinedDir = sample.combinedDirection;
        _recentSampleCount++;
        if (_recentSampleCount >= 90)
        {
            repeatedSampleRatio = _recentRepeatedCount / (float)_recentSampleCount;
            _recentSampleCount = 0;
            _recentRepeatedCount = 0;
        }

        // Apply optional 5-point calibration offset in head-local coordinates
        Vector3 headLocalDir = camT.InverseTransformDirection(sample.combinedDirection).normalized;
        if (applyCalibrationOffset)
        {
            headLocalDir = (calibrationOffset * headLocalDir).normalized;
            sample.combinedDirection = camT.TransformDirection(headLocalDir).normalized;
        }
        sample.headLocalDirection = headLocalDir;

        return sample;
    }

    private void RecordIpdSample(float ipdMm)
    {
        _ipdSampleCount++;
        double delta = ipdMm - _ipdMean;
        _ipdMean += delta / _ipdSampleCount;
        double delta2 = ipdMm - _ipdMean;
        _ipdM2 += delta * delta2;

        meanEstimatedIpdMm = (float)_ipdMean;
        ipdStandardDeviationMm = _ipdSampleCount > 1 ? (float)Math.Sqrt(_ipdM2 / (_ipdSampleCount - 1)) : 0f;
    }

    public void CycleVisionCorrection()
    {
        int next = ((int)visionCorrection + 1) % Enum.GetValues(typeof(VisionCorrectionType)).Length;
        visionCorrection = (VisionCorrectionType)next;
    }

    public void ToggleFoveatedRendering()
    {
        enableFoveatedRendering = !enableFoveatedRendering;
        ApplyFoveatedRenderingSettings();
    }

    public void ApplyFoveatedRenderingSettings()
    {
        _displaySubsystems.Clear();
        SubsystemManager.GetSubsystems(_displaySubsystems);
        foreach (var display in _displaySubsystems)
        {
            if (display == null || !display.running) continue;
            try
            {
                display.foveatedRenderingLevel = enableFoveatedRendering ? Mathf.Clamp01(foveatedRenderingLevel) : 0f;
                display.foveatedRenderingFlags = enableFoveatedRendering
                    ? XRDisplaySubsystem.FoveatedRenderingFlags.GazeAllowed
                    : XRDisplaySubsystem.FoveatedRenderingFlags.None;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[VREyeTracking] Foveated rendering not supported on active display: {ex.Message}");
            }
        }
    }

    public void ToggleGazeUISelection()
    {
        enableGazeUISelection = !enableGazeUISelection;
        _currentGazeButton = null;
        _gazeDwellTimer = 0f;
    }

    private void UpdateGazeUISelection(EyeGazeSample sample)
    {
        EnsureGazeReticle();
        Ray ray = new Ray(sample.combinedOrigin, sample.combinedDirection);

        Button hitButton = null;
        Vector3 hitPoint = sample.combinedOrigin + sample.combinedDirection * 4f;
        bool hasHit = false;

        // Check physics colliders on UI layer first, then World-Space Canvas GraphicRaycasters
        if (Physics.Raycast(ray, out RaycastHit hit, gazeMaxRayDistance))
        {
            Button btn = hit.collider.GetComponentInParent<Button>();
            if (btn != null && btn.interactable && btn.gameObject.activeInHierarchy)
            {
                hitButton = btn;
                hitPoint = hit.point;
                hasHit = true;
            }
        }

        if (hitButton == null)
        {
            // Plane intersection against all active World-Space Canvases
            Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            float bestDist = gazeMaxRayDistance;

            for (int c = 0; c < canvases.Length; c++)
            {
                Canvas canvas = canvases[c];
                if (canvas == null || !canvas.isActiveAndEnabled || canvas.renderMode != RenderMode.WorldSpace) continue;

                Plane canvasPlane = new Plane(-canvas.transform.forward, canvas.transform.position);
                if (!canvasPlane.Raycast(ray, out float enter) || enter <= 0.1f || enter >= bestDist) continue;

                Vector3 worldPt = ray.GetPoint(enter);
                Button[] buttons = canvas.GetComponentsInChildren<Button>(false);
                for (int b = 0; b < buttons.Length; b++)
                {
                    Button btn = buttons[b];
                    if (btn == null || !btn.interactable) continue;
                    RectTransform rt = btn.GetComponent<RectTransform>();
                    if (rt == null) continue;

                    Vector3 localPt = rt.InverseTransformPoint(worldPt);
                    if (rt.rect.Contains(new Vector2(localPt.x, localPt.y)))
                    {
                        bestDist = enter;
                        hitButton = btn;
                        hitPoint = worldPt;
                        hasHit = true;

                        // Compute visual angular size of the UI button (paper guideline: >= 3.5 - 7.1 deg)
                        float worldWidth = rt.rect.width * rt.lossyScale.x;
                        float worldHeight = rt.rect.height * rt.lossyScale.y;
                        float minDim = Mathf.Min(worldWidth, worldHeight);
                        lastUiTargetAngularSizeDeg = 2f * Mathf.Atan(minDim / (2f * Mathf.Max(0.1f, enter))) * Mathf.Rad2Deg;
                        lastUiTargetMeetsSizeGuideline = lastUiTargetAngularSizeDeg >= recommendedMinUiTargetDegrees;
                    }
                }
            }
        }

        if (hasHit && hitButton != null)
        {
            _gazeReticleObj.SetActive(true);
            _gazeReticleObj.transform.position = hitPoint - sample.combinedDirection * 0.02f;
            float dist = Vector3.Distance(sample.combinedOrigin, hitPoint);
            float scale = Mathf.Clamp(dist * 0.012f, 0.012f, 0.25f);
            _gazeReticleObj.transform.localScale = Vector3.one * scale;

            if (_currentGazeButton == hitButton)
            {
                _gazeDwellTimer += Time.deltaTime;
                float t = Mathf.Clamp01(_gazeDwellTimer / Mathf.Max(0.2f, gazeDwellSeconds));
                if (_gazeReticleRenderer != null)
                {
                    _gazeReticleRenderer.material.color = Color.Lerp(Color.cyan, Color.green, t);
                }

                if (_gazeDwellTimer >= gazeDwellSeconds)
                {
                    _gazeDwellTimer = 0f;
                    hitButton.onClick.Invoke();
                }
            }
            else
            {
                _currentGazeButton = hitButton;
                _gazeDwellTimer = 0f;
            }
        }
        else
        {
            _currentGazeButton = null;
            _gazeDwellTimer = 0f;
            if (_gazeReticleObj != null) _gazeReticleObj.SetActive(false);
        }
    }

    private void EnsureGazeReticle()
    {
        if (_gazeReticleObj != null) return;
        _gazeReticleObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        _gazeReticleObj.name = "EyeGaze_UI_Reticle";
        Destroy(_gazeReticleObj.GetComponent<Collider>());
        _gazeReticleRenderer = _gazeReticleObj.GetComponent<Renderer>();
        Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
        if (unlit != null)
        {
            _gazeReticleRenderer.material = new Material(unlit);
        }
        _gazeReticleRenderer.material.color = Color.cyan;
        _gazeReticleRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        _gazeReticleRenderer.receiveShadows = false;
        _gazeReticleObj.SetActive(false);
    }
}
