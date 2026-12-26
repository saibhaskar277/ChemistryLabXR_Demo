using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Generic per-atom-type object pool. Resets atom physics/selection state on
/// reuse and guards against double-returns and prefab/type mismatches.
/// </summary>
public class AtomPool : MonoBehaviour
{
    private sealed class PoolBucket
    {
        public readonly Queue<AtomController> Items = new();
    }

    private readonly Dictionary<AtomType, PoolBucket> pools = new();
    private readonly HashSet<AtomController> pooled = new();

    public AtomController Spawn(AtomType type, Vector3 position, Quaternion rotation, GameObject prefab)
    {
        if (prefab == null)
        {
            Debug.LogError($"[AtomPool] Cannot spawn '{type}': prefab is null.", this);
            return null;
        }

        if (!prefab.TryGetComponent(out AtomController prefabAtom))
        {
            Debug.LogError($"[AtomPool] Prefab '{prefab.name}' is missing an AtomController.", prefab);
            return null;
        }

        if (prefabAtom.AtomType != type)
        {
            Debug.LogError($"[AtomPool] Prefab '{prefab.name}' is registered as '{prefabAtom.AtomType}' but was requested as '{type}'.", prefab);
            return null;
        }

        var bucket = GetOrCreateBucket(type);
        AtomController atom = null;
        while (bucket.Items.Count > 0 && atom == null)
            atom = bucket.Items.Dequeue();

        if (atom == null)
            atom = Instantiate(prefab, transform).GetComponent<AtomController>();

        pooled.Remove(atom);
        atom.transform.SetParent(null, false);
        atom.ResetForPool();
        atom.transform.SetPositionAndRotation(position, rotation);
        atom.gameObject.SetActive(true);
        return atom;
    }

    public void ReturnToPool(AtomController atom)
    {
        if (atom == null || !pooled.Add(atom))
            return;

        atom.ResetForPool();
        atom.transform.SetParent(transform, false);
        atom.gameObject.SetActive(false);

        GetOrCreateBucket(atom.AtomType).Items.Enqueue(atom);
    }

    public int GetPooledCount(AtomType type)
    {
        return pools.TryGetValue(type, out var bucket) ? bucket.Items.Count : 0;
    }

    private PoolBucket GetOrCreateBucket(AtomType type)
    {
        if (!pools.TryGetValue(type, out var bucket))
        {
            bucket = new PoolBucket();
            pools[type] = bucket;
        }

        return bucket;
    }
}
