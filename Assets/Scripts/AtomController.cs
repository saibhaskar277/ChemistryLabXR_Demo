using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// XR interactable atom. Owns only its own state (type, selection, physics
/// reset). Bond-zone membership is handled by <see cref="BondZone"/> so pooling
/// and selection state can never leave stale references behind.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class AtomController : XRGrabInteractable
{
    [SerializeField] private AtomType atomType;

    public AtomType AtomType => atomType;
    public bool IsSelected { get; private set; }

    /// <summary>Raised when the atom starts/stops being grabbed. bool = isSelected.</summary>
    public event Action<AtomController, bool> SelectionChanged;

    private Rigidbody body;

    protected override void Awake()
    {
        base.Awake();
        body = GetComponent<Rigidbody>();
    }

    protected override void OnSelectEntered(SelectEnterEventArgs args)
    {
        base.OnSelectEntered(args);
        SetSelected(true);
    }

    protected override void OnSelectExited(SelectExitEventArgs args)
    {
        base.OnSelectExited(args);
        SetSelected(false);
    }

    protected override void OnDisable()
    {
        // Never leak a selected state when pooled/deactivated. Zone membership
        // is cleared separately through trigger exit, so reset silently.
        IsSelected = false;
        base.OnDisable();
    }

    /// <summary>Called by the pool when spawning/recycling the atom.</summary>
    public void ResetForPool()
    {
        // Silently clear state: a pooled atom must not notify listeners and
        // re-enter the bond zone while it is being recycled.
        IsSelected = false;

        if (body != null)
        {
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }
    }

#if UNITY_EDITOR
    /// <summary>Editor helper used by the asset setup pipeline.</summary>
    public void EditorSetAtomType(AtomType type) => atomType = type;
#endif

    private void SetSelected(bool selected)
    {
        if (IsSelected == selected)
            return;

        IsSelected = selected;
        SelectionChanged?.Invoke(this, selected);
    }
}
