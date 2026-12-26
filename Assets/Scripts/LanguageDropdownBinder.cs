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

    private void Start()
    {
        SyncToCurrentLanguage();
    }

    private void OnDestroy()
    {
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
        OnLanguageSelected?.Invoke(selectedLanguage);
    }
}
