using UnityEngine;

/// <summary>
/// Realistic Cricket Ball Physics simulation including aerodynamic drag, 
/// Magnus effect (swing/drift), seam tilt, and bounce sound/vfx.
/// </summary>
[RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
public class BallPhysics : MonoBehaviour
{
    [Header("Ball Physical Specifications")]
    [Tooltip("Standard cricket ball mass is ~159.5 to 163 grams (0.16 kg)")]
    public float ballMass = 0.16f;
    [Tooltip("Standard cricket ball radius is ~0.036m (7.2cm diameter)")]
    public float ballRadius = 0.036f;

    [Header("Aerodynamics & Swing (Magnus Effect)")]
    [Tooltip("Air density at standard sea level (kg/m^3)")]
    public float airDensity = 1.225f;
    [Tooltip("Drag coefficient for smooth leather cricket ball (~0.30 - 0.40)")]
    public float dragCoefficient = 0.35f;
    [Tooltip("Magnus lift/swing coefficient")]
    public float magnusCoefficient = 0.000045f;
    [Tooltip("Enable Magnus lateral swing force in flight")]
    public bool enableSwingPhysics = true;

    [Header("Seam & Swing Direction")]
    [Tooltip("Current angular velocity/spin vector in rad/s")]
    public Vector3 spinAxis = Vector3.up;
    public float spinRPM = 1800f; // Typical fast bowler seam backspin ~1500-2200 RPM
    [Tooltip("If true (ReverseSwing), suppresses early swing and triggers sharp late swing in the second half of flight.")]
    public bool lateSwingOnly = false;

    [Header("Post-Bounce Seam Cut & Spin Turn")]
    [Tooltip("Lateral X velocity kick applied immediately upon pitching (Incutter, Outcutter, OffSpin, LegSpin, Googly).")]
    public float postBounceLateralVelocity = 0f;
    [Tooltip("Vertical Y bounce multiplier upon pitching (<1 = Flipper skid, >1 = TopSpin/Seam extra bounce).")]
    public float postBounceVerticalMultiplier = 1.0f;
    [Tooltip("Forward Z speed multiplier upon pitching (>1 = Flipper fast skid).")]
    public float postBounceForwardMultiplier = 1.0f;

    [Header("Audio & Effects")]
    public AudioClip pitchBounceClip;
    public AudioClip batHitClip;
    public ParticleSystem pitchDustParticles;
    public TrailRenderer ballTrail;

    private Rigidbody _rb;
    private SphereCollider _collider;
    private AudioSource _audioSource;
    private bool _hasPitched = false;
    private float _crossSectionalArea;
    private static Material _cachedLeatherMaterial;
    private static Material _cachedWhiteLeatherMaterial;
    private static Material _cachedTrailMaterial;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticCache()
    {
        _cachedLeatherMaterial = null;
        _cachedWhiteLeatherMaterial = null;
        _cachedTrailMaterial = null;
    }

    public bool HasPitched => _hasPitched;
    public Rigidbody Rb => _rb;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _collider = GetComponent<SphereCollider>();
        _audioSource = GetComponent<AudioSource>();

        if (_audioSource == null)
        {
            _audioSource = gameObject.AddComponent<AudioSource>();
            _audioSource.spatialBlend = 1.0f; // Full 3D spatial audio for VR
            _audioSource.playOnAwake = false;
        }

        ConfigurePhysicsProperties();
        ApplyLeatherVisuals();
    }

    public void ApplyLeatherVisuals()
    {
        bool isNightMatch = StadiumBuilder.Instance != null && StadiumBuilder.Instance.isNightMode;
        Renderer rend = GetComponent<Renderer>();
        if (rend != null)
        {
            rend.sharedMaterial = isNightMatch ? GetOrCreateWhiteLeatherMaterial() : GetOrCreateLeatherMaterial();
        }

        if (ballTrail == null) ballTrail = GetComponent<TrailRenderer>();
        if (ballTrail != null)
        {
            ballTrail.sharedMaterial = GetOrCreateTrailMaterial();
            ballTrail.startColor = isNightMatch ? new Color(0.95f, 0.97f, 1.0f, 0.55f) : new Color(0.85f, 0.14f, 0.10f, 0.45f);
            ballTrail.endColor = isNightMatch ? new Color(0.95f, 0.97f, 1.0f, 0.0f) : new Color(0.85f, 0.14f, 0.10f, 0.0f);
        }
    }

    /// <summary>
    /// Creates and caches a crisp White ODI/T20 match ball material for Night Mode under floodlights.
    /// </summary>
    public static Material GetOrCreateWhiteLeatherMaterial()
    {
        if (_cachedWhiteLeatherMaterial != null) return _cachedWhiteLeatherMaterial;

        int texW = 256, texH = 128;
        Texture2D whiteTex = new Texture2D(texW, texH, TextureFormat.RGBA32, true);
        Color whiteLeather = new Color(0.95f, 0.96f, 0.97f);
        Color darkSeam = new Color(0.16f, 0.18f, 0.22f);

        for (int y = 0; y < texH; y++)
        {
            float v = (float)y / texH;
            bool isSeam = Mathf.Abs(v - 0.5f) < 0.045f;
            for (int x = 0; x < texW; x++)
            {
                float grain = 0.94f + Mathf.PerlinNoise(x * 0.35f, y * 0.35f) * 0.08f;
                bool stitch = isSeam && ((x % 6) < 3) && (Mathf.Abs(v - 0.475f) < 0.012f || Mathf.Abs(v - 0.525f) < 0.012f);
                whiteTex.SetPixel(x, y, stitch ? darkSeam : whiteLeather * grain);
            }
        }
        whiteTex.Apply(true);

        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLit == null) urpLit = Shader.Find("Standard");
        Material mat = new Material(urpLit);
        mat.name = "CricketBall_WhiteODI_Mat";
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
        mat.color = Color.white;
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", whiteTex);
        mat.mainTexture = whiteTex;
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.58f);
        if (mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", new Color(0.18f, 0.19f, 0.21f)); // Subtle floodlight visibility pop
        }
        _cachedWhiteLeatherMaterial = mat;
        return _cachedWhiteLeatherMaterial;
    }

    private static Material GetOrCreateTrailMaterial()
    {
        if (_cachedTrailMaterial != null) return _cachedTrailMaterial;

        Shader trailShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (trailShader == null) trailShader = Shader.Find("Sprites/Default");
        if (trailShader == null) trailShader = Shader.Find("Universal Render Pipeline/Unlit");

        Material mat = new Material(trailShader);
        mat.name = "CricketBallTrail_Mat";
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
        _cachedTrailMaterial = mat;
        return _cachedTrailMaterial;
    }

    /// <summary>
    /// Creates and caches a realistic red leather cricket ball material with pebbled leather grain,
    /// subtle polish sheen, and a raised white-stitched equatorial seam + normal map.
    /// </summary>
    public static Material GetOrCreateLeatherMaterial()
    {
        if (_cachedLeatherMaterial != null) return _cachedLeatherMaterial;

        const int width = 512;
        const int height = 256;

        Texture2D albedoTex = new Texture2D(width, height, TextureFormat.RGBA32, true);
        albedoTex.wrapMode = TextureWrapMode.Repeat;
        albedoTex.filterMode = FilterMode.Bilinear;

        Texture2D normalTex = new Texture2D(width, height, TextureFormat.RGBA32, true, true);
        normalTex.wrapMode = TextureWrapMode.Repeat;
        normalTex.filterMode = FilterMode.Bilinear;

        float[,] heightMap = new float[width, height];

        Color deepCrimson = new Color(0.36f, 0.015f, 0.015f, 1f);
        Color cherryLeather = new Color(0.54f, 0.028f, 0.022f, 1f);
        Color stitchCream = new Color(0.86f, 0.78f, 0.66f, 1f);
        Color seamShadow = new Color(0.18f, 0.008f, 0.008f, 1f);

        for (int y = 0; y < height; y++)
        {
            float v = y / (float)(height - 1); // 0..1 from pole to pole, 0.5 = equator
            float distFromEquator = Mathf.Abs(v - 0.5f);

            for (int x = 0; x < width; x++)
            {
                float u = x / (float)(width - 1);

                // Multi-octave deterministic leather pore/pebble noise
                float n1 = Mathf.PerlinNoise(u * 24f, v * 12f);
                float n2 = Mathf.PerlinNoise(u * 72f + 13.7f, v * 36f + 5.1f);
                float grain = n1 * 0.55f + n2 * 0.45f;

                Color col = Color.Lerp(deepCrimson, cherryLeather, grain);
                float h = 0.35f + grain * 0.14f;

                // Equatorial stitched seam (central groove + 2 raised ridges + 4 rows of white stitches)
                if (distFromEquator < 0.055f)
                {
                    // Central leather join groove
                    if (distFromEquator < 0.008f)
                    {
                        col = Color.Lerp(col, seamShadow, 0.75f);
                        h = 0.18f;
                    }
                    else
                    {
                        // Raised seam lip
                        float ridge = Mathf.Sin(((distFromEquator - 0.008f) / 0.047f) * Mathf.PI);
                        h += ridge * 0.35f;

                        // 4 rows of dashed linen stitches (2 on each side of central groove)
                        bool innerRow = Mathf.Abs(distFromEquator - 0.018f) < 0.0045f;
                        bool outerRow = Mathf.Abs(distFromEquator - 0.038f) < 0.0045f;
                        if (innerRow || outerRow)
                        {
                            float stitchPhase = Mathf.Repeat(u * 56f + (outerRow ? 0.5f : 0f), 1f);
                            if (stitchPhase < 0.56f)
                            {
                                col = stitchCream;
                                h += 0.32f;
                            }
                        }
                    }
                }

                albedoTex.SetPixel(x, y, col);
                heightMap[x, y] = h;
            }
        }
        albedoTex.Apply(true);

        // Convert heightmap to tangent-space normal map
        const float bumpStrength = 3.2f;
        for (int y = 0; y < height; y++)
        {
            int yPrev = Mathf.Max(0, y - 1);
            int yNext = Mathf.Min(height - 1, y + 1);
            for (int x = 0; x < width; x++)
            {
                int xPrev = (x - 1 + width) % width;
                int xNext = (x + 1) % width;

                float dx = (heightMap[xNext, y] - heightMap[xPrev, y]) * bumpStrength;
                float dy = (heightMap[x, yNext] - heightMap[x, yPrev]) * bumpStrength;

                Vector3 n = new Vector3(-dx, -dy, 1f).normalized;
                normalTex.SetPixel(x, y, new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f));
            }
        }
        normalTex.Apply(true);

        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
        Material mat = new Material(urpLit != null ? urpLit : Shader.Find("Standard"));
        mat.name = "RealRedLeatherCricketBall_Mat";
        mat.color = Color.white;
        mat.mainTexture = albedoTex;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", albedoTex);

        if (mat.HasProperty("_BumpMap"))
        {
            mat.SetTexture("_BumpMap", normalTex);
            mat.SetFloat("_BumpScale", 1.15f);
            mat.EnableKeyword("_NORMALMAP");
        }
        if (mat.HasProperty("_Smoothness"))
        {
            mat.SetFloat("_Smoothness", 0.58f);
        }
        if (mat.HasProperty("_Metallic"))
        {
            mat.SetFloat("_Metallic", 0.04f);
        }

        _cachedLeatherMaterial = mat;
        return _cachedLeatherMaterial;
    }

    /// <summary>
    /// Configures Rigidbody and SphereCollider to exact ICC/MCC physical specs.
    /// </summary>
    public void ConfigurePhysicsProperties()
    {
        if (_rb == null) _rb = GetComponent<Rigidbody>();
        if (_collider == null) _collider = GetComponent<SphereCollider>();

        _rb.mass = ballMass;
        _rb.interpolation = RigidbodyInterpolation.Interpolate;
        _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        _rb.linearDamping = 0.05f;
        _rb.angularDamping = 0.05f;

        _collider.radius = ballRadius;
        _crossSectionalArea = Mathf.PI * ballRadius * ballRadius;
    }

    /// <summary>
    /// Launch the ball with specified velocity and spin vector.
    /// </summary>
    public void Launch(Vector3 initialVelocity, Vector3 initialSpinAxis, float rpm)
    {
        _hasPitched = false;
        _rb.isKinematic = false;
        _rb.linearVelocity = initialVelocity;

        // Convert RPM to Rad/s (1 RPM = 2*PI / 60 rad/s)
        float radPerSec = rpm * (2f * Mathf.PI / 60f);
        _rb.angularVelocity = initialSpinAxis.normalized * radPerSec;
        spinAxis = initialSpinAxis.normalized;
        spinRPM = rpm;

        if (ballTrail != null)
        {
            ballTrail.Clear();
            ballTrail.enabled = true;
        }
    }

    private void FixedUpdate()
    {
        if (_rb.isKinematic) return;

        Vector3 velocity = _rb.linearVelocity;
        float speed = velocity.magnitude;

        if (speed < 0.1f) return;

        // 1. Aerodynamic Drag Force: F_drag = -0.5 * rho * v^2 * Cd * A * v_hat
        float dragForceMag = 0.5f * airDensity * speed * speed * dragCoefficient * _crossSectionalArea;
        Vector3 dragForce = -velocity.normalized * dragForceMag;
        _rb.AddForce(dragForce, ForceMode.Force);

        // 2. Magnus Effect (Aerodynamic Swing / Drift): F_magnus = S * (omega x v)
        if (enableSwingPhysics && !_hasPitched)
        {
            float stageMultiplier = 1.0f;
            if (lateSwingOnly)
            {
                // Reverse swing: minimal early movement (Z > 11m), sharp late movement (Z <= 11m)
                stageMultiplier = transform.position.z <= 11.0f ? 2.35f : 0.15f;
            }

            Vector3 magnusForce = Vector3.Cross(_rb.angularVelocity, velocity) * (magnusCoefficient * stageMultiplier);
            _rb.AddForce(magnusForce, ForceMode.Force);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        // Check if hitting the Pitch surface
        if (collision.gameObject.CompareTag("Pitch") || collision.gameObject.name.Contains("Pitch") || collision.gameObject.name.Contains("Ground"))
        {
            if (!_hasPitched)
            {
                _hasPitched = true;
                ApplyPostBounceSeamAndSpinDeviation();
                if (collision.contactCount > 0)
                {
                    Vector3 pitchPt = collision.GetContact(0).point;
                    if (CricketLBWManager.Instance != null) CricketLBWManager.Instance.NotifyBallPitched(pitchPt);
                    if (LBWSystem.Instance != null) LBWSystem.Instance.RecordBallPitch(pitchPt);
                }
                PlayPitchBounceFeedback(collision);
            }
        }
    }

    private void PlayPitchBounceFeedback(Collision collision)
    {
        if (_audioSource != null && pitchBounceClip != null)
        {
            float pitchImpactVolume = Mathf.Clamp01(collision.relativeVelocity.magnitude / 35f);
            _audioSource.pitch = Random.Range(0.92f, 1.08f);
            _audioSource.PlayOneShot(pitchBounceClip, pitchImpactVolume);
        }

        if (pitchDustParticles != null)
        {
            ContactPoint contact = collision.GetContact(0);
            pitchDustParticles.transform.position = contact.point;
            pitchDustParticles.transform.forward = contact.normal;
            pitchDustParticles.Play();
        }
    }

    private void ApplyPostBounceSeamAndSpinDeviation()
    {
        if (_rb == null || _rb.isKinematic) return;

        // Wait one physics tick or modify post-collision velocity directly
        Vector3 v = _rb.linearVelocity;
        v.x += postBounceLateralVelocity;
        if (v.y > 0f)
        {
            v.y *= postBounceVerticalMultiplier;
        }
        v.z *= postBounceForwardMultiplier;
        _rb.linearVelocity = v;
    }
}

