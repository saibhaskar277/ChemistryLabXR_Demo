// LabPreviewCapture.cs
// Renders editor preview PNGs of the decorated scenes to a temp folder so the
// layout can be visually verified without entering play mode.
// Menu: Tools > Lab > Capture Previews.

using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class LabPreviewCapture
{
    private const int W = 1280;
    private const int H = 720;

    [MenuItem("Tools/Lab/Capture Previews")]
    public static void CaptureMenu()
    {
        string original = EditorSceneManager.GetActiveScene().path;
        string dir = LabSceneDecorator.PreviewDir;
        EditorSceneManager.OpenScene("Assets/Scenes/ChemistryLab.unity", OpenSceneMode.Single);
        CaptureChemistry(dir);
        EditorSceneManager.OpenScene("Assets/Scenes/MoleculesTutorial.unity", OpenSceneMode.Single);
        CaptureTutorial(dir);
        if (!string.IsNullOrEmpty(original))
            EditorSceneManager.OpenScene(original, OpenSceneMode.Single);
    }

    public static void CaptureChemistry(string dir)
    {
        Directory.CreateDirectory(dir);
        RenderView(Path.Combine(dir, "chemistry_front.png"),
            new Vector3(0f, 1.55f, -4.6f), new Vector3(0f, 1.0f, 0.6f), 62f);
        RenderView(Path.Combine(dir, "chemistry_left.png"),
            new Vector3(-2.6f, 1.85f, -3.2f), new Vector3(0.1f, 0.95f, 0.7f), 62f);
        RenderView(Path.Combine(dir, "chemistry_right.png"),
            new Vector3(2.6f, 1.85f, -3.2f), new Vector3(-0.1f, 0.95f, 0.7f), 62f);
        RenderView(Path.Combine(dir, "chemistry_top.png"),
            new Vector3(3.4f, 3.6f, -2.6f), new Vector3(0f, 0.7f, 0.8f), 60f);
        // Approximate player view including the world-space UI canvases.
        RenderView(Path.Combine(dir, "chemistry_player_view.png"),
            new Vector3(-0.25f, 1.42f, -3.0f), new Vector3(0f, 1.3f, 1.5f), 68f, true);
    }

    public static void CaptureTutorial(string dir)
    {
        Directory.CreateDirectory(dir);
        RenderView(Path.Combine(dir, "tutorial_front.png"),
            new Vector3(0f, 1.8f, -4.4f), new Vector3(0f, 0.6f, 0.2f), 60f);
    }

    [MenuItem("Tools/Lab/Capture Molecule Sheet")]
    public static void CaptureMoleculeSheetMenu()
    {
        string original = EditorSceneManager.GetActiveScene().path;
        CaptureMoleculeSheet(LabSceneDecorator.PreviewDir);
        string restore = string.IsNullOrEmpty(original) || original == "Assets/Scenes/MoleculesTutorial.unity"
            ? "Assets/Scenes/ChemistryLab.unity"
            : original;
        EditorSceneManager.OpenScene(restore, OpenSceneMode.Single);
    }

    /// <summary>
    /// Instantiates the eleven gameplay prefabs (4 atoms + 7 molecules) in a
    /// throw-away preview scene and renders two verification sheets.
    /// Leaves no scene open; the caller reopens a saved scene afterwards.
    /// </summary>
    public static void CaptureMoleculeSheet(string dir)
    {
        Directory.CreateDirectory(dir);
        Scene preview = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ground.name = "PreviewGround";
        ground.transform.position = new Vector3(0f, -0.06f, 0.2f);
        ground.transform.localScale = new Vector3(30f, 0.1f, 30f);
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit == null) lit = Shader.Find("Standard");
        var groundMat = new Material(lit);
        if (groundMat.HasProperty("_BaseColor"))
        {
            groundMat.SetColor("_BaseColor", new Color(0.035f, 0.045f, 0.065f, 1f));
            groundMat.SetFloat("_Smoothness", 0.3f);
        }
        else
        {
            groundMat.SetColor("_Color", new Color(0.035f, 0.045f, 0.065f, 1f));
        }
        ground.GetComponent<Renderer>().sharedMaterial = groundMat;

        var key = new GameObject("PreviewKeyLight");
        var kl = key.AddComponent<Light>();
        kl.type = LightType.Directional;
        kl.intensity = 1.5f;
        kl.color = new Color(1f, 0.97f, 0.92f);
        key.transform.rotation = Quaternion.Euler(42f, -32f, 0f);

        var fill = new GameObject("PreviewFillLight");
        var fl = fill.AddComponent<Light>();
        fl.type = LightType.Directional;
        fl.intensity = 0.75f;
        fl.color = new Color(0.72f, 0.82f, 1f);
        fill.transform.rotation = Quaternion.Euler(20f, 148f, 0f);

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.55f, 0.65f, 0.8f);
        RenderSettings.ambientEquatorColor = new Color(0.32f, 0.37f, 0.45f);
        RenderSettings.ambientGroundColor = new Color(0.08f, 0.09f, 0.11f);

        string prefabRoot = "Assets/Models/Prefabs/";
        var moleculeItems = new (string name, string file, Vector3 pos)[]
        {
            ("Water", "Molecules/H2OMolecule.prefab", new Vector3(-2.15f, 0.55f, 1.0f)),
            ("CarbonDioxide", "Molecules/Co2Molecule.prefab", new Vector3(-0.72f, 0.47f, 1.0f)),
            ("Methane", "Molecules/CH4Molecule.prefab", new Vector3(0.72f, 0.55f, 1.0f)),
            ("Ammonia", "Molecules/NH3Molecule.prefab", new Vector3(2.15f, 0.55f, 1.0f)),
            ("Hydrogen", "Molecules/H2Molecule.prefab", new Vector3(-1.45f, 0.45f, -1.0f)),
            ("Oxygen", "Molecules/O2Molecule.prefab", new Vector3(0f, 0.45f, -1.0f)),
            ("Nitrogen", "Molecules/N2Molecule.prefab", new Vector3(1.45f, 0.45f, -1.0f)),
        };
        var previewInstances = new System.Collections.Generic.List<GameObject>();
        foreach (var item in moleculeItems)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(prefabRoot + item.file);
            if (asset == null)
            {
                Debug.LogWarning("[Lab] Missing prefab for preview: " + prefabRoot + item.file);
                continue;
            }
            var go = PrefabUtility.InstantiatePrefab(asset, preview) as GameObject;
            if (go == null) continue;
            go.name = "Preview_" + item.name;
            go.transform.position = item.pos;
            go.transform.rotation = Quaternion.identity;
            previewInstances.Add(go);
        }
        RenderView(Path.Combine(dir, "preview_molecules_unity.png"),
            new Vector3(0f, 1.9f, -4.9f), new Vector3(0f, 0.35f, 0.15f), 44f);

        foreach (var go in previewInstances)
            if (go != null) Object.DestroyImmediate(go);
        previewInstances.Clear();

        var atomItems = new (string name, string file, Vector3 pos)[]
        {
            ("HydrogenAtom", "hydrogenAtom.prefab", new Vector3(-1.05f, 0.35f, 0f)),
            ("OxygenAtom", "oxygenAtom.prefab", new Vector3(-0.35f, 0.35f, 0f)),
            ("CarbonAtom", "carbonAtom.prefab", new Vector3(0.35f, 0.35f, 0f)),
            ("NitrogenAtom", "nitrogenAtom.prefab", new Vector3(1.05f, 0.35f, 0f)),
        };
        foreach (var item in atomItems)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(prefabRoot + item.file);
            if (asset == null)
            {
                Debug.LogWarning("[Lab] Missing prefab for preview: " + prefabRoot + item.file);
                continue;
            }
            var go = PrefabUtility.InstantiatePrefab(asset, preview) as GameObject;
            if (go == null) continue;
            go.name = "Preview_" + item.name;
            go.transform.position = item.pos;
            go.transform.rotation = Quaternion.identity;
        }
        RenderView(Path.Combine(dir, "preview_atoms_unity.png"),
            new Vector3(0f, 0.42f, -2.55f), new Vector3(0f, 0.33f, 0f), 36f);

        Object.DestroyImmediate(groundMat);
        EditorSceneManager.CloseScene(preview, true);
    }

    private static void RenderView(string outPath, Vector3 camPos, Vector3 lookAt, float fov, bool showCanvases = false)
    {
        var camGo = new GameObject("__LabPreviewCam");
        camGo.hideFlags = HideFlags.HideAndDontSave;
        var cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = fov;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 100f;
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.allowHDR = true;
        camGo.transform.position = camPos;
        camGo.transform.LookAt(lookAt, Vector3.up);

        // Temporarily hide world-space UI canvases so the environment itself is visible.
        var hidden = new System.Collections.Generic.List<GameObject>();
        if (!showCanvases)
        {
            foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (canvas != null && canvas.gameObject.activeSelf && canvas.transform.parent == null)
                {
                    canvas.gameObject.SetActive(false);
                    hidden.Add(canvas.gameObject);
                }
            }
        }

        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
        rt.antiAliasing = 1;
        cam.targetTexture = rt;
        try
        {
            if (showCanvases)
                Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply();
            byte[] png = tex.EncodeToPNG();
            File.WriteAllBytes(outPath, png);
            Debug.Log("[Lab] Preview saved " + outPath + " (" + png.Length + " bytes)");
            Object.DestroyImmediate(tex);
        }
        catch (System.Exception ex)
        {
            Debug.LogError("[Lab] Preview render failed: " + ex);
        }
        finally
        {
            cam.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(camGo);
            foreach (var go in hidden)
                if (go != null) go.SetActive(true);
        }
    }
}
