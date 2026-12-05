using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds distinct sculpted 3D humanoid cricket fielders (zero Unity primitives)
/// matching the fielding team's sky-blue & royal-blue cricket kit with varied heights,
/// skin tones, hairstyles, sun caps, and sporty sunglasses.
/// </summary>
public static class FielderVisualBuilder
{
    public struct FielderRigRefs
    {
        public Transform root;
        public Transform pelvis;
        public Transform spine;
        public Transform head;
        public Transform leftShoulder, leftElbow, leftHand;
        public Transform rightShoulder, rightElbow, rightHand;
        public Transform leftHip, leftKnee;
        public Transform rightHip, rightKnee;
        public Transform handSocket;
    }

    public struct PlayerAppearance
    {
        public float heightScale;
        public Color skinTone;
        public Color hairColor;
        public bool wearSunCap;
        public bool wearSunglasses;
    }

    private static Texture2D _sharedJerseyTex;
    private static Material _sharedJerseyMat;
    private static Material _sharedSleeveMat;
    private static Material _sharedTrouserMat;
    private static Material _sharedShoeWhiteMat;
    private static Material _sharedShoeAccentMat;
    private static Material _sharedCapMat;
    private static Material _sharedGlassesMat;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticCache()
    {
        _sharedJerseyTex = null;
        _sharedJerseyMat = null;
        _sharedSleeveMat = null;
        _sharedTrouserMat = null;
        _sharedShoeWhiteMat = null;
        _sharedShoeAccentMat = null;
        _sharedCapMat = null;
        _sharedGlassesMat = null;
    }

    public static FielderRigRefs BuildFielder(Transform parent, int playerIndex, PlayerAppearance appearance)
    {
        EnsureSharedMaterials();

        var refs = new FielderRigRefs();
        Material skinMat = CreateLitMat($"Fielder_Skin_{playerIndex}", appearance.skinTone, null, 0.25f, 0.0f);
        Material hairMat = CreateLitMat($"Fielder_Hair_{playerIndex}", appearance.hairColor, null, 0.14f, 0.0f);

        GameObject rootObj = new GameObject($"Fielder_Rig_{playerIndex}");
        rootObj.transform.SetParent(parent, false);
        rootObj.transform.localScale = Vector3.one * appearance.heightScale;
        refs.root = rootObj.transform;

        // 1. Pelvis & Spine/Torso
        refs.pelvis = CreateJoint("Pelvis", refs.root, new Vector3(0f, 0.94f, 0f));
        CreateMesh("Pelvis_Mesh", refs.pelvis, Vector3.zero, BuildLoftedTube(new (float y, float rx, float rz, float zOff)[] {
            (-0.08f, 0.148f, 0.104f,  0.000f),
            ( 0.00f, 0.162f, 0.114f, -0.004f),
            ( 0.08f, 0.146f, 0.102f,  0.002f)
        }, 16, true, true), _sharedTrouserMat);

        refs.spine = CreateJoint("Spine", refs.pelvis, new Vector3(0f, 0.07f, 0f));
        CreateMesh("Torso_Jersey", refs.spine, Vector3.zero, BuildLoftedTube(new (float y, float rx, float rz, float zOff)[] {
            (-0.02f, 0.142f, 0.098f, 0.000f),
            ( 0.12f, 0.140f, 0.096f, 0.005f),
            ( 0.26f, 0.166f, 0.114f, 0.010f),
            ( 0.38f, 0.192f, 0.124f, 0.014f),
            ( 0.47f, 0.208f, 0.116f, 0.008f),
            ( 0.54f, 0.068f, 0.068f, 0.004f)
        }, 18, true, true), _sharedJerseyMat);

        // 2. Neck, Head, Hair, Optional Sun Cap & Sunglasses (NO helmet/pads for outfielders)
        refs.head = CreateJoint("Head", refs.spine, new Vector3(0f, 0.58f, 0.006f));
        CreateMesh("Neck", refs.head, new Vector3(0f, -0.06f, 0f), BuildLoftedTube(new (float y, float rx, float rz, float zOff)[] {
            (0.00f, 0.060f, 0.060f, 0f),
            (0.07f, 0.056f, 0.058f, 0f)
        }, 12, false, false), skinMat);

        CreateMesh("Head_Sculpt", refs.head, Vector3.zero, BuildLoftedTube(new (float y, float rx, float rz, float zOff)[] {
            (-0.02f, 0.036f, 0.042f, 0.022f),
            ( 0.02f, 0.066f, 0.076f, 0.014f),
            ( 0.08f, 0.082f, 0.096f, 0.006f),
            ( 0.14f, 0.084f, 0.100f, 0.000f),
            ( 0.20f, 0.044f, 0.052f, -0.006f)
        }, 16, true, true), skinMat);

        // Hair cap
        CreateMesh("Hair_Cap", refs.head, new Vector3(0f, 0.125f, -0.014f),
            BuildEllipsoid(0.086f, 0.072f, 0.094f, 12, 8), hairMat);

        if (appearance.wearSunCap)
        {
            CreateMesh("SunCap_Crown", refs.head, new Vector3(0f, 0.145f, -0.004f),
                BuildEllipsoid(0.094f, 0.062f, 0.104f, 14, 8), _sharedCapMat);
            CreateMesh("SunCap_Brim", refs.head, new Vector3(0f, 0.128f, 0.098f),
                BuildEllipsoid(0.088f, 0.010f, 0.062f, 12, 6), _sharedCapMat);
        }

        if (appearance.wearSunglasses)
        {
            CreateMesh("Sunglasses_Visor", refs.head, new Vector3(0f, 0.094f, 0.094f),
                BuildEllipsoid(0.076f, 0.018f, 0.020f, 12, 6), _sharedGlassesMat);
        }

        // 3. Arms (Half-sleeve jersey + bare athletic hands, NO batting/keeping gloves)
        BuildArm(refs.spine, true, skinMat, out refs.leftShoulder, out refs.leftElbow, out refs.leftHand);
        BuildArm(refs.spine, false, skinMat, out refs.rightShoulder, out refs.rightElbow, out refs.rightHand);

        GameObject sock = new GameObject("HandSocket");
        sock.transform.SetParent(refs.rightHand, false);
        sock.transform.localPosition = new Vector3(0f, -0.07f, 0.03f);
        refs.handSocket = sock.transform;

        // 4. Legs (Royal-blue cricket trousers + white athletic cricket shoes, NO leg pads)
        BuildLeg(refs.pelvis, true, out refs.leftHip, out refs.leftKnee);
        BuildLeg(refs.pelvis, false, out refs.rightHip, out refs.rightKnee);

        return refs;
    }

    private static void BuildArm(Transform spine, bool isLeft, Material skinMat,
        out Transform shoulder, out Transform elbow, out Transform hand)
    {
        float side = isLeft ? -1f : 1f;
        string tag = isLeft ? "L" : "R";

        shoulder = CreateJoint($"Shoulder_{tag}", spine, new Vector3(side * 0.21f, 0.44f, 0.006f));
        CreateMesh($"Sleeve_{tag}", shoulder, Vector3.zero, BuildLoftedTube(new (float y, float rx, float rz, float zOff)[] {
            ( 0.02f, 0.065f, 0.065f, 0f),
            (-0.15f, 0.055f, 0.055f, 0f)
        }, 12, true, true), _sharedSleeveMat);
        CreateMesh($"UpperArm_{tag}", shoulder, Vector3.zero, BuildLoftedTube(new (float y, float rx, float rz, float zOff)[] {
            (-0.14f, 0.047f, 0.047f, 0f),
            (-0.28f, 0.040f, 0.040f, 0f)
        }, 12, true, true), skinMat);

        elbow = CreateJoint($"Elbow_{tag}", shoulder, new Vector3(0f, -0.28f, 0f));
        CreateMesh($"Forearm_{tag}", elbow, Vector3.zero, BuildLoftedTube(new (float y, float rx, float rz, float zOff)[] {
            ( 0.01f, 0.042f, 0.042f, 0f),
            (-0.26f, 0.030f, 0.028f, 0f)
        }, 12, true, true), skinMat);

        hand = CreateJoint($"Hand_{tag}", elbow, new Vector3(0f, -0.26f, 0f));
        CreateMesh($"HandMesh_{tag}", hand, new Vector3(0f, -0.055f, 0f),
            BuildEllipsoid(0.036f, 0.062f, 0.024f, 10, 8), skinMat);
    }

    private static void BuildLeg(Transform pelvis, bool isLeft, out Transform hip, out Transform knee)
    {
        float side = isLeft ? -1f : 1f;
        string tag = isLeft ? "L" : "R";

        hip = CreateJoint($"Hip_{tag}", pelvis, new Vector3(side * 0.116f, -0.04f, 0f));
        CreateMesh($"Thigh_{tag}", hip, Vector3.zero, BuildLoftedTube(new (float y, float rx, float rz, float zOff)[] {
            ( 0.02f, 0.084f, 0.084f, 0f),
            (-0.43f, 0.062f, 0.062f, 0f)
        }, 14, true, true), _sharedTrouserMat);

        knee = CreateJoint($"Knee_{tag}", hip, new Vector3(0f, -0.43f, 0f));
        CreateMesh($"Shin_{tag}", knee, Vector3.zero, BuildLoftedTube(new (float y, float rx, float rz, float zOff)[] {
            ( 0.01f, 0.060f, 0.060f, 0f),
            (-0.42f, 0.044f, 0.044f, 0f)
        }, 12, true, true), _sharedTrouserMat);

        CreateMesh($"Shoe_White_{tag}", knee, new Vector3(0f, -0.45f, 0.050f),
            BuildEllipsoid(0.054f, 0.038f, 0.126f, 12, 8), _sharedShoeWhiteMat);
        CreateMesh($"Shoe_Accent_{tag}", knee, new Vector3(0f, -0.478f, 0.050f),
            BuildEllipsoid(0.056f, 0.014f, 0.128f, 12, 6), _sharedShoeAccentMat);
    }

    private static void EnsureSharedMaterials()
    {
        if (_sharedJerseyMat != null) return;

        _sharedJerseyTex = CreateTeamJerseyTex(256, 256);
        _sharedJerseyMat = CreateLitMat("Fielder_TeamJersey", Color.white, _sharedJerseyTex, 0.16f, 0.0f);
        _sharedSleeveMat = CreateLitMat("Fielder_TeamSleeve", new Color(0.22f, 0.60f, 0.94f), null, 0.16f, 0.0f);
        _sharedTrouserMat = CreateLitMat("Fielder_TeamTrousers", new Color(0.14f, 0.34f, 0.86f), null, 0.15f, 0.0f);
        _sharedShoeWhiteMat = CreateLitMat("Fielder_ShoeWhite", new Color(0.96f, 0.97f, 0.98f), null, 0.30f, 0.0f);
        _sharedShoeAccentMat = CreateLitMat("Fielder_ShoeRedSole", new Color(0.84f, 0.16f, 0.20f), null, 0.28f, 0.0f);
        _sharedCapMat = CreateLitMat("Fielder_SunCapBlue", new Color(0.08f, 0.22f, 0.56f), null, 0.22f, 0.0f);
        _sharedGlassesMat = CreateLitMat("Fielder_Sunglasses", new Color(0.05f, 0.08f, 0.12f), null, 0.92f, 0.65f);
    }

    private static Texture2D CreateTeamJerseyTex(int w, int h)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, true);
        Color skyBlue = new Color(0.22f, 0.60f, 0.94f);
        Color royalBlue = new Color(0.14f, 0.36f, 0.86f);
        Color orangePiping = new Color(0.95f, 0.50f, 0.14f);

        for (int y = 0; y < h; y++)
        {
            float v = (float)y / h;
            for (int x = 0; x < w; x++)
            {
                float u = (float)x / w;
                float frontU = (u > 0.5f) ? (u - 1.0f) : u;
                float absU = Mathf.Abs(frontU);
                Color c = (v > 0.72f || absU > 0.20f) ? skyBlue : royalBlue;
                if (absU > 0.195f && absU < 0.215f && v < 0.62f) c = orangePiping;
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply(true);
        return tex;
    }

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
                int a = r * ringStride + s, b = (r + 1) * ringStride + s, c = b + 1, d = a + 1;
                tris.Add(a); tris.Add(b); tris.Add(c);
                tris.Add(a); tris.Add(c); tris.Add(d);
            }
        }

        if (capBottom)
        {
            int cIdx = verts.Count;
            verts.Add(new Vector3(0f, rings[0].y, rings[0].zOff));
            uvs.Add(new Vector2(0.5f, 0f));
            for (int s = 0; s < radialSegs; s++) { tris.Add(cIdx); tris.Add(s + 1); tris.Add(s); }
        }
        if (capTop)
        {
            int last = (rings.Length - 1) * ringStride;
            int cIdx = verts.Count;
            verts.Add(new Vector3(0f, rings[rings.Length - 1].y, rings[rings.Length - 1].zOff));
            uvs.Add(new Vector2(0.5f, 1f));
            for (int s = 0; s < radialSegs; s++) { tris.Add(cIdx); tris.Add(last + s); tris.Add(last + s + 1); }
        }

        Mesh m = new Mesh();
        m.SetVertices(verts); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
        m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }

    private static Mesh BuildEllipsoid(float rx, float ry, float rz, int lonSegs, int latSegs)
    {
        var verts = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();
        for (int lat = 0; lat <= latSegs; lat++)
        {
            float phi = ((float)lat / latSegs) * Mathf.PI;
            for (int lon = 0; lon <= lonSegs; lon++)
            {
                float theta = ((float)lon / lonSegs) * Mathf.PI * 2f;
                verts.Add(new Vector3(Mathf.Sin(theta) * Mathf.Sin(phi) * rx, Mathf.Cos(phi) * ry, Mathf.Cos(theta) * Mathf.Sin(phi) * rz));
                uvs.Add(new Vector2((float)lon / lonSegs, (float)lat / latSegs));
            }
        }
        int stride = lonSegs + 1;
        for (int lat = 0; lat < latSegs; lat++)
        {
            for (int lon = 0; lon < lonSegs; lon++)
            {
                int a = lat * stride + lon, b = (lat + 1) * stride + lon, c = b + 1, d = a + 1;
                tris.Add(a); tris.Add(b); tris.Add(c);
                tris.Add(a); tris.Add(c); tris.Add(d);
            }
        }
        Mesh m = new Mesh();
        m.SetVertices(verts); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
        m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }

    private static Transform CreateJoint(string name, Transform parent, Vector3 localPos)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;
        return obj.transform;
    }

    private static void CreateMesh(string name, Transform parent, Vector3 localPos, Mesh mesh, Material mat)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;
        obj.AddComponent<MeshFilter>().sharedMesh = mesh;
        obj.AddComponent<MeshRenderer>().sharedMaterial = mat;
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
