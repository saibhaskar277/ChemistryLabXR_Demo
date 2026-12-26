using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

/// <summary>
/// Resolves a TMP font for each Indian regional language at runtime.
/// The Noto Sans TTF files live in Resources/Localization/Fonts so they are
/// included in builds; each language gets a cached dynamic SDF font asset.
/// Hindi/Marathi use the pre-built Devanagari SDF asset on the language data.
/// </summary>
public static class LanguageFonts
{
    private const string ResourceFolder = "Localization/Fonts/";
    private const string BaseFontResource = "Fonts & Materials/LiberationSans SDF";

    private static readonly Dictionary<Language, TMP_FontAsset> cache = new();
    private static TMP_FontAsset baseFont;
    private static bool baseResolved;

    /// <summary>Latin/fallback font used for English and for missing glyphs.</summary>
    public static TMP_FontAsset Fallback
    {
        get
        {
            ResolveBase();
            return baseFont;
        }
    }

    /// <summary>Returns a cached dynamic font asset for the language, or null if it uses the asset's own font.</summary>
    public static TMP_FontAsset Get(Language language)
    {
        if (cache.TryGetValue(language, out TMP_FontAsset existing) && existing != null)
            return existing;

        string file = ResourceFile(language);
        if (string.IsNullOrEmpty(file))
            return null;

        Font source = Resources.Load<Font>(ResourceFolder + file);
        if (source == null)
        {
            Debug.LogWarning($"[LanguageFonts] Font resource not found: {ResourceFolder}{file}");
            return null;
        }

        TMP_FontAsset font = TMP_FontAsset.CreateFontAsset(
            source, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);

        if (font == null)
        {
            Debug.LogWarning($"[LanguageFonts] Could not create TMP font asset from {file}");
            return null;
        }

        font.name = source.name + " SDF (Runtime)";
        AddFallback(font);
        cache[language] = font;
        return font;
    }

    /// <summary>Adds the base Latin font as a fallback so mixed English/native text renders.</summary>
    public static void AddFallback(TMP_FontAsset font)
    {
        if (font == null)
            return;

        ResolveBase();
        if (baseFont == null || font == baseFont)
            return;

        if (font.fallbackFontAssetTable == null)
            font.fallbackFontAssetTable = new List<TMP_FontAsset>();

        if (!font.fallbackFontAssetTable.Contains(baseFont))
            font.fallbackFontAssetTable.Add(baseFont);
    }

    private static void ResolveBase()
    {
        if (baseResolved)
            return;

        baseResolved = true;
        baseFont = Resources.Load<TMP_FontAsset>(BaseFontResource);
        if (baseFont == null)
            Debug.LogWarning("[LanguageFonts] Base TMP font not found: " + BaseFontResource);
    }

    private static string ResourceFile(Language language) => language switch
    {
        Language.Kannada => "NotoSansKannada-Regular",
        Language.Tamil => "NotoSansTamil-Regular",
        Language.Telugu => "NotoSansTelugu-Regular",
        Language.Malayalam => "NotoSansMalayalam-Regular",
        Language.Bengali => "NotoSansBengali-Regular",
        Language.Gujarati => "NotoSansGujarati-Regular",
        Language.Punjabi => "NotoSansGurmukhi-Regular",
        Language.Odia => "NotoSansOriya-Regular",
        Language.Assamese => "NotoSansBengali-Regular",
        Language.Urdu => "NotoSansArabic-Regular",
        _ => null,   // English, Spanish, Hindi and Marathi use the font assigned on the data asset
    };
}
