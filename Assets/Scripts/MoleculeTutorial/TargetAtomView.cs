using System;
using TMPro;
using UnityEngine;

/// <summary>
/// Shows one required atom type and how many of it are still needed.
/// </summary>
public class TargetAtomView : MonoBehaviour
{
    public AtomType targetAtomType { get; private set; }

    [SerializeField] private TextMeshProUGUI targetAtomText;
    [SerializeField] private TextMeshProUGUI atomCount;

    /// <summary>Legacy string-based binder. Prefer the AtomType overload.</summary>
    public void SetTargetAtomData(string atomName, int count)
    {
        if (Enum.TryParse(atomName, out AtomType type))
            SetTargetAtomData(type, atomName, count);
        else
            Debug.LogWarning($"[TargetAtomView] Unknown atom type '{atomName}'.", this);
    }

    public void SetTargetAtomData(AtomType type, string displayName, int count)
    {
        targetAtomType = type;

        if (targetAtomText != null)
            targetAtomText.text = displayName;

        UpdateTargetCount(count);
    }

    public void UpdateTargetCount(int count)
    {
        if (atomCount != null)
            atomCount.text = Mathf.Max(0, count).ToString();
    }
}
