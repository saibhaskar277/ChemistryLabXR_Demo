using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Data-driven tutorial HUD: builds one <see cref="TargetAtomView"/> per
/// required atom type, tracks remaining counts from atom-added events and
/// updates the description text.
/// </summary>
public class BuildMoleculeUI : MonoBehaviour
{
    [FormerlySerializedAs("atomsCointainer")]
    [SerializeField] private Transform atomsContainer;

    [FormerlySerializedAs("TargetAtomViewPrefab")]
    [SerializeField] private TargetAtomView targetAtomViewPrefab;

    [SerializeField] private TMP_Text descriptionText;

    private readonly Dictionary<AtomType, TargetAtomView> targetViews = new();
    private readonly Dictionary<AtomType, int> remainingAtoms = new();
    private string moleculeName;
    private bool initialized;

    private void OnEnable()
    {
        EventManager.ListenEvent<OnAtomAddedEvent>(OnAtomAddedEventListener);
    }

    private void OnDisable()
    {
        EventManager.StopListening<OnAtomAddedEvent>(OnAtomAddedEventListener);
    }

    public void Initialize(MoleculeData molecule)
    {
        if (molecule == null)
        {
            Debug.LogError("[BuildMoleculeUI] Target molecule is null.", this);
            return;
        }

        Initialize(molecule.requirements, molecule.moleculeName);
    }

    public void Initialize(IReadOnlyList<AtomRequirement> atomRequirements, string displayName = null)
    {
        ClearTargets();

        moleculeName = displayName;
        var required = MoleculeRecipeMatcher.BuildRequiredCounts(atomRequirements);

        if (atomsContainer == null || targetAtomViewPrefab == null)
        {
            Debug.LogError("[BuildMoleculeUI] Container or target atom view prefab is not assigned.", this);
            return;
        }

        foreach (var pair in required)
        {
            if (pair.Value <= 0)
                continue;

            var view = Instantiate(targetAtomViewPrefab, atomsContainer);
            view.SetTargetAtomData(pair.Key, pair.Key.ToString(), pair.Value);
            targetViews[pair.Key] = view;
            remainingAtoms[pair.Key] = pair.Value;
        }

        initialized = true;
        RefreshDescription();
    }

    private void ClearTargets()
    {
        foreach (var view in targetViews.Values)
        {
            if (view != null)
                Destroy(view.gameObject);
        }

        targetViews.Clear();
        remainingAtoms.Clear();
        initialized = false;
    }

    private void OnAtomAddedEventListener(OnAtomAddedEvent evt)
    {
        OnAtomAdded(evt.atomType);
    }

    public void OnAtomAdded(AtomType atom)
    {
        if (!initialized || !remainingAtoms.TryGetValue(atom, out int remaining) || remaining <= 0)
            return;

        remaining--;
        remainingAtoms[atom] = remaining;

        if (targetViews.TryGetValue(atom, out var view) && view != null)
            view.UpdateTargetCount(remaining);

        RefreshDescription();
    }

    private void RefreshDescription()
    {
        if (descriptionText == null)
            return;

        List<string> parts = new();
        foreach (var pair in remainingAtoms)
        {
            if (pair.Value > 0)
                parts.Add($"{pair.Value} {pair.Key}");
        }

        if (parts.Count == 0)
        {
            descriptionText.text = string.IsNullOrEmpty(moleculeName)
                ? "Molecule completed!"
                : $"{moleculeName} completed!";
        }
        else
        {
            descriptionText.text = "Remaining: " + string.Join(", ", parts);
        }
    }
}
