using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Pushes a VR world-space UI menu canvas backward so the batsman's bat never clips into it,
/// and makes the supporting stand pole material fully transparent (URP & Standard compatible).
/// </summary>
[DisallowMultipleComponent]
public class AdjustVRMenuDisplay : MonoBehaviour
{
    [Header("Menu Canvas Placement")]
    [Tooltip("Transform of the world-space VR UI Canvas (or stand root) to push away from the batsman.")]
    public Transform uiCanvasTransform;

    [Tooltip("Distance in meters to push the UI Canvas backward along its forward/local Z-axis.")]
    public float backwardOffset = 1.5f;

    [Header("Stand Pole Transparency")]
    [Tooltip("MeshRenderer of the cylinder/pole supporting the VR controls board.")]
    public Renderer standMeshRenderer;

    private void Start()
    {
        PushCanvasBackward();
        MakeStandFullyTransparent();
    }

    /// <summary>
    /// Moves the VR UI Canvas further away along its forward axis so the batsman can swing freely.
    /// </summary>
    public void PushCanvasBackward()
    {
        if (uiCanvasTransform == null) return;
        uiCanvasTransform.position += uiCanvasTransform.forward * backwardOffset;
    }

    /// <summary>
    /// Switches the stand pole's material to Transparent/Fade mode and sets alpha to 0.0f.
    /// </summary>
    public void MakeStandFullyTransparent()
    {
        if (standMeshRenderer == null) return;

        standMeshRenderer.shadowCastingMode = ShadowCastingMode.Off;
        standMeshRenderer.receiveShadows = false;

        Material mat = standMeshRenderer.material;
        if (mat == null) return;

        // URP Lit / Unlit Transparent mode setup
        if (mat.HasProperty("_Surface"))
        {
            mat.SetFloat("_Surface", 1f); // 0 = Opaque, 1 = Transparent
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f); // Alpha blend
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHATEST_ON");
        }
        // Built-in Standard Shader Fade/Transparent mode setup
        else if (mat.HasProperty("_Mode"))
        {
            mat.SetFloat("_Mode", 2f); // Fade
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        }

        if (mat.HasProperty("_SrcBlend")) mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        if (mat.HasProperty("_DstBlend")) mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        if (mat.HasProperty("_ZWrite")) mat.SetInt("_ZWrite", 0);

        mat.renderQueue = (int)RenderQueue.Transparent;

        if (mat.HasProperty("_BaseColor"))
        {
            Color c = mat.GetColor("_BaseColor");
            c.a = 0.0f;
            mat.SetColor("_BaseColor", c);
        }

        if (mat.HasProperty("_Color"))
        {
            Color c = mat.GetColor("_Color");
            c.a = 0.0f;
            mat.SetColor("_Color", c);
        }
        else
        {
            Color c = mat.color;
            c.a = 0.0f;
            mat.color = c;
        }
    }
}
