using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Generates a clean, VR-ready modern international daytime cricket stadium:
/// - Lush mowed grass outfield with subtle radial mowing rings and crisp 30-yard circle
/// - Continuous white boundary rope and sleek digital LED perimeter boards (zero outer clutter)
/// - Three parallel clay pitches at the center (playable center + 2 flanking clay strips)
/// - Two-tier open-air bowl with patterned green, blue & white seating and mid-tier sponsor banners
/// - Multi-story dark-glass pavilion at the bowler's end with large matte-black sight screens
/// - Sleek curved white cantilevered roof supported by slender steel pillars & angled V-struts
/// - Four tall corner LED floodlight towers, clear blue afternoon sky with horizon haze, and natural sunlight
/// </summary>
public class StadiumBuilder : MonoBehaviour
{
    [Header("Stadium Dimensions")]
    public float boundaryRadius = 58.0f;
    public float stadiumOuterRadius = 94.0f;
    public float stadiumRoofHeight = 25.0f;
    public int radialSegments = 48;

    [Header("Daytime Sky Palette")]
    public Color skyZenithColor = new Color(0.32f, 0.62f, 0.90f);    // Clear Afternoon Sky Blue
    public Color skyMidColor = new Color(0.60f, 0.80f, 0.96f);       // Bright Azure Mid-Sky
    public Color skyHorizonColor = new Color(0.92f, 0.95f, 0.96f);   // Subtle Atmospheric Horizon Haze
    public Color skyGroundColor = new Color(0.78f, 0.84f, 0.82f);    // Soft Horizon Base

    [Header("Turf & Pitch Palette")]
    public Color grassLightGreen = new Color(0.16f, 0.50f, 0.13f);   // Sunlit Mowed Turf Green
    public Color grassDarkGreen = new Color(0.11f, 0.40f, 0.10f);    // Rich Deep Emerald Mowing Band
    public Color clayPitchColor = new Color(0.76f, 0.70f, 0.56f);    // Dry Rolled Cricket Clay

    [Header("Architecture Palette")]
    public Color roofWhiteColor = new Color(0.92f, 0.93f, 0.94f);    // Sleek White Cantilever Roof
    public Color roofTrimColor = new Color(0.32f, 0.35f, 0.38f);     // Dark Structural Roof Lip
    public Color steelPillarColor = new Color(0.74f, 0.77f, 0.80f);  // Slender Brushed Steel Pillars
    public Color concreteColor = new Color(0.86f, 0.87f, 0.85f);     // Clean Architectural Concrete
    public Color pavilionGlassColor = new Color(0.08f, 0.11f, 0.14f);// Dark Reflective Pavilion Glass
    public Color sightScreenBlack = new Color(0.11f, 0.11f, 0.12f);  // Matte-Black Sight Screen

    [Header("Lighting")]
    public Color sunLightColor = new Color(1.0f, 0.97f, 0.91f);      // Warm Natural Afternoon Sunlight
    public Color floodlightColor = new Color(0.98f, 0.99f, 1.0f);
    public bool isNightMode = false;

    public static StadiumBuilder Instance { get; private set; }
    public event Action<bool> OnNightModeChanged;

    private const float PitchCenterZ = 10.06f;

    // Runtime Day/Night toggle references
    private Material _skyMat;
    private Texture2D _daySkyTex;
    private Texture2D _nightSkyTex;
    private Light _primarySunLight;
    private Material _floodlightLedMat;
    private Material _perimeterLedMat;
    private readonly List<Light> _floodlightSpots = new List<Light>();
    private readonly List<GameObject> _floodlightBeams = new List<GameObject>();
    private readonly List<Material> _floodlightCellMats = new List<Material>();
    private Material _beamMat;
    private UnityEngine.Rendering.Volume _bloomVolume;
    private UnityEngine.Rendering.Universal.Bloom _bloom;

    private void Awake()
    {
        Instance = this;
    }

    private void Update()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.nKey.wasPressedThisFrame)
        {
            ToggleDayNightMode();
        }
#endif
    }

    public void ToggleDayNightMode()
    {
        SetNightMode(!isNightMode);
    }

    /// <summary>
    /// Dynamically switches between Daytime Afternoon Sunlight and Night Match under 4 LED Floodlight Towers
    /// (with Shadows = None on floodlights for locked 90 FPS VR performance and automatic White/Red match ball swap).
    /// </summary>
    public void SetNightMode(bool night)
    {
        isNightMode = night;

        // 1. Skybox Dome & Atmospheric Horizon Fog
        if (_skyMat != null)
        {
            Texture2D targetSky = night ? _nightSkyTex : _daySkyTex;
            if (targetSky != null)
            {
                if (_skyMat.HasProperty("_BaseMap")) _skyMat.SetTexture("_BaseMap", targetSky);
                _skyMat.mainTexture = targetSky;
            }
        }

        if (night)
        {
            // Broadcast-Quality International Night Cricket Floodlight Rig (Wankhede / IPL Style):
            // Blazingly bright neutral-white field & stands, while the sky above the roof stays deep night-blue!
            if (_primarySunLight != null)
            {
                _primarySunLight.transform.rotation = Quaternion.Euler(65f, -35f, 0f);
                _primarySunLight.color = new Color(0.961f, 0.976f, 1.0f); // #F5F9FF crisp neutral-white broadcast LEDs
                _primarySunLight.intensity = 1.8f;
                _primarySunLight.shadows = LightShadows.Soft;
                _primarySunLight.shadowStrength = 0.58f;
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.106f, 0.169f, 0.282f) * 1.1f;     // #1B2B48
            RenderSettings.ambientEquatorColor = new Color(0.231f, 0.306f, 0.420f) * 1.1f; // #3B4E6B
            RenderSettings.ambientGroundColor = new Color(0.165f, 0.231f, 0.180f) * 1.1f;  // #2A3B2E
            RenderSettings.fog = false;
        }
        else
        {
            // Bright Natural Afternoon Sunlight
            if (_primarySunLight != null)
            {
                _primarySunLight.transform.rotation = Quaternion.Euler(44f, -38f, 0f);
                _primarySunLight.color = sunLightColor;
                _primarySunLight.intensity = 1.65f;
                _primarySunLight.shadows = LightShadows.Soft;
                _primarySunLight.shadowStrength = 0.65f;
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.78f, 0.94f);
            RenderSettings.ambientEquatorColor = new Color(0.80f, 0.85f, 0.88f);
            RenderSettings.ambientGroundColor = new Color(0.24f, 0.38f, 0.20f);
            RenderSettings.fog = false;
        }

        // 2. 4 Stadium LED Floodlight Towers (Intense #FFFFFF x 6.0 emission + 4 Shadowless Wide Spot Lights)
        if (_floodlightLedMat != null && _floodlightLedMat.HasProperty("_EmissionColor"))
        {
            _floodlightLedMat.EnableKeyword("_EMISSION");
            Color emiss = night
                ? Color.white * 6.0f // Intense broadcast stadium floodlight glow
                : new Color(0.65f, 0.68f, 0.72f);
            _floodlightLedMat.SetColor("_EmissionColor", emiss);
        }

        foreach (Light spot in _floodlightSpots)
        {
            if (spot != null) spot.enabled = night;
        }

        // Glowing 6x4 LED lamp cells blaze at HDR 9.0 in Night Mode, volumetric beams stream down to the pitch
        foreach (Material cellMat in _floodlightCellMats)
        {
            if (cellMat == null) continue;
            Color c = night ? Color.white * 9.0f : new Color(0.55f, 0.57f, 0.60f);
            if (cellMat.HasProperty("_BaseColor")) cellMat.SetColor("_BaseColor", c);
            if (cellMat.HasProperty("_Color")) cellMat.SetColor("_Color", c);
            cellMat.color = c;
        }
        foreach (GameObject beam in _floodlightBeams)
        {
            if (beam != null) beam.SetActive(night);
        }
        UpdateBloomForMode(night);

        // 3. Boost Perimeter LED Advertising Board Glow in Night Mode
        if (_perimeterLedMat != null && _perimeterLedMat.HasProperty("_EmissionColor"))
        {
            _perimeterLedMat.EnableKeyword("_EMISSION");
            _perimeterLedMat.SetColor("_EmissionColor", night ? new Color(1.35f, 1.35f, 1.35f) : new Color(0.35f, 0.35f, 0.35f));
        }

        // 4. Switch Live Cricket Balls to White ODI/T20 Ball in Night Mode (Red Test Ball in Day Mode)
        BallPhysics[] liveBalls = FindObjectsByType<BallPhysics>(FindObjectsSortMode.None);
        foreach (var b in liveBalls)
        {
            if (b != null) b.ApplyLeatherVisuals();
        }

        OnNightModeChanged?.Invoke(isNightMode);
    }

    public GameObject BuildInternationalStadium(Transform parent = null)
    {
        // Remove existing stadium if re-generating
        GameObject old = GameObject.Find("--- INTERNATIONAL CRICKET STADIUM ---");
        if (old != null)
        {
            old.name = "--- OLD_STADIUM_DISPOSED ---";
            old.SetActive(false);
            if (Application.isPlaying) Destroy(old);
            else DestroyImmediate(old);
        }

        // Remove any legacy oversized rectangular outfield planes that bleed green grass outside the stadium bowl
        GameObject legacyOutfield = GameObject.Find("Stadium_Outfield");
        if (legacyOutfield != null)
        {
            legacyOutfield.SetActive(false);
            if (Application.isPlaying) Destroy(legacyOutfield);
            else DestroyImmediate(legacyOutfield);
        }

        GameObject stadiumRoot = new GameObject("--- INTERNATIONAL CRICKET STADIUM ---");
        if (parent != null) stadiumRoot.transform.SetParent(parent, false);

        // 1. Procedural PBR Textures & Materials
        Texture2D grassTex = GenerateMowedGrassTexture(256);
        Texture2D seatTex = GenerateSeatTierTexture(512, 256);
        Texture2D perimeterLedTex = GeneratePerimeterLedTexture(512, 64);
        Texture2D fasciaBannerTex = GenerateMidTierBannerTexture(1024, 128);
        Texture2D clayTex = GenerateClayPitchTexture(256);

        Material grassDarkMat = CreateTexturedLitMaterial("Grass_DarkGreen", grassDarkGreen, grassTex, new Vector2(18f, 3f), 0.12f);
        Material grassLightMat = CreateTexturedLitMaterial("Grass_LightGreen", grassLightGreen, grassTex, new Vector2(18f, 3f), 0.14f);
        Material clayMat = CreateTexturedLitMaterial("Clay_SidePitch", clayPitchColor, clayTex, new Vector2(1f, 4f), 0.10f);
        Material boundaryRopeMat = CreateLitMaterial("Boundary_Rope_White", new Color(0.97f, 0.97f, 0.97f), 0.25f);
        Material perimeterLedMat = CreateTexturedEmissiveMaterial("LED_Perimeter_Board", Color.white, perimeterLedTex, new Color(0.35f, 0.35f, 0.35f), 0.45f);
        _perimeterLedMat = perimeterLedMat;
        Material fasciaBannerMat = CreateTexturedLitMaterial("MidTier_Sponsor_Fascia", Color.white, fasciaBannerTex, Vector2.one, 0.25f);
        Material concreteMat = CreateLitMaterial("Stadium_Concrete", concreteColor, 0.18f);
        Material seatsMat = CreateTexturedLitMaterial("Stadium_Seats_GreenBlueWhite", Color.white, seatTex, new Vector2(2f, 1.5f), 0.22f);
        Material roofMat = CreateLitMaterial("Stadium_White_Roof", roofWhiteColor, 0.30f);
        Material roofTrimMat = CreateLitMaterial("Stadium_Roof_Trim", roofTrimColor, 0.40f);
        Material steelMat = CreateLitMaterial("Steel_Pillars", steelPillarColor, 0.55f, 0.65f);
        Material pavilionGlassMat = CreateLitMaterial("Pavilion_DarkGlass", pavilionGlassColor, 0.88f, 0.35f);
        Material sightScreenMat = CreateLitMaterial("MatteBlack_SightScreen", sightScreenBlack, 0.06f);
        Material floodlightMat = CreateEmissiveMaterial("Floodlight_LED_Bank", new Color(0.95f, 0.97f, 1.0f), new Color(0.75f, 0.78f, 0.82f));
        _floodlightLedMat = floodlightMat;
        Material screenBaseMat = CreateEmissiveMaterial("Jumbotron_Screen_Base", new Color(0.08f, 0.14f, 0.24f), new Color(0.25f, 0.45f, 0.70f));

        // 2. Clear Blue Afternoon Sky Dome with Horizon Haze
        BuildDaytimeSkyDome(stadiumRoot.transform);

        // 3. Mowed Outfield with Subtle Radial Mowing Patterns (Clean, No Outer Clutter)
        BuildMowedLawnOutfield(stadiumRoot.transform, grassDarkMat, grassLightMat, concreteMat);

        // 4. Three Parallel Clay Center Pitches (2 Flanking Clay Strips beside Playable Center Pitch)
        BuildFlankingCenterPitches(stadiumRoot.transform, clayMat);

        // 5. Crisp White 30-Yard Fielding Restriction Circle
        BuildFieldingCircle(stadiumRoot.transform);

        // 6. Clean Continuous White Boundary Rope & Sleek LED Perimeter Boards
        BuildCleanBoundary(stadiumRoot.transform, boundaryRopeMat, perimeterLedMat);

        // 7. Matte-Black Sight Screens (Bowler's End & Batsman's End)
        BuildSightScreens(stadiumRoot.transform, sightScreenMat, roofTrimMat);

        // 8. Two-Tier Open-Air Bowl, Mid-Tier Sponsor Fascia & Sleek White Cantilevered Roof
        BuildTwoTierBowlAndRoof(stadiumRoot.transform, concreteMat, seatsMat, fasciaBannerMat, roofMat, roofTrimMat, steelMat);

        // 9. Modern Multi-Story Dark-Glass Pavilion directly at the Bowler's End
        BuildBowlerEndPavilion(stadiumRoot.transform, concreteMat, pavilionGlassMat, roofTrimMat);

        // 10. Corner Stadium Screens + Main Scoreboard Jumbotron (VRScoreboardUI target)
        BuildJumbotrons(stadiumRoot.transform, screenBaseMat, roofTrimMat);

        // 11. Four Tall Corner LED Floodlight Towers
        BuildFourCornerFloodlights(stadiumRoot.transform, steelMat, roofTrimMat, floodlightMat);

        // 12. Natural Afternoon Sunlight & Atmospheric Horizon Lighting
        ConfigureAfternoonLighting(stadiumRoot.transform);

        return stadiumRoot;
    }

    private void BuildDaytimeSkyDome(Transform parent)
    {
        GameObject skyDome = new GameObject("Daytime_SkyDome");
        skyDome.transform.SetParent(parent, false);
        skyDome.transform.position = new Vector3(0f, 0f, PitchCenterZ);

        MeshFilter mf = skyDome.AddComponent<MeshFilter>();
        MeshRenderer mr = skyDome.AddComponent<MeshRenderer>();
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;

        _daySkyTex = BuildSkyGradientTexture(skyGroundColor, skyHorizonColor, skyMidColor, skyZenithColor);
        _nightSkyTex = BuildSkyGradientTexture(
            new Color(0.03f, 0.06f, 0.12f),
            new Color(0.055f, 0.122f, 0.239f), // #0E1F3D Night Horizon
            new Color(0.035f, 0.075f, 0.165f),
            new Color(0.020f, 0.043f, 0.102f)  // #050B1A Deep Night Zenith
        );

        Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
        if (unlitShader == null) unlitShader = Shader.Find("Unlit/Texture");

        _skyMat = new Material(unlitShader);
        _skyMat.mainTexture = isNightMode ? _nightSkyTex : _daySkyTex;
        _skyMat.name = "DayNightSky_Material";
        mr.sharedMaterial = _skyMat;

        mf.sharedMesh = GenerateInvertedDomeMesh(260f, 150f, 36, 18);
    }

    private static Texture2D BuildSkyGradientTexture(Color groundCol, Color horizonCol, Color midCol, Color zenithCol)
    {
        Texture2D gradientTex = new Texture2D(1, 256, TextureFormat.RGBA32, false);
        gradientTex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < 256; y++)
        {
            float t = y / 255.0f;
            Color c;
            if (t < 0.08f)
                c = Color.Lerp(groundCol, horizonCol, t / 0.08f);
            else if (t < 0.30f)
                c = Color.Lerp(horizonCol, midCol, (t - 0.08f) / 0.22f);
            else
                c = Color.Lerp(midCol, zenithCol, (t - 0.30f) / 0.70f);
            gradientTex.SetPixel(0, y, c);
        }
        gradientTex.Apply();
        return gradientTex;
    }

    private void BuildMowedLawnOutfield(Transform parent, Material darkGrass, Material lightGrass, Material apronMat)
    {
        GameObject fieldRoot = new GameObject("Outfield_LawnRings");
        fieldRoot.transform.SetParent(parent, false);

        int ringCount = 10;
        float outfieldOuterR = boundaryRadius + 1.5f;
        float ringStep = outfieldOuterR / ringCount;

        for (int r = 0; r < ringCount; r++)
        {
            float innerR = r * ringStep;
            float outerR = (r + 1) * ringStep;
            Material currentMat = (r % 2 == 0) ? darkGrass : lightGrass;

            GameObject ring = new GameObject($"GrassRing_{r}");
            ring.transform.SetParent(fieldRoot.transform, false);

            MeshFilter mf = ring.AddComponent<MeshFilter>();
            MeshRenderer mr = ring.AddComponent<MeshRenderer>();
            mr.sharedMaterial = currentMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;

            mf.sharedMesh = GenerateRingMesh(innerR, outerR, radialSegments, -0.055f);
        }

        // Clean circular grey concrete exterior plaza around the stadium base (clips green turf strictly inside boundary!)
        GameObject apron = new GameObject("Outer_Concrete_Plaza");
        apron.isStatic = true;
        apron.transform.SetParent(fieldRoot.transform, false);
        MeshFilter apronMf = apron.AddComponent<MeshFilter>();
        MeshRenderer apronMr = apron.AddComponent<MeshRenderer>();
        apronMr.sharedMaterial = apronMat;
        apronMr.shadowCastingMode = ShadowCastingMode.Off;
        apronMf.sharedMesh = GenerateRingMesh(outfieldOuterR, stadiumOuterRadius + 14f, radialSegments, -0.06f);
    }

    /// <summary>
    /// Adds two flanking parallel clay cricket pitches beside the playable center pitch
    /// to form the classic 3-strip international cricket square.
    /// </summary>
    private void BuildFlankingCenterPitches(Transform parent, Material clayMat)
    {
        GameObject stripsRoot = new GameObject("Center_Parallel_Pitches");
        stripsRoot.transform.SetParent(parent, false);

        float[] lateralOffsets = { -4.6f, 4.6f };
        for (int i = 0; i < lateralOffsets.Length; i++)
        {
            GameObject strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            strip.name = i == 0 ? "Flanking_ClayPitch_Left" : "Flanking_ClayPitch_Right";
            strip.transform.SetParent(stripsRoot.transform, false);
            strip.transform.position = new Vector3(lateralOffsets[i], -0.05f, PitchCenterZ);
            strip.transform.localScale = new Vector3(3.05f, 0.09f, 22.56f);
            Renderer r = strip.GetComponent<Renderer>();
            r.sharedMaterial = clayMat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            Destroy(strip.GetComponent<Collider>());
        }
    }

    private void BuildFieldingCircle(Transform parent)
    {
        GameObject circleRoot = new GameObject("30Yard_FieldingCircle");
        circleRoot.transform.SetParent(parent, false);

        Material whiteChalkMat = CreateLitMaterial("White_Chalk", new Color(0.97f, 0.97f, 0.97f), 0.10f);
        float circleRadius = 27.43f; // 30 yards

        GameObject lineObj = new GameObject("Circle_Line");
        lineObj.transform.SetParent(circleRoot.transform, false);

        MeshFilter mf = lineObj.AddComponent<MeshFilter>();
        MeshRenderer mr = lineObj.AddComponent<MeshRenderer>();
        mr.sharedMaterial = whiteChalkMat;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mf.sharedMesh = GenerateRingMesh(circleRadius - 0.11f, circleRadius + 0.11f, 64, -0.042f);
    }

    /// <summary>
    /// Clean continuous white boundary rope separating the green outfield from
    /// sleek digital LED perimeter boards, with zero floating distance signs or clutter.
    /// </summary>
    private void BuildCleanBoundary(Transform parent, Material ropeMat, Material perimeterLedMat)
    {
        GameObject boundaryRoot = new GameObject("Boundary_Perimeter");
        boundaryRoot.transform.SetParent(parent, false);

        int count = radialSegments;
        float angleStep = 360f / count;
        float boardRadius = boundaryRadius + 1.45f;
        float boardSegLen = (2f * Mathf.PI * boardRadius / count) * 1.02f;

        for (int i = 0; i < count; i++)
        {
            float angleRad = (i * angleStep) * Mathf.Deg2Rad;
            float nextAngleRad = ((i + 1) * angleStep) * Mathf.Deg2Rad;
            float midAngleRad = ((i + 0.5f) * angleStep) * Mathf.Deg2Rad;

            Vector3 posThis = new Vector3(Mathf.Sin(angleRad) * boundaryRadius, 0.055f, PitchCenterZ + Mathf.Cos(angleRad) * boundaryRadius);
            Vector3 posNext = new Vector3(Mathf.Sin(nextAngleRad) * boundaryRadius, 0.055f, PitchCenterZ + Mathf.Cos(nextAngleRad) * boundaryRadius);
            Vector3 midPoint = (posThis + posNext) * 0.5f;
            Vector3 ropeDir = posNext - posThis;

            // 1. Continuous Crisp White Boundary Rope
            GameObject ropeSeg = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ropeSeg.name = $"Boundary_Rope_{i}";
            ropeSeg.transform.SetParent(boundaryRoot.transform, false);
            ropeSeg.transform.position = midPoint;
            ropeSeg.transform.rotation = Quaternion.LookRotation(ropeDir) * Quaternion.Euler(90f, 0f, 0f);
            ropeSeg.transform.localScale = new Vector3(0.18f, ropeDir.magnitude * 0.505f, 0.18f);
            ropeSeg.GetComponent<Renderer>().sharedMaterial = ropeMat;
            ropeSeg.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            // 2. Clean Digital LED Perimeter Advertising Board (1.05m tall, flush behind rope)
            Vector3 boardPos = new Vector3(Mathf.Sin(midAngleRad) * boardRadius, 0.52f, PitchCenterZ + Mathf.Cos(midAngleRad) * boardRadius);
            Quaternion boardRot = Quaternion.LookRotation(new Vector3(0f, 0.52f, PitchCenterZ) - boardPos);

            GameObject ledBoard = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ledBoard.name = $"LED_PerimeterBoard_{i}";
            ledBoard.transform.SetParent(boundaryRoot.transform, false);
            ledBoard.transform.position = boardPos;
            ledBoard.transform.rotation = boardRot;
            ledBoard.transform.localScale = new Vector3(boardSegLen, 1.05f, 0.30f);
            ledBoard.GetComponent<Renderer>().sharedMaterial = perimeterLedMat;

            // Keep collider on perimeter board so balls stop cleanly at the boundary
            BoxCollider col = ledBoard.GetComponent<BoxCollider>();
            if (col != null) col.isTrigger = false;
        }
    }

    private void BuildSightScreens(Transform parent, Material matteBlackMat, Material frameMat)
    {
        GameObject screensRoot = new GameObject("Sight_Screens");
        screensRoot.transform.SetParent(parent, false);

        float screenDist = boundaryRadius + 3.2f;

        // 1. Large Matte-Black Sight Screen centered in front of the Bowler's End Pavilion
        CreateSingleSightScreen(screensRoot.transform, "SightScreen_BowlerEnd",
            new Vector3(0f, 4.1f, PitchCenterZ + screenDist), Quaternion.Euler(0f, 180f, 0f), matteBlackMat, frameMat);

        // 2. Matching Matte-Black Sight Screen behind the Batsman's End
        CreateSingleSightScreen(screensRoot.transform, "SightScreen_BatsmanEnd",
            new Vector3(0f, 4.1f, PitchCenterZ - screenDist), Quaternion.identity, matteBlackMat, frameMat);
    }

    private void CreateSingleSightScreen(Transform parent, string name, Vector3 pos, Quaternion rot, Material faceMat, Material frameMat)
    {
        GameObject screen = new GameObject(name);
        screen.transform.SetParent(parent, false);
        screen.transform.position = pos;
        screen.transform.rotation = rot;

        GameObject face = GameObject.CreatePrimitive(PrimitiveType.Cube);
        face.name = "Screen_Face";
        face.transform.SetParent(screen.transform, false);
        face.transform.localScale = new Vector3(16.0f, 8.0f, 0.45f);
        face.GetComponent<Renderer>().sharedMaterial = faceMat;
        Destroy(face.GetComponent<Collider>());

        // Clean thin architectural frame border
        GameObject topCap = GameObject.CreatePrimitive(PrimitiveType.Cube);
        topCap.name = "Top_Frame";
        topCap.transform.SetParent(screen.transform, false);
        topCap.transform.localPosition = new Vector3(0f, 4.12f, 0f);
        topCap.transform.localScale = new Vector3(16.3f, 0.25f, 0.55f);
        topCap.GetComponent<Renderer>().sharedMaterial = frameMat;
        Destroy(topCap.GetComponent<Collider>());
    }

    private void BuildTwoTierBowlAndRoof(
        Transform parent,
        Material concreteMat,
        Material seatsMat,
        Material fasciaBannerMat,
        Material roofMat,
        Material roofTrimMat,
        Material steelMat)
    {
        GameObject standsRoot = new GameObject("Stadium_Grandstands");
        standsRoot.transform.SetParent(parent, false);

        int standSegments = 32;
        float angleStep = 360f / standSegments;

        // Pre-build 2 shared GPU-instanced modular concrete bleacher assets (Lower & Upper tiers)
        var lowerBleacherAssets = ModularBleacherBuilder.CreateSectionAssets(
            sectionWidth: 12.2f,
            rowCount: 11,
            seatsPerRow: 16,
            rowRise: 0.78f,
            rowRun: 1.05f,
            stairWidth: 1.65f,
            baseSupportHeight: 0.5f
        );
        var upperBleacherAssets = ModularBleacherBuilder.CreateSectionAssets(
            sectionWidth: 15.0f,
            rowCount: 9,
            seatsPerRow: 19,
            rowRise: 0.78f,
            rowRun: 1.05f,
            stairWidth: 1.80f,
            baseSupportHeight: 1.8f
        );

        // Pre-build 2 GPU-instanced low-poly seated crowd mesh variants (~87% occupancy) per tier
        var lowerCrowdA = ModularCrowdBuilder.CreateCrowdSectionAssets(12.2f, 11, 16, 0.78f, 1.05f, 1.65f, 1);
        var lowerCrowdB = ModularCrowdBuilder.CreateCrowdSectionAssets(12.2f, 11, 16, 0.78f, 1.05f, 1.65f, 2);
        var upperCrowdA = ModularCrowdBuilder.CreateCrowdSectionAssets(15.0f, 9, 19, 0.78f, 1.05f, 1.80f, 3);
        var upperCrowdB = ModularCrowdBuilder.CreateCrowdSectionAssets(15.0f, 9, 19, 0.78f, 1.05f, 1.80f, 4);

        // Wankhede-style exterior concrete facade (with horizontal ventilation louvers), smooth white curved facade,
        // and iconic red-and-white inner roof fascia materials
        Texture2D louverTex = GenerateExteriorLouverConcreteTexture(256, 256);
        Material wankhedeWallMat = CreateTexturedLitMaterial("Wankhede_ExteriorLouverWall", new Color(0.76f, 0.74f, 0.69f), louverTex, new Vector2(1f, 1f), 0.20f);
        Material smoothWhiteFacadeMat = CreateLitMaterial("Wankhede_SmoothWhiteFacade", new Color(0.93f, 0.94f, 0.95f), 0.28f);
        Material buttressMat = CreateLitMaterial("Wankhede_ConcreteButtress", new Color(0.68f, 0.67f, 0.63f), 0.18f);
        Material redFasciaMat = CreateLitMaterial("Wankhede_RedRoofFascia", new Color(0.84f, 0.14f, 0.16f), 0.30f);

        for (int i = 0; i < standSegments; i++)
        {
            float angleDeg = i * angleStep;
            float angleRad = angleDeg * Mathf.Deg2Rad;
            Quaternion segmentRot = Quaternion.Euler(0f, angleDeg, 0f);

            // Bowler's end pavilion opening occupies segments centered near 0 deg (i == 0, 1, 31)
            bool isPavilionBay = (i == 0 || i == 1 || i == standSegments - 1);
            // Smooth curved white architectural facade section on one side (matching Wankhede reference)
            bool isWhiteFacadeBay = (i >= 7 && i <= 12);

            float sinA = Mathf.Sin(angleRad);
            float cosA = Mathf.Cos(angleRad);

            // 1. Modular Lower Tier Concrete Bleacher + 3D Glossy Blue Bucket Seats + Staircase + Glass Guardrails
            Vector3 lowerFrontPos = new Vector3(sinA * 61.5f, 0f, PitchCenterZ + cosA * 61.5f);
            ModularBleacherBuilder.InstantiateSection(standsRoot.transform, $"LowerTier_Bleacher_{i}", lowerFrontPos, segmentRot, lowerBleacherAssets);
            ModularCrowdBuilder.InstantiateCrowdSection(standsRoot.transform, $"LowerTier_Crowd_{i}", lowerFrontPos, segmentRot, (i % 2 == 0) ? lowerCrowdA : lowerCrowdB);

            // 2. Continuous Curved Wankhede Exterior Bowl Wall (with horizontal recessed ventilation louvers & vertical pillars)
            Vector3 extWallPos = new Vector3(sinA * 89.8f, 10.6f, PitchCenterZ + cosA * 89.8f);
            GameObject extWall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            extWall.name = isWhiteFacadeBay ? $"Wankhede_WhiteFacade_{i}" : $"Wankhede_ExteriorWall_{i}";
            extWall.isStatic = true;
            extWall.transform.SetParent(standsRoot.transform, false);
            extWall.transform.position = extWallPos;
            extWall.transform.rotation = segmentRot;
            extWall.transform.localScale = new Vector3(17.8f, 21.2f, 0.9f);
            extWall.GetComponent<Renderer>().sharedMaterial = isWhiteFacadeBay ? smoothWhiteFacadeMat : wankhedeWallMat;
            Destroy(extWall.GetComponent<Collider>());

            // Structural vertical concrete exterior buttresses every 2 bays (outside the louver wall)
            if (i % 2 == 0 && !isWhiteFacadeBay)
            {
                Vector3 buttressPos = new Vector3(sinA * 91.2f, 10.2f, PitchCenterZ + cosA * 91.2f);
                GameObject buttress = GameObject.CreatePrimitive(PrimitiveType.Cube);
                buttress.name = $"Wankhede_Buttress_{i}";
                buttress.isStatic = true;
                buttress.transform.SetParent(standsRoot.transform, false);
                buttress.transform.position = buttressPos;
                buttress.transform.rotation = segmentRot;
                buttress.transform.localScale = new Vector3(2.4f, 20.4f, 2.2f);
                buttress.GetComponent<Renderer>().sharedMaterial = buttressMat;
                Destroy(buttress.GetComponent<Collider>());
            }

            if (!isPavilionBay)
            {
                // 3. Mid-Tier Sponsor Fascia Banner Ring
                Vector3 fasciaPos = new Vector3(sinA * 75.2f, 11.4f, PitchCenterZ + cosA * 75.2f);
                GameObject fascia = GameObject.CreatePrimitive(PrimitiveType.Cube);
                fascia.name = $"MidTier_Banner_{i}";
                fascia.isStatic = true;
                fascia.transform.SetParent(standsRoot.transform, false);
                fascia.transform.position = fasciaPos;
                fascia.transform.rotation = segmentRot;
                fascia.transform.localScale = new Vector3(15.2f, 2.35f, 0.5f);
                fascia.GetComponent<Renderer>().sharedMaterial = fasciaBannerMat;
                Destroy(fascia.GetComponent<Collider>());

                // 4. Modular Upper Tier Concrete Bleacher + 3D Glossy Blue Bucket Seats + Staircase + Glass Guardrails
                Vector3 upperFrontPos = new Vector3(sinA * 75.8f, 12.5f, PitchCenterZ + cosA * 75.8f);
                ModularBleacherBuilder.InstantiateSection(standsRoot.transform, $"UpperTier_Bleacher_{i}", upperFrontPos, segmentRot, upperBleacherAssets);
                ModularCrowdBuilder.InstantiateCrowdSection(standsRoot.transform, $"UpperTier_Crowd_{i}", upperFrontPos, segmentRot, (i % 2 == 0) ? upperCrowdA : upperCrowdB);
            }

            // 5. Open-Air Metallic Steel Truss Cantilever Roof (Wankhede Signature — NO solid flat slab!)
            // External vertical steel rib spine rising up the exterior wall
            Vector3 extSpinePos = new Vector3(sinA * 92.2f, 13.0f, PitchCenterZ + cosA * 92.2f);
            GameObject extSpine = GameObject.CreatePrimitive(PrimitiveType.Cube);
            extSpine.name = $"SteelTruss_ExtSpine_{i}";
            extSpine.isStatic = true;
            extSpine.transform.SetParent(standsRoot.transform, false);
            extSpine.transform.position = extSpinePos;
            extSpine.transform.rotation = segmentRot;
            extSpine.transform.localScale = new Vector3(0.45f, 25.0f, 0.55f);
            extSpine.GetComponent<Renderer>().sharedMaterial = steelMat;
            Destroy(extSpine.GetComponent<Collider>());

            // Top & bottom chords of radial cantilevered steel truss rib arching inward over the bowl
            Vector3 topChordPos = new Vector3(sinA * 81.8f, stadiumRoofHeight + 0.55f, PitchCenterZ + cosA * 81.8f);
            GameObject topChord = GameObject.CreatePrimitive(PrimitiveType.Cube);
            topChord.name = $"SteelTruss_TopChord_{i}";
            topChord.isStatic = true;
            topChord.transform.SetParent(standsRoot.transform, false);
            topChord.transform.position = topChordPos;
            topChord.transform.rotation = segmentRot * Quaternion.Euler(4f, 0f, 0f);
            topChord.transform.localScale = new Vector3(0.38f, 0.35f, 21.6f);
            topChord.GetComponent<Renderer>().sharedMaterial = steelMat;
            Destroy(topChord.GetComponent<Collider>());

            Vector3 botChordPos = new Vector3(sinA * 81.8f, stadiumRoofHeight - 0.55f, PitchCenterZ + cosA * 81.8f);
            GameObject botChord = GameObject.CreatePrimitive(PrimitiveType.Cube);
            botChord.name = $"SteelTruss_BotChord_{i}";
            botChord.isStatic = true;
            botChord.transform.SetParent(standsRoot.transform, false);
            botChord.transform.position = botChordPos;
            botChord.transform.rotation = segmentRot * Quaternion.Euler(4f, 0f, 0f);
            botChord.transform.localScale = new Vector3(0.32f, 0.30f, 21.4f);
            botChord.GetComponent<Renderer>().sharedMaterial = steelMat;
            Destroy(botChord.GetComponent<Collider>());

            // Open-grid concentric metallic steel purlin rings (4 airy rings letting blue sky & sunlight through)
            float[] purlinRadii = { 73.5f, 79.5f, 85.5f, 91.2f };
            for (int p = 0; p < purlinRadii.Length; p++)
            {
                float rP = purlinRadii[p];
                float yP = stadiumRoofHeight + (p - 1.5f) * 0.35f;
                float chordLen = (2f * Mathf.PI * rP / standSegments) * 1.02f;
                Vector3 pPos = new Vector3(sinA * rP, yP, PitchCenterZ + cosA * rP);
                GameObject purlin = GameObject.CreatePrimitive(PrimitiveType.Cube);
                purlin.name = $"SteelTruss_Purlin_{i}_{p}";
                purlin.isStatic = true;
                purlin.transform.SetParent(standsRoot.transform, false);
                purlin.transform.position = pPos;
                purlin.transform.rotation = segmentRot;
                purlin.transform.localScale = new Vector3(chordLen, 0.28f, 0.32f);
                purlin.GetComponent<Renderer>().sharedMaterial = steelMat;
                Destroy(purlin.GetComponent<Collider>());
            }

            // Iconic Wankhede Red-and-White inner roof fascia panels along the inner lip
            Vector3 lipPos = new Vector3(sinA * 71.2f, stadiumRoofHeight - 0.75f, PitchCenterZ + cosA * 71.2f);
            GameObject lip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            lip.name = $"Wankhede_InnerRoofFascia_{i}";
            lip.isStatic = true;
            lip.transform.SetParent(standsRoot.transform, false);
            lip.transform.position = lipPos;
            lip.transform.rotation = segmentRot;
            lip.transform.localScale = new Vector3(14.3f, 0.72f, 0.35f);
            lip.GetComponent<Renderer>().sharedMaterial = (i % 2 == 0) ? redFasciaMat : roofMat;
            Destroy(lip.GetComponent<Collider>());
        }
    }

    private static Texture2D GenerateExteriorLouverConcreteTexture(int w, int h)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, true);
        tex.wrapMode = TextureWrapMode.Repeat;
        for (int y = 0; y < h; y++)
        {
            float v = (float)y / h;
            // 6 recessed dark horizontal ventilation louver bands along exterior concrete wall
            float band = (v * 6f) % 1f;
            bool isRecessedLouver = (band > 0.22f && band < 0.48f) && (v > 0.08f && v < 0.92f);
            for (int x = 0; x < w; x++)
            {
                float grain = 0.94f + Mathf.PerlinNoise(x * 0.08f, y * 0.08f) * 0.10f;
                float shade = isRecessedLouver ? 0.38f : grain;
                tex.SetPixel(x, y, new Color(shade, shade * 0.99f, shade * 0.96f, 1f));
            }
        }
        tex.Apply(true);
        return tex;
    }

    /// <summary>
    /// Modern multi-story dark-glass pavilion located directly at the bowler's end,
    /// centered behind the matte-black sight screen.
    /// </summary>
    private void BuildBowlerEndPavilion(Transform parent, Material concreteMat, Material glassMat, Material frameMat)
    {
        GameObject pavRoot = new GameObject("BowlerEnd_Glass_Pavilion");
        pavRoot.transform.SetParent(parent, false);
        pavRoot.transform.position = new Vector3(0f, 15.8f, PitchCenterZ + 78.5f);

        // Clean architectural concrete outer frame
        GameObject shell = GameObject.CreatePrimitive(PrimitiveType.Cube);
        shell.name = "Pavilion_ConcreteShell";
        shell.transform.SetParent(pavRoot.transform, false);
        shell.transform.localScale = new Vector3(34.0f, 11.4f, 9.5f);
        shell.GetComponent<Renderer>().sharedMaterial = concreteMat;
        Destroy(shell.GetComponent<Collider>());

        // Recessed multi-story dark reflective glass facade
        GameObject glass = GameObject.CreatePrimitive(PrimitiveType.Cube);
        glass.name = "Pavilion_DarkGlassFacade";
        glass.transform.SetParent(pavRoot.transform, false);
        glass.transform.localPosition = new Vector3(0f, -0.1f, -4.65f);
        glass.transform.localScale = new Vector3(28.5f, 9.2f, 0.4f);
        glass.GetComponent<Renderer>().sharedMaterial = glassMat;
        Destroy(glass.GetComponent<Collider>());

        // Horizontal floor slabs (3-story glass mullion grid)
        for (int f = -1; f <= 1; f++)
        {
            GameObject slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
            slab.name = $"Pavilion_FloorSlab_{f + 2}";
            slab.transform.SetParent(pavRoot.transform, false);
            slab.transform.localPosition = new Vector3(0f, f * 3.0f, -4.88f);
            slab.transform.localScale = new Vector3(28.8f, 0.28f, 0.22f);
            slab.GetComponent<Renderer>().sharedMaterial = frameMat;
            Destroy(slab.GetComponent<Collider>());
        }

        // Vertical steel window mullions
        for (int m = -4; m <= 4; m++)
        {
            GameObject mullion = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mullion.name = $"Pavilion_Mullion_{m + 4}";
            mullion.transform.SetParent(pavRoot.transform, false);
            mullion.transform.localPosition = new Vector3(m * 3.5f, -0.1f, -4.88f);
            mullion.transform.localScale = new Vector3(0.18f, 9.2f, 0.20f);
            mullion.GetComponent<Renderer>().sharedMaterial = frameMat;
            Destroy(mullion.GetComponent<Collider>());
        }
    }

    private void BuildJumbotrons(Transform parent, Material displayMat, Material frameMat)
    {
        GameObject screenRoot = new GameObject("Scoreboard_Jumbotrons");
        screenRoot.transform.SetParent(parent, false);

        // Main live scoreboard tucked cleanly under the right-hand upper roof (clear of roof lip)
        Vector3 mainPos = new Vector3(42f, 17.8f, PitchCenterZ + 55f);
        Quaternion mainRot = Quaternion.LookRotation(mainPos - new Vector3(0f, 1.7f, 1.22f));
        CreateJumbotron(screenRoot.transform, "Main_Scoreboard_Jumbotron", mainPos, mainRot, displayMat, frameMat);

        // Symmetrical left-hand upper roof screen (hosts VR CRICKET CONTROLS UI, clear of roof lip)
        Vector3 leftPos = new Vector3(-42f, 17.8f, PitchCenterZ + 55f);
        Quaternion leftRot = Quaternion.LookRotation(leftPos - new Vector3(0f, 1.7f, 1.22f));
        CreateJumbotron(screenRoot.transform, "Jumbotron_LeftWing", leftPos, leftRot, displayMat, frameMat);
    }

    private void CreateJumbotron(Transform parent, string name, Vector3 position, Quaternion rotation, Material displayMat, Material frameMat)
    {
        GameObject jumbotron = new GameObject(name);
        jumbotron.transform.SetParent(parent, false);
        jumbotron.transform.position = position;
        jumbotron.transform.rotation = rotation;

        GameObject frame = GameObject.CreatePrimitive(PrimitiveType.Cube);
        frame.name = "Frame";
        frame.transform.SetParent(jumbotron.transform, false);
        frame.transform.localScale = new Vector3(22f, 11f, 1.2f);
        frame.GetComponent<Renderer>().sharedMaterial = frameMat;
        Destroy(frame.GetComponent<Collider>());

        GameObject screen = GameObject.CreatePrimitive(PrimitiveType.Quad);
        screen.name = "Screen_Face";
        screen.transform.SetParent(jumbotron.transform, false);
        screen.transform.localPosition = new Vector3(0f, 0f, -0.61f);
        screen.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        screen.transform.localScale = new Vector3(20f, 9.5f, 1f);
        screen.GetComponent<Renderer>().sharedMaterial = displayMat;
        Destroy(screen.GetComponent<Collider>());
    }

    /// <summary>
    /// Four tall corner LED floodlight towers positioned symmetrically outside the roof canopy.
    /// </summary>
    private void BuildFourCornerFloodlights(Transform parent, Material steelMat, Material frameMat, Material emissiveLightMat)
    {
        _floodlightSpots.Clear();
        _floodlightBeams.Clear();
        _floodlightCellMats.Clear();
        GameObject lightTowersRoot = new GameObject("Floodlight_Towers");
        lightTowersRoot.transform.SetParent(parent, false);

        float cornerOffset = 76f;
        float towerHeight = 58f;
        Material whiteLatticeMat = CreateLitMaterial("Floodlight_WhiteLattice", new Color(0.92f, 0.93f, 0.95f), 0.35f, 0.35f);

        Vector3[] towerPositions = new Vector3[]
        {
            new Vector3( cornerOffset, 0f, PitchCenterZ + cornerOffset),
            new Vector3(-cornerOffset, 0f, PitchCenterZ + cornerOffset),
            new Vector3( cornerOffset, 0f, PitchCenterZ - cornerOffset),
            new Vector3(-cornerOffset, 0f, PitchCenterZ - cornerOffset)
        };

        for (int i = 0; i < towerPositions.Length; i++)
        {
            Vector3 basePos = towerPositions[i];
            Vector3 headPos = new Vector3(basePos.x, towerHeight, basePos.z);
            Vector3 lookTarget = new Vector3(0f, 0f, PitchCenterZ);

            GameObject tower = new GameObject($"Floodlight_Tower_{i + 1}");
            tower.transform.SetParent(lightTowersRoot.transform, false);

            // Tall slender steel mast
            GameObject pylon = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pylon.name = "Pylon_Mast";
            pylon.transform.SetParent(tower.transform, false);
            pylon.transform.position = new Vector3(basePos.x, towerHeight * 0.5f, basePos.z);
            pylon.transform.localScale = new Vector3(1.5f, towerHeight * 0.5f, 1.5f);
            pylon.GetComponent<Renderer>().sharedMaterial = whiteLatticeMat;
            Destroy(pylon.GetComponent<Collider>());

            // LED Head Bank Frame
            GameObject head = new GameObject("Head_Frame");
            head.transform.SetParent(tower.transform, false);
            head.transform.position = headPos;
            head.transform.rotation = Quaternion.LookRotation(lookTarget - headPos);

            GameObject chassis = GameObject.CreatePrimitive(PrimitiveType.Cube);
            chassis.transform.SetParent(head.transform, false);
            chassis.transform.localScale = new Vector3(10.5f, 5.8f, 0.7f);
            chassis.GetComponent<Renderer>().sharedMaterial = frameMat;
            Destroy(chassis.GetComponent<Collider>());

            GameObject lampFace = GameObject.CreatePrimitive(PrimitiveType.Quad);
            lampFace.name = "LampBacking_Dark";
            lampFace.transform.SetParent(head.transform, false);
            lampFace.transform.localPosition = new Vector3(0f, 0f, 0.36f);
            lampFace.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            lampFace.transform.localScale = new Vector3(9.9f, 5.3f, 1f);
            lampFace.GetComponent<Renderer>().sharedMaterial = frameMat;
            Destroy(lampFace.GetComponent<Collider>());

            // FRONT-FACING 6x4 grid of blindingly bright white LED lamp cells (HDR unlit emissive).
            // NOTE: Unity Quads face -Z, so cells are rotated 180 deg to face the pitch (+Z); previously they were back-face culled = dark panels!
            Material cellMat = CreateUnlitHdrMaterial($"Floodlight_LED_Cell_{i + 1}", isNightMode ? Color.white * 9.0f : new Color(0.55f, 0.57f, 0.60f));
            _floodlightCellMats.Add(cellMat);
            const int cols = 6, rowsN = 4;
            float cellW = 9.6f / cols, cellH = 5.0f / rowsN;
            for (int cy = 0; cy < rowsN; cy++)
            {
                for (int cx = 0; cx < cols; cx++)
                {
                    GameObject cell = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    cell.name = $"LED_Cell_{cx}_{cy}";
                    cell.transform.SetParent(head.transform, false);
                    cell.transform.localPosition = new Vector3(-4.8f + cellW * (cx + 0.5f), -2.5f + cellH * (cy + 0.5f), 0.37f);
                    cell.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                    cell.transform.localScale = new Vector3(cellW * 0.86f, cellH * 0.82f, 1f);
                    Renderer cr = cell.GetComponent<Renderer>();
                    cr.sharedMaterial = cellMat;
                    cr.shadowCastingMode = ShadowCastingMode.Off;
                    cr.receiveShadows = false;
                    Destroy(cell.GetComponent<Collider>());
                }
            }

            // Soft additive volumetric light beam frustum streaming from the lamp face down to the pitch
            GameObject beam = new GameObject($"Floodlight_Beam_{i + 1}");
            beam.transform.SetParent(head.transform, false);
            beam.transform.localPosition = new Vector3(0f, 0f, 0.4f);
            float beamLen = Vector3.Distance(headPos, lookTarget) * 0.97f;
            beam.AddComponent<MeshFilter>().sharedMesh = BuildLightBeamMesh(4.6f, 2.6f, 24f, beamLen, 20);
            MeshRenderer bmr = beam.AddComponent<MeshRenderer>();
            bmr.sharedMaterial = GetOrCreateBeamMaterial();
            bmr.shadowCastingMode = ShadowCastingMode.Off;
            bmr.receiveShadows = false;
            beam.SetActive(isNightMode);
            _floodlightBeams.Add(beam);

            // High-Output Shadowless VR-Optimized Stadium Floodlight Spot Light aimed at pitch center
            GameObject spotObj = new GameObject($"Floodlight_Spot_{i + 1}");
            spotObj.transform.SetParent(head.transform, false);
            Light spot = spotObj.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = new Color(1.0f, 0.992f, 0.973f); // #FFFDF8 broadcast white LEDs
            spot.range = 260f;
            spot.spotAngle = 85f;
            spot.innerSpotAngle = 62f;
            spot.intensity = 12000f; // URP punctual falloff is inverse-square: ~1.0+ at 100m, reaches the whole 70m turf
            spot.shadows = LightShadows.None; // Critical for locked 90 FPS VR performance
            spot.enabled = isNightMode;
            _floodlightSpots.Add(spot);
        }
    }

    private Material GetOrCreateBeamMaterial()
    {
        if (_beamMat != null) return _beamMat;

        Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (sh == null) sh = Shader.Find("Legacy Shaders/Particles/Additive");
        if (sh == null) sh = Shader.Find("Sprites/Default");

        _beamMat = new Material(sh) { name = "Floodlight_VolumetricBeam_Additive" };
        if (_beamMat.HasProperty("_Surface")) _beamMat.SetFloat("_Surface", 1f);          // Transparent
        if (_beamMat.HasProperty("_Blend")) _beamMat.SetFloat("_Blend", 2f);              // Additive
        if (_beamMat.HasProperty("_SrcBlend")) _beamMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        if (_beamMat.HasProperty("_DstBlend")) _beamMat.SetFloat("_DstBlend", (float)BlendMode.One);
        if (_beamMat.HasProperty("_ZWrite")) _beamMat.SetFloat("_ZWrite", 0f);
        if (_beamMat.HasProperty("_Cull")) _beamMat.SetFloat("_Cull", 0f);                // Visible from inside & outside
        _beamMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        _beamMat.EnableKeyword("_ALPHABLEND_ON");
        _beamMat.SetOverrideTag("RenderType", "Transparent");
        _beamMat.renderQueue = (int)RenderQueue.Transparent + 5;

        Color beamCol = new Color(0.91f, 0.953f, 1.0f, 1f); // #E8F3FF
        if (_beamMat.HasProperty("_BaseColor")) _beamMat.SetColor("_BaseColor", beamCol);
        if (_beamMat.HasProperty("_TintColor")) _beamMat.SetColor("_TintColor", beamCol);
        _beamMat.color = beamCol;
        return _beamMat;
    }

    /// <summary>
    /// Tapered open frustum along local +Z. Vertex-color alpha: 0.08 at the bulbs, fading to 0.0 at the pitch end
    /// and softly fading at the silhouette edges (double-sided so it reads from inside the beam too).
    /// </summary>
    private static Mesh BuildLightBeamMesh(float startRadiusX, float startRadiusY, float endRadius, float length, int radialSegs)
    {
        var verts = new List<Vector3>();
        var cols = new List<Color>();
        var tris = new List<int>();
        int rings = 6;

        for (int r = 0; r <= rings; r++)
        {
            float t = (float)r / rings;
            float rx = Mathf.Lerp(startRadiusX, endRadius, t);
            float ry = Mathf.Lerp(startRadiusY, endRadius, t);
            float alpha = Mathf.Lerp(0.08f, 0.0f, Mathf.SmoothStep(0f, 1f, t));
            for (int s = 0; s <= radialSegs; s++)
            {
                float ang = ((float)s / radialSegs) * Mathf.PI * 2f;
                verts.Add(new Vector3(Mathf.Cos(ang) * rx, Mathf.Sin(ang) * ry, t * length));
                cols.Add(new Color(1f, 1f, 1f, alpha));
            }
        }

        int stride = radialSegs + 1;
        for (int r = 0; r < rings; r++)
        {
            for (int s = 0; s < radialSegs; s++)
            {
                int a = r * stride + s, b = (r + 1) * stride + s, c = b + 1, d = a + 1;
                tris.Add(a); tris.Add(b); tris.Add(c);
                tris.Add(a); tris.Add(c); tris.Add(d);
                tris.Add(a); tris.Add(c); tris.Add(b);
                tris.Add(a); tris.Add(d); tris.Add(c);
            }
        }

        Mesh m = new Mesh();
        m.SetVertices(verts);
        m.SetColors(cols);
        m.SetTriangles(tris, 0);
        m.RecalculateBounds();
        return m;
    }

    private static Material CreateUnlitHdrMaterial(string name, Color hdrColor)
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
        if (sh == null) sh = Shader.Find("Unlit/Color");
        Material mat = new Material(sh) { name = name };
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", hdrColor);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", hdrColor);
        mat.color = hdrColor;
        return mat;
    }

    /// <summary>
    /// Global Volume Bloom (Threshold 1.0, Intensity 0.6, Scatter 0.7) so HDR floodlight cells get a natural halo/glare.
    /// </summary>
    private void UpdateBloomForMode(bool night)
    {
        if (_bloomVolume == null)
        {
            GameObject volObj = new GameObject("Night_Bloom_GlobalVolume");
            volObj.transform.SetParent(transform, false);
            _bloomVolume = volObj.AddComponent<UnityEngine.Rendering.Volume>();
            _bloomVolume.isGlobal = true;
            _bloomVolume.priority = 10f;

            UnityEngine.Rendering.VolumeProfile profile = ScriptableObject.CreateInstance<UnityEngine.Rendering.VolumeProfile>();
            _bloom = profile.Add<UnityEngine.Rendering.Universal.Bloom>(true);
            _bloom.threshold.Override(1.0f);
            _bloom.intensity.Override(0.6f);
            _bloom.scatter.Override(0.7f);
            _bloomVolume.sharedProfile = profile;
        }
        _bloomVolume.weight = night ? 1f : 0f;

        // Make sure post-processing is enabled on the player's XR / main camera
        Camera cam = Camera.main;
        if (cam != null)
        {
            var uacd = cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            if (uacd != null) uacd.renderPostProcessing = true;
        }
    }

    private void ConfigureAfternoonLighting(Transform parent)
    {
        // Align any pre-existing scene Directional Light so there is a single crisp afternoon sun
        Light[] existingLights = FindObjectsByType<Light>(FindObjectsSortMode.None);
        Light primarySun = null;
        foreach (Light l in existingLights)
        {
            if (l.type == LightType.Directional)
            {
                if (primarySun == null)
                {
                    primarySun = l;
                }
                else
                {
                    l.enabled = false;
                }
            }
        }

        if (primarySun == null)
        {
            GameObject sunObj = new GameObject("Afternoon_Sun_DirectionalLight");
            sunObj.transform.SetParent(parent, false);
            primarySun = sunObj.AddComponent<Light>();
            primarySun.type = LightType.Directional;
        }

        _primarySunLight = primarySun;
        primarySun.transform.rotation = Quaternion.Euler(44f, -38f, 0f);
        SetNightMode(isNightMode);
    }

    // -------------------------------------------------------------------------
    // Procedural PBR Textures (Zero external asset dependencies, crisp in VR)
    // -------------------------------------------------------------------------

    private Texture2D GenerateMowedGrassTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.anisoLevel = 8;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float n1 = Mathf.PerlinNoise(x * 0.12f, y * 0.12f);
                float n2 = Mathf.PerlinNoise(x * 0.45f + 13.7f, y * 0.45f + 7.3f);
                float blade = 0.86f + (n1 * 0.14f) + ((n2 - 0.5f) * 0.10f);
                tex.SetPixel(x, y, new Color(blade * 0.96f, blade, blade * 0.94f, 1f));
            }
        }
        tex.Apply(true);
        return tex;
    }

    private Texture2D GenerateClayPitchTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.anisoLevel = 4;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float n = Mathf.PerlinNoise(x * 0.08f, y * 0.08f);
                float grain = Mathf.PerlinNoise(x * 0.35f + 5f, y * 0.35f + 9f);
                float v = 0.88f + n * 0.10f + (grain - 0.5f) * 0.08f;
                tex.SetPixel(x, y, new Color(v, v * 0.98f, v * 0.92f, 1f));
            }
        }
        tex.Apply(true);
        return tex;
    }

    /// <summary>
    /// Generates crisp rows of patterned green, blue, and white stadium seats
    /// separated by clean white concrete stair aisles.
    /// </summary>
    private Texture2D GenerateSeatTierTexture(int width, int height)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, true);
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.anisoLevel = 8;

        Color concreteStep = new Color(0.84f, 0.86f, 0.86f);
        Color aisleWhite = new Color(0.92f, 0.93f, 0.92f);
        Color seatGreen = new Color(0.10f, 0.66f, 0.36f);
        Color seatTeal = new Color(0.08f, 0.56f, 0.48f);
        Color seatBlue = new Color(0.12f, 0.44f, 0.78f);
        Color seatWhite = new Color(0.94f, 0.95f, 0.96f);

        int rows = 14;
        int seatsPerRow = 32;

        for (int y = 0; y < height; y++)
        {
            float rowF = (float)y / height * rows;
            float rowFrac = rowF - Mathf.Floor(rowF);
            int rowIdx = Mathf.FloorToInt(rowF);

            for (int x = 0; x < width; x++)
            {
                float colF = (float)x / width * seatsPerRow;
                int colIdx = Mathf.FloorToInt(colF);
                float colFrac = colF - colIdx;

                // White concrete stair aisles at the left & right edges of each bay
                if (colIdx == 0 || colIdx == seatsPerRow - 1)
                {
                    float stepShade = (rowFrac < 0.25f) ? 0.88f : 1.0f;
                    tex.SetPixel(x, y, aisleWhite * stepShade);
                    continue;
                }

                // Concrete walkway/riser between rows
                if (rowFrac < 0.28f || colFrac < 0.14f || colFrac > 0.86f)
                {
                    tex.SetPixel(x, y, concreteStep * (rowFrac < 0.15f ? 0.82f : 1.0f));
                    continue;
                }

                // Patterned green, blue, and white seat mosaic matching the reference stadium
                int wave = (colIdx * 3 + rowIdx * 2) % 11;
                Color seatColor;
                if (wave == 0 || wave == 5)
                    seatColor = seatWhite;
                else if (wave == 2 || wave == 3 || wave == 8)
                    seatColor = seatBlue;
                else if (wave == 4 || wave == 9)
                    seatColor = seatTeal;
                else
                    seatColor = seatGreen;

                // Subtle seat backrest shading
                float shade = Mathf.Lerp(0.76f, 1.04f, (rowFrac - 0.28f) / 0.72f);
                tex.SetPixel(x, y, seatColor * shade);
            }
        }
        tex.Apply(true);
        return tex;
    }

    private Texture2D GenerateMidTierBannerTexture(int width, int height)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, true);
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.anisoLevel = 8;

        Color[] panelBgs =
        {
            new Color(0.95f, 0.96f, 0.98f), // Crisp White/Blue panel
            new Color(0.08f, 0.56f, 0.30f), // Vibrant Emerald Green panel
            new Color(0.84f, 0.14f, 0.14f), // Bright Red panel
            new Color(0.96f, 0.96f, 0.94f)  // Clean White/Gold panel
        };
        Color[] accentColors =
        {
            new Color(0.08f, 0.24f, 0.62f), // Deep Navy Blue accent
            new Color(0.98f, 0.84f, 0.16f), // Bright Gold accent
            new Color(0.98f, 0.98f, 0.98f), // Crisp White accent
            new Color(0.88f, 0.56f, 0.10f)  // Amber Gold accent
        };

        int panels = 4;
        int panelW = width / panels;

        for (int y = 0; y < height; y++)
        {
            float v = (float)y / height;
            for (int x = 0; x < width; x++)
            {
                int p = Mathf.Clamp(x / panelW, 0, panels - 1);
                float u = (float)(x % panelW) / panelW;

                Color c = panelBgs[p];
                // Clean top/bottom trim border
                if (v < 0.08f || v > 0.92f || u < 0.015f || u > 0.985f)
                {
                    c = new Color(0.82f, 0.84f, 0.86f);
                }
                else
                {
                    // Stylized bold graphic sponsor emblem bars in center of each panel
                    bool inBar = v > 0.34f && v < 0.66f && u > 0.22f && u < 0.78f;
                    bool isGap = ((int)(u * 26f) % 4) == 0;
                    if (inBar && !isGap)
                    {
                        c = accentColors[p];
                    }
                    else if (u > 0.07f && u < 0.16f && v > 0.28f && v < 0.72f)
                    {
                        c = accentColors[p];
                    }
                }
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply(true);
        return tex;
    }

    private Texture2D GeneratePerimeterLedTexture(int width, int height)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, true);
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.anisoLevel = 8;

        for (int y = 0; y < height; y++)
        {
            float v = (float)y / height;
            for (int x = 0; x < width; x++)
            {
                float u = (float)x / width;
                int seg = Mathf.FloorToInt(u * 4f);

                Color bg = (seg == 0) ? new Color(0.10f, 0.12f, 0.15f)
                         : (seg == 1) ? new Color(0.08f, 0.42f, 0.22f)
                         : (seg == 2) ? new Color(0.76f, 0.14f, 0.14f)
                                      : new Color(0.92f, 0.94f, 0.96f);

                Color fg = (seg == 3) ? new Color(0.08f, 0.24f, 0.58f) : new Color(0.95f, 0.96f, 0.98f);

                float localU = (u * 4f) - seg;
                bool stripe = v > 0.32f && v < 0.68f && localU > 0.18f && localU < 0.82f && ((int)(localU * 18f) % 3 != 0);
                Color c = (v < 0.10f || v > 0.90f) ? new Color(0.12f, 0.14f, 0.16f) : (stripe ? fg : bg);
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply(true);
        return tex;
    }

    // -------------------------------------------------------------------------
    // Procedural Mesh & Material Helpers
    // -------------------------------------------------------------------------

    private Mesh GenerateRingMesh(float innerRadius, float outerRadius, int segments, float yOffset)
    {
        Mesh mesh = new Mesh();
        int vertCount = (segments + 1) * 2;
        Vector3[] vertices = new Vector3[vertCount];
        Vector2[] uvs = new Vector2[vertCount];
        int[] triangles = new int[segments * 6];

        float angleStep = (2f * Mathf.PI) / segments;
        int t = 0;

        for (int i = 0; i <= segments; i++)
        {
            float angle = i * angleStep;
            float cos = Mathf.Cos(angle);
            float sin = Mathf.Sin(angle);

            int vInner = i * 2;
            int vOuter = i * 2 + 1;

            vertices[vInner] = new Vector3(sin * innerRadius, yOffset, PitchCenterZ + cos * innerRadius);
            vertices[vOuter] = new Vector3(sin * outerRadius, yOffset, PitchCenterZ + cos * outerRadius);

            uvs[vInner] = new Vector2((float)i / segments, 0f);
            uvs[vOuter] = new Vector2((float)i / segments, 1f);

            if (i < segments)
            {
                triangles[t++] = vInner;
                triangles[t++] = vOuter;
                triangles[t++] = vInner + 2;

                triangles[t++] = vOuter;
                triangles[t++] = vOuter + 2;
                triangles[t++] = vInner + 2;
            }
        }

        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private Mesh GenerateInvertedDomeMesh(float radius, float height, int lonSegments, int latSegments)
    {
        Mesh mesh = new Mesh();
        int vertCount = (lonSegments + 1) * (latSegments + 1);
        Vector3[] vertices = new Vector3[vertCount];
        Vector2[] uvs = new Vector2[vertCount];
        int[] triangles = new int[lonSegments * latSegments * 6];

        int v = 0;
        int t = 0;

        for (int lat = 0; lat <= latSegments; lat++)
        {
            float vNorm = (float)lat / latSegments;
            float phi = vNorm * Mathf.PI * 0.5f;

            float y = Mathf.Sin(phi) * height;
            float r = Mathf.Cos(phi) * radius;

            for (int lon = 0; lon <= lonSegments; lon++)
            {
                float uNorm = (float)lon / lonSegments;
                float theta = uNorm * Mathf.PI * 2f;

                float x = Mathf.Sin(theta) * r;
                float z = Mathf.Cos(theta) * r;

                vertices[v] = new Vector3(x, y - 5f, z);
                uvs[v] = new Vector2(uNorm, vNorm);
                v++;
            }
        }

        for (int lat = 0; lat < latSegments; lat++)
        {
            for (int lon = 0; lon < lonSegments; lon++)
            {
                int current = lat * (lonSegments + 1) + lon;
                int next = current + lonSegments + 1;

                triangles[t++] = current;
                triangles[t++] = next;
                triangles[t++] = current + 1;

                triangles[t++] = next;
                triangles[t++] = next + 1;
                triangles[t++] = current + 1;
            }
        }

        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        return mesh;
    }

    private Material CreateLitMaterial(string name, Color color, float smoothness, float metallic = 0f)
    {
        Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
        if (litShader == null) litShader = Shader.Find("Standard");

        Material mat = new Material(litShader);
        mat.name = name;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        mat.color = color;
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
        return mat;
    }

    private Material CreateTexturedLitMaterial(string name, Color tint, Texture2D tex, Vector2 tiling, float smoothness)
    {
        Material mat = CreateLitMaterial(name, tint, smoothness);
        if (tex != null)
        {
            if (mat.HasProperty("_BaseMap"))
            {
                mat.SetTexture("_BaseMap", tex);
                mat.SetTextureScale("_BaseMap", tiling);
            }
            mat.mainTexture = tex;
            mat.mainTextureScale = tiling;
        }
        return mat;
    }

    private Material CreateEmissiveMaterial(string name, Color baseColor, Color emissiveColor)
    {
        Material mat = CreateLitMaterial(name, baseColor, 0.35f);
        if (mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emissiveColor);
        }
        return mat;
    }

    private Material CreateTexturedEmissiveMaterial(string name, Color tint, Texture2D tex, Color emissiveColor, float smoothness)
    {
        Material mat = CreateTexturedLitMaterial(name, tint, tex, Vector2.one, smoothness);
        if (mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emissiveColor);
            if (mat.HasProperty("_EmissionMap") && tex != null)
            {
                mat.SetTexture("_EmissionMap", tex);
            }
        }
        return mat;
    }
}
