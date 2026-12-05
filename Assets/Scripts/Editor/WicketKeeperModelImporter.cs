using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Automatically configures any .fbx / .glb 3D Humanoid model dropped into Assets/Models/WicketKeeper/
/// with Unity's Humanoid Avatar rig, and provides a one-click menu item to build
/// Assets/Resources/Characters/WicketKeeperHumanoid.prefab with clean URP Lit PBR materials.
/// </summary>
public class WicketKeeperModelImporter : AssetPostprocessor
{
    private const string ModelFolder = "Assets/Models/WicketKeeper";
    private const string OutputPrefabPath = "Assets/Resources/Characters/WicketKeeperHumanoid.prefab";

    private void OnPreprocessModel()
    {
        if (!assetPath.Replace('\\', '/').StartsWith(ModelFolder)) return;

        ModelImporter importer = assetImporter as ModelImporter;
        if (importer == null) return;

        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        importer.importNormals = ModelImporterNormals.Import;
    }

    [MenuItem("VR Cricket/Setup Imported WicketKeeper Humanoid")]
    public static void SetupImportedWicketKeeper()
    {
        if (!Directory.Exists(ModelFolder))
        {
            Directory.CreateDirectory(ModelFolder);
            AssetDatabase.Refresh();
        }

        string[] guids = AssetDatabase.FindAssets("t:Model", new[] { ModelFolder });
        if (guids.Length == 0)
        {
            EditorUtility.DisplayDialog(
                "No WicketKeeper Model Found",
                "Please place your .fbx or .glb Humanoid Wicket Keeper model inside:\n\nAssets/Models/WicketKeeper/\n\nThen run this menu item again.",
                "OK"
            );
            return;
        }

        string modelPath = AssetDatabase.GUIDToAssetPath(guids[0]);
        ModelImporter importer = AssetImporter.GetAtPath(modelPath) as ModelImporter;
        if (importer != null && importer.animationType != ModelImporterAnimationType.Human)
        {
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.SaveAndReimport();
        }

        GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        if (modelAsset == null) return;

        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
        instance.name = "WicketKeeperHumanoid";

        // Upgrade materials to URP Lit PBR and disable harsh shadow casting on helmet face grille
        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
        foreach (Renderer r in instance.GetComponentsInChildren<Renderer>(true))
        {
            string lower = r.gameObject.name.ToLowerInvariant();
            if (lower.Contains("grille") || lower.Contains("grill") || lower.Contains("visor") || lower.Contains("cage"))
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
            }

            foreach (Material mat in r.sharedMaterials)
            {
                if (mat == null) continue;
                if (urpLit != null && mat.shader != urpLit && !mat.shader.name.Contains("Universal Render Pipeline"))
                {
                    mat.shader = urpLit;
                }
                string matLower = mat.name.ToLowerInvariant();
                if (matLower.Contains("skin") || matLower.Contains("face") || matLower.Contains("head"))
                {
                    if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.28f);
                    if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.0f);
                    if (mat.HasProperty("_OcclusionStrength")) mat.SetFloat("_OcclusionStrength", 0.35f);
                }
            }
        }

        string outDir = Path.GetDirectoryName(OutputPrefabPath);
        if (!string.IsNullOrEmpty(outDir) && !Directory.Exists(outDir))
        {
            Directory.CreateDirectory(outDir);
        }

        PrefabUtility.SaveAsPrefabAsset(instance, OutputPrefabPath);
        Object.DestroyImmediate(instance);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"[WicketKeeperModelImporter] Configured Humanoid WicketKeeper prefab at {OutputPrefabPath} from {modelPath}.");
    }
}
