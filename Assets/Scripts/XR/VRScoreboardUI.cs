using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

/// <summary>
/// Builds and updates the live 3D Stadium Jumbotron Scoreboard and
/// the interactive VR Crease Control Panel (clickable with VR controller rays).
/// </summary>
public class VRScoreboardUI : MonoBehaviour
{
    private Text _jumboScoreText;
    private Text _jumboDetailText;
    private Text _jumboOutcomeText;

    private Text _standStatusText;
    private Text _standPresetBtnText;
    private Text _speedMeterValueText;
    private Text _speedMeterTierText;
    private Image _speedMeterBarFill;
    private Image[] _speedButtonImages;
    private Font _uiFont;

    private void Start()
    {
        _uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (_uiFont == null)
        {
            _uiFont = Font.CreateDynamicFontFromOSFont("Arial", 24);
        }

        BuildJumbotronCanvas();
        BuildVRCreaseControlStand();
        BuildVRSpeedMeterStand();

        if (CricketGameManager.Instance != null)
        {
            CricketGameManager.Instance.OnScoreChanged += RefreshUI;
        }
        RefreshUI();
    }

    private void OnDestroy()
    {
        if (CricketGameManager.Instance != null)
        {
            CricketGameManager.Instance.OnScoreChanged -= RefreshUI;
        }
    }

    private void BuildJumbotronCanvas()
    {
        GameObject jumboObj = GameObject.Find("Main_Scoreboard_Jumbotron");
        if (jumboObj == null) return;

        GameObject canvasObj = new GameObject("Jumbotron_LiveScore_Canvas");
        canvasObj.transform.SetParent(jumboObj.transform, false);
        canvasObj.transform.localPosition = new Vector3(0f, 0f, -0.65f);
        canvasObj.transform.localRotation = Quaternion.identity;

        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;

        RectTransform rt = canvas.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(1000f, 475f);
        rt.localScale = new Vector3(0.02f, 0.02f, 0.02f); // 20m x 9.5m matching screen face

        // Dark stadium screen background
        GameObject bgObj = new GameObject("Background");
        bgObj.transform.SetParent(canvasObj.transform, false);
        Image bgImg = bgObj.AddComponent<Image>();
        bgImg.color = new Color(0.04f, 0.07f, 0.14f, 0.96f);
        RectTransform bgRt = bgObj.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;

        _jumboScoreText = CreateText(canvasObj.transform, "ScoreText", new Vector2(0f, 110f), new Vector2(920f, 160f), 96, FontStyle.Bold, Color.white);
        _jumboDetailText = CreateText(canvasObj.transform, "DetailText", new Vector2(0f, -15f), new Vector2(920f, 90f), 44, FontStyle.Normal, new Color(0.4f, 0.9f, 1f));
        _jumboOutcomeText = CreateText(canvasObj.transform, "OutcomeText", new Vector2(0f, -135f), new Vector2(920f, 110f), 56, FontStyle.Bold, new Color(1f, 0.85f, 0.2f));
    }

    private void BuildVRCreaseControlStand()
    {
        GameObject standObj = new GameObject("VR_Crease_Control_Stand");
        standObj.transform.position = new Vector3(-1.45f, 1.05f, 2.15f);
        standObj.transform.rotation = Quaternion.Euler(12f, -35f, 0f);

        // Stand Pole
        GameObject pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pole.name = "Stand_Pole";
        pole.transform.SetParent(standObj.transform, false);
        pole.transform.localPosition = new Vector3(0f, -0.55f, 0.05f);
        pole.transform.localScale = new Vector3(0.04f, 0.50f, 0.04f);
        Destroy(pole.GetComponent<Collider>());

        // World-Space Interactive Canvas for VR Ray Clicking
        GameObject canvasObj = new GameObject("VR_Control_Canvas");
        canvasObj.transform.SetParent(standObj.transform, false);

        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvasObj.AddComponent<TrackedDeviceGraphicRaycaster>();

        RectTransform rt = canvas.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(560f, 520f);
        rt.localScale = new Vector3(0.0014f, 0.0014f, 0.0014f);

        GameObject bgObj = new GameObject("PanelBG");
        bgObj.transform.SetParent(canvasObj.transform, false);
        Image bg = bgObj.AddComponent<Image>();
        bg.color = new Color(0.06f, 0.09f, 0.16f, 0.92f);
        RectTransform bgRt = bgObj.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;

        CreateText(canvasObj.transform, "Title", new Vector2(0f, 215f), new Vector2(520f, 55f), 28, FontStyle.Bold, new Color(0.35f, 0.9f, 1f), "VR CRICKET CONTROLS");
        _standStatusText = CreateText(canvasObj.transform, "Status", new Vector2(0f, 155f), new Vector2(520f, 70f), 22, FontStyle.Bold, Color.white);

        CreateVRButton(canvasObj.transform, "BowlBtn", new Vector2(0f, 75f), new Vector2(460f, 64f), new Color(0.12f, 0.58f, 0.25f), "BOWL NEXT BALL [SPACE]", () =>
        {
            if (CricketGameManager.Instance != null) CricketGameManager.Instance.BowlNextBall();
        });

        _standPresetBtnText = CreateVRButton(canvasObj.transform, "PresetBtn", new Vector2(0f, 0f), new Vector2(460f, 60f), new Color(0.16f, 0.36f, 0.65f), "DELIVERY: 140 km/h Outswing [T]", () =>
        {
            if (CricketGameManager.Instance != null) CricketGameManager.Instance.CycleDeliveryPreset();
        });

        CreateVRButton(canvasObj.transform, "EquipBatBtn", new Vector2(-118f, -78f), new Vector2(220f, 58f), new Color(0.65f, 0.42f, 0.12f), "HOLD BAT [G]", () =>
        {
            if (CricketGameManager.Instance != null) CricketGameManager.Instance.SummonOrEquipBat();
        });

        CreateVRButton(canvasObj.transform, "GuardBtn", new Vector2(118f, -78f), new Vector2(220f, 58f), new Color(0.30f, 0.36f, 0.52f), "TAKE GUARD [R]", () =>
        {
            if (CricketGameManager.Instance != null) CricketGameManager.Instance.RecenterBatsman();
        });

        CreateVRButton(canvasObj.transform, "StanceBtn", new Vector2(-118f, -152f), new Vector2(220f, 56f), new Color(0.28f, 0.28f, 0.36f), "SWITCH RH/LH", () =>
        {
            var rig = FindAnyObjectByType<VRCricketPlayerRig>();
            if (rig != null) rig.ToggleStance();
        });

        CreateVRButton(canvasObj.transform, "ResetBtn", new Vector2(118f, -152f), new Vector2(220f, 56f), new Color(0.60f, 0.16f, 0.16f), "RESET MATCH", () =>
        {
            if (CricketGameManager.Instance != null) CricketGameManager.Instance.ResetMatch();
        });

        CreateText(canvasObj.transform, "SimHint", new Vector2(0f, -220f), new Vector2(520f, 45f), 17, FontStyle.Italic, new Color(0.8f, 0.85f, 0.9f), "VR: Grab Bat with Grip | PC Sim: Hold [G] to Equip, Move Mouse to Swing");

        AdjustVRMenuDisplay adjust = standObj.AddComponent<AdjustVRMenuDisplay>();
        adjust.uiCanvasTransform = canvasObj.transform;
        adjust.backwardOffset = 1.5f;
        adjust.standMeshRenderer = pole.GetComponent<Renderer>();
    }

    private void BuildVRSpeedMeterStand()
    {
        GameObject standObj = new GameObject("VR_Speed_Meter_Stand");
        standObj.transform.position = new Vector3(1.40f, 1.05f, 2.15f);
        standObj.transform.rotation = Quaternion.Euler(12f, 35f, 0f);

        GameObject pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pole.name = "SpeedStand_Pole";
        pole.transform.SetParent(standObj.transform, false);
        pole.transform.localPosition = new Vector3(0f, -0.55f, 0.05f);
        pole.transform.localScale = new Vector3(0.04f, 0.50f, 0.04f);
        Destroy(pole.GetComponent<Collider>());

        GameObject canvasObj = new GameObject("VR_SpeedMeter_Canvas");
        canvasObj.transform.SetParent(standObj.transform, false);

        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvasObj.AddComponent<TrackedDeviceGraphicRaycaster>();

        RectTransform rt = canvas.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(560f, 480f);
        rt.localScale = new Vector3(0.0014f, 0.0014f, 0.0014f);

        GameObject bgObj = new GameObject("PanelBG");
        bgObj.transform.SetParent(canvasObj.transform, false);
        Image bg = bgObj.AddComponent<Image>();
        bg.color = new Color(0.05f, 0.08f, 0.15f, 0.94f);
        RectTransform bgRt = bgObj.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;

        CreateText(canvasObj.transform, "Header", new Vector2(0f, 198f), new Vector2(520f, 48f), 26, FontStyle.Bold, new Color(1f, 0.82f, 0.2f), "BOWLING SPEED METER");
        _speedMeterValueText = CreateText(canvasObj.transform, "SpeedReadout", new Vector2(0f, 134f), new Vector2(520f, 70f), 54, FontStyle.Bold, Color.white, "140 KM/H");
        _speedMeterTierText = CreateText(canvasObj.transform, "SpeedTier", new Vector2(0f, 84f), new Vector2(520f, 34f), 20, FontStyle.Bold, new Color(0.4f, 0.92f, 1f), "FAST BOWLING");

        // Speedometer gauge bar
        GameObject barBgObj = new GameObject("SpeedBarBG");
        barBgObj.transform.SetParent(canvasObj.transform, false);
        Image barBg = barBgObj.AddComponent<Image>();
        barBg.color = new Color(0.14f, 0.18f, 0.26f, 1f);
        RectTransform barBgRt = barBgObj.GetComponent<RectTransform>();
        barBgRt.anchoredPosition = new Vector2(0f, 50f);
        barBgRt.sizeDelta = new Vector2(460f, 18f);

        GameObject barFillObj = new GameObject("SpeedBarFill");
        barFillObj.transform.SetParent(barBgObj.transform, false);
        _speedMeterBarFill = barFillObj.AddComponent<Image>();
        _speedMeterBarFill.color = new Color(0.95f, 0.55f, 0.12f, 1f);
        RectTransform fillRt = barFillObj.GetComponent<RectTransform>();
        fillRt.anchorMin = new Vector2(0f, 0f);
        fillRt.anchorMax = new Vector2(0.85f, 1f);
        fillRt.offsetMin = Vector2.zero;
        fillRt.offsetMax = Vector2.zero;

        // 8 Speed Selector Buttons (80, 90, 100, 110 / 120, 130, 140, 150)
        int[] speeds = CricketGameManager.SpeedOptionsKmh;
        _speedButtonImages = new Image[speeds.Length];

        for (int i = 0; i < speeds.Length; i++)
        {
            int speedValue = speeds[i];
            int row = i / 4;
            int col = i % 4;
            float x = -174f + col * 116f;
            float y = -28f - row * 94f;

            Text btnLabel = CreateVRButton(canvasObj.transform, $"SpeedBtn_{speedValue}", new Vector2(x, y), new Vector2(104f, 76f),
                new Color(0.16f, 0.22f, 0.34f), $"{speedValue}\nkm/h", () =>
                {
                    if (CricketGameManager.Instance != null)
                    {
                        CricketGameManager.Instance.SetDeliverySpeed(speedValue);
                    }
                });

            btnLabel.fontSize = 20;
            _speedButtonImages[i] = btnLabel.transform.parent.GetComponent<Image>();
        }

        CreateText(canvasObj.transform, "Hint", new Vector2(0f, -198f), new Vector2(520f, 40f), 17, FontStyle.Italic, new Color(0.8f, 0.85f, 0.9f), "VR: Point & Click Speed | PC Keys: [ or ] to Change Speed");

        AdjustVRMenuDisplay adjust = standObj.AddComponent<AdjustVRMenuDisplay>();
        adjust.uiCanvasTransform = canvasObj.transform;
        adjust.backwardOffset = 1.5f;
        adjust.standMeshRenderer = pole.GetComponent<Renderer>();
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

        return CreateText(btnObj.transform, "Label", Vector2.zero, size - new Vector2(12f, 8f), 20, FontStyle.Bold, Color.white, label);
    }

    public void RefreshUI()
    {
        var gm = CricketGameManager.Instance;
        if (gm == null) return;

        if (_jumboScoreText != null)
            _jumboScoreText.text = $"SCORE: {gm.runs} / {gm.wickets}";

        if (_jumboDetailText != null)
            _jumboDetailText.text = $"OVERS: {gm.OversFormatted}   |   4s: {gm.fours}   6s: {gm.sixes}   |   PACE: {gm.lastBallSpeedKmh:F0} KM/H";

        if (_jumboOutcomeText != null)
            _jumboOutcomeText.text = gm.lastOutcomeBanner;

        if (_standStatusText != null)
            _standStatusText.text = $"{gm.runs}/{gm.wickets} ({gm.OversFormatted} ov)  •  {gm.lastOutcomeBanner}";

        if (_standPresetBtnText != null)
            _standPresetBtnText.text = $"DELIVERY: {gm.GetPresetLabel(gm.currentPreset)} [T]";

        RefreshSpeedMeterUI(gm);
    }

    private void RefreshSpeedMeterUI(CricketGameManager gm)
    {
        int selectedSpeed = Mathf.RoundToInt(gm.selectedDeliverySpeedKmh);
        float norm = Mathf.InverseLerp(70f, 155f, selectedSpeed);

        Color tierColor;
        string tierLabel;
        if (selectedSpeed <= 90)
        {
            tierColor = new Color(0.25f, 0.82f, 0.95f);
            tierLabel = "SPIN / SLOW PACE";
        }
        else if (selectedSpeed <= 120)
        {
            tierColor = new Color(0.30f, 0.88f, 0.42f);
            tierLabel = "MEDIUM PACE";
        }
        else if (selectedSpeed <= 140)
        {
            tierColor = new Color(0.98f, 0.65f, 0.14f);
            tierLabel = "FAST BOWLING";
        }
        else
        {
            tierColor = new Color(0.96f, 0.24f, 0.22f);
            tierLabel = "EXPRESS PACE!";
        }

        if (_speedMeterValueText != null)
            _speedMeterValueText.text = $"{selectedSpeed} KM/H";

        if (_speedMeterTierText != null)
        {
            _speedMeterTierText.text = tierLabel;
            _speedMeterTierText.color = tierColor;
        }

        if (_speedMeterBarFill != null)
        {
            _speedMeterBarFill.color = tierColor;
            RectTransform fillRt = _speedMeterBarFill.rectTransform;
            fillRt.anchorMax = new Vector2(Mathf.Clamp(norm, 0.12f, 1f), 1f);
        }

        if (_speedButtonImages != null)
        {
            int[] speeds = CricketGameManager.SpeedOptionsKmh;
            for (int i = 0; i < speeds.Length && i < _speedButtonImages.Length; i++)
            {
                if (_speedButtonImages[i] == null) continue;
                bool isSelected = speeds[i] == selectedSpeed;
                _speedButtonImages[i].color = isSelected
                    ? new Color(0.14f, 0.68f, 0.28f)
                    : new Color(0.16f, 0.22f, 0.34f);
            }
        }
    }
}
