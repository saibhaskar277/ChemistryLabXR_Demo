// LabSceneDecorator.cs
// Builds the decorated lab environment inside the existing scenes using the
// CC0 lab prop FBX assets under Assets/Models/Lab/Props:
//   - ChemistryLab.unity: workbench, glass safety guard, floor tiles, walls,
//     furniture, lab instruments, glassware and lights.
//   - MoleculesTutorial.unity: light floor/prop decoration (keeps gameplay objects).
// All original gameplay objects, colliders, canvases and serialized references are
// left untouched; only the primitive table/ground MeshRenderers are hidden and
// replaced by detailed visuals.

using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class LabSceneDecorator
{
    public const int DecorRevision = 6;
    private const string DecorKey = "Lab.SceneDecorRevision";
    private const string ChemistryScene = "Assets/Scenes/ChemistryLab.unity";
    private const string TutorialScene = "Assets/Scenes/MoleculesTutorial.unity";
    public const string PreviewDir = "C:/Users/Sai/AppData/Local/Temp/opencode/lab_assets/previews";

    private static readonly Dictionary<string, GameObject> PropCache = new Dictionary<string, GameObject>();
    private static readonly List<string> MissingProps = new List<string>();

    private static readonly string[] RequiredProps =
    {
        "Bench_Run_Module", "Bench_Run_Drawer_Module", "Wash_Up_Sink_Unit", "Reagent_Shelf_Over_Bench",
        "Fume_Cupboard", "Lab_Stool", "Lab_Stool_Tall", "Whiteboard", "Solvent_Bottle_Shelf",
        "Chemical_Store_Cabinet", "Hot_Plate_Stirrer", "Water_Bath", "Rotary_Evaporator", "Centrifuge",
        "Vortex_Mixer", "Drying_Oven", "Upright_Microscope", "Ph_Meter", "Analytical_Balance",
        "Spectrophotometer", "Liquid_Nitrogen_Dewar", "Beaker_Set", "Flask_Set", "Test_Tube_Rack",
        "Sample_Vial_Rack", "Pipette_Stand", "Eyewash_Station", "Safety_Shower", "Sharps_Bin",
        "Waste_Bin_Set", "Lab_Floor_Tile", "Lab_Wall_Module", "Lab_Wall_Module_Blue",
        "Beaker", "Erlenmeyer_Flask", "Round_Bottom_Flask", "Bunsen_Burner", "Burette",
        "Graduated_Cylinder", "Retort_Stand", "Lab_Funnel", "Safety_Goggles", "Petri_Dish", "Pipette",
        "Workbench_Top", "Workbench_Guard"
    };

    [InitializeOnLoadMethod]
    private static void Register()
    {
        EditorApplication.delayCall += RunIfNeeded;
    }

    public static void RunIfNeeded()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += RunIfNeeded;
            return;
        }
        if (EditorPrefs.GetInt(LabMaterialBuilder.MaterialsReadyKey, 0) < LabMaterialBuilder.MaterialsRevision)
            return;
        if (EditorPrefs.GetInt(DecorKey, 0) >= DecorRevision)
            return;
        RunDecoration();
    }

    [MenuItem("Tools/Lab/Rebuild Scene Decor")]
    public static void RebuildMenu()
    {
        RunDecoration();
    }

    private static void RunDecoration()
    {
        PropCache.Clear();
        MissingProps.Clear();
        if (!AllPropsImported())
        {
            Debug.LogWarning("[Lab] Waiting for lab prop FBX imports: missing " + string.Join(", ", MissingProps));
            EditorApplication.delayCall += RunIfNeeded;
            return;
        }

        string originalScene = EditorSceneManager.GetActiveScene().path;

        // ---------------- ChemistryLab ----------------
        Scene chem = EditorSceneManager.OpenScene(ChemistryScene, OpenSceneMode.Single);
        DecorateChemistryScene(chem);
        EditorSceneManager.MarkSceneDirty(chem);
        EditorSceneManager.SaveScene(chem, ChemistryScene);
        LabPreviewCapture.CaptureChemistry(PreviewDir);

        // ---------------- MoleculesTutorial ----------------
        if (File.Exists(TutorialScene))
        {
            Scene tut = EditorSceneManager.OpenScene(TutorialScene, OpenSceneMode.Single);
            DecorateTutorialScene(tut);
            EditorSceneManager.MarkSceneDirty(tut);
            EditorSceneManager.SaveScene(tut, TutorialScene);
            LabPreviewCapture.CaptureTutorial(PreviewDir);
        }

        // ---------------- Molecule / atom sheet (temporary scene, not saved) ----------------
        LabPreviewCapture.CaptureMoleculeSheet(PreviewDir);

        // Restore a lab scene after the temporary preview scene.
        string restorePath = string.IsNullOrEmpty(originalScene) || originalScene == TutorialScene
            ? ChemistryScene
            : originalScene;
        if (File.Exists(restorePath) && EditorSceneManager.GetActiveScene().path != restorePath)
            EditorSceneManager.OpenScene(restorePath, OpenSceneMode.Single);

        EditorPrefs.SetInt(DecorKey, DecorRevision);
        Debug.Log("[Lab] Scene decoration complete. Previews -> " + PreviewDir);
    }

    private static bool AllPropsImported()
    {
        bool ready = true;
        foreach (string name in RequiredProps)
        {
            string path = LabMaterialBuilder.PropsRoot + "/" + name + "/" + name + ".fbx";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            {
                MissingProps.Add(name);
                ready = false;
            }
        }
        return ready;
    }

    // =====================================================================
    //  ChemistryLab
    // =====================================================================
    private static void DecorateChemistryScene(Scene scene)
    {
        // Idempotent: remove previous decoration root.
        var oldEnv = FindRoot(scene, "LabEnvironment");
        if (oldEnv != null)
            Object.DestroyImmediate(oldEnv);

        // Hide the primitive table visuals but KEEP their colliders / transforms intact.
        foreach (string n in new[] { "table", "table (1)", "table (2)", "table (3)" })
        {
            var go = FindRoot(scene, n);
            if (go == null) continue;
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null) mr.enabled = false;
        }

        // Ground material: dark slate so any area beyond the floor tiles looks clean.
        var ground = FindRoot(scene, "ground");
        if (ground != null)
        {
            var mr = ground.GetComponent<MeshRenderer>();
            if (mr != null)
                mr.sharedMaterial = GetOrCreateSolidMaterial("M_Ground", new Color(0.032f, 0.038f, 0.048f), 0f, 0.15f);
        }

        var env = new GameObject("LabEnvironment");
        var floorRoot = MakeChild(env.transform, "Floor");
        var wallRoot = MakeChild(env.transform, "Walls");
        var benchRoot = MakeChild(env.transform, "Workbench");
        var tableDecor = MakeChild(env.transform, "TableDecor");
        var furniture = MakeChild(env.transform, "Furniture");
        var lighting = MakeChild(env.transform, "Lighting");

        // ---------- Floor tiles (6 x 5 grid of 2 m tiles) ----------
        foreach (float x in new[] { -5f, -3f, -1f, 1f, 3f, 5f })
            foreach (float z in new[] { -4f, -2f, 0f, 2f, 4f })
                Spawn("Lab_Floor_Tile", floorRoot, new Vector3(x, -0.06f, z), 0f, 1f, false);

        // ---------- Walls (10 m x 6 m room, open at the front) ----------
        foreach (float x in new[] { -4f, -2f, 0f, 2f, 4f })
            Spawn(x == 0f ? "Lab_Wall_Module_Blue" : "Lab_Wall_Module", wallRoot, new Vector3(x, 0f, 3.6f), 0f, 1f, false);
        foreach (float z in new[] { 2.6f, 0.6f, -1.4f })
        {
            Spawn("Lab_Wall_Module", wallRoot, new Vector3(-5.0f, 0f, z), 90f, 1f, false);
            Spawn("Lab_Wall_Module", wallRoot, new Vector3(5.0f, 0f, z), -90f, 1f, false);
        }

        // ---------- Main workbench ----------
        // Two rows of three 1 m bench cabinets beneath a 3 x 2 m worktop slab.
        // Top surface y = 0.92 matches the original table collider.
        foreach (float x in new[] { -1f, 0f, 1f })
        {
            string backModule = Mathf.Abs(x) < 0.01f ? "Bench_Run_Drawer_Module" : "Bench_Run_Module";
            string frontModule = Mathf.Abs(x) < 0.01f ? "Bench_Run_Module" : "Bench_Run_Drawer_Module";
            Spawn(backModule, benchRoot, new Vector3(x, 0f, 0.615f), 0f, 1f, false);
            Spawn(frontModule, benchRoot, new Vector3(x, 0f, -0.38f), 180f, 1f, false);
        }
        // Both custom meshes already carry their world-space height baked in.
        Spawn("Workbench_Top", benchRoot, Vector3.zero, 0f, 1f, true);
        Spawn("Workbench_Guard", benchRoot, Vector3.zero, 0f, 1f, true);

        // ---------- Tabletop glassware / instruments ----------
        // Keep the central reaction area (around bondZone at 0.055, 0.92, 0.33) and
        // the atom spawn point (-0.73, -0.65) clear of tall props.
        // Back edge
        Spawn("Hot_Plate_Stirrer", tableDecor, TablePos(-1.05f, 0.76f), 180f, 1f, false);
        Spawn("Beaker", tableDecor, new Vector3(-1.05f, 0.92f + 0.236f, 0.76f), 30f, 1.35f, false);
        Spawn("Spectrophotometer", tableDecor, TablePos(-0.22f, 0.80f), 180f, 1f, false);
        Spawn("Bunsen_Burner", tableDecor, TablePos(0.95f, 0.82f), 180f, 1f, false);
        Spawn("Retort_Stand", tableDecor, TablePos(1.28f, 0.58f), 180f, 1f, false);
        Spawn("Round_Bottom_Flask", tableDecor, TablePos(0.98f, 0.48f), 15f, 1.5f, false);

        // Left side
        Spawn("Analytical_Balance", tableDecor, TablePos(-1.23f, 0.30f), 180f, 1f, false);
        Spawn("Sample_Vial_Rack", tableDecor, TablePos(-1.30f, -0.22f), 90f, 1f, false);
        Spawn("Flask_Set", tableDecor, TablePos(-1.18f, -0.55f), 10f, 1f, false);
        Spawn("Beaker", tableDecor, TablePos(-1.20f, -0.84f), 60f, 1.5f, false);

        // Front-center (between spawn area and right side)
        Spawn("Petri_Dish", tableDecor, TablePos(-0.30f, -0.86f), 0f, 1.2f, false);
        Spawn("Lab_Funnel", tableDecor, TablePos(-0.26f, -0.58f), 0f, 1.3f, false);

        // Front-right
        Spawn("Graduated_Cylinder", tableDecor, TablePos(0.42f, -0.66f), 0f, 1.2f, false);
        Spawn("Test_Tube_Rack", tableDecor, TablePos(0.72f, -0.68f), 0f, 1f, false);
        Spawn("Beaker_Set", tableDecor, TablePos(0.56f, -0.87f), 5f, 1f, false);
        Spawn("Erlenmeyer_Flask", tableDecor, TablePos(0.98f, -0.62f), 20f, 1.5f, false);
        Spawn("Safety_Goggles", tableDecor, TablePos(1.16f, -0.85f), 20f, 1f, false);
        Spawn("Pipette_Stand", tableDecor, TablePos(1.28f, -0.42f), 0f, 1f, false);

        // Right side
        Spawn("Upright_Microscope", tableDecor, TablePos(1.27f, 0.12f), 180f, 1f, false);
        Spawn("Ph_Meter", tableDecor, TablePos(1.18f, -0.20f), 180f, 1f, false);

        // ---------- Side benches along the walls ----------
        // Right wall bench (faces -X), 4 modules from z = -1.9 .. 2.1
        Spawn("Bench_Run_Drawer_Module", benchRoot, new Vector3(4.53f, 0f, 1.6f), -90f, 1f, false);
        Spawn("Wash_Up_Sink_Unit", benchRoot, new Vector3(4.53f, 0f, 0.6f), -90f, 1f, false);
        Spawn("Bench_Run_Module", benchRoot, new Vector3(4.53f, 0f, -0.4f), -90f, 1f, false);
        Spawn("Bench_Run_Drawer_Module", benchRoot, new Vector3(4.53f, 0f, -1.4f), -90f, 1f, false);

        Spawn("Drying_Oven", furniture, new Vector3(4.54f, 0.9f, 1.62f), -90f, 1f, false);
        Spawn("Water_Bath", furniture, new Vector3(4.55f, 0.9f, -0.20f), -90f, 1f, false);
        Spawn("Vortex_Mixer", furniture, new Vector3(4.56f, 0.9f, -0.70f), -90f, 1f, false);
        Spawn("Solvent_Bottle_Shelf", furniture, new Vector3(4.58f, 0.9f, -1.38f), -90f, 1f, false);

        // Left wall bench (faces +X), 4 modules from z = -1.9 .. 2.1
        Spawn("Bench_Run_Module", benchRoot, new Vector3(-4.53f, 0f, 1.6f), 90f, 1f, false);
        Spawn("Bench_Run_Drawer_Module", benchRoot, new Vector3(-4.53f, 0f, 0.6f), 90f, 1f, false);
        Spawn("Bench_Run_Module", benchRoot, new Vector3(-4.53f, 0f, -0.4f), 90f, 1f, false);
        Spawn("Bench_Run_Drawer_Module", benchRoot, new Vector3(-4.53f, 0f, -1.4f), 90f, 1f, false);

        Spawn("Rotary_Evaporator", furniture, new Vector3(-4.48f, 0.9f, 1.55f), 90f, 1f, false);
        Spawn("Centrifuge", furniture, new Vector3(-4.55f, 0.9f, 0.72f), 90f, 1f, false);
        Spawn("Test_Tube_Rack", furniture, new Vector3(-4.52f, 0.9f, -0.05f), 90f, 1f, false);
        Spawn("Sample_Vial_Rack", furniture, new Vector3(-4.52f, 0.9f, -0.42f), 90f, 1f, false);
        Spawn("Beaker_Set", furniture, new Vector3(-4.50f, 0.9f, -0.78f), 90f, 1f, false);
        Spawn("Burette", furniture, new Vector3(-4.60f, 0.9f, -1.55f), 90f, 1f, false);

        // Wall-mounted reagent shelves above the side benches
        Spawn("Reagent_Shelf_Over_Bench", furniture, new Vector3(4.79f, 1.42f, 0.60f), -90f, 1f, false);
        Spawn("Reagent_Shelf_Over_Bench", furniture, new Vector3(-4.79f, 1.42f, 0.90f), 90f, 1f, false);

        // ---------- Back wall furniture ----------
        Spawn("Fume_Cupboard", furniture, new Vector3(-3.55f, 0f, 3.05f), 180f, 1f, false);
        Spawn("Chemical_Store_Cabinet", furniture, new Vector3(-1.95f, 0f, 3.12f), 180f, 1f, false);
        Spawn("Whiteboard", furniture, new Vector3(1.75f, 1.72f, 3.27f), 180f, 1f, false);
        Spawn("Eyewash_Station", furniture, new Vector3(2.75f, 0f, 3.32f), 180f, 1f, false);
        Spawn("Safety_Shower", furniture, new Vector3(3.30f, 0f, 3.14f), 180f, 1f, false);
        Spawn("Sharps_Bin", furniture, new Vector3(2.30f, 0f, 3.32f), 180f, 1f, false);
        Spawn("Waste_Bin_Set", furniture, new Vector3(4.10f, 0f, 2.95f), 180f, 1f, false);
        Spawn("Liquid_Nitrogen_Dewar", furniture, new Vector3(4.53f, 0f, 2.42f), -90f, 1f, false);

        // Stools around the workbench and side benches
        Spawn("Lab_Stool", furniture, new Vector3(-2.05f, 0f, -0.25f), 25f, 1f, false);
        Spawn("Lab_Stool_Tall", furniture, new Vector3(2.15f, 0f, -0.30f), 60f, 1f, false);
        Spawn("Lab_Stool", furniture, new Vector3(2.10f, 0f, 0.80f), 110f, 1f, false);
        Spawn("Lab_Stool", furniture, new Vector3(3.85f, 0f, 0.45f), 80f, 1f, false);

        // ---------- Lighting ----------
        CreatePointLight(lighting, "LabLight_BackLeft", new Vector3(-2.6f, 2.5f, 0.6f), new Color(1f, 0.96f, 0.90f), 5.5f, 10f);
        CreatePointLight(lighting, "LabLight_BackRight", new Vector3(2.6f, 2.5f, 0.6f), new Color(1f, 0.96f, 0.90f), 5.5f, 10f);
        CreatePointLight(lighting, "LabLight_Front", new Vector3(0f, 2.5f, -1.7f), new Color(0.95f, 0.97f, 1f), 4.5f, 10f);

        Debug.Log("[Lab] ChemistryLab decorated. Roots: " + scene.rootCount);
    }

    // =====================================================================
    //  MoleculesTutorial (light-touch: floor tiles + a few props, keeps gameplay)
    // =====================================================================
    private static void DecorateTutorialScene(Scene scene)
    {
        var oldEnv = FindRoot(scene, "LabEnvironment");
        if (oldEnv != null)
            Object.DestroyImmediate(oldEnv);

        // Ground material: dark slate so the area beyond the tiles matches the main lab.
        var plane = FindRoot(scene, "Plane");
        if (plane != null)
        {
            var mr = plane.GetComponent<MeshRenderer>();
            if (mr != null)
                mr.sharedMaterial = GetOrCreateSolidMaterial("M_Ground", new Color(0.032f, 0.038f, 0.048f), 0f, 0.15f);
        }

        var env = new GameObject("LabEnvironment");
        var floorRoot = MakeChild(env.transform, "Floor");
        var propsRoot = MakeChild(env.transform, "TutorialProps");

        // Repair the tutorial HUD prefab reference: the field is typed as
        // TargetAtomView but the scene used to store the prefab's root GameObject,
        // which Unity rejects (treated as null at runtime).
        var moleculeUi = Object.FindFirstObjectByType<BuildMoleculeUI>(FindObjectsInactive.Include);
        if (moleculeUi == null)
        {
            Debug.LogWarning("[Lab] BuildMoleculeUI not found in tutorial scene");
        }
        else
        {
            var uiSo = new SerializedObject(moleculeUi);
            var uiProp = uiSo.FindProperty("targetAtomViewPrefab");
            var viewAsset = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Scripts/MoleculeTutorial/targetAtomView.prefab");
            var viewComponent = viewAsset != null ? viewAsset.GetComponent<TargetAtomView>() : null;
            if (uiProp == null)
            {
                Debug.LogWarning("[Lab] SerializedProperty targetAtomViewPrefab not found on BuildMoleculeUI");
            }
            else if (viewComponent == null)
            {
                Debug.LogWarning("[Lab] Could not resolve TargetAtomView on targetAtomView.prefab");
            }
            else if (!ReferenceEquals(uiProp.objectReferenceValue, viewComponent))
            {
                uiProp.objectReferenceValue = viewComponent;
                uiSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(moleculeUi);
                Debug.Log("[Lab] Repaired BuildMoleculeUI.targetAtomViewPrefab -> " + viewComponent.name);
            }
        }

        // Tile the plane around the tutorial stage (Plane is 10x10 at origin).
        foreach (float x in new[] { -4f, -2f, 0f, 2f, 4f })
            foreach (float z in new[] { -4f, -2f, 0f, 2f, 4f })
                Spawn("Lab_Floor_Tile", floorRoot, new Vector3(x, -0.061f, z), 0f, 1f, false);

        // A few chemistry display props around the stage (kept off the tutorial cube).
        // Props sitting on the stage block itself (its top is at y = 0.57).
        Spawn("Beaker_Set", propsRoot, new Vector3(-1.35f, 0.57f, 0.55f), 15f, 1.6f, false);
        Spawn("Flask_Set", propsRoot, new Vector3(0.10f, 0.57f, 0.55f), -20f, 1.6f, false);
        Spawn("Beaker_Set", propsRoot, new Vector3(-2.0f, 0.001f, -0.9f), 20f, 1.6f, false);
        Spawn("Erlenmeyer_Flask", propsRoot, new Vector3(-1.55f, 0.001f, -1.15f), 0f, 2.0f, false);
        Spawn("Flask_Set", propsRoot, new Vector3(1.65f, 0.001f, -1.0f), -15f, 1.6f, false);
        Spawn("Test_Tube_Rack", propsRoot, new Vector3(2.05f, 0.001f, -0.4f), 30f, 1.4f, false);
        Spawn("Upright_Microscope", propsRoot, new Vector3(-1.9f, 0.001f, 0.8f), 135f, 1.2f, false);
        Spawn("Lab_Stool", propsRoot, new Vector3(1.3f, 0.001f, 0.7f), 200f, 1f, false);
    }

    // =====================================================================
    //  Helpers
    // =====================================================================
    private static Vector3 TablePos(float x, float z)
    {
        return new Vector3(x, 0.92f, z);
    }

    private static Transform MakeChild(Transform parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    private static GameObject FindRoot(Scene scene, string name)
    {
        foreach (var go in scene.GetRootGameObjects())
            if (go.name == name)
                return go;
        return null;
    }

    private static GameObject Spawn(string prop, Transform parent, Vector3 pos, float rotY, float scale, bool verbose)
    {
        if (!PropCache.TryGetValue(prop, out GameObject asset) || asset == null)
        {
            string path = LabMaterialBuilder.PropsRoot + "/" + prop + "/" + prop + ".fbx";
            asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null)
            {
                Debug.LogError("[Lab] Missing prop asset: " + path);
                return null;
            }
            PropCache[prop] = asset;
        }

        var go = PrefabUtility.InstantiatePrefab(asset, parent) as GameObject;
        if (go == null)
        {
            Debug.LogError("[Lab] Could not instantiate " + prop);
            return null;
        }
        go.name = prop;
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
        go.transform.localScale = Vector3.one * scale;

        TuneRenderers(go);

        if (verbose)
        {
            Bounds b = CalculateBounds(go);
            Debug.Log($"[Lab] Spawned {prop} at {pos} rotY={rotY} scale={scale:F2} boundsSize={b.size} boundsCenter={b.center}");
        }
        return go;
    }

    private static void TuneRenderers(GameObject go)
    {
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            bool anyTransparent = false;
            foreach (var m in r.sharedMaterials)
            {
                if (m == null) continue;
                if (m.HasProperty("_Surface") && m.GetFloat("_Surface") > 0.5f)
                    anyTransparent = true;
            }
            if (anyTransparent)
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    private static Bounds CalculateBounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0)
            return new Bounds(go.transform.position, Vector3.zero);
        Bounds b = rs[0].bounds;
        for (int i = 1; i < rs.Length; i++)
            b.Encapsulate(rs[i].bounds);
        return b;
    }

    private static void CreatePointLight(Transform parent, string name, Vector3 pos, Color color, float intensity, float range)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = color;
        l.intensity = intensity;
        l.range = range;
        l.shadows = LightShadows.None;
        l.renderMode = LightRenderMode.Auto;
    }

    private static Material GetOrCreateSolidMaterial(string name, Color color, float metallic, float smoothness)
    {
        string dir = "Assets/Models/Lab/Materials";
        if (!AssetDatabase.IsValidFolder("Assets/Models/Lab/Materials"))
        {
            if (!AssetDatabase.IsValidFolder("Assets/Models/Lab"))
                AssetDatabase.CreateFolder("Assets/Models", "Lab");
            AssetDatabase.CreateFolder("Assets/Models/Lab", "Materials");
        }
        string path = dir + "/" + name + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        else if (mat.shader != shader)
        {
            mat.shader = shader;
        }
        if (shader != null && shader.name == "Universal Render Pipeline/Lit")
        {
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Surface", 0f);
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.Zero);
            mat.SetFloat("_ZWrite", 1f);
        }
        else
        {
            mat.SetColor("_Color", color);
        }
        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();
        return mat;
    }
}
