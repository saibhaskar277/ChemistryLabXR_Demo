using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Central localization service. Loads a language dataset, resolves missing
/// keys through a fallback language (English by default) and notifies
/// listeners whenever the active language changes.
/// </summary>
public class LocalizationManager : MonoBehaviour
{
    public static LocalizationManager Instance { get; private set; }

    [SerializeField] private LanguageDatabase languageDatabase;

    public bool IsInitialized { get; private set; }
    public TMP_FontAsset CurrentFontStyle { get; private set; }

    [SerializeField] private Language currentLanguage;
    public Language CurrentLanguage => currentLanguage;

    private readonly Dictionary<LocalizationKey, string> localizedText = new();
    private readonly Dictionary<LocalizationKey, string> fallbackText = new();
    private Language? fallbackLanguage;

    public event Action OnLanguageChanged;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        EnsureFallbackLanguage();

        var data = GetLanguageSO(currentLanguage);
        if (data == null && currentLanguage != Language.English)
        {
            Debug.LogWarning($"[Localization] No data for '{currentLanguage}', falling back to English.");
            currentLanguage = Language.English;
            data = GetLanguageSO(Language.English);
        }

        LoadLanguage(data);
    }

    private void EnsureFallbackLanguage()
    {
        if (fallbackLanguage.HasValue)
            return;

        if (currentLanguage == Language.English)
            return;

        SetFallbackLanguage(Language.English);
    }

    public void SetLanguage(Language language)
    {
        if (language == currentLanguage && IsInitialized)
            return;

        var data = GetLanguageSO(language);
        if (data == null)
        {
            Debug.LogError($"[Localization] No LocalizationDataSO found for: {language}");
            return;
        }

        currentLanguage = language;
        EnsureFallbackLanguage();
        LoadLanguage(data);
    }

    public void SetFallbackLanguage(Language language)
    {
        fallbackLanguage = language;
        fallbackText.Clear();

        var data = GetLanguageSO(language);
        if (data == null)
        {
            Debug.LogWarning($"[Localization] Fallback language '{language}' not found.");
            return;
        }

        PopulateEntries(data, fallbackText);
    }

    private LocalizationDataSO GetLanguageSO(Language language)
    {
        if (languageDatabase == null)
        {
            Debug.LogError("[Localization] LanguageDatabaseSO is missing.");
            return null;
        }

        return languageDatabase.languages?.Find(x => x != null && x.languageName == language);
    }

    public void LoadLanguage(LocalizationDataSO data)
    {
        if (data == null)
        {
            Debug.LogError("[Localization] LocalizationDataSO is null!");
            return;
        }

        IsInitialized = false;
        localizedText.Clear();
        PopulateEntries(data, localizedText);

        TMP_FontAsset resolvedFont = data.font;
        if (resolvedFont == null)
            resolvedFont = LanguageFonts.Get(data.languageName);
        if (resolvedFont == null)
            resolvedFont = LanguageFonts.Fallback;

        if (resolvedFont != null)
        {
            LanguageFonts.AddFallback(resolvedFont);
            CurrentFontStyle = resolvedFont;
        }
        else
        {
            CurrentFontStyle = null;
            Debug.LogWarning($"[Localization] No font assigned in '{data.languageName}'.");
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        foreach (LocalizationKey key in Enum.GetValues(typeof(LocalizationKey)))
        {
            if (!localizedText.ContainsKey(key))
                Debug.LogError($"[Localization] Missing key in '{data.languageName}': {key}");
        }
#endif

        IsInitialized = true;
        OnLanguageChanged?.Invoke();
    }

    private static void PopulateEntries(LocalizationDataSO data, Dictionary<LocalizationKey, string> target)
    {
        if (data.entries == null)
            return;

        foreach (var entry in data.entries)
        {
            if (entry == null)
                continue;

            if (string.IsNullOrEmpty(entry.value))
                Debug.LogWarning($"[Localization] Empty value for key '{entry.key}' in '{data.languageName}'.");

            target[entry.key] = entry.value;
        }
    }

    public string GetText(LocalizationKey key)
    {
        if (localizedText.TryGetValue(key, out string value) && !string.IsNullOrEmpty(value))
            return value;

        if (fallbackLanguage.HasValue && fallbackText.TryGetValue(key, out string fallback) && !string.IsNullOrEmpty(fallback))
        {
            Debug.LogWarning($"[Localization] Missing '{key}' in '{currentLanguage}', using fallback.");
            return fallback;
        }

        Debug.LogError($"[Localization] Missing key in all languages: {key}");
        return $"[{key}]";
    }
}
