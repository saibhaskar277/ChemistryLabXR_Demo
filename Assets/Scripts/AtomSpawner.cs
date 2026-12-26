using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds the atom library UI from <see cref="AtomDatabase"/> and spawns atoms
/// from the pool. Fully data driven: adding an entry to the database adds a
/// UI button without code changes.
/// </summary>
public class AtomSpawner : MonoBehaviour
{
    [Header("Data")]
    [SerializeField] private AtomDatabase database;

    [Header("UI")]
    [SerializeField] private Transform contentRoot;
    [SerializeField] private AtomViewItem itemPrefab;

    [Header("Spawn")]
    [SerializeField] private AtomPool atomPool;
    [SerializeField] private Transform spawnPoint;

    private readonly List<AtomViewItem> spawnedItems = new();
    private bool uiBuilt;

    private void Start()
    {
        BuildUI();
    }

    private void BuildUI()
    {
        if (uiBuilt)
            return;

        if (database == null || contentRoot == null || itemPrefab == null || database.atoms == null)
        {
            Debug.LogError("[AtomSpawner] Database, content root or item prefab is not assigned.", this);
            return;
        }

        uiBuilt = true;

        foreach (var atom in database.atoms)
        {
            if (atom == null)
                continue;

            var item = Instantiate(itemPrefab, contentRoot);
            item.Bind(atom, SpawnAtom);
            spawnedItems.Add(item);
        }
    }

    public void SpawnAtom(AtomType type)
    {
        if (database == null || atomPool == null || spawnPoint == null)
        {
            Debug.LogError("[AtomSpawner] Cannot spawn atom: references are missing.", this);
            return;
        }

        var data = database.GetAtomDataByType(type);
        if (data == null || data.prefab == null)
        {
            Debug.LogError($"[AtomSpawner] No atom prefab registered for '{type}'.", this);
            return;
        }

        atomPool.Spawn(type, spawnPoint.position, spawnPoint.rotation, data.prefab);
    }
}
