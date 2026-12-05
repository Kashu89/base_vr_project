using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Builds and updates the VR World-Space Temporal Occlusion Training Panel:
/// allows toggling Perception-Only / Perception-Action modes, Occlusion Windows,
/// Length & Line predictions, Point-Light / Above-Real-Time / Pressure modes, and CSV export.
/// </summary>
public class TemporalOcclusionTrainingUI : MonoBehaviour
{
    private Font _uiFont;
    private Text _statsText;
    private Text _feedbackText;
    private Text _modeBtnText;
    private Text _windowBtnText;
    private Text _pointLightBtnText;
    private Text _speedScaleBtnText;
    private Text _pressureBtnText;
    private Text _protocolBtnText;
    private Text _bowlerStyleBtnText;

    private string _pendingLength = "";
    private string _pendingLine = "";
    private GameObject _standRoot;

    private void Update()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.oKey.wasPressedThisFrame && _standRoot != null)
        {
            _standRoot.SetActive(!_standRoot.activeSelf);
        }
#endif
    }

    private void Start()
    {
        _uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (_uiFont == null)
        {
            _uiFont = Font.CreateDynamicFontFromOSFont("Arial", 22);
        }

        BuildTrainingPanel();

        if (TemporalOcclusionManager.Instance != null)
        {
            TemporalOcclusionManager.Instance.OnTrainingStateChanged += RefreshUI;
        }
        RefreshUI();
    }

    private void OnDestroy()
    {
        if (TemporalOcclusionManager.Instance != null)
        {
            TemporalOcclusionManager.Instance.OnTrainingStateChanged -= RefreshUI;
        }
    }

    private void BuildTrainingPanel()
    {
        // Hidden by default so the left stands & outfield stay 100% unobstructed (press [O] to toggle Lab panel)
        GameObject standObj = new GameObject("VR_Temporal_Occlusion_Stand");
        standObj.transform.position = new Vector3(-3.8f, 1.05f, -2.4f);
        standObj.transform.rotation = Quaternion.Euler(10f, -115f, 0f);
        _standRoot = standObj;
        standObj.SetActive(false);

        GameObject canvasObj = new GameObject("VR_Occlusion_Canvas");
        canvasObj.transform.SetParent(standObj.transform, false);

        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvasObj.AddComponent<TrackedDeviceGraphicRaycaster>();

        RectTransform rt = canvas.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(600f, 580f);
        rt.localScale = new Vector3(0.00145f, 0.00145f, 0.00145f);

        GameObject bgObj = new GameObject("PanelBG");
        bgObj.transform.SetParent(canvasObj.transform, false);
        Image bg = bgObj.AddComponent<Image>();
        bg.color = new Color(0.06f, 0.07f, 0.14f, 0.94f);
        RectTransform bgRt = bgObj.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;

        CreateText(canvasObj.transform, "Title", new Vector2(0f, 250f), new Vector2(560f, 44f), 25, FontStyle.Bold, new Color(0.4f, 0.92f, 1f), "TEMPORAL OCCLUSION LAB");
        _statsText = CreateText(canvasObj.transform, "Stats", new Vector2(0f, 206f), new Vector2(560f, 34f), 19, FontStyle.Bold, Color.white);
        _feedbackText = CreateText(canvasObj.transform, "Feedback", new Vector2(0f, 166f), new Vector2(560f, 38f), 19, FontStyle.Bold, new Color(1f, 0.85f, 0.25f));

        // Mode & Window selectors
        _modeBtnText = CreateVRButton(canvasObj.transform, "ModeBtn", new Vector2(-135f, 110f), new Vector2(260f, 50f), new Color(0.14f, 0.45f, 0.65f), "MODE: OFF", () =>
        {
            if (TemporalOcclusionManager.Instance != null) TemporalOcclusionManager.Instance.CycleTrainingMode();
        });

        _windowBtnText = CreateVRButton(canvasObj.transform, "WindowBtn", new Vector2(135f, 110f), new Vector2(260f, 50f), new Color(0.26f, 0.34f, 0.54f), "WINDOW: AtRelease0ms", () =>
        {
            if (TemporalOcclusionManager.Instance != null) TemporalOcclusionManager.Instance.CycleOcclusionWindow();
        });

        // Perception-Only Length Prediction Row
        CreateText(canvasObj.transform, "LenLabel", new Vector2(0f, 56f), new Vector2(540f, 28f), 17, FontStyle.Bold, new Color(0.8f, 0.9f, 1f), "PREDICT LENGTH (Perception-Only):");
        CreateVRButton(canvasObj.transform, "LenFull", new Vector2(-175f, 16f), new Vector2(165f, 46f), new Color(0.18f, 0.32f, 0.24f), "FULL", () => SelectLength("Full"));
        CreateVRButton(canvasObj.transform, "LenGood", new Vector2(0f, 16f), new Vector2(165f, 46f), new Color(0.18f, 0.32f, 0.24f), "GOOD", () => SelectLength("Good"));
        CreateVRButton(canvasObj.transform, "LenShort", new Vector2(175f, 16f), new Vector2(165f, 46f), new Color(0.18f, 0.32f, 0.24f), "SHORT", () => SelectLength("Short"));

        // Perception-Only Line Prediction Row
        CreateText(canvasObj.transform, "LineLabel", new Vector2(0f, -34f), new Vector2(540f, 28f), 17, FontStyle.Bold, new Color(0.8f, 0.9f, 1f), "PREDICT LINE (Auto-submits with Length):");
        CreateVRButton(canvasObj.transform, "LineOff", new Vector2(-175f, -74f), new Vector2(165f, 46f), new Color(0.32f, 0.24f, 0.42f), "OUTSIDE OFF", () => SelectLine("OutsideOff"));
        CreateVRButton(canvasObj.transform, "LineStumps", new Vector2(0f, -74f), new Vector2(165f, 46f), new Color(0.32f, 0.24f, 0.42f), "STUMPS", () => SelectLine("Stumps"));
        CreateVRButton(canvasObj.transform, "LineLeg", new Vector2(175f, -74f), new Vector2(165f, 46f), new Color(0.32f, 0.24f, 0.42f), "LEG SIDE", () => SelectLine("LegSide"));

        // Transfer & Stress Manipulations Row
        _pointLightBtnText = CreateVRButton(canvasObj.transform, "PointLightBtn", new Vector2(-175f, -148f), new Vector2(165f, 48f), new Color(0.24f, 0.26f, 0.34f), "POINT-LIGHT: OFF", () =>
        {
            if (TemporalOcclusionManager.Instance != null) TemporalOcclusionManager.Instance.TogglePointLightDisplay();
        });

        _speedScaleBtnText = CreateVRButton(canvasObj.transform, "SpeedScaleBtn", new Vector2(0f, -148f), new Vector2(165f, 48f), new Color(0.24f, 0.26f, 0.34f), "SPEED: 1.00x", () =>
        {
            if (TemporalOcclusionManager.Instance != null) TemporalOcclusionManager.Instance.ToggleAboveRealTime();
        });

        _pressureBtnText = CreateVRButton(canvasObj.transform, "PressureBtn", new Vector2(175f, -148f), new Vector2(165f, 48f), new Color(0.45f, 0.18f, 0.22f), "PRESSURE: OFF", () =>
        {
            if (TemporalOcclusionManager.Instance != null) TemporalOcclusionManager.Instance.TogglePressureMode();
        });

        _protocolBtnText = CreateVRButton(canvasObj.transform, "ProtocolBtn", new Vector2(-175f, -218f), new Vector2(165f, 48f), new Color(0.55f, 0.35f, 0.12f), "START PROTOCOL", () =>
        {
            if (TemporalOcclusionManager.Instance != null) TemporalOcclusionManager.Instance.ToggleStudyProtocol();
        });

        _bowlerStyleBtnText = CreateVRButton(canvasObj.transform, "BowlerStyleBtn", new Vector2(0f, -218f), new Vector2(165f, 48f), new Color(0.22f, 0.38f, 0.58f), "BOWLER: R-FAST", () =>
        {
            var bowler = FindAnyObjectByType<BowlerController>();
            if (bowler != null)
            {
                bowler.CycleBowlerStyle();
                RefreshUI();
            }
        });

        CreateVRButton(canvasObj.transform, "ExportBtn", new Vector2(175f, -218f), new Vector2(165f, 48f), new Color(0.14f, 0.52f, 0.30f), "EXPORT CSV", () =>
        {
            if (TemporalOcclusionManager.Instance != null) TemporalOcclusionManager.Instance.ExportSessionCsv();
        });
    }

    private void SelectLength(string len)
    {
        _pendingLength = len;
        TrySubmitIfReady();
    }

    private void SelectLine(string line)
    {
        _pendingLine = line;
        TrySubmitIfReady();
    }

    private void TrySubmitIfReady()
    {
        if (!string.IsNullOrEmpty(_pendingLength) && !string.IsNullOrEmpty(_pendingLine))
        {
            if (TemporalOcclusionManager.Instance != null)
            {
                TemporalOcclusionManager.Instance.SubmitPrediction(_pendingLength, _pendingLine);
            }
            _pendingLength = "";
            _pendingLine = "";
        }
        else if (_feedbackText != null)
        {
            _feedbackText.text = $"SELECTED: {(_pendingLength != "" ? _pendingLength : "?")} / {(_pendingLine != "" ? _pendingLine : "?")}";
        }
    }

    public void RefreshUI()
    {
        var tom = TemporalOcclusionManager.Instance;
        if (tom == null) return;

        if (_statsText != null)
            _statsText.text = $"TRIALS: {tom.totalTrials}  |  ACC: {tom.AccuracyPercent:F0}%  |  RT: {tom.lastDecisionTimeMs:F0}ms";

        if (_feedbackText != null)
            _feedbackText.text = tom.lastFeedbackText;

        if (_modeBtnText != null)
            _modeBtnText.text = $"MODE: {tom.trainingMode}";

        if (_windowBtnText != null)
            _windowBtnText.text = $"WINDOW: {tom.occlusionWindow}";

        if (_pointLightBtnText != null)
            _pointLightBtnText.text = $"POINT-LIGHT: {(tom.pointLightDisplayMode ? "ON" : "OFF")}";

        if (_speedScaleBtnText != null)
            _speedScaleBtnText.text = $"SPEED: {tom.aboveRealTimeScale:F2}x";

        if (_pressureBtnText != null)
            _pressureBtnText.text = $"PRESSURE: {(tom.simulatedPressureMode ? "ON" : "OFF")}";

        if (_protocolBtnText != null)
            _protocolBtnText.text = tom.autoStudyProtocolActive ? $"PHASE: {tom.currentPhase}" : "START PROTOCOL";

        if (_bowlerStyleBtnText != null)
        {
            var bowler = FindAnyObjectByType<BowlerController>();
            string styleTag = (bowler != null && bowler.bowlerStyle == BowlerController.BowlerStyle.LeftArmSpin) ? "L-SPIN" : "R-FAST";
            _bowlerStyleBtnText.text = $"BOWLER: {styleTag}";
        }
    }

    private Text CreateText(Transform parent, string name, Vector2 pos, Vector2 size, int fontSize, FontStyle style, Color color, string initialText = "")
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        Text txt = obj.AddComponent<Text>();
        txt.font = _uiFont;
        txt.fontSize = fontSize;
        txt.fontStyle = style;
        txt.color = color;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.horizontalOverflow = HorizontalWrapMode.Wrap;
        txt.verticalOverflow = VerticalWrapMode.Overflow;
        txt.text = initialText;

        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return txt;
    }

    private Text CreateVRButton(Transform parent, string name, Vector2 pos, Vector2 size, Color btnColor, string label, UnityEngine.Events.UnityAction onClick)
    {
        GameObject btnObj = new GameObject(name);
        btnObj.transform.SetParent(parent, false);

        Image img = btnObj.AddComponent<Image>();
        img.color = btnColor;

        Button btn = btnObj.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(onClick);

        RectTransform rt = btnObj.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        return CreateText(btnObj.transform, "Label", Vector2.zero, size - new Vector2(10f, 6f), 17, FontStyle.Bold, Color.white, label);
    }
}
