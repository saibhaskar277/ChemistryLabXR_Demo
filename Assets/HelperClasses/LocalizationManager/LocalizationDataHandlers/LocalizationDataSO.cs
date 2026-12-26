using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

[CreateAssetMenu(fileName = "LocalizationData", menuName = "Localization/Language Data")]
public class LocalizationDataSO : ScriptableObject
{
    public Language languageName;
    public TMP_FontAsset font;
    public List<LocalizationEntry> entries = new();
}


[Serializable]
public class LocalizationEntry
{
    public LocalizationKey key;
    [TextArea] public string value;
}


public enum Language
{
    English,
    Spanish,
    // Indian regional languages (new values are appended to keep the serialized
    // indices of existing languages/assets stable).
    Hindi,
    Kannada,
    Tamil,
    Telugu,
    Malayalam,
    Marathi,
    Bengali,
    Gujarati,
    Punjabi,
    Odia,
    Assamese,
    Urdu
}

public enum LocalizationKey
{
    AtomLibraryText,
    MoleculeName,
    ChemicalFormula,
    MoleculeDescription,
    BondType,
    BondAngle
}
