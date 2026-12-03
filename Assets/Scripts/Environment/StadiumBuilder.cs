using UnityEngine;

/// <summary>
/// Generates an exact replica of an international cricket stadium (MCG / Day-Night style)
/// featuring:
/// - Thick 3D raised white boundary rope (25cm diameter)
/// - Continuous 3D triangular foam cushions ("Toblerone" boundary wedges with 4/6 branding)
/// - 1.25m tall digital glowing LED perimeter boards
/// - White sight screen behind the bowler
/// - 30-yard fielding circle and mowed concentric grass rings
/// - Multi-tier grandstands with cantilever roof canopy
/// - 5 High-mast floodlight towers + dedicated pitch corridor lights
/// - Photorealistic twilight sunset sky dome
/// </summary>
public class StadiumBuilder : MonoBehaviour
{
    [Header("Stadium Dimensions")]
    public float boundaryRadius = 58.0f;       // Standard T20 international boundary (~58-65m)
    public float stadiumOuterRadius = 105.0f;   // Outer stadium rim
    public float stadiumRoofHeight = 35.0f;    // Cantilever roof height
    public int radialSegments = 40;            // Boundary smoothness

    [Header("Color Palette (Sampled from Reference Image)")]
    // Sky Dome Gradient
    public Color skyZenithColor = new Color(0.11f, 0.08f, 0.18f);   // Deep Twilight Violet (#1C142E)
    public Color skyMidColor = new Color(0.24f, 0.16f, 0.28f);      // Dusky Mauve (#3D2947)
    public Color skyHorizonColor = new Color(0.84f, 0.48f, 0.35f);  // Sunset Peach Coral (#D67B59)
    public Color skyGroundColor = new Color(0.12f, 0.08f, 0.10f);   // Dark Dusk Base

    // Floodlight Illumination
    public Color floodlightColor = new Color(1.0f, 0.98f, 0.95f);   // Piercing Diamond White

    // Outfield Turf Grass
    public Color grassLightGreen = new Color(0.34f, 0.62f, 0.18f);  // Floodlit Lime Emerald (#579E2E)
    public Color grassDarkGreen = new Color(0.22f, 0.46f, 0.14f);   // Rich Mowed Emerald (#387524)

    // Grandstand & Architecture
    public Color roofSteelColor = new Color(0.11f, 0.12f, 0.14f);   // Industrial Gunmetal Charcoal
    public Color trussPylonColor = new Color(0.18f, 0.19f, 0.22f);  // Steel Pylon Columns
    public Color grandstandCrowdColor = new Color(0.16f, 0.17f, 0.22f); // Packed Evening Grandstand
    public Color concreteFasciaColor = new Color(0.25f, 0.27f, 0.30f);

    // Digital LED Displays
    public Color ledCyanEmission = new Color(0.1f, 1.4f, 2.2f);     // Electric Cyan Glow
    public Color ledMagentaEmission = new Color(2.0f, 0.2f, 0.9f);  // Hot Magenta Glow

    public GameObject BuildInternationalStadium(Transform parent = null)
    {
        // Remove existing stadium if re-generating
        GameObject old = GameObject.Find("--- INTERNATIONAL CRICKET STADIUM ---");
        if (old != null) DestroyImmediate(old);

        GameObject stadiumRoot = new GameObject("--- INTERNATIONAL CRICKET STADIUM ---");
        if (parent != null) stadiumRoot.transform.SetParent(parent, false);

        // 1. Shaders & Shared Materials
        Material grassDarkMat = CreateLitMaterial("Grass_DarkGreen", grassDarkGreen, 0.25f);
        Material grassLightMat = CreateLitMaterial("Grass_LightGreen", grassLightGreen, 0.25f);
        Material boundaryRopeMat = CreateLitMaterial("Boundary_Rope_White", new Color(0.98f, 0.98f, 0.98f), 0.4f);
        Material cushionOrangeMat = CreateLitMaterial("Boundary_Cushion_Orange", new Color(0.95f, 0.45f, 0.10f), 0.3f);
        Material ledCyanMat = CreateEmissiveMaterial("LED_Cyan_Board", new Color(0f, 0.4f, 0.6f), ledCyanEmission);
        Material ledMagentaMat = CreateEmissiveMaterial("LED_Magenta_Board", new Color(0.5f, 0f, 0.3f), ledMagentaEmission);
        Material concreteMat = CreateLitMaterial("Stadium_Concrete", concreteFasciaColor, 0.5f);
        Material crowdMat = CreateLitMaterial("Stadium_Crowd", grandstandCrowdColor, 0.8f);
        Material roofMat = CreateLitMaterial("Stadium_Roof", roofSteelColor, 0.4f);
        Material trussMat = CreateLitMaterial("Steel_Truss", trussPylonColor, 0.3f);
        Material floodlightMat = CreateEmissiveMaterial("Floodlight_Emissive", Color.white, new Color(3.5f, 3.4f, 3.2f));
        Material sightScreenMat = CreateLitMaterial("White_SightScreen", new Color(0.95f, 0.95f, 0.95f), 0.2f);

        // 2. Sunset Dusk Sky Dome
        BuildSunsetDuskSkyDome(stadiumRoot.transform);

        // 3. Outfield with Concentric Mowed Lawn Rings
        BuildMowedLawnOutfield(stadiumRoot.transform, grassDarkMat, grassLightMat);

        // 4. 30-Yard Fielding Circle & Markings
        BuildFieldingCircle(stadiumRoot.transform);

        // 5. Highly Visible 3D Boundary Rope, Toblerone Foam Cushions & 1.25m LED Boards
        BuildProminentBoundary(stadiumRoot.transform, boundaryRopeMat, cushionOrangeMat, ledCyanMat, ledMagentaMat);

        // 6. White Sight Screens (Straight Bowler End & Batsman End)
        BuildSightScreens(stadiumRoot.transform, sightScreenMat, trussMat);

        // 7. Multi-Tier Grandstand Bowl & Cantilever Roof Canopy
        BuildGrandstandsAndRoof(stadiumRoot.transform, concreteMat, crowdMat, roofMat, trussMat, ledCyanMat);

        // 8. Giant Scoreboard Jumbotrons
        BuildJumbotrons(stadiumRoot.transform, ledCyanMat);

        // 9. 5 High-Mast Floodlight Towers with Spot Beams
        BuildFloodlightTowers(stadiumRoot.transform, trussMat, floodlightMat);

        // 10. 5 Dedicated Stadium Brightness Lights
        Build5DedicatedBrightLights(stadiumRoot.transform);

        // 11. Configure Lighting & Ambient Environment
        ConfigureDuskLighting();

        return stadiumRoot;
    }

    private void BuildSunsetDuskSkyDome(Transform parent)
    {
        GameObject skyDome = new GameObject("Sunset_Dusk_SkyDome");
        skyDome.transform.SetParent(parent, false);
        skyDome.transform.position = new Vector3(0f, 0f, 10.06f);

        MeshFilter mf = skyDome.AddComponent<MeshFilter>();
        MeshRenderer mr = skyDome.AddComponent<MeshRenderer>();

        Texture2D gradientTex = new Texture2D(1, 256, TextureFormat.RGBA32, false);
        gradientTex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < 256; y++)
        {
            float t = y / 255.0f;
            Color c;
            if (t < 0.22f)
                c = Color.Lerp(skyGroundColor, skyHorizonColor, t / 0.22f);
            else if (t < 0.52f)
                c = Color.Lerp(skyHorizonColor, skyMidColor, (t - 0.22f) / 0.30f);
            else
                c = Color.Lerp(skyMidColor, skyZenithColor, (t - 0.52f) / 0.48f);
            gradientTex.SetPixel(0, y, c);
        }
        gradientTex.Apply();

        Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
        if (unlitShader == null) unlitShader = Shader.Find("Unlit/Texture");

        Material skyMat = new Material(unlitShader);
        skyMat.mainTexture = gradientTex;
        skyMat.name = "DuskSky_Material";
        mr.sharedMaterial = skyMat;

        mf.sharedMesh = GenerateInvertedDomeMesh(240f, 130f, 32, 16);
    }

    private void BuildMowedLawnOutfield(Transform parent, Material darkGrass, Material lightGrass)
    {
        GameObject fieldRoot = new GameObject("Outfield_LawnRings");
        fieldRoot.transform.SetParent(parent, false);

        int ringCount = 8;
        float ringStep = boundaryRadius / ringCount;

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

            mf.sharedMesh = GenerateRingMesh(innerR, outerR, radialSegments, -0.055f);
        }
    }

    private void BuildFieldingCircle(Transform parent)
    {
        GameObject circleRoot = new GameObject("30Yard_FieldingCircle");
        circleRoot.transform.SetParent(parent, false);

        Material whiteChalkMat = CreateLitMaterial("White_Chalk", new Color(0.95f, 0.95f, 0.95f), 0.9f);
        float circleRadius = 27.43f; // 30 yards
        Vector3 pitchCenter = new Vector3(0f, 0f, 10.06f);

        GameObject lineObj = new GameObject("Circle_Line");
        lineObj.transform.SetParent(circleRoot.transform, false);
        lineObj.transform.position = pitchCenter;

        MeshFilter mf = lineObj.AddComponent<MeshFilter>();
        MeshRenderer mr = lineObj.AddComponent<MeshRenderer>();
        mr.sharedMaterial = whiteChalkMat;
        mf.sharedMesh = GenerateRingMesh(circleRadius - 0.10f, circleRadius + 0.10f, 48, 0.003f);
    }

    /// <summary>
    /// Builds a highly visible 3D boundary line with:
    /// 1. Thick 3D raised white boundary rope (cylinder chain, 25cm diameter)
    /// 2. 3D Triangular Foam Cushions ("Toblerone" wedges with 4/6 branding)
    /// 3. 1.25m tall digital glowing LED advertising perimeter boards
    /// 4. Boundary distance signage (60m / 65m)
    /// </summary>
    private void BuildProminentBoundary(Transform parent, Material ropeMat, Material cushionMat, Material ledCyan, Material ledMagenta)
    {
        GameObject boundaryRoot = new GameObject("Boundary_Perimeter_4_6");
        boundaryRoot.transform.SetParent(parent, false);

        float centerZ = 10.06f;
        int count = radialSegments;
        float angleStep = 360f / count;
        float segmentArcLength = (2f * Mathf.PI * boundaryRadius / count);

        for (int i = 0; i < count; i++)
        {
            float angleDeg = i * angleStep;
            float angleRad = angleDeg * Mathf.Deg2Rad;
            float nextAngleRad = (i + 1) * angleStep * Mathf.Deg2Rad;

            Vector3 posThis = new Vector3(Mathf.Sin(angleRad) * boundaryRadius, 0.10f, centerZ + Mathf.Cos(angleRad) * boundaryRadius);
            Vector3 posNext = new Vector3(Mathf.Sin(nextAngleRad) * boundaryRadius, 0.10f, centerZ + Mathf.Cos(nextAngleRad) * boundaryRadius);
            Vector3 midPoint = (posThis + posNext) * 0.5f;
            Vector3 ropeDir = (posNext - posThis);
            Quaternion ropeRot = Quaternion.LookRotation(ropeDir);
            Quaternion facingCenter = Quaternion.LookRotation(new Vector3(0f, 0f, centerZ) - midPoint);

            // 1. Thick 3D Cylindrical White Boundary Rope (High visibility, 22cm thickness)
            GameObject ropeSeg = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ropeSeg.name = $"Boundary_Rope_{i}";
            ropeSeg.transform.SetParent(boundaryRoot.transform, false);
            ropeSeg.transform.position = midPoint;
            ropeSeg.transform.rotation = ropeRot * Quaternion.Euler(90f, 0f, 0f);
            ropeSeg.transform.localScale = new Vector3(0.22f, ropeDir.magnitude * 0.5f, 0.22f);
            ropeSeg.GetComponent<Renderer>().sharedMaterial = ropeMat;
            ropeSeg.tag = "Untagged";

            // 2. 3D Triangular Foam Toblerone Wedge Cushions (Classic 4/6 boundary cushion)
            Vector3 cushionPos = midPoint + (midPoint - new Vector3(0f, 0f, centerZ)).normalized * 0.40f;
            cushionPos.y = 0.18f;

            GameObject cushion = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cushion.name = $"Boundary_Cushion_Toblerone_{i}";
            cushion.transform.SetParent(boundaryRoot.transform, false);
            cushion.transform.position = cushionPos;
            cushion.transform.rotation = facingCenter * Quaternion.Euler(45f, 0f, 0f); // Tilted wedge look
            cushion.transform.localScale = new Vector3(segmentArcLength * 0.95f, 0.35f, 0.35f);
            cushion.GetComponent<Renderer>().sharedMaterial = (i % 3 == 0) ? cushionMat : ropeMat;

            // BoxCollider so cricket balls register boundary crossing
            BoxCollider bCol = cushion.GetComponent<BoxCollider>();
            bCol.isTrigger = false;

            // 3. Tall Digital Glowing LED Perimeter Advertising Boards (Height: 1.25m, 1.5m behind rope)
            float boardRadius = boundaryRadius + 1.8f;
            Vector3 boardPos = new Vector3(Mathf.Sin(angleRad) * boardRadius, 0.62f, centerZ + Mathf.Cos(angleRad) * boardRadius);
            Quaternion boardRot = Quaternion.LookRotation(new Vector3(0f, 0f, centerZ) - boardPos);

            GameObject ledBoard = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ledBoard.name = $"LED_PerimeterBoard_{i}";
            ledBoard.transform.SetParent(boundaryRoot.transform, false);
            ledBoard.transform.position = boardPos;
            ledBoard.transform.rotation = boardRot;
            ledBoard.transform.localScale = new Vector3((2f * Mathf.PI * boardRadius / count) * 0.97f, 1.25f, 0.40f);
            ledBoard.GetComponent<Renderer>().sharedMaterial = (i % 2 == 0) ? ledCyan : ledMagenta;
            Destroy(ledBoard.GetComponent<Collider>());
        }

        // Add 4 Prominent "FOUR / SIX" Distance Signs (Straight, Square, Fine Leg)
        CreateBoundaryDistanceSign(boundaryRoot.transform, new Vector3(0f, 0.8f, centerZ + boundaryRadius + 1.2f), "65m STRAIGHT");
        CreateBoundaryDistanceSign(boundaryRoot.transform, new Vector3(boundaryRadius + 1.2f, 0.8f, centerZ), "60m SQUARE");
        CreateBoundaryDistanceSign(boundaryRoot.transform, new Vector3(-(boundaryRadius + 1.2f), 0.8f, centerZ), "60m SQUARE");
        CreateBoundaryDistanceSign(boundaryRoot.transform, new Vector3(0f, 0.8f, centerZ - (boundaryRadius + 1.2f)), "65m BEHIND");
    }

    private void CreateBoundaryDistanceSign(Transform parent, Vector3 pos, string label)
    {
        GameObject sign = GameObject.CreatePrimitive(PrimitiveType.Cube);
        sign.name = $"Sign_{label}";
        sign.transform.SetParent(parent, false);
        sign.transform.position = pos;
        sign.transform.rotation = Quaternion.LookRotation(new Vector3(0f, 0f, 10.06f) - pos);
        sign.transform.localScale = new Vector3(3.5f, 1.4f, 0.3f);
        sign.GetComponent<Renderer>().sharedMaterial = CreateEmissiveMaterial("Sign_Emissive", new Color(0.9f, 0.5f, 0f), new Color(2.5f, 1.2f, 0f)); // Bright Gold
        Destroy(sign.GetComponent<Collider>());
    }

    private void BuildSightScreens(Transform parent, Material screenMat, Material pylonMat)
    {
        GameObject screensRoot = new GameObject("Sight_Screens");
        screensRoot.transform.SetParent(parent, false);

        float centerZ = 10.06f;
        float screenDist = boundaryRadius + 3.5f;

        // 1. Sight Screen behind Bowler (Straight down ground: Z ~ 68m)
        CreateSingleSightScreen(screensRoot.transform, new Vector3(0f, 4.5f, centerZ + screenDist), Quaternion.Euler(0f, 180f, 0f), screenMat, pylonMat);

        // 2. Sight Screen behind Batsman (Fine leg / wicketkeeper end: Z ~ -48m)
        CreateSingleSightScreen(screensRoot.transform, new Vector3(0f, 4.5f, centerZ - screenDist), Quaternion.Euler(0f, 0f, 0f), screenMat, pylonMat);
    }

    private void CreateSingleSightScreen(Transform parent, Vector3 pos, Quaternion rot, Material faceMat, Material frameMat)
    {
        GameObject screen = new GameObject("White_SightScreen");
        screen.transform.SetParent(parent, false);
        screen.transform.position = pos;
        screen.transform.rotation = rot;

        // White Slat Screen Face (14m wide, 8m tall)
        GameObject face = GameObject.CreatePrimitive(PrimitiveType.Cube);
        face.name = "Screen_Face";
        face.transform.SetParent(screen.transform, false);
        face.transform.localScale = new Vector3(14.0f, 8.0f, 0.5f);
        face.GetComponent<Renderer>().sharedMaterial = faceMat;
        Destroy(face.GetComponent<Collider>());

        // Steel Frame Pillars
        for (int p = -1; p <= 1; p += 2)
        {
            GameObject pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pillar.transform.SetParent(screen.transform, false);
            pillar.transform.localPosition = new Vector3(p * 6.5f, -0.5f, -0.3f);
            pillar.transform.localScale = new Vector3(0.5f, 4.5f, 0.5f);
            pillar.GetComponent<Renderer>().sharedMaterial = frameMat;
            Destroy(pillar.GetComponent<Collider>());
        }
    }

    private void BuildGrandstandsAndRoof(Transform parent, Material concreteMat, Material crowdMat, Material roofMat, Material trussMat, Material ledMat)
    {
        GameObject standsRoot = new GameObject("Stadium_Grandstands");
        standsRoot.transform.SetParent(parent, false);

        float centerZ = 10.06f;
        int standSegments = 32;
        float angleStep = 360f / standSegments;

        for (int i = 0; i < standSegments; i++)
        {
            float angleDeg = i * angleStep;
            float angleRad = angleDeg * Mathf.Deg2Rad;
            Quaternion segmentRot = Quaternion.Euler(0f, angleDeg, 0f);

            // 1. Lower Tier Stand (Inclined stadium bowl: R: 66m -> 78m)
            Vector3 lowerPos = new Vector3(Mathf.Sin(angleRad) * 71f, 4.0f, centerZ + Mathf.Cos(angleRad) * 71f);
            GameObject lowerStand = GameObject.CreatePrimitive(PrimitiveType.Cube);
            lowerStand.name = $"LowerStand_{i}";
            lowerStand.transform.SetParent(standsRoot.transform, false);
            lowerStand.transform.position = lowerPos;
            lowerStand.transform.rotation = segmentRot;
            lowerStand.transform.localScale = new Vector3(14.5f, 7.5f, 13f);
            lowerStand.GetComponent<Renderer>().sharedMaterial = crowdMat;
            Destroy(lowerStand.GetComponent<Collider>());

            // 2. Middle LED Ribbon Display Tier
            Vector3 ribbonPos = new Vector3(Mathf.Sin(angleRad) * 78.5f, 8.8f, centerZ + Mathf.Cos(angleRad) * 78.5f);
            GameObject ribbon = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ribbon.name = $"LED_Ribbon_{i}";
            ribbon.transform.SetParent(standsRoot.transform, false);
            ribbon.transform.position = ribbonPos;
            ribbon.transform.rotation = segmentRot;
            ribbon.transform.localScale = new Vector3(16f, 1.4f, 0.4f);
            ribbon.GetComponent<Renderer>().sharedMaterial = ledMat;
            Destroy(ribbon.GetComponent<Collider>());

            // 3. Upper Tier Stand (Massive crowd grandstand: R: 80m -> 100m)
            Vector3 upperPos = new Vector3(Mathf.Sin(angleRad) * 90f, 18.0f, centerZ + Mathf.Cos(angleRad) * 90f);
            GameObject upperStand = GameObject.CreatePrimitive(PrimitiveType.Cube);
            upperStand.name = $"UpperStand_{i}";
            upperStand.transform.SetParent(standsRoot.transform, false);
            upperStand.transform.position = upperPos;
            upperStand.transform.rotation = segmentRot;
            upperStand.transform.localScale = new Vector3(18f, 17.0f, 22f);
            upperStand.GetComponent<Renderer>().sharedMaterial = crowdMat;
            Destroy(upperStand.GetComponent<Collider>());

            // 4. Cantilever Roof Canopy
            Vector3 roofPos = new Vector3(Mathf.Sin(angleRad) * 86f, stadiumRoofHeight, centerZ + Mathf.Cos(angleRad) * 86f);
            GameObject roofSection = GameObject.CreatePrimitive(PrimitiveType.Cube);
            roofSection.name = $"RoofCanopy_{i}";
            roofSection.transform.SetParent(standsRoot.transform, false);
            roofSection.transform.position = roofPos;
            roofSection.transform.rotation = segmentRot * Quaternion.Euler(7f, 0f, 0f);
            roofSection.transform.localScale = new Vector3(20.5f, 1.3f, 30f);
            roofSection.GetComponent<Renderer>().sharedMaterial = roofMat;
            Destroy(roofSection.GetComponent<Collider>());

            // 5. Roof Steel Support Columns
            Vector3 trussPos = new Vector3(Mathf.Sin(angleRad) * 100f, 20.0f, centerZ + Mathf.Cos(angleRad) * 100f);
            GameObject truss = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            truss.name = $"RoofPylon_{i}";
            truss.transform.SetParent(standsRoot.transform, false);
            truss.transform.position = trussPos;
            truss.transform.localScale = new Vector3(0.9f, 18.0f, 0.9f);
            truss.GetComponent<Renderer>().sharedMaterial = trussMat;
            Destroy(truss.GetComponent<Collider>());
        }
    }

    private void BuildJumbotrons(Transform parent, Material displayMat)
    {
        GameObject screenRoot = new GameObject("Scoreboard_Jumbotrons");
        screenRoot.transform.SetParent(parent, false);

        float centerZ = 10.06f;

        // Screen 1: Mid-Wicket Stand (+X)
        CreateJumbotron(screenRoot.transform, "Jumbotron_MidWicket", new Vector3(80f, 24f, centerZ + 30f), Quaternion.Euler(15f, -115f, 0f), displayMat);

        // Screen 2: Extra Cover Stand (-X)
        CreateJumbotron(screenRoot.transform, "Jumbotron_ExtraCover", new Vector3(-80f, 24f, centerZ + 30f), Quaternion.Euler(15f, 115f, 0f), displayMat);

        // Screen 3: Straight Pavilion Main Scoreboard (clearly readable from batsman's crease!)
        Vector3 straightPos = new Vector3(22f, 18f, centerZ + 66f);
        Quaternion straightRot = Quaternion.LookRotation(straightPos - new Vector3(0f, 2f, 1.22f));
        CreateJumbotron(screenRoot.transform, "Main_Scoreboard_Jumbotron", straightPos, straightRot, displayMat);
    }

    private void CreateJumbotron(Transform parent, string name, Vector3 position, Quaternion rotation, Material displayMat)
    {
        GameObject jumbotron = new GameObject(name);
        jumbotron.transform.SetParent(parent, false);
        jumbotron.transform.position = position;
        jumbotron.transform.rotation = rotation;

        // Frame
        GameObject frame = GameObject.CreatePrimitive(PrimitiveType.Cube);
        frame.name = "Frame";
        frame.transform.SetParent(jumbotron.transform, false);
        frame.transform.localScale = new Vector3(22f, 11f, 1.2f);
        frame.GetComponent<Renderer>().sharedMaterial = CreateLitMaterial("Screen_Frame", Color.black, 0.5f);
        Destroy(frame.GetComponent<Collider>());

        // Display Face
        GameObject screen = GameObject.CreatePrimitive(PrimitiveType.Quad);
        screen.name = "Screen_Face";
        screen.transform.SetParent(jumbotron.transform, false);
        screen.transform.localPosition = new Vector3(0f, 0f, -0.61f);
        screen.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        screen.transform.localScale = new Vector3(20f, 9.5f, 1f);
        screen.GetComponent<Renderer>().sharedMaterial = displayMat;
        Destroy(screen.GetComponent<Collider>());
    }

    private void BuildFloodlightTowers(Transform parent, Material pylonMat, Material emissiveLightMat)
    {
        GameObject lightTowersRoot = new GameObject("Floodlight_Towers");
        lightTowersRoot.transform.SetParent(parent, false);

        float centerZ = 10.06f;
        float towerDist = 68f;
        float towerHeight = 48f;

        Vector3[] towerPositions = new Vector3[]
        {
            new Vector3( towerDist, 0f, centerZ + 50f),
            new Vector3(-towerDist, 0f, centerZ + 50f),
            new Vector3( towerDist, 0f, centerZ - 50f),
            new Vector3(-towerDist, 0f, centerZ - 50f),
            new Vector3( 0f,        0f, centerZ + 72f)
        };

        for (int i = 0; i < towerPositions.Length; i++)
        {
            Vector3 basePos = towerPositions[i];
            Vector3 headPos = new Vector3(basePos.x, towerHeight, basePos.z);
            Vector3 lookTarget = new Vector3(0f, 0f, centerZ);

            GameObject tower = new GameObject($"Floodlight_Tower_{i + 1}");
            tower.transform.SetParent(lightTowersRoot.transform, false);

            // 1. High-Mast Steel Pylon
            GameObject pylon = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pylon.name = "Pylon_Mast";
            pylon.transform.SetParent(tower.transform, false);
            pylon.transform.position = new Vector3(basePos.x, towerHeight * 0.5f, basePos.z);
            pylon.transform.localScale = new Vector3(1.6f, towerHeight * 0.5f, 1.6f);
            pylon.GetComponent<Renderer>().sharedMaterial = pylonMat;
            Destroy(pylon.GetComponent<Collider>());

            // 2. Floodlight Head Lattice Frame
            GameObject head = new GameObject("Head_Frame");
            head.transform.SetParent(tower.transform, false);
            head.transform.position = headPos;
            head.transform.rotation = Quaternion.LookRotation(lookTarget - headPos);

            GameObject chassis = GameObject.CreatePrimitive(PrimitiveType.Cube);
            chassis.transform.SetParent(head.transform, false);
            chassis.transform.localScale = new Vector3(12f, 6.5f, 0.8f);
            chassis.GetComponent<Renderer>().sharedMaterial = pylonMat;
            Destroy(chassis.GetComponent<Collider>());

            // 3. Glowing Lamp Bank
            GameObject lampFace = GameObject.CreatePrimitive(PrimitiveType.Quad);
            lampFace.transform.SetParent(head.transform, false);
            lampFace.transform.localPosition = new Vector3(0f, 0f, 0.42f);
            lampFace.transform.localScale = new Vector3(11.2f, 5.8f, 1f);
            lampFace.GetComponent<Renderer>().sharedMaterial = emissiveLightMat;
            Destroy(lampFace.GetComponent<Collider>());

            // 4. Spot Light
            GameObject spotLightObj = new GameObject("SpotBeam");
            spotLightObj.transform.SetParent(head.transform, false);
            Light spot = spotLightObj.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.range = 180f;
            spot.spotAngle = 75f;
            spot.innerSpotAngle = 55f;
            spot.intensity = 6.5f;
            spot.color = floodlightColor;
            spot.shadows = LightShadows.None;
        }
    }

    private void Build5DedicatedBrightLights(Transform parent)
    {
        GameObject lightsGroup = new GameObject("--- 5_DEDICATED_BRIGHT_LIGHTS ---");
        lightsGroup.transform.SetParent(parent, false);

        // Light 1: Overhead 22-Yard Pitch Corridor Downlight
        GameObject l1Obj = new GameObject("Light_1_PitchCorridor_Overhead");
        l1Obj.transform.SetParent(lightsGroup.transform, false);
        l1Obj.transform.position = new Vector3(0f, 32f, 10.06f);
        l1Obj.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        Light l1 = l1Obj.AddComponent<Light>();
        l1.type = LightType.Spot;
        l1.range = 70f;
        l1.spotAngle = 90f;
        l1.innerSpotAngle = 65f;
        l1.intensity = 5.5f;
        l1.color = floodlightColor;
        l1.shadows = LightShadows.None;

        // Light 2: Batsman Crease Key Spotlight
        GameObject l2Obj = new GameObject("Light_2_BatsmanCrease_Spotlight");
        l2Obj.transform.SetParent(lightsGroup.transform, false);
        l2Obj.transform.position = new Vector3(2.5f, 16f, -3.5f);
        l2Obj.transform.rotation = Quaternion.Euler(55f, -20f, 0f);
        Light l2 = l2Obj.AddComponent<Light>();
        l2.type = LightType.Spot;
        l2.range = 45f;
        l2.spotAngle = 70f;
        l2.innerSpotAngle = 50f;
        l2.intensity = 4.8f;
        l2.color = Color.white;
        l2.shadows = LightShadows.None;

        // Light 3: Bowler Crease Key Spotlight
        GameObject l3Obj = new GameObject("Light_3_BowlerCrease_Spotlight");
        l3Obj.transform.SetParent(lightsGroup.transform, false);
        l3Obj.transform.position = new Vector3(-2.5f, 16f, 25f);
        l3Obj.transform.rotation = Quaternion.Euler(55f, 160f, 0f);
        Light l3 = l3Obj.AddComponent<Light>();
        l3.type = LightType.Spot;
        l3.range = 45f;
        l3.spotAngle = 70f;
        l3.innerSpotAngle = 50f;
        l3.intensity = 4.8f;
        l3.color = Color.white;
        l3.shadows = LightShadows.None;

        // Light 4: Main Stadium Directional Floodlight
        GameObject l4Obj = new GameObject("Light_4_MainStadium_DirectionalFlood");
        l4Obj.transform.SetParent(lightsGroup.transform, false);
        l4Obj.transform.rotation = Quaternion.Euler(62f, -35f, 0f);
        Light l4 = l4Obj.AddComponent<Light>();
        l4.type = LightType.Directional;
        l4.intensity = 2.4f;
        l4.color = new Color(0.97f, 0.98f, 1.0f);
        l4.shadows = LightShadows.Soft;

        // Light 5: 360-Degree Outfield Soft Fill
        GameObject l5Obj = new GameObject("Light_5_Outfield_SoftFill");
        l5Obj.transform.SetParent(lightsGroup.transform, false);
        l5Obj.transform.position = new Vector3(0f, 38f, 10.06f);
        Light l5 = l5Obj.AddComponent<Light>();
        l5.type = LightType.Point;
        l5.range = 140f;
        l5.intensity = 3.5f;
        l5.color = new Color(0.92f, 0.96f, 1.0f);
        l5.shadows = LightShadows.None;
    }

    private void ConfigureDuskLighting()
    {
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.42f, 0.48f, 0.58f);
        RenderSettings.ambientEquatorColor = new Color(0.38f, 0.42f, 0.48f);
        RenderSettings.ambientGroundColor = new Color(0.24f, 0.34f, 0.22f);
    }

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

            vertices[vInner] = new Vector3(sin * innerRadius, yOffset, 10.06f + cos * innerRadius);
            vertices[vOuter] = new Vector3(sin * outerRadius, yOffset, 10.06f + cos * outerRadius);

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

    private Material CreateLitMaterial(string name, Color color, float smoothness)
    {
        Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
        if (litShader == null) litShader = Shader.Find("Standard");

        Material mat = new Material(litShader);
        mat.name = name;
        mat.color = color;
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        return mat;
    }

    private Material CreateEmissiveMaterial(string name, Color baseColor, Color emissiveColor)
    {
        Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
        if (litShader == null) litShader = Shader.Find("Standard");

        Material mat = new Material(litShader);
        mat.name = name;
        mat.color = baseColor;
        if (mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emissiveColor);
        }
        return mat;
    }
}
