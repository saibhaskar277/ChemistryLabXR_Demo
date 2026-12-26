using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Bridges XR hover/select state of a molecule prefab to the shared molecule
/// info UI through events. Molecule data is resolved lazily so initialization
/// order between this component and the database provider does not matter.
/// </summary>
[RequireComponent(typeof(XRGrabInteractable))]
public class MoleculeInfoHandler : MonoBehaviour
{
    [SerializeField] private MoleculeType moleculeType;

    private XRGrabInteractable grabInteractable;
    private MoleculeData moleculeData;
    private bool dataRequested;

    private bool isHovered;
    private bool isSelected;
    private bool isShowing;

    private void Awake()
    {
        grabInteractable = GetComponent<XRGrabInteractable>();
    }

    private void OnEnable()
    {
        if (grabInteractable != null)
        {
            grabInteractable.hoverEntered.AddListener(OnHoverEntered);
            grabInteractable.hoverExited.AddListener(OnHoverExited);
            grabInteractable.selectEntered.AddListener(OnSelectEntered);
            grabInteractable.selectExited.AddListener(OnSelectExited);
        }
    }

    private void OnDisable()
    {
        if (grabInteractable != null)
        {
            grabInteractable.hoverEntered.RemoveListener(OnHoverEntered);
            grabInteractable.hoverExited.RemoveListener(OnHoverExited);
            grabInteractable.selectEntered.RemoveListener(OnSelectEntered);
            grabInteractable.selectExited.RemoveListener(OnSelectExited);
        }

        isHovered = false;
        isSelected = false;

        if (isShowing)
        {
            isShowing = false;
            EventManager.RaiseEvent(new OnMoleculeDeselectedEvent());
        }
    }

    private static bool CanShowInfo()
    {
        return MoleculeUI.Instance == null || MoleculeUI.Instance.canShowMoleculeInfo;
    }

    private void RefreshUIState()
    {
        bool shouldShow = (isHovered || isSelected) && CanShowInfo();

        if (shouldShow && !isShowing)
        {
            var data = ResolveMoleculeData();
            if (data == null)
                return;

            isShowing = true;
            EventManager.RaiseEvent(new OnMoleculeHoveredEvent(data));
        }
        else if (!shouldShow && isShowing)
        {
            isShowing = false;
            EventManager.RaiseEvent(new OnMoleculeDeselectedEvent());
        }
    }

    private MoleculeData ResolveMoleculeData()
    {
        if (!dataRequested)
        {
            dataRequested = true;
            EventManager.RaiseEvent(new OnMoleculeInfoRequestedEvent(
                moleculeType,
                data => moleculeData = data
            ));
        }

        if (moleculeData == null)
            Debug.LogWarning($"[MoleculeInfoHandler] No MoleculeData found for '{moleculeType}' on '{name}'.", this);

        return moleculeData;
    }

    private void OnHoverEntered(HoverEnterEventArgs args)
    {
        if (!CanShowInfo())
            return;

        isHovered = true;
        RefreshUIState();
    }

    private void OnHoverExited(HoverExitEventArgs args)
    {
        isHovered = false;
        RefreshUIState();
    }

    private void OnSelectEntered(SelectEnterEventArgs args)
    {
        if (!CanShowInfo())
            return;

        isSelected = true;
        RefreshUIState();
    }

    private void OnSelectExited(SelectExitEventArgs args)
    {
        isSelected = false;
        RefreshUIState();
    }
}
