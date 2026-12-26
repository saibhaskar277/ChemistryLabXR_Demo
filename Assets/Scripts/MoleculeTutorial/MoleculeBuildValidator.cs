using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Validates atoms inserted into the tutorial socket against the target
/// molecule's recipe (types AND counts), consumes accepted atoms, tracks
/// progress and announces when the whole molecule has been assembled.
/// </summary>
[RequireComponent(typeof(XRSocketInteractor))]
public class MoleculeBuildValidator : MonoBehaviour
{
    [SerializeField] private MoleculeData targetMolecule;

    private readonly Dictionary<AtomType, int> acceptedCounts = new();
    private Dictionary<AtomType, int> requiredCounts = new();
    private int totalAccepted;
    private int totalRequired;
    private XRSocketInteractor socket;

    private void Awake()
    {
        socket = GetComponent<XRSocketInteractor>();
        CacheRequirements();
    }

    private void OnEnable()
    {
        CacheRequirements();
        socket.selectEntered.AddListener(OnAtomInserted);
    }

    private void OnDisable()
    {
        socket.selectEntered.RemoveListener(OnAtomInserted);
    }

    private void CacheRequirements()
    {
        requiredCounts = MoleculeRecipeMatcher.BuildRequiredCounts(
            targetMolecule != null ? targetMolecule.requirements : null);
        totalRequired = 0;
        foreach (var pair in requiredCounts)
            totalRequired += pair.Value;
    }

    private void OnAtomInserted(SelectEnterEventArgs args)
    {
        if (args?.interactableObject == null)
            return;

        var interactable = args.interactableObject;
        var atom = interactable.transform.GetComponentInParent<AtomController>();
        if (atom == null)
            return;

        var atomType = atom.AtomType;

        if (!CanAcceptAtom(atomType))
        {
            Debug.Log($"[MoleculeBuildValidator] {atomType} is not accepted by {GetTargetName()} right now.");
            ExitSocket(interactable);
            return;
        }

        acceptedCounts.TryGetValue(atomType, out int current);
        acceptedCounts[atomType] = current + 1;
        totalAccepted++;

        // Release the socket before consuming the atom so XR interaction
        // state never references a destroyed object.
        ExitSocket(interactable);
        Destroy(atom.gameObject);

        EventManager.RaiseEvent(new OnAtomAddedEvent(atomType));

        if (totalRequired > 0 && totalAccepted >= totalRequired)
            EventManager.RaiseEvent(new OnMoleculeCreatedEvent(targetMolecule));
    }

    private void ExitSocket(IXRSelectInteractable interactable)
    {
        if (socket == null || interactable == null || !socket.hasSelection)
            return;

        socket.interactionManager?.SelectExit(socket, interactable);
    }

    private bool CanAcceptAtom(AtomType atomType)
    {
        if (!requiredCounts.TryGetValue(atomType, out int required) || required <= 0)
            return false;

        acceptedCounts.TryGetValue(atomType, out int current);
        return current < required;
    }

    /// <summary>True when one more atom of this type can still be accepted.</summary>
    public bool ValidateAtom(AtomType atom)
    {
        return CanAcceptAtom(atom);
    }

    private string GetTargetName()
    {
        return targetMolecule != null
            ? $"{targetMolecule.moleculeName} ({targetMolecule.moleculeType})"
            : "no target molecule";
    }
}
