// LabMaterialBuilder.cs
// Builds URP Lit materials for every lab prop under Assets/Models/Lab/Props/<Name>/
// from its materials.json (authored by the Blender conversion pipeline) and remaps
// the FBX's material slots to those assets.
//
// Auto-runs on editor load. Menu: Assets > Lab > Rebuild Materials.

using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class LabMaterialBuilder
{
    public const string PropsRoot = "Assets/Models/Lab/Props";
    public const string MaterialsReadyKey = "Lab.MaterialsRevision";
    public const int MaterialsRevision = 1;

    [System.Serializable]
    private class LabMatSpec
    {
        public string slot;
        public float[] color;
        public float metallic;
        public float roughness;
        public float alpha;
        public string baseColorTex;
        public string normalTex;
        public float[] emission;
        public float emissionStrength;
        public string kind;
    }

    [System.Serializable]
    private class LabAssetSpec
    {
        public string asset;
        public string kind;
        public int tris;
        public float[] bounds;
        public LabMatSpec[] materials;
    }

    [InitializeOnLoadMethod]
    private static void RegisterAutoBuild()
    {
        EditorApplication.delayCall += () => BuildAll(false);
    }

    [MenuItem("Assets/Lab/Rebuild Materials")]
    private static void BuildAllMenu()
    {
        BuildAll(true);
    }

    public static void BuildAll(bool force)
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += () => BuildAll(force);
            return;
        }

        if (!AssetDatabase.IsValidFolder(PropsRoot))
            return;

        bool anyChanged = false;
        foreach (string folder in Directory.GetDirectories(PropsRoot))
        {
            string unityFolder = folder.Replace("\\", "/");
            if (!AssetDatabase.IsValidFolder(unityFolder))
                continue;
            string name = Path.GetFileName(unityFolder);
            string fbxPath = unityFolder + "/" + name + ".fbx";
            string jsonPath = unityFolder + "/materials.json";
            if (!File.Exists(fbxPath) || !File.Exists(jsonPath))
                continue;

            anyChanged |= BuildForAsset(name, unityFolder, fbxPath, jsonPath, force);
        }

        if (anyChanged)
            AssetDatabase.SaveAssets();

        EditorPrefs.SetInt(MaterialsReadyKey, MaterialsRevision);
        LabSceneDecorator.RunIfNeeded();
    }

    private static bool BuildForAsset(string assetName, string folder, string fbxPath, string jsonPath, bool force)
    {
        LabAssetSpec spec;
        try
        {
            spec = JsonUtility.FromJson<LabAssetSpec>(File.ReadAllText(jsonPath));
        }
        catch (System.Exception ex)
        {
            Debug.LogError("[Lab] Failed to parse " + jsonPath + ": " + ex.Message);
            return false;
        }
        if (spec == null || spec.materials == null)
            return false;

        string matDir = folder + "/Materials";
        if (!AssetDatabase.IsValidFolder(matDir))
            AssetDatabase.CreateFolder(folder, "Materials");

        Shader urp = Shader.Find("Universal Render Pipeline/Lit");
        Shader shader = urp != null ? urp : Shader.Find("Standard");
        if (shader == null) shader = Shader.Find("Diffuse");

        bool changed = false;
        bool isUrp = urp != null;
        var requested = new Dictionary<string, Material>();

        foreach (var ms in spec.materials)
        {
            if (ms == null || string.IsNullOrEmpty(ms.slot))
                continue;

            string safeSlot = Sanitize(ms.slot);
            string matPath = matDir + "/M_" + safeSlot + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            bool created = false;
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
                created = true;
                changed = true;
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
                changed = true;
            }

            // Textures
            Texture2D baseTex = null;
            Texture2D normalTex = null;
            if (!string.IsNullOrEmpty(ms.baseColorTex))
            {
                string tp = folder + "/Textures/" + ms.baseColorTex;
                bool tc = ConfigureTexture(tp, true, false);
                changed |= tc;
                baseTex = AssetDatabase.LoadAssetAtPath<Texture2D>(tp);
            }
            if (!string.IsNullOrEmpty(ms.normalTex))
            {
                string tp = folder + "/Textures/" + ms.normalTex;
                bool tc = ConfigureTexture(tp, false, true);
                changed |= tc;
                normalTex = AssetDatabase.LoadAssetAtPath<Texture2D>(tp);
            }

            float alpha = ms.alpha <= 0f ? 1f : Mathf.Clamp01(ms.alpha);
            bool transparent = alpha < 0.985f;

            Color baseColor = Color.white;
            if (ms.color != null && ms.color.Length >= 3)
            {
                float r = ms.color[0], g = ms.color[1], b = ms.color[2];
                baseColor = new Color(r, g, b, alpha);
            }
            if (baseTex != null)
                baseColor = new Color(1f, 1f, 1f, alpha);

            if (isUrp)
            {
                mat.SetColor("_BaseColor", baseColor);
                mat.SetTexture("_BaseMap", baseTex);
                mat.SetFloat("_Metallic", Mathf.Clamp01(ms.metallic));
                mat.SetFloat("_Smoothness", Mathf.Clamp01(1f - ms.roughness));
                mat.SetFloat("_WorkflowMode", 1f);
                mat.SetFloat("_SmoothnessTextureChannel", 0f);
                mat.SetFloat("_SpecularHighlights", 1f);
                mat.SetFloat("_EnvironmentReflections", 1f);

                if (normalTex != null)
                {
                    mat.SetTexture("_BumpMap", normalTex);
                    mat.SetFloat("_BumpScale", 1f);
                    mat.EnableKeyword("_NORMALMAP");
                }
                else
                {
                    mat.SetTexture("_BumpMap", null);
                    mat.DisableKeyword("_NORMALMAP");
                }

                if (ms.emissionStrength > 0f && ms.emission != null && ms.emission.Length >= 3)
                {
                    Color e = new Color(ms.emission[0], ms.emission[1], ms.emission[2], 1f) * ms.emissionStrength;
                    mat.SetColor("_EmissionColor", e);
                    mat.EnableKeyword("_EMISSION");
                    mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }
                else
                {
                    mat.SetColor("_EmissionColor", Color.black);
                    mat.DisableKeyword("_EMISSION");
                }

                mat.SetFloat("_AlphaClip", 0f);
                mat.DisableKeyword("_ALPHATEST_ON");

                if (transparent)
                {
                    mat.SetFloat("_Surface", 1f);
                    mat.SetFloat("_Blend", 0f);
                    mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                    mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                    mat.SetFloat("_ZWrite", 0f);
                    mat.SetFloat("_Cull", 2f);
                    mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    mat.SetOverrideTag("RenderType", "Transparent");
                    mat.renderQueue = (int)RenderQueue.Transparent;
                    mat.SetShaderPassEnabled("ShadowCaster", false);
                }
                else
                {
                    mat.SetFloat("_Surface", 0f);
                    mat.SetFloat("_Blend", 0f);
                    mat.SetFloat("_SrcBlend", (float)BlendMode.One);
                    mat.SetFloat("_DstBlend", (float)BlendMode.Zero);
                    mat.SetFloat("_ZWrite", 1f);
                    mat.SetFloat("_Cull", 2f);
                    mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    mat.SetOverrideTag("RenderType", "Opaque");
                    mat.renderQueue = (int)RenderQueue.Geometry;
                    mat.SetShaderPassEnabled("ShadowCaster", true);
                }
            }
            else
            {
                mat.SetColor("_Color", baseColor);
                mat.SetTexture("_MainTex", baseTex);
                mat.SetFloat("_Metallic", Mathf.Clamp01(ms.metallic));
                mat.SetFloat("_Glossiness", Mathf.Clamp01(1f - ms.roughness));
                if (normalTex != null)
                {
                    mat.SetTexture("_BumpMap", normalTex);
                    mat.EnableKeyword("_NORMALMAP");
                }
            }

            EditorUtility.SetDirty(mat);
            if (!created)
                changed = true; // property updates need a save

            requested[ms.slot] = mat;
        }

        if (changed)
            AssetDatabase.SaveAssets();

        bool remapped = RemapFbxMaterials(fbxPath, requested, force);
        return changed || remapped;
    }

    private static bool RemapFbxMaterials(string fbxPath, Dictionary<string, Material> requested, bool force)
    {
        ModelImporter importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
        if (importer == null)
            return false;

        var embedded = new List<string>();
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
        {
            if (o is Material m)
                embedded.Add(m.name);
        }

        var existing = importer.GetExternalObjectMap();
        bool changed = false;
        var missing = new List<string>();

        foreach (var kv in requested)
        {
            string slot = kv.Key;
            bool found = embedded.Count == 0;
            foreach (string emb in embedded)
            {
                if (emb == slot || emb.StartsWith(slot + " ") ||
                    string.Equals(emb, slot, System.StringComparison.OrdinalIgnoreCase))
                {
                    slot = emb;
                    found = true;
                    break;
                }
            }
            if (!found)
                missing.Add(kv.Key);

            var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), slot);
            if (!existing.TryGetValue(id, out Object current) || current != kv.Value)
            {
                importer.AddRemap(id, kv.Value);
                changed = true;
            }
        }

        if (force && !changed)
            changed = true;

        if (changed)
        {
            importer.SaveAndReimport();
            if (missing.Count > 0)
                Debug.LogWarning("[Lab] " + fbxPath + " could not find embedded slots for [" +
                                 string.Join(", ", missing) + "]; embedded=[" + string.Join(", ", embedded) + "]");
        }
        return changed;
    }

    private static bool ConfigureTexture(string path, bool sRGB, bool normalMap)
    {
        TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null)
            return false;

        bool dirty = false;
        var wantType = normalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
        if (imp.textureType != wantType) { imp.textureType = wantType; dirty = true; }
        bool wantSrgb = !normalMap && sRGB;
        if (imp.sRGBTexture != wantSrgb) { imp.sRGBTexture = wantSrgb; dirty = true; }
        if (!imp.mipmapEnabled) { imp.mipmapEnabled = true; dirty = true; }
        if (imp.maxTextureSize != 1024) { imp.maxTextureSize = 1024; dirty = true; }
        if (imp.anisoLevel != 4) { imp.anisoLevel = 4; dirty = true; }
        if (dirty)
        {
            imp.SaveAndReimport();
            return true;
        }
        return false;
    }

    public static string Sanitize(string s)
    {
        var sb = new System.Text.StringBuilder();
        foreach (char c in s)
            sb.Append(char.IsLetterOrDigit(c) || c == '_' ? c : '_');
        return sb.ToString().Trim('_');
    }
}
