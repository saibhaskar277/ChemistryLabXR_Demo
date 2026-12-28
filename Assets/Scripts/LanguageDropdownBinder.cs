using ChemistryLab.Presentation;
using static ChemistryLab.Presentation.LabSurface;
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Binds the language dropdown to the <see cref="Language"/> enum and
/// LocalizationManager in a data-driven way.
/// </summary>
public class LanguageDropdownBinder : MonoBehaviour
{
    [SerializeField] private TMP_Dropdown dropdown;

    public Action<Language> OnLanguageSelected;

    private readonly List<Language> languages = new();

    private void Awake()
    {
        if (dropdown == null)
        {
            Debug.LogError("[LanguageDropdownBinder] Dropdown is not assigned.", this);
            return;
        }

        PopulateDropdown();
        dropdown.onValueChanged.AddListener(OnDropdownChanged);
    }

    private TMP_Text selected;
    private LocalizationManager manager;

    private void Start()
    {
        manager = LocalizationManager.Instance;
        if (manager == null || dropdown == null || !GetComponentInParent<Canvas>()) return;
        dropdown.gameObject.SetActive(false);
        foreach (var text in GetComponentsInChildren<TMP_Text>(true))
            if (text.transform.parent == transform) text.gameObject.SetActive(false);

        var panel = Panel(transform, "Language selector");
        Label(panel, "Language", 40, 20, 455, 90, 54, White, true);
        selected = Label(panel, "", 510, 20, 410, 90, 38, Mint, true, true);
        manager.OnLanguageChanged += RefreshSelection;
        RefreshSelection();
        new LabPages<Language>(panel, languages, 4, DrawLanguage);
    }

    private void DrawLanguage(Language language, RectTransform cell)
    {
        var tile = ActionTile(cell, 0, 0, 432, cell.rect.height,
            () => OnDropdownChanged(languages.IndexOf(language)));
        Label(tile.transform, language.ToString(), 12, 0, 408, cell.rect.height, 38, White, true, true);
    }

    private void RefreshSelection()
    {
        SyncToCurrentLanguage();
        selected.text = manager.CurrentLanguage.ToString();
    }

    private void OnDestroy()
    {
        if (manager != null) manager.OnLanguageChanged -= RefreshSelection;
        if (dropdown != null)
            dropdown.onValueChanged.RemoveListener(OnDropdownChanged);
    }

    private void PopulateDropdown()
    {
        languages.Clear();
        dropdown.ClearOptions();

        var options = new List<string>();
        foreach (Language language in Enum.GetValues(typeof(Language)))
        {
            languages.Add(language);
            options.Add(language.ToString());
        }

        dropdown.AddOptions(options);
    }

    private void SyncToCurrentLanguage()
    {
        var manager = LocalizationManager.Instance;
        if (dropdown == null || manager == null)
            return;

        int index = languages.IndexOf(manager.CurrentLanguage);
        if (index < 0)
            return;

        dropdown.SetValueWithoutNotify(index);
    }

    private void OnDropdownChanged(int index)
    {
        if (index < 0 || index >= languages.Count)
            return;

        Language selectedLanguage = languages[index];
        LocalizationManager.Instance?.SetLanguage(selectedLanguage);
        if (manager != null && manager.CurrentLanguage == selectedLanguage)
            OnLanguageSelected?.Invoke(selectedLanguage);
        else if (selected != null) selected.text = selectedLanguage + " unavailable";
    }
}
