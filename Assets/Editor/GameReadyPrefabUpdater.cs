// GameReadyPrefabUpdater.cs
// Swaps the primitive sphere/bond visuals inside the existing atom and molecule
// prefabs for the generated game-ready FBX models, while preserving every
// serialized component (Rigidbody, XRGrabInteractable, AtomController,
// MoleculeInfoHandler, anchors) and the prefab GUIDs referenced by scenes,
// databases and MoleculeData assets.
//
// Runs automatically once per domain load for every prefab whose game-ready
// FBX + material exist and that does not yet contain a "GameReadyVisual" child.

using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class GameReadyPrefabUpdater
{
    private const string GameReadyRoot = "Assets/Models/GameReady";
    private const string VisualChildName = "GameReadyVisual";
    private const float AtomDiameter = 0.30f;   // matches SphereCollider radius 0.15
    private const float MoleculeMaxSize = 1.0f; // max bounding dimension in metres
    // Bump to force every prefab to rebuild its GameReadyVisual on next domain load
    // (e.g. after the FBX visual asset was replaced).
    private const int VisualRevision = 3;

    private struct Mapping
    {
        public string assetName;   // folder / fbx / material name under GameReady
        public string prefabPath;
        public bool isAtom;

        public Mapping(string assetName, string prefabPath, bool isAtom)
        {
            this.assetName = assetName;
            this.prefabPath = prefabPath;
            this.isAtom = isAtom;
        }
    }

    private static readonly Mapping[] Mappings =
    {
        new Mapping("HydrogenAtom", "Assets/Models/Prefabs/hydrogenAtom.prefab", true),
        new Mapping("OxygenAtom", "Assets/Models/Prefabs/oxygenAtom.prefab", true),
        new Mapping("CarbonAtom", "Assets/Models/Prefabs/carbonAtom.prefab", true),
        new Mapping("NitrogenAtom", "Assets/Models/Prefabs/nitrogenAtom.prefab", true),
        new Mapping("Water", "Assets/Models/Prefabs/Molecules/H2OMolecule.prefab", false),
        new Mapping("CarbonDioxide", "Assets/Models/Prefabs/Molecules/Co2Molecule.prefab", false),
        new Mapping("Methane", "Assets/Models/Prefabs/Molecules/CH4Molecule.prefab", false),
        new Mapping("Ammonia", "Assets/Models/Prefabs/Molecules/NH3Molecule.prefab", false),
        new Mapping("Hydrogen", "Assets/Models/Prefabs/Molecules/H2Molecule.prefab", false),
        new Mapping("Oxygen", "Assets/Models/Prefabs/Molecules/O2Molecule.prefab", false),
        new Mapping("Nitrogen", "Assets/Models/Prefabs/Molecules/N2Molecule.prefab", false),
    };

    [InitializeOnLoadMethod]
    private static void RegisterAutoApply()
    {
        EditorApplication.delayCall += AutoApply;
    }

    [MenuItem("Assets/Game Ready/Apply Models To Prefabs")]
    private static void ApplyAllMenu()
    {
        ApplyAll(true);
        EditorPrefs.SetInt("GameReady.VisualRevision", VisualRevision);
    }

    private static void AutoApply()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += AutoApply;
            return;
        }

        int rev = EditorPrefs.GetInt("GameReady.VisualRevision", 0);
        ApplyAll(rev != VisualRevision);
        EditorPrefs.SetInt("GameReady.VisualRevision", VisualRevision);
    }

    private static void ApplyAll(bool force)
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += () => ApplyAll(force);
            return;
        }

        foreach (var map in Mappings)
        {
            string folder = GameReadyRoot + "/" + map.assetName;
            string fbxPath = folder + "/" + map.assetName + ".fbx";
            string matPath = folder + "/Materials/M_" + map.assetName + ".mat";
            bool procedural = System.IO.File.Exists(folder + "/procedural.json");

            if (AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath) == null)
                continue; // asset not imported yet; retried on next domain load / menu run
            if (!procedural && AssetDatabase.LoadAssetAtPath<Material>(matPath) == null)
                continue; // material builder has not run yet
            if (!System.IO.File.Exists(map.prefabPath))
                continue;

            ApplyToPrefab(map, fbxPath, force);
        }
    }

    private static void ApplyToPrefab(Mapping map, string fbxPath, bool force)
    {
        string prefabPath = map.prefabPath;
        GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
        if (root == null)
            return;

        try
        {
            Transform existing = root.transform.Find(VisualChildName);
            if (existing != null && !force && !ContainsCollisionHelper(existing))
                return;

            if (existing != null)
                UnityEngine.Object.DestroyImmediate(existing.gameObject);

            // Remove legacy primitive visuals (spheres/bonds) and any colliders
            // living on them. Empty anchors (e.g. "Attach") are preserved.
            var toRemove = new List<GameObject>();
            foreach (Transform child in root.transform)
            {
                bool hasVisual = child.GetComponentInChildren<MeshFilter>(true) != null
                                 || child.GetComponentInChildren<MeshRenderer>(true) != null
                                 || child.GetComponentInChildren<Collider>(true) != null;
                if (hasVisual)
                    toRemove.Add(child.gameObject);
            }

            foreach (var go in toRemove)
                UnityEngine.Object.DestroyImmediate(go);

            // Root collider setup.
            if (map.isAtom)
            {
                var sphere = root.GetComponent<SphereCollider>();
                if (sphere == null)
                    sphere = root.AddComponent<SphereCollider>();
                sphere.radius = AtomDiameter * 0.5f;
                sphere.center = Vector3.zero;
            }
            else
            {
                foreach (var col in root.GetComponents<Collider>())
                    UnityEngine.Object.DestroyImmediate(col);
            }

            // Instantiate the generated model as a nested model prefab instance.
            var modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset, root.transform);
            if (visual == null)
            {
                Debug.LogError($"[GameReadyPrefabUpdater] Failed to instantiate {fbxPath}");
                return;
            }

            visual.name = VisualChildName;
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one;

            // Unity imports UCX_ helper meshes as extra renderable children.
            // Collision is handled explicitly on the prefab root, so remove
            // the helper meshes from the visual hierarchy.
            foreach (Transform t in visual.GetComponentsInChildren<Transform>(true))
            {
                if (t != null && t != visual.transform && IsCollisionHelperName(t.name))
                    UnityEngine.Object.DestroyImmediate(t.gameObject);
            }

            Bounds bounds;
            LogHierarchy(visual);
            if (!TryCalculateBounds(root.transform, visual, out bounds))
            {
                Debug.LogError($"[GameReadyPrefabUpdater] No renderers found in {fbxPath}");
                return;
            }

            float maxDim = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            if (maxDim <= 0.0001f)
            {
                Debug.LogError($"[GameReadyPrefabUpdater] Degenerate bounds in {fbxPath}");
                return;
            }

            float targetSize = map.isAtom ? AtomDiameter : MoleculeMaxSize;
            float scale = targetSize / maxDim;
            visual.transform.localScale = Vector3.one * scale;

            // Centre the visual on the prefab pivot. bounds.center is in root
            // local space because visual is currently at the root origin.
            visual.transform.localPosition = -bounds.center * scale;

            if (!map.isAtom)
            {
                var box = root.AddComponent<BoxCollider>();
                box.center = Vector3.zero;
                box.size = bounds.size * scale;
            }

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Debug.Log($"[GameReadyPrefabUpdater] Updated {prefabPath} with {map.assetName} " +
                      $"(bounds size {bounds.size}, scale {scale:F3}, localPos {visual.transform.localPosition})");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static bool TryCalculateBounds(Transform root, GameObject visual, out Bounds bounds)
    {
        Renderer[] renderers = visual.GetComponentsInChildren<Renderer>(true);
        bool hasAny = false;
        bounds = new Bounds(Vector3.zero, Vector3.zero);

        foreach (var renderer in renderers)
        {
            if (renderer != null && IsCollisionHelperName(renderer.gameObject.name))
                continue;

            if (renderer is MeshRenderer || renderer is SkinnedMeshRenderer)
            {
                // Convert renderer world bounds to root local space.
                if (!hasAny)
                {
                    bounds = ToRootSpace(root, renderer.bounds);
                    hasAny = true;
                }
                else
                {
                    bounds.Encapsulate(ToRootSpace(root, renderer.bounds));
                }
            }
        }

        return hasAny;
    }

    private static bool ContainsCollisionHelper(Transform parent)
    {
        foreach (Transform t in parent.GetComponentsInChildren<Transform>(true))
        {
            if (t != parent && IsCollisionHelperName(t.name))
                return true;
        }
        return false;
    }

    private static bool IsCollisionHelperName(string name)
    {
        return name.StartsWith("UCX_") || name.StartsWith("UBX_")
            || name.StartsWith("USP_") || name.StartsWith("UCP_");
    }

    private static Bounds ToRootSpace(Transform root, Bounds worldBounds)
    {
        Vector3 min = worldBounds.min;
        Vector3 max = worldBounds.max;
        Vector3 localCenter = root.InverseTransformPoint(worldBounds.center);
        Vector3 localExtents = new Vector3(
            Mathf.Abs(root.InverseTransformVector(max - min).x) * 0.5f,
            Mathf.Abs(root.InverseTransformVector(max - min).y) * 0.5f,
            Mathf.Abs(root.InverseTransformVector(max - min).z) * 0.5f);
        return new Bounds(localCenter, localExtents * 2f);
    }

    private static void LogHierarchy(GameObject go)
    {
        var sb = new System.Text.StringBuilder();
        sb.Append("[GameReadyPrefabUpdater] Hierarchy of ").Append(go.name).Append(": ");
        foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
        {
            sb.Append(t.name).Append('[');
            foreach (var c in t.GetComponents<Component>())
                sb.Append(c == null ? "null" : c.GetType().Name).Append(',');
            sb.Append("] ");
        }
        Debug.Log(sb.ToString());
    }
}
