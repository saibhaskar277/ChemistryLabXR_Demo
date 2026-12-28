using static ChemistryLab.Presentation.LabSurface;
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

    private readonly Dictionary<AtomType, int> remaining = new();
    private readonly Dictionary<AtomType, TMP_Text> counters = new();
    private RectTransform root, fill;
    private TMP_Text progress;
    private int total, accepted;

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
        if (!GetComponentInParent<Canvas>()) return;
        if (root != null)
        {
            root.gameObject.SetActive(false);
            Destroy(root.gameObject);
        }
        if (atomsContainer != null) atomsContainer.gameObject.SetActive(false);
        if (descriptionText != null) descriptionText.gameObject.SetActive(false);
        remaining.Clear();
        counters.Clear();
        total = accepted = 0;
        var recipe = MoleculeRecipeMatcher.BuildRequiredCounts(atomRequirements);
        root = Panel(transform, "Guided assembly");
        Label(root, displayName ?? "Build molecule", 40, 24, 670, 88, 54, White, true);
        progress = Label(root, "", 718, 24, 202, 88, 44, Mint, true, true);
        Block(root, "Track", 40, 128, 880, 16, Tile);
        fill = Block(root, "Progress", 40, 128, 0, 16, Mint).rectTransform;
        int i = 0;
        foreach (var pair in recipe)
        {
            remaining.Add(pair.Key, pair.Value);
            total += pair.Value;
            float height = 410f / recipe.Count;
            float y = 172 + i++ * height;
            Block(root, "Requirement", 40, y, 880, height - 10, Tile);
            Label(root, pair.Key.ToString(), 68, y, 540, height - 10, 40, White, true);
            counters[pair.Key] = Label(root, pair.Value.ToString(), 624, y, 270, height - 10, 40, Soft, true, true);
        }
        descriptionText = Label(root, "", 40, 594, 880, 92, 37, Mint, true, true);
        Refresh();
    }

    private void OnAtomAddedEventListener(OnAtomAddedEvent evt) => OnAtomAdded(evt.atomType);

    public void OnAtomAdded(AtomType atom)
    {
        if (!remaining.TryGetValue(atom, out int count) || count <= 0) return;
        remaining[atom] = --count;
        accepted++;
        counters[atom].text = count == 0 ? "Done" : count.ToString();
        if (count == 0) counters[atom].color = Mint;
        Refresh();
    }

    private void Refresh()
    {
        progress.text = $"{accepted} / {total}";
        fill.sizeDelta = new Vector2(total == 0 ? 0 : 880f * accepted / total, 16);
        descriptionText.text = total == 0 ? "No recipe assigned" :
            accepted == total ? "Assembly complete" : "Place the remaining atoms in the socket";
    }
}
