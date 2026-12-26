// GameReadyMaterialBuilder.cs
// Builds materials + remaps FBX material slots for the atom/molecule assets under
// Assets/Models/GameReady.
//
// Two asset layouts are supported:
//   1. Procedural (current): <Name>/<Name>.fbx + <Name>/procedural.json
//      -> shared URP Lit materials in Assets/Models/GameReady/ProceduralMaterials
//   2. Legacy textured export: <Name>/<Name>.fbx + <Name>/Textures/Unity/*.png
//      -> <Name>/Materials/M_<Name>.mat
//
// Auto-runs on editor load, and via menu Assets > Game Ready.

using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class GameReadyMaterialBuilder
{
    private const string AutoBuildRoot = "Assets/Models/GameReady";
    private const string ProceduralMatRoot = "Assets/Models/GameReady/ProceduralMaterials";

    [System.Serializable]
    private class ProcMat
    {
        public string name;
        public float[] baseColor;
        public float metallic;
        public float roughness;
    }

    [System.Serializable]
    private class ProcSpec
    {
        public string asset;
        public int tris;
        public ProcMat[] materials;
        public float[] bounds;
    }

    [MenuItem("Assets/Game Ready/Build Material", false, 30)]
    private static void BuildMaterialFromSelection()
    {
        string fbxPath = ResolveFbxPath();
        if (fbxPath == null)
        {
            EditorUtility.DisplayDialog("Game Ready",
                "Select an asset folder (or its .fbx file) under Assets/Models/GameReady.", "OK");
            return;
        }

        BuildForAsset(fbxPath, true);
    }

    [MenuItem("Assets/Game Ready/Build All Materials")]
    private static void BuildAllMenu()
    {
        BuildAllMissingMaterials(true);
    }

    [InitializeOnLoadMethod]
    private static void RegisterAutoBuild()
    {
        EditorApplication.delayCall += () => BuildAllMissingMaterials(false);
    }

    private static void BuildAllMissingMaterials(bool force)
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += () => BuildAllMissingMaterials(force);
            return;
        }

        if (!AssetDatabase.IsValidFolder(AutoBuildRoot))
            return;

        foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { AutoBuildRoot }))
        {
            string fbxPath = AssetDatabase.GUIDToAssetPath(guid);
            if (!fbxPath.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase))
                continue;

            BuildForAsset(fbxPath, force);
        }
    }

    private static void BuildForAsset(string fbxPath, bool force)
    {
        string folder = Path.GetDirectoryName(fbxPath).Replace("\\", "/");
        string name = Path.GetFileNameWithoutExtension(fbxPath);

        if (File.Exists(folder + "/procedural.json"))
        {
            BuildProceduralForFbx(fbxPath, name, folder, force);
            return;
        }

        string matPath = folder + "/Materials/M_" + name + ".mat";
        if (!force && AssetDatabase.LoadAssetAtPath<Material>(matPath) != null)
            return;

        BuildTexturedForFbx(fbxPath, name, folder);
    }

    // ------------------------------------------------------------------
    // Procedural (clean ball-and-stick geometry, flat PBR materials)
    // ------------------------------------------------------------------
    private static void BuildProceduralForFbx(string fbxPath, string assetName, string folder, bool force)
    {
        string jsonPath = folder + "/procedural.json";
        ProcSpec spec;
        try
        {
            spec = JsonUtility.FromJson<ProcSpec>(File.ReadAllText(jsonPath));
        }
        catch (System.Exception ex)
        {
            Debug.LogError("[Game Ready] Failed to parse " + jsonPath + ": " + ex.Message);
            return;
        }

        if (spec == null || spec.materials == null || spec.materials.Length == 0)
        {
            Debug.LogError("[Game Ready] Empty procedural spec: " + jsonPath);
            return;
        }

        if (!AssetDatabase.IsValidFolder(ProceduralMatRoot))
        {
            AssetDatabase.CreateFolder(AutoBuildRoot, "ProceduralMaterials");
            AssetDatabase.Refresh();
        }

        Shader urp = Shader.Find("Universal Render Pipeline/Lit");
        Shader shader = urp != null ? urp : Shader.Find("Standard");
        if (shader == null) shader = Shader.Find("Diffuse");

        var slotToMaterial = new Dictionary<string, Material>();
        foreach (var pm in spec.materials)
        {
            if (pm == null || string.IsNullOrEmpty(pm.name))
                continue;

            string matPath = ProceduralMatRoot + "/M_" + pm.name + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }

            Color c = Color.white;
            if (pm.baseColor != null && pm.baseColor.Length >= 3)
                c = new Color(pm.baseColor[0], pm.baseColor[1], pm.baseColor[2], 1f);

            if (urp != null)
            {
                mat.SetColor("_BaseColor", c);
                mat.SetFloat("_Metallic", Mathf.Clamp01(pm.metallic));
                mat.SetFloat("_Smoothness", Mathf.Clamp01(1f - pm.roughness));
                mat.SetFloat("_Surface", 0f);
                mat.SetFloat("_Blend", 0f);
                mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
                mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.Zero);
                mat.SetFloat("_ZWrite", 1f);
                mat.SetFloat("_WorkflowMode", 1f);
                mat.SetFloat("_SpecularHighlights", 1f);
                mat.SetFloat("_EnvironmentReflections", 1f);
                mat.SetOverrideTag("RenderType", "Opaque");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Geometry;
                mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.DisableKeyword("_ALPHATEST_ON");
                mat.DisableKeyword("_METALLICSPECGLOSSMAP");
                mat.DisableKeyword("_NORMALMAP");
                mat.DisableKeyword("_EMISSION");
            }
            else
            {
                mat.SetColor("_Color", c);
                mat.SetFloat("_Metallic", Mathf.Clamp01(pm.metallic));
                mat.SetFloat("_Glossiness", Mathf.Clamp01(1f - pm.roughness));
            }

            EditorUtility.SetDirty(mat);
            slotToMaterial[pm.name] = mat;
        }

        AssetDatabase.SaveAssets();
        RemapFbxMaterials(fbxPath, slotToMaterial, force);
    }

    // ------------------------------------------------------------------
    // Legacy textured export
    // ------------------------------------------------------------------
    private static void BuildTexturedForFbx(string fbxPath, string name, string folder)
    {
        string texDir = folder + "/Textures/Unity";

        string albedoPath = texDir + "/" + name + "_Albedo.png";
        string normalPath = texDir + "/" + name + "_Normal.png";
        string msPath = texDir + "/" + name + "_MetallicSmoothness.png";
        string aoPath = texDir + "/" + name + "_AO.png";

        ConfigureTexture(albedoPath, true, false);
        ConfigureTexture(normalPath, false, true);
        ConfigureTexture(msPath, false, false);
        ConfigureTexture(aoPath, false, false);

        Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
        Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
        Texture2D ms = AssetDatabase.LoadAssetAtPath<Texture2D>(msPath);
        Texture2D ao = AssetDatabase.LoadAssetAtPath<Texture2D>(aoPath);

        if (albedo == null)
            Debug.LogWarning("[Game Ready] No Albedo found at " + albedoPath + " - material will be created without it.");

        string matDir = folder + "/Materials";
        if (!AssetDatabase.IsValidFolder(matDir))
            AssetDatabase.CreateFolder(folder, "Materials");
        string matPath = matDir + "/M_" + name + ".mat";

        Shader urp = Shader.Find("Universal Render Pipeline/Lit");
        bool urpOk = urp != null;
        Shader shader = urpOk ? urp : Shader.Find("Standard");
        if (shader == null) shader = Shader.Find("Diffuse");

        Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, matPath);
        }
        else
        {
            mat.shader = shader;
        }

        if (urpOk)
        {
            mat.SetColor("_BaseColor", Color.white);
            if (albedo != null) mat.SetTexture("_BaseMap", albedo);
            if (normal != null)
            {
                mat.SetTexture("_BumpMap", normal);
                mat.SetFloat("_BumpScale", 1f);
                mat.EnableKeyword("_NORMALMAP");
            }
            if (ms != null)
            {
                mat.SetTexture("_MetallicGlossMap", ms);
                mat.SetFloat("_Metallic", 1f);
                mat.SetFloat("_Smoothness", 1f);
                mat.SetFloat("_SmoothnessTextureChannel", 0f);
                mat.SetFloat("_WorkflowMode", 1f);
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            if (ao != null)
            {
                mat.SetTexture("_OcclusionMap", ao);
                mat.SetFloat("_OcclusionStrength", 1f);
            }
            mat.SetFloat("_Surface", 0f);
            mat.SetOverrideTag("RenderType", "Opaque");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Geometry;
        }
        else
        {
            if (albedo != null) mat.SetTexture("_MainTex", albedo);
            if (normal != null)
            {
                mat.SetTexture("_BumpMap", normal);
                mat.EnableKeyword("_NORMALMAP");
            }
            if (ms != null)
            {
                mat.SetTexture("_MetallicGlossMap", ms);
                mat.SetFloat("_Metallic", 1f);
                mat.SetFloat("_GlossMapScale", 1f);
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
        }

        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();
        RemapFbxMaterials(fbxPath, new Dictionary<string, Material> { { mat.name, mat } }, true);
    }

    // ------------------------------------------------------------------
    // Helpers
    // ------------------------------------------------------------------
    private static void RemapFbxMaterials(string fbxPath, Dictionary<string, Material> requested, bool force)
    {
        ModelImporter importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
        if (importer == null)
            return;

        var embeddedNames = new List<string>();
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
        {
            if (o is Material m)
                embeddedNames.Add(m.name);
        }

        // Some importers leave imported materials as sub-assets with suffixes; also allow
        // matching by prefix so "Mol_H" still maps to "Mol_H (Instance)"-style names.
        var mapping = new Dictionary<Material, List<string>>();
        foreach (var kv in requested)
        {
            string slot = kv.Key;
            bool matched = false;
            foreach (string emb in embeddedNames)
            {
                if (emb == slot || emb.StartsWith(slot + " "))
                {
                    slot = emb;
                    matched = true;
                    break;
                }
            }
            if (!matched && embeddedNames.Count > 0)
            {
                // Try case-insensitive / sanitized fallback
                foreach (string emb in embeddedNames)
                {
                    if (string.Equals(emb, kv.Key, System.StringComparison.OrdinalIgnoreCase))
                    {
                        slot = emb;
                        matched = true;
                        break;
                    }
                }
            }
            if (!mapping.TryGetValue(kv.Value, out var list))
            {
                list = new List<string>();
                mapping[kv.Value] = list;
            }
            list.Add(slot);
        }

        var existing = importer.GetExternalObjectMap();
        bool changed = false;
        var wanted = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
        foreach (var kv in requested)
            wanted.Add(kv.Key);
        // Drop stale remap entries left over from older material layouts so the
        // importer state only references materials that actually exist.
        foreach (var kv in new List<KeyValuePair<AssetImporter.SourceAssetIdentifier, Object>>(existing))
        {
            if (kv.Key.type == typeof(Material) && !wanted.Contains(kv.Key.name))
            {
                importer.RemoveRemap(kv.Key);
                changed = true;
            }
        }
        foreach (var kv in mapping)
        {
            foreach (string slot in kv.Value)
            {
                var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), slot);
                if (!existing.TryGetValue(id, out Object current) || current != kv.Key)
                {
                    importer.AddRemap(id, kv.Key);
                    changed = true;
                }
            }
        }

        if (force && !changed)
        {
            // Still ensure remaps are honoured after FBX/model replacement.
            changed = true;
        }

        if (changed)
        {
            importer.SaveAndReimport();
            Debug.Log("[Game Ready] Remapped materials on " + fbxPath + " -> embedded [" +
                      string.Join(", ", embeddedNames) + "] requested [" + string.Join(", ", requested.Keys) + "]");
        }
    }

    private static string ResolveFbxPath()
    {
        Object obj = Selection.activeObject;
        if (obj == null) return null;
        string path = AssetDatabase.GetAssetPath(obj);
        if (string.IsNullOrEmpty(path)) return null;

        if (path.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase))
            return path;

        string folder = AssetDatabase.IsValidFolder(path)
            ? path
            : Path.GetDirectoryName(path).Replace("\\", "/");
        if (!AssetDatabase.IsValidFolder(folder)) return null;

        foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { folder }))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            string dir = Path.GetDirectoryName(p).Replace("\\", "/");
            if (string.Equals(dir, folder, System.StringComparison.OrdinalIgnoreCase))
                return p;
        }
        return null;
    }

    private static void ConfigureTexture(string path, bool sRGB, bool normalMap)
    {
        TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return;
        imp.textureType = normalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
        imp.sRGBTexture = normalMap ? false : sRGB;
        imp.mipmapEnabled = true;
        imp.maxTextureSize = 2048;
        imp.SaveAndReimport();
    }
}
