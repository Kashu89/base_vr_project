using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Builds a sculpted, anatomically contoured MS Dhoni style 3D Wicket Keeper
/// matching the reference image (zero Unity primitives):
/// - Sculpted face with painted eyes/brows/lips/stubble, warm skin PBR, medium-long dark hair
/// - Royal-blue helmet with circular crest emblem, curved peak, and shadow-free dark wire grille
/// - Sky-blue & royal-blue India jersey with orange piping, chest crest & matching royal-blue trousers
/// - Sky-blue ribbed wicket-keeping leg pads with knee rolls & rear straps
/// - White cricket shoes with red sole accents & white-and-blue padded keeping gloves
/// </summary>
public static class MSDhoniKeeperBuilder
{
    public struct KeeperRigRefs
    {
        public Transform root;
        public Transform pelvis;
        public Transform spine;
        public Transform chest;
        public Transform neck;
        public Transform head;

        public Transform leftShoulder, leftElbow, leftHand;
        public Transform rightShoulder, rightElbow, rightHand;
        public Transform leftHip, leftKnee, leftAnkle;
        public Transform rightHip, rightKnee, rightAnkle;
    }

    public static KeeperRigRefs Build(Transform parent)
    {
        var refs = new KeeperRigRefs();

        Transform old = parent.Find("MSDhoni_Keeper_Rig");
        if (old != null) Object.Destroy(old.gameObject);

        // High-detail procedural textures matching the reference image
        Texture2D faceTex = CreateFaceTexture(256, 256);
        Texture2D jerseyTex = CreateIndiaJerseyTexture(512, 512);
        Texture2D helmetTex = CreateHelmetCrestTexture(256, 256);
        Texture2D padRibTex = CreateSkyBlueRibbedPadTexture(256, 256);

        Material skinBodyMat = CreateLitMat("Dhoni_SkinBody", new Color(0.77f, 0.56f, 0.42f), null, 0.26f, 0.0f);
        Material faceMat = CreateLitMat("Dhoni_Face", Color.white, faceTex, 0.26f, 0.0f);
        Material hairMat = CreateLitMat("Dhoni_DarkHair", new Color(0.06f, 0.05f, 0.05f), null, 0.14f, 0.0f);
        Material helmetMat = CreateLitMat("Dhoni_RoyalBlueHelmet", Color.white, helmetTex, 0.72f, 0.14f);
        Material helmetSolidBlue = CreateLitMat("Dhoni_HelmetPeakBlue", new Color(0.06f, 0.20f, 0.50f), null, 0.70f, 0.14f);
        Material earStrapWhite = CreateLitMat("Dhoni_EarStrapWhite", new Color(0.92f, 0.93f, 0.95f), null, 0.25f, 0.0f);
        Material grilleMetalMat = CreateLitMat("Dhoni_WireGrille", new Color(0.20f, 0.22f, 0.25f), null, 0.78f, 0.85f);

        Material jerseyMat = CreateLitMat("Dhoni_IndiaJersey", Color.white, jerseyTex, 0.16f, 0.0f);
        Material skyBlueSleeveMat = CreateLitMat("Dhoni_SkyBlueSleeve", new Color(0.22f, 0.60f, 0.94f), null, 0.16f, 0.0f);
        Material royalBlueTrouserMat = CreateLitMat("Dhoni_RoyalBlueTrousers", new Color(0.14f, 0.34f, 0.86f), null, 0.15f, 0.0f);
        Material skyBluePadMat = CreateLitMat("Dhoni_SkyBlueRibbedPads", Color.white, padRibTex, 0.34f, 0.0f);
        Material padStrapMat = CreateLitMat("Dhoni_PadStrap", new Color(0.10f, 0.14f, 0.24f), null, 0.20f, 0.0f);
        Material shoeWhiteMat = CreateLitMat("Dhoni_ShoeWhite", new Color(0.96f, 0.97f, 0.98f), null, 0.32f, 0.0f);
        Material shoeRedAccentMat = CreateLitMat("Dhoni_ShoeRedAccent", new Color(0.84f, 0.14f, 0.18f), null, 0.30f, 0.0f);
        Material gloveWhiteMat = CreateLitMat("Dhoni_GloveWhite", new Color(0.96f, 0.97f, 0.98f), null, 0.32f, 0.0f);
        Material gloveBlueMat = CreateLitMat("Dhoni_GloveBlue", new Color(0.12f, 0.46f, 0.92f), null, 0.32f, 0.0f);

        GameObject rootObj = new GameObject("MSDhoni_Keeper_Rig");
        rootObj.transform.SetParent(parent, false);
        refs.root = rootObj.transform;

        // 1. Pelvis & Royal-Blue Trousers Base
        refs.pelvis = CreateJoint("Pelvis", refs.root, new Vector3(0f, 0.94f, 0f));
        CreateMesh("Pelvis_Mesh", refs.pelvis, Vector3.zero, BuildLoftedTube(new (float y, float rx, float rz, float zOff)[] {
            (-0.09f, 0.152f, 0.106f,  0.000f),
            ( 0.00f, 0.166f, 0.116f, -0.004f),
            ( 0.08f, 0.148f, 0.104f,  0.002f)
        }, 22, true, true), royalBlueTrouserMat);

        // 2. Spine & Seamless Athletic Torso (Sky-Blue & Royal-Blue India Jersey)
        refs.spine = CreateJoint("Spine", refs.pelvis, new Vector3(0f, 0.07f, 0f));
        refs.chest = CreateJoint("Chest", refs.spine, new Vector3(0f, 0.16f, 0f));

        CreateMesh("Torso_IndiaJersey", refs.spine, Vector3.zero, BuildLoftedTube(new (float y, float rx, float rz, float zOff)[] {
            (-0.02f, 0.144f, 0.100f, 0.000f),
            ( 0.10f, 0.140f, 0.096f, 0.006f),
            ( 0.22f, 0.162f, 0.114f, 0.012f),
            ( 0.34f, 0.194f, 0.128f, 0.016f),
            ( 0.44f, 0.214f, 0.120f, 0.010f),
            ( 0.50f, 0.140f, 0.092f, 0.004f),
            ( 0.53f, 0.068f, 0.068f, 0.004f)
        }, 28, true, true), jerseyMat);

        // Collared jersey V-neck
        CreateMesh("Jersey_Collar", refs.chest, new Vector3(0f, 0.355f, 0.004f), BuildLoftedTube(new (float y, float rx, float rz, float zOff)[] {
            (0.00f, 0.088f, 0.086f, 0.000f),
            (0.034f, 0.078f, 0.078f, 0.002f)
        }, 20, false, false), royalBlueTrouserMat);

        // 3. Neck, Sculpted MS Dhoni Head, Medium-Long Dark Hair & Royal-Blue Helmet + Shadow-Free Wire Grille
        refs.neck = CreateJoint("Neck", refs.chest, new Vector3(0f, 0.365f, 0.004f));
        CreateMesh("Neck_Mesh", refs.neck, Vector3.zero, BuildLoftedTube(new (float y, float rx, float rz, float zOff)[] {
            (0.00f, 0.062f, 0.062f, 0.000f),
            (0.05f, 0.058f, 0.060f, 0.003f),
            (0.095f, 0.060f, 0.062f, 0.006f)
        }, 16, true, true), skinBodyMat);

        refs.head = CreateJoint("Head", refs.neck, new Vector3(0f, 0.095f, 0.006f));
        BuildHeadHairAndHelmet(refs.head, faceMat, skinBodyMat, hairMat, helmetMat, helmetSolidBlue, earStrapWhite, grilleMetalMat);

        // 4. Arms (Sky-Blue Half-Sleeves, Muscular Forearms, White & Blue Padded Keeping Gloves)
        BuildArm(refs.chest, true, skyBlueSleeveMat, skinBodyMat, gloveWhiteMat, gloveBlueMat,
            out refs.leftShoulder, out refs.leftElbow, out refs.leftHand);
        BuildArm(refs.chest, false, skyBlueSleeveMat, skinBodyMat, gloveWhiteMat, gloveBlueMat,
            out refs.rightShoulder, out refs.rightElbow, out refs.rightHand);

        // 5. Legs (Royal-Blue Trousers, Sky-Blue Ribbed Leg Pads, White Shoes with Red Accents)
        BuildLeg(refs.pelvis, true, royalBlueTrouserMat, skyBluePadMat, padStrapMat, shoeWhiteMat, shoeRedAccentMat,
            out refs.leftHip, out refs.leftKnee, out refs.leftAnkle);
        BuildLeg(refs.pelvis, false, royalBlueTrouserMat, skyBluePadMat, padStrapMat, shoeWhiteMat, shoeRedAccentMat,
            out refs.rightHip, out refs.rightKnee, out refs.rightAnkle);

        return refs;
    }

    private static void BuildHeadHairAndHelmet(
        Transform head,
        Material faceMat,
        Material skinMat,
        Material hairMat,
        Material helmetCrestMat,
        Material helmetBlueMat,
        Material earStrapMat,
        Material grilleMat)
    {
        // Anatomically sculpted head with painted facial features texture (eyes, brows, lips, jawline)
        CreateMesh("Head_Face", head, Vector3.zero, BuildLoftedTube(new (float y, float rx, float rz, float zOff)[] {
            (-0.024f, 0.036f, 0.042f, 0.026f), // Chin
            ( 0.006f, 0.064f, 0.074f, 0.018f), // Jawline
            ( 0.046f, 0.078f, 0.092f, 0.010f), // Cheeks & mouth
            ( 0.090f, 0.084f, 0.098f, 0.006f), // Eyes & bridge
            ( 0.130f, 0.086f, 0.102f, 0.002f), // Brow & forehead
            ( 0.175f, 0.076f, 0.092f, -0.004f),// Cranium
            ( 0.205f, 0.042f, 0.052f, -0.008f) // Crown
        }, 28, true, true), faceMat);

        // Subtle sculpted nose bridge
        CreateMesh("Nose", head, new Vector3(0f, 0.064f, 0.096f), BuildLoftedTube(new (float y, float rx, float rz, float zOff)[] {
            (0.000f, 0.013f, 0.015f, 0.005f),
            (0.014f, 0.011f, 0.016f, 0.006f),
            (0.034f, 0.008f, 0.009f, 0.000f)
        }, 10, true, true), skinMat);

        // Signature MS Dhoni medium-long dark hair flowing beneath back of helmet past the nape
        CreateMesh("Hair_BackFlow", head, new Vector3(0f, 0.025f, -0.062f), BuildLoftedTube(new (float y, float rx, float rz, float zOff)[] {
            (-0.085f, 0.092f, 0.044f, -0.018f), // Flowing locks at collar/nape
            (-0.045f, 0.096f, 0.052f, -0.012f),
            ( 0.015f, 0.094f, 0.058f, -0.004f),
            ( 0.065f, 0.088f, 0.056f,  0.000f)
        }, 18, true, true), hairMat);

        // Royal-Blue Cricket Helmet Shell with circular front emblem crest
        CreateMesh("Helmet_Shell", head, new Vector3(0f, 0.098f, -0.006f), BuildLoftedTube(new (float y, float rx, float rz, float zOff)[] {
            (-0.028f, 0.096f, 0.104f, -0.024f),
            ( 0.016f, 0.104f, 0.114f, -0.012f),
            ( 0.056f, 0.108f, 0.118f,  0.000f),
            ( 0.096f, 0.098f, 0.110f, -0.004f),
            ( 0.126f, 0.068f, 0.078f, -0.008f),
            ( 0.140f, 0.024f, 0.028f, -0.008f)
        }, 28, false, true), helmetCrestMat);

        // Curved Helmet Visor / Peak
        CreateMesh("Helmet_Peak", head, new Vector3(0f, 0.132f, 0.092f),
            BuildCurvedPeak(0.102f, 0.078f, 0.013f, 16), helmetBlueMat);

        // White ear padding/chinstrap hinges on sides of helmet (matching reference)
        for (int s = -1; s <= 1; s += 2)
        {
            CreateMesh(s < 0 ? "EarPad_L" : "EarPad_R", head, new Vector3(s * 0.098f, 0.068f, -0.008f),
                BuildEllipsoid(0.014f, 0.036f, 0.024f, 10, 8), earStrapMat);
        }

        // Thin, realistic dark-metallic wire face grille (Cast Shadows = OFF so zero dark shadows over eyes!)
        float[] barHeights = { 0.088f, 0.054f, 0.020f, -0.012f };
        float[] barRadii = { 0.113f, 0.117f, 0.114f, 0.104f };
        for (int i = 0; i < barHeights.Length; i++)
        {
            MeshRenderer mr = CreateMesh($"Helmet_WireGrille_Arc_{i}", head, new Vector3(0f, barHeights[i], 0.014f),
                BuildCurvedArcTube(barRadii[i], -68f, 68f, 0.0028f, 18), grilleMat);
            mr.shadowCastingMode = ShadowCastingMode.Off;
        }

        float[] strutAngles = { -52f, -20f, 20f, 52f };
        for (int i = 0; i < strutAngles.Length; i++)
        {
            float rad = strutAngles[i] * Mathf.Deg2Rad;
            Vector3 p = new Vector3(Mathf.Sin(rad) * 0.114f, 0.038f, 0.014f + Mathf.Cos(rad) * 0.114f);
            MeshRenderer mr = CreateMesh($"Helmet_WireGrille_Strut_{i}", head, p, BuildLoftedTube(new (float y, float rx, float rz, float zOff)[] {
                (-0.052f, 0.0026f, 0.0026f, 0f),
                ( 0.052f, 0.0026f, 0.0026f, 0f)
            }, 8, true, true), grilleMat);
            mr.shadowCastingMode = ShadowCastingMode.Off;
        }
    }

    private static void BuildArm(
        Transform chest,
        bool isLeft,
        Material sleeveMat,
        Material skinMat,
        Material gloveWhiteMat,
        Material gloveBlueMat,
        out Transform shoulder,
        out Transform elbow,
        out Transform hand)
    {
        float side = isLeft ? -1f : 1f;
        string tag = isLeft ? "L" : "R";

        shoulder = CreateJoint($"Shoulder_{tag}", chest, new Vector3(side * 0.214f, 0.265f, 0.008f));

        // Sky-blue half sleeve
        CreateMesh($"Sleeve_{tag}", shoulder, Vector3.zero, BuildLoftedTube(new (float y, float rx, float rz, float zOff)[] {
            ( 0.03f, 0.068f, 0.068f, 0f),
            (-0.06f, 0.064f, 0.064f, 0f),
            (-0.15f, 0.058f, 0.058f, 0f),
            (-0.165f, 0.050f, 0.050f, 0f)
        }, 16, true, true), sleeveMat);

        CreateMesh($"BicepSkin_{tag}", shoulder, Vector3.zero, BuildLoftedTube(new (float y, float rx, float rz, float zOff)[] {
            (-0.14f, 0.049f, 0.049f, 0f),
            (-0.22f, 0.046f, 0.046f, 0f),
            (-0.28f, 0.042f, 0.042f, 0f)
        }, 14, true, true), skinMat);

        elbow = CreateJoint($"Elbow_{tag}", shoulder, new Vector3(0f, -0.28f, 0f));

        CreateMesh($"Forearm_{tag}", elbow, Vector3.zero, BuildLoftedTube(new (float y, float rx, float rz, float zOff)[] {
            ( 0.01f, 0.044f, 0.044f, 0f),
            (-0.08f, 0.046f, 0.044f, 0f),
            (-0.18f, 0.036f, 0.034f, 0f),
            (-0.26f, 0.031f, 0.028f, 0f)
        }, 14, true, true), skinMat);

        hand = CreateJoint($"Hand_{tag}", elbow, new Vector3(0f, -0.26f, 0f));

        // White-and-Blue Heavily Padded Wicket-Keeping Gloves (matching reference)
        CreateMesh($"GloveCuff_Blue_{tag}", hand, Vector3.zero, BuildLoftedTube(new (float y, float rx, float rz, float zOff)[] {
            ( 0.04f, 0.052f, 0.046f, 0.000f),
            (-0.02f, 0.056f, 0.048f, 0.004f),
            (-0.055f, 0.066f, 0.040f, 0.008f)
        }, 16, true, true), gloveBlueMat);

        CreateMesh($"GlovePalm_White_{tag}", hand, new Vector3(0f, -0.05f, 0.008f), BuildLoftedTube(new (float y, float rx, float rz, float zOff)[] {
            ( 0.00f, 0.066f, 0.036f, 0.000f),
            (-0.06f, 0.080f, 0.032f, 0.010f),
            (-0.115f, 0.076f, 0.028f, 0.014f)
        }, 16, true, true), gloveWhiteMat);

        CreateMesh($"GloveFingers_Blue_{tag}", hand, new Vector3(0f, -0.155f, 0.020f), BuildLoftedTube(new (float y, float rx, float rz, float zOff)[] {
            ( 0.00f, 0.074f, 0.028f, 0.000f),
            (-0.055f, 0.054f, 0.022f, 0.004f)
        }, 14, true, true), gloveBlueMat);

        CreateMesh($"GloveThumb_Blue_{tag}", hand, new Vector3(-side * 0.062f, -0.105f, 0.020f),
            BuildEllipsoid(0.026f, 0.050f, 0.024f, 10, 8), gloveBlueMat);
    }

    private static void BuildLeg(
        Transform pelvis,
        bool isLeft,
        Material trouserMat,
        Material skyBluePadMat,
        Material strapMat,
        Material shoeWhiteMat,
        Material shoeRedMat,
        out Transform hip,
        out Transform knee,
        out Transform ankle)
    {
        float side = isLeft ? -1f : 1f;
        string tag = isLeft ? "L" : "R";

        hip = CreateJoint($"Hip_{tag}", pelvis, new Vector3(side * 0.118f, -0.04f, 0f));
        CreateMesh($"Thigh_{tag}", hip, Vector3.zero, BuildLoftedTube(new (float y, float rx, float rz, float zOff)[] {
            ( 0.02f, 0.086f, 0.086f, 0.000f),
            (-0.14f, 0.082f, 0.084f, 0.004f),
            (-0.30f, 0.070f, 0.072f, 0.002f),
            (-0.43f, 0.062f, 0.064f, 0.000f)
        }, 16, true, true), trouserMat);

        knee = CreateJoint($"Knee_{tag}", hip, new Vector3(0f, -0.43f, 0f));
        CreateMesh($"Shin_{tag}", knee, Vector3.zero, BuildLoftedTube(new (float y, float rx, float rz, float zOff)[] {
            ( 0.01f, 0.060f, 0.060f, 0.000f),
            (-0.16f, 0.056f, 0.058f, -0.006f),
            (-0.34f, 0.046f, 0.048f, -0.004f),
            (-0.42f, 0.042f, 0.044f,  0.000f)
        }, 14, true, true), trouserMat);

        // Sky-Blue Ribbed Wicket-Keeping Leg Pad (matching reference image!)
        CreateMesh($"LegPad_SkyBlue_{tag}", knee, new Vector3(0f, 0f, 0.042f), BuildLoftedTube(new (float y, float rx, float rz, float zOff)[] {
            ( 0.120f, 0.074f, 0.036f, -0.006f),
            ( 0.060f, 0.086f, 0.044f,  0.004f),
            ( 0.000f, 0.092f, 0.050f,  0.010f),
            (-0.070f, 0.086f, 0.046f,  0.008f),
            (-0.200f, 0.082f, 0.044f,  0.006f),
            (-0.340f, 0.076f, 0.042f,  0.004f),
            (-0.395f, 0.066f, 0.034f,  0.000f)
        }, 20, true, true), skyBluePadMat);

        // Dark rear Velcro straps
        float[] strapY = { -0.05f, -0.18f, -0.31f };
        for (int i = 0; i < strapY.Length; i++)
        {
            CreateMesh($"PadStrap_{tag}_{i}", knee, new Vector3(0f, strapY[i], -0.005f), BuildLoftedTube(new (float y, float rx, float rz, float zOff)[] {
                ( 0.015f, 0.066f, 0.066f, 0f),
                (-0.015f, 0.066f, 0.066f, 0f)
            }, 14, false, false), strapMat);
        }

        ankle = CreateJoint($"Ankle_{tag}", knee, new Vector3(0f, -0.42f, 0f));
        // White cricket shoes with red sole/heel accents
        CreateMesh($"Shoe_White_{tag}", ankle, new Vector3(0f, -0.032f, 0.048f),
            BuildEllipsoid(0.056f, 0.040f, 0.128f, 14, 10), shoeWhiteMat);
        CreateMesh($"Shoe_RedSole_{tag}", ankle, new Vector3(0f, -0.060f, 0.048f),
            BuildEllipsoid(0.058f, 0.015f, 0.130f, 14, 6), shoeRedMat);
    }

    // -------------------------------------------------------------------------
    // High-Detail Procedural Textures (Face, India Jersey, Helmet Crest, Ribbed Pads)
    // -------------------------------------------------------------------------

    private static Texture2D CreateFaceTexture(int w, int h)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, true);
        Color skinBase = new Color(0.77f, 0.56f, 0.42f);
        Color skinShade = new Color(0.65f, 0.44f, 0.32f);
        Color hairDark = new Color(0.08f, 0.06f, 0.05f);
        Color stubble = new Color(0.58f, 0.42f, 0.32f);
        Color lipColor = new Color(0.64f, 0.36f, 0.32f);
        Color eyeWhite = new Color(0.94f, 0.94f, 0.93f);
        Color irisDark = new Color(0.14f, 0.09f, 0.06f);

        for (int y = 0; y < h; y++)
        {
            float v = (float)y / h; // 0 = chin, 1 = crown
            for (int x = 0; x < w; x++)
            {
                float u = (float)x / w; // In BuildLoftedTube, ang = u*2*PI, so front (+Z) is u=0 / u=1!
                // Wrap u into [-0.5, +0.5] where 0 = dead center front of face (+Z)
                float faceU = (u > 0.5f) ? (u - 1.0f) : u;
                float absU = Mathf.Abs(faceU);

                float grain = 0.96f + Mathf.PerlinNoise(x * 0.16f, y * 0.16f) * 0.07f;
                Color c = skinBase * grain;

                // Subtle jawline stubble & cheek contour
                if (v < 0.32f && absU < 0.24f)
                    c = Color.Lerp(c, stubble, 0.42f);
                if (absU > 0.26f)
                    c = Color.Lerp(c, skinShade, 0.35f);

                // Back hair cap
                if (absU > 0.30f || v > 0.78f)
                    c = hairDark;

                // Focused Eyebrows (v ~ 0.57, |faceU| in [0.03, 0.11])
                if (v > 0.55f && v < 0.59f && absU > 0.025f && absU < 0.115f)
                    c = hairDark;

                // Realistic Eyes (v ~ 0.49, |faceU| ~ 0.068)
                float dxEye = (absU - 0.068f) / 0.032f;
                float dyEye = (v - 0.49f) / 0.022f;
                float eyeDist = dxEye * dxEye + dyEye * dyEye;
                if (eyeDist < 1.0f)
                {
                    c = eyeWhite;
                    float dxIris = (absU - 0.068f) / 0.015f;
                    float dyIris = (v - 0.49f) / 0.017f;
                    if (dxIris * dxIris + dyIris * dyIris < 1.0f)
                    {
                        c = irisDark;
                        // Subtle white eye catchlight
                        if (absU > 0.063f && absU < 0.070f && v > 0.493f && v < 0.501f)
                            c = Color.white;
                    }
                }

                // Lips (v ~ 0.25, |faceU| < 0.055)
                float dxLip = absU / 0.055f;
                float dyLip = (v - 0.25f) / 0.016f;
                if (dxLip * dxLip + dyLip * dyLip < 1.0f)
                    c = lipColor;

                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply(true);
        return tex;
    }

    private static Texture2D CreateIndiaJerseyTexture(int w, int h)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, true);
        Color skyBlue = new Color(0.22f, 0.60f, 0.94f);
        Color royalBlue = new Color(0.14f, 0.36f, 0.86f);
        Color orangeAccent = new Color(0.95f, 0.50f, 0.14f);
        Color goldCrest = new Color(0.96f, 0.78f, 0.24f);

        for (int y = 0; y < h; y++)
        {
            float v = (float)y / h;
            for (int x = 0; x < w; x++)
            {
                float u = (float)x / w;
                float frontU = (u > 0.5f) ? (u - 1.0f) : u;
                float absU = Mathf.Abs(frontU);

                float fold = 0.94f + Mathf.PerlinNoise(u * 10f, v * 14f) * 0.10f;
                Color c = (v > 0.72f || absU > 0.20f) ? skyBlue : royalBlue;

                // Orange side waist piping (matching MS Dhoni jersey reference)
                if (absU > 0.195f && absU < 0.215f && v < 0.62f)
                    c = orangeAccent;

                // Circular chest crest emblem on left chest (frontU ~ +0.075, v ~ 0.70)
                float dCrest = Vector2.Distance(new Vector2(frontU, v), new Vector2(0.075f, 0.70f));
                if (dCrest < 0.032f)
                    c = (dCrest > 0.018f) ? goldCrest : royalBlue;

                // Stylized "INDIA" gold-bordered chest lettering band (|frontU| < 0.11, v in [0.54, 0.61])
                if (v > 0.54f && v < 0.61f && absU < 0.105f)
                {
                    int col = Mathf.FloorToInt((frontU + 0.105f) / 0.21f * 15f);
                    if (col % 3 != 2)
                        c = (v > 0.555f && v < 0.595f) ? orangeAccent : goldCrest;
                }

                tex.SetPixel(x, y, c * fold);
            }
        }
        tex.Apply(true);
        return tex;
    }

    private static Texture2D CreateHelmetCrestTexture(int w, int h)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, true);
        Color royalNavy = new Color(0.06f, 0.20f, 0.52f);
        Color gold = new Color(0.95f, 0.78f, 0.26f);
        Color skyInner = new Color(0.24f, 0.60f, 0.92f);

        for (int y = 0; y < h; y++)
        {
            float v = (float)y / h;
            for (int x = 0; x < w; x++)
            {
                float u = (float)x / w;
                float frontU = (u > 0.5f) ? (u - 1.0f) : u;
                Color c = royalNavy;

                // Circular front emblem crest centered at frontU = 0, v = 0.56
                float d = Vector2.Distance(new Vector2(frontU * 1.4f, v - 0.56f), Vector2.zero);
                if (d < 0.11f)
                {
                    if (d > 0.085f) c = gold;
                    else if (d > 0.045f) c = skyInner;
                    else c = gold;
                }
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply(true);
        return tex;
    }

    private static Texture2D CreateSkyBlueRibbedPadTexture(int w, int h)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, true);
        Color skyPad = new Color(0.28f, 0.68f, 0.96f);

        for (int y = 0; y < h; y++)
        {
            float v = (float)y / h;
            bool kneeSeam = (v > 0.62f && v < 0.64f) || (v > 0.74f && v < 0.76f) || (v > 0.85f && v < 0.87f);
            for (int x = 0; x < w; x++)
            {
                float u = (float)x / w;
                // Vertical cane ribs along shin
                float rib = (v < 0.62f) ? (0.88f + 0.16f * Mathf.Abs(Mathf.Sin(u * Mathf.PI * 14f))) : 1.0f;
                float shade = kneeSeam ? 0.72f : rib;
                tex.SetPixel(x, y, skyPad * shade);
            }
        }
        tex.Apply(true);
        return tex;
    }

    // -------------------------------------------------------------------------
    // Smooth Procedural Lofted Mesh Helpers (Zero Unity Primitives)
    // -------------------------------------------------------------------------

    private static Mesh BuildLoftedTube((float y, float rx, float rz, float zOff)[] rings, int radialSegs, bool capBottom, bool capTop)
    {
        var verts = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();

        int ringStride = radialSegs + 1;
        for (int r = 0; r < rings.Length; r++)
        {
            float v = (float)r / Mathf.Max(1, rings.Length - 1);
            var ring = rings[r];
            for (int s = 0; s <= radialSegs; s++)
            {
                float u = (float)s / radialSegs;
                float ang = u * Mathf.PI * 2f;
                verts.Add(new Vector3(Mathf.Sin(ang) * ring.rx, ring.y, ring.zOff + Mathf.Cos(ang) * ring.rz));
                uvs.Add(new Vector2(u, v));
            }
        }

        for (int r = 0; r < rings.Length - 1; r++)
        {
            for (int s = 0; s < radialSegs; s++)
            {
                int a = r * ringStride + s;
                int b = (r + 1) * ringStride + s;
                int c = (r + 1) * ringStride + s + 1;
                int d = r * ringStride + s + 1;
                tris.Add(a); tris.Add(b); tris.Add(c);
                tris.Add(a); tris.Add(c); tris.Add(d);
            }
        }

        if (capBottom)
        {
            int centerIdx = verts.Count;
            verts.Add(new Vector3(0f, rings[0].y, rings[0].zOff));
            uvs.Add(new Vector2(0.5f, 0f));
            for (int s = 0; s < radialSegs; s++) { tris.Add(centerIdx); tris.Add(s + 1); tris.Add(s); }
        }

        if (capTop)
        {
            int lastStart = (rings.Length - 1) * ringStride;
            int centerIdx = verts.Count;
            verts.Add(new Vector3(0f, rings[rings.Length - 1].y, rings[rings.Length - 1].zOff));
            uvs.Add(new Vector2(0.5f, 1f));
            for (int s = 0; s < radialSegs; s++) { tris.Add(centerIdx); tris.Add(lastStart + s); tris.Add(lastStart + s + 1); }
        }

        Mesh m = new Mesh();
        m.SetVertices(verts);
        m.SetUVs(0, uvs);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    private static Mesh BuildEllipsoid(float rx, float ry, float rz, int lonSegs, int latSegs)
    {
        var verts = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();

        for (int lat = 0; lat <= latSegs; lat++)
        {
            float v = (float)lat / latSegs;
            float phi = v * Mathf.PI;
            float sinPhi = Mathf.Sin(phi);
            float cosPhi = Mathf.Cos(phi);

            for (int lon = 0; lon <= lonSegs; lon++)
            {
                float u = (float)lon / lonSegs;
                float theta = u * Mathf.PI * 2f;
                verts.Add(new Vector3(Mathf.Sin(theta) * sinPhi * rx, cosPhi * ry, Mathf.Cos(theta) * sinPhi * rz));
                uvs.Add(new Vector2(u, v));
            }
        }

        int stride = lonSegs + 1;
        for (int lat = 0; lat < latSegs; lat++)
        {
            for (int lon = 0; lon < lonSegs; lon++)
            {
                int a = lat * stride + lon;
                int b = (lat + 1) * stride + lon;
                int c = (lat + 1) * stride + lon + 1;
                int d = lat * stride + lon + 1;
                tris.Add(a); tris.Add(b); tris.Add(c);
                tris.Add(a); tris.Add(c); tris.Add(d);
            }
        }

        Mesh m = new Mesh();
        m.SetVertices(verts);
        m.SetUVs(0, uvs);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    private static Mesh BuildCurvedPeak(float halfWidth, float depth, float thickness, int segs)
    {
        var verts = new List<Vector3>();
        var tris = new List<int>();

        for (int i = 0; i <= segs; i++)
        {
            float t = (float)i / segs;
            float ang = Mathf.Lerp(-65f, 65f, t) * Mathf.Deg2Rad;
            float sinA = Mathf.Sin(ang);
            float cosA = Mathf.Cos(ang);

            Vector3 backTop = new Vector3(sinA * halfWidth, thickness * 0.5f, (cosA - 1f) * 0.055f);
            Vector3 frontTop = new Vector3(sinA * halfWidth * 0.85f, -0.008f, depth * cosA);
            Vector3 backBot = backTop - Vector3.up * thickness;
            Vector3 frontBot = frontTop - Vector3.up * (thickness * 0.65f);

            verts.Add(backTop); verts.Add(frontTop); verts.Add(backBot); verts.Add(frontBot);
        }

        for (int i = 0; i < segs; i++)
        {
            int b = i * 4;
            int n = (i + 1) * 4;
            tris.Add(b + 0); tris.Add(b + 1); tris.Add(n + 1);
            tris.Add(b + 0); tris.Add(n + 1); tris.Add(n + 0);
            tris.Add(b + 2); tris.Add(n + 3); tris.Add(b + 3);
            tris.Add(b + 2); tris.Add(n + 2); tris.Add(n + 3);
            tris.Add(b + 1); tris.Add(b + 3); tris.Add(n + 3);
            tris.Add(b + 1); tris.Add(n + 3); tris.Add(n + 1);
        }

        Mesh m = new Mesh();
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    private static Mesh BuildCurvedArcTube(float arcRadius, float startDeg, float endDeg, float tubeRadius, int segs)
    {
        int sides = 8;
        var verts = new List<Vector3>();
        var tris = new List<int>();

        for (int i = 0; i <= segs; i++)
        {
            float t = (float)i / segs;
            float ang = Mathf.Lerp(startDeg, endDeg, t) * Mathf.Deg2Rad;
            Vector3 center = new Vector3(Mathf.Sin(ang) * arcRadius, 0f, Mathf.Cos(ang) * arcRadius);
            Vector3 outward = center.normalized;

            for (int s = 0; s <= sides; s++)
            {
                float phi = ((float)s / sides) * Mathf.PI * 2f;
                verts.Add(center + outward * (Mathf.Cos(phi) * tubeRadius) + Vector3.up * (Mathf.Sin(phi) * tubeRadius));
            }
        }

        int stride = sides + 1;
        for (int i = 0; i < segs; i++)
        {
            for (int s = 0; s < sides; s++)
            {
                int a = i * stride + s;
                int b = (i + 1) * stride + s;
                int c = (i + 1) * stride + s + 1;
                int d = i * stride + s + 1;
                tris.Add(a); tris.Add(b); tris.Add(c);
                tris.Add(a); tris.Add(c); tris.Add(d);
            }
        }

        Mesh m = new Mesh();
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    private static Transform CreateJoint(string name, Transform parent, Vector3 localPos)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;
        return obj.transform;
    }

    private static MeshRenderer CreateMesh(string name, Transform parent, Vector3 localPos, Mesh mesh, Material mat)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;
        obj.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer mr = obj.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        return mr;
    }

    private static Material CreateLitMat(string name, Color color, Texture2D tex, float smoothness, float metallic)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");

        Material mat = new Material(shader);
        mat.name = name;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        mat.color = color;
        if (tex != null)
        {
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            mat.mainTexture = tex;
        }
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
        return mat;
    }
}
