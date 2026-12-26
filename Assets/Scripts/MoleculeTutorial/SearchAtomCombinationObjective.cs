using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Counts how many atoms of each required type have been supplied and completes
/// once the full <see cref="TargetCombination"/> recipe is satisfied.
/// </summary>
public class SearchAtomCombinationObjective : BaseQuestObjective
{
    public MoleculeData TargetCombination { get; }

    private readonly Dictionary<AtomType, int> requiredCounts = new();
    private readonly Dictionary<AtomType, int> foundAtoms = new();
    private int totalRequired;
    private int totalFound;

    public SearchAtomCombinationObjective(string description, MoleculeData targetCombination)
        : base(description)
    {
        TargetCombination = targetCombination;
        requiredCounts = MoleculeRecipeMatcher.BuildRequiredCounts(targetCombination != null ? targetCombination.requirements : null);
        foreach (var pair in requiredCounts)
            totalRequired += pair.Value;
    }

    public override void StartObjective()
    {
        base.StartObjective();
        foundAtoms.Clear();
        totalFound = 0;
    }

    public void AtomFound(AtomType atomType)
    {
        if (IsCompleted || TargetCombination == null)
            return;

        if (!requiredCounts.TryGetValue(atomType, out int required) || required <= 0)
            return;

        foundAtoms.TryGetValue(atomType, out int current);
        if (current >= required)
            return;

        foundAtoms[atomType] = current + 1;
        totalFound++;
        CheckCompletion();
    }

    public int GetFoundCount(AtomType atomType)
    {
        return foundAtoms.TryGetValue(atomType, out int count) ? count : 0;
    }

    private void CheckCompletion()
    {
        if (totalRequired <= 0 || TargetCombination == null)
            return;

        if (totalFound >= totalRequired)
            CompleteObjective();
    }

    public override void CompleteObjective()
    {
        if (IsCompleted)
            return;

        base.CompleteObjective();
        Debug.Log("Correct atom combination found!");
    }
}
