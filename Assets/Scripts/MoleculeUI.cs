using static ChemistryLab.Presentation.LabSurface;
using TMPro;
using UnityEngine;

/// <summary>
/// Displays information for the molecule currently hovered/selected and
/// narrates it through the speech event channel.
/// </summary>
public class MoleculeUI : MonoBehaviour
{
    public static MoleculeUI Instance { get; private set; }

    [Header("Panel")]
    [SerializeField] private GameObject infoPanel;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text formulaText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private TMP_Text bondTypeText;
    [SerializeField] private TMP_Text bondAngleText;

    public bool canShowMoleculeInfo { get; private set; } = true;

    private bool isShown;
    private MoleculeData activeData;
    private LocalizationManager languageSource;

    private void Start()
    {
        languageSource = LocalizationManager.Instance;
        if (languageSource != null) languageSource.OnLanguageChanged += RefreshLanguage;
    }

    private void RefreshLanguage()
    {
        if (isShown && activeData != null) Show(new OnMoleculeHoveredEvent(activeData));
    }

    private void BuildPanel()
    {
        if (GetComponentInParent<Canvas>() == null) return;
        var root = Panel(transform, "Molecule inspection");
        infoPanel = root.gameObject;
        nameText = Label(root, "", 40, 22, 880, 88, 52, White, true);
        formulaText = Label(root, "", 40, 116, 880, 72, 44, Mint, true);
        Block(root, "Rule", 40, 204, 880, 3, Tile);
        descriptionText = Label(root, "", 40, 218, 880, 290, 37, Soft);
        Block(root, "Bond", 40, 534, 430, 146, Tile);
        Block(root, "Angle", 490, 534, 430, 146, Tile);
        bondTypeText = Label(root, "", 58, 542, 394, 130, 35, White, true, true);
        bondAngleText = Label(root, "", 508, 542, 394, 130, 35, White, true, true);
    }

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
        canShowMoleculeInfo = true;
        SetPanelVisible(false);
        BuildPanel();
        SetPanelVisible(false);
    }

    private void OnEnable()
    {
        EventManager.ListenEvent<OnMoleculeHoveredEvent>(Show);
        EventManager.ListenEvent<OnMoleculeDeselectedEvent>(OnMoleculeDeselected);
    }

    private void OnDisable()
    {
        EventManager.StopListening<OnMoleculeHoveredEvent>(Show);
        EventManager.StopListening<OnMoleculeDeselectedEvent>(OnMoleculeDeselected);

        if (isShown)
            Hide();
    }

    private void OnDestroy()
    {
        if (languageSource != null) languageSource.OnLanguageChanged -= RefreshLanguage;
        if (Instance == this)
            Instance = null;
    }

    private void OnMoleculeDeselected(OnMoleculeDeselectedEvent _)
    {
        Hide();
    }

    private void Show(OnMoleculeHoveredEvent e)
    {
        var data = e?.moleculeData;
        if (data == null)
            return;

        activeData = data;
        var loc = LocalizationManager.Instance;
        SetPanelVisible(true);
        canShowMoleculeInfo = false;

        TMP_FontAsset font = loc != null ? loc.CurrentFontStyle : null;
        bool rtl = loc != null && loc.CurrentLanguage == Language.Urdu;
        TMP_Text[] texts = { nameText, formulaText, descriptionText, bondTypeText, bondAngleText };
        foreach (TMP_Text text in texts)
        {
            if (text == null)
                continue;

            if (font != null)
                text.font = font;
            text.isRightToLeftText = rtl;
        }

        SetText(nameText, GetLocalized(loc, LocalizationKey.MoleculeName) + " " + data.moleculeName);
        SetText(formulaText, GetLocalized(loc, LocalizationKey.ChemicalFormula) + " " + data.formula);
        SetText(descriptionText, GetLocalized(loc, LocalizationKey.MoleculeDescription) + ": " + data.description);
        SetText(bondTypeText, GetLocalized(loc, LocalizationKey.BondType) + " " + data.bondType);
        SetText(bondAngleText, GetLocalized(loc, LocalizationKey.BondAngle) + " " + data.bondAngle);

        string narration =
            $"{GetText(nameText)}. " +
            $"{GetText(formulaText)}. " +
            $"{GetText(descriptionText)}. " +
            $"{GetText(bondTypeText)}. " +
            $"{GetText(bondAngleText)}.";

        EventManager.RaiseEvent(new OnSpeechPlayEvent(narration));
    }

    private void Hide()
    {
        activeData = null;
        bool wasShown = isShown;
        SetPanelVisible(false);
        canShowMoleculeInfo = true;

        if (wasShown)
            EventManager.RaiseEvent(new OnSpeechStopEvent());
    }

    private void SetPanelVisible(bool visible)
    {
        isShown = visible;
        if (infoPanel != null)
            infoPanel.SetActive(visible);
    }

    private static string GetLocalized(LocalizationManager loc, LocalizationKey key)
    {
        return loc != null ? loc.GetText(key) : key.ToString();
    }

    private static void SetText(TMP_Text target, string value)
    {
        if (target != null)
            target.text = value;
    }

    private static string GetText(TMP_Text source)
    {
        return source != null ? source.text : string.Empty;
    }
}
