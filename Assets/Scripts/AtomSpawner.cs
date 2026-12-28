using ChemistryLab.Presentation;
using static ChemistryLab.Presentation.LabSurface;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds the atom library UI from <see cref="AtomDatabase"/> and spawns atoms
/// from the pool. Fully data driven: adding an entry to the database adds a
/// UI button without code changes.
/// </summary>
public class AtomSpawner : MonoBehaviour
{
    [Header("Data")]
    [SerializeField] private AtomDatabase database;

    [Header("UI")]
    [SerializeField] private Transform contentRoot;
    [SerializeField] private AtomViewItem itemPrefab;

    [Header("Spawn")]
    [SerializeField] private AtomPool atomPool;
    [SerializeField] private Transform spawnPoint;

    private TMPro.TMP_Text heading;
    private LocalizationManager localization;

    private void Start()
    {
        if (database == null || database.atoms == null || contentRoot == null || !GetComponentInParent<Canvas>())
            return;

        var panel = Panel(transform, "Element library");
        contentRoot.gameObject.SetActive(false);
        foreach (var label in GetComponentsInChildren<TMPro.TMP_Text>(true))
            if (label.transform.parent == transform) label.gameObject.SetActive(false);

        heading = Label(panel, "", 40, 22, 880, 88, 56, White, true);
        localization = LocalizationManager.Instance;
        if (localization != null) localization.OnLanguageChanged += RefreshHeading;
        RefreshHeading();
        var entries = database.atoms.FindAll(a => a != null && a.prefab != null);
        new LabPages<AtomViewItemData>(panel, entries, 2, DrawAtom);
    }

    private void RefreshHeading()
    {
        heading.text = localization == null ? "Atom library" : localization.GetText(LocalizationKey.AtomLibraryText);
        if (localization != null && localization.CurrentFontStyle != null) heading.font = localization.CurrentFontStyle;
        heading.isRightToLeftText = localization != null && localization.CurrentLanguage == Language.Urdu;
    }

    private void OnDestroy()
    {
        if (localization != null) localization.OnLanguageChanged -= RefreshHeading;
    }

    private void DrawAtom(AtomViewItemData data, RectTransform cell)
    {
        var tile = ActionTile(cell, 0, 0, 432, 215, () => SpawnAtom(data.atomType)).transform;
        var accent = data.atomType switch
        {
            AtomType.Oxygen => Hex("#FF958D"),
            AtomType.Nitrogen => Hex("#8DBEFF"),
            AtomType.Carbon => Hex("#D4BEFF"),
            _ => Mint
        };
        Block(tile, "Edge", 0, 0, 7, 215, accent);
        if (data.icon != null)
        {
            var icon = Block(tile, "Atom", 288, 28, 116, 116, White);
            icon.sprite = data.icon;
            icon.preserveAspect = true;
        }
        Label(tile, data.atomType.ToString().Substring(0, 1), 30, 12, 230, 118, 88, accent, true);
        Label(tile, data.displayName, 32, 134, 322, 64, 39, White, true);
        Label(tile, "+", 358, 132, 58, 66, 46, Mint, true, true);
    }

    public void SpawnAtom(AtomType type)
    {
        if (database == null || atomPool == null || spawnPoint == null)
        {
            Debug.LogError("[AtomSpawner] Cannot spawn atom: references are missing.", this);
            return;
        }

        var data = database.GetAtomDataByType(type);
        if (data == null || data.prefab == null)
        {
            Debug.LogError($"[AtomSpawner] No atom prefab registered for '{type}'.", this);
            return;
        }

        atomPool.Spawn(type, spawnPoint.position, spawnPoint.rotation, data.prefab);
    }
}
