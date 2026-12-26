using System.Collections.Generic;

/// <summary>
/// Pure, reusable recipe matching logic shared by the main lab and the tutorial.
/// A molecule requirement list may contain multiple entries for the same atom
/// type; those are merged before comparing counts.
/// </summary>
public static class MoleculeRecipeMatcher
{
    public static bool TryFindMatch(
        IReadOnlyList<MoleculeData> molecules,
        IReadOnlyCollection<AtomController> atoms,
        out MoleculeData match)
    {
        match = null;

        if (molecules == null || atoms == null || atoms.Count == 0)
            return false;

        var types = new List<AtomType>(atoms.Count);
        foreach (var atom in atoms)
        {
            if (atom != null)
                types.Add(atom.AtomType);
        }

        return TryFindMatch(molecules, types, out match);
    }

    public static bool TryFindMatch(
        IReadOnlyList<MoleculeData> molecules,
        IReadOnlyList<AtomType> atoms,
        out MoleculeData match)
    {
        match = null;

        if (molecules == null || atoms == null || atoms.Count == 0)
            return false;

        for (int i = 0; i < molecules.Count; i++)
        {
            var molecule = molecules[i];
            if (Matches(molecule, atoms))
            {
                match = molecule;
                return true;
            }
        }

        return false;
    }

    public static bool Matches(MoleculeData molecule, IReadOnlyList<AtomType> atoms)
    {
        if (molecule == null || molecule.requirements == null || molecule.requirements.Count == 0)
            return false;

        if (atoms == null || atoms.Count == 0)
            return false;

        var required = BuildRequiredCounts(molecule.requirements);
        if (required == null || required.Count == 0)
            return false;

        int totalRequired = 0;
        foreach (var pair in required)
            totalRequired += pair.Value;

        if (totalRequired != atoms.Count)
            return false;

        var available = new Dictionary<AtomType, int>(required.Count);
        for (int i = 0; i < atoms.Count; i++)
        {
            var type = atoms[i];
            available.TryGetValue(type, out int current);
            available[type] = current + 1;
        }

        foreach (var pair in required)
        {
            if (!available.TryGetValue(pair.Key, out int count) || count != pair.Value)
                return false;
        }

        return available.Count == required.Count;
    }

    public static Dictionary<AtomType, int> BuildRequiredCounts(IReadOnlyList<AtomRequirement> requirements)
    {
        var required = new Dictionary<AtomType, int>();
        if (requirements == null)
            return required;

        for (int i = 0; i < requirements.Count; i++)
        {
            var requirement = requirements[i];
            if (requirement == null || requirement.count <= 0)
                continue;

            required.TryGetValue(requirement.atomType, out int current);
            required[requirement.atomType] = current + requirement.count;
        }

        return required;
    }
}
