using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Trigger zone that keeps <see cref="BondManager"/> in sync with the atoms
/// that are currently placed (dropped) inside it. An atom only counts while it
/// is inside the zone AND not being held by an interactor.
/// </summary>
[RequireComponent(typeof(Collider))]
public class BondZone : MonoBehaviour
{
    public BondManager bondManager;

    private readonly HashSet<AtomController> atomsInside = new();

    private void OnTriggerEnter(Collider other)
    {
        var atom = other != null ? other.GetComponentInParent<AtomController>() : null;
        if (atom == null || !atomsInside.Add(atom))
            return;

        atom.SelectionChanged += OnAtomSelectionChanged;

        if (!atom.IsSelected)
            bondManager?.AddAtom(atom);
    }

    private void OnTriggerExit(Collider other)
    {
        var atom = other != null ? other.GetComponentInParent<AtomController>() : null;
        if (atom == null || !atomsInside.Remove(atom))
            return;

        atom.SelectionChanged -= OnAtomSelectionChanged;
        bondManager?.RemoveAtom(atom);
    }

    private void OnAtomSelectionChanged(AtomController atom, bool isSelected)
    {
        if (atom == null || !atomsInside.Contains(atom))
            return;

        if (isSelected)
            bondManager?.RemoveAtom(atom);
        else
            bondManager?.AddAtom(atom);
    }

    private void OnDisable()
    {
        ClearAtoms();
    }

    private void OnDestroy()
    {
        ClearAtoms();
    }

    private void ClearAtoms()
    {
        if (atomsInside.Count == 0)
            return;

        foreach (var atom in atomsInside)
        {
            if (atom == null)
                continue;

            atom.SelectionChanged -= OnAtomSelectionChanged;
            bondManager?.RemoveAtom(atom);
        }

        atomsInside.Clear();
    }
}
