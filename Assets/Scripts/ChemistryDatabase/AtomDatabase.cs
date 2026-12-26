using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "XR Chemistry/Atom Database")]
public class AtomDatabase : ScriptableObject
{
    public List<AtomViewItemData> atoms = new();

    public AtomViewItemData GetAtomDataByType(AtomType type)
    {
        if (atoms == null)
            return null;

        for (int i = 0; i < atoms.Count; i++)
        {
            var data = atoms[i];
            if (data != null && data.atomType == type)
                return data;
        }

        return null;
    }
}

[System.Serializable]
public class AtomViewItemData
{
    public AtomType atomType;
    public string displayName;
    public Sprite icon;
    public GameObject prefab;
}
