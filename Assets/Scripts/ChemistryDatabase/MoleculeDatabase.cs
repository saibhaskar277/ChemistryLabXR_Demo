using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "XR Chemistry/Molecule Database")]
public class MoleculeDatabase : ScriptableObject
{
    [SerializeField] private List<MoleculeData> molecules = new();

    public IReadOnlyList<MoleculeData> GetAllMolecules()
    {
        return molecules ?? (IReadOnlyList<MoleculeData>)System.Array.Empty<MoleculeData>();
    }

    public MoleculeData GetMoleculeByType(MoleculeType type)
    {
        if (molecules == null)
            return null;

        for (int i = 0; i < molecules.Count; i++)
        {
            var molecule = molecules[i];
            if (molecule != null && molecule.moleculeType == type)
                return molecule;
        }

        return null;
    }
}
