using System.Collections;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(TextMeshProUGUI))]
public class LocalizedTextTMP : MonoBehaviour
{
    [SerializeField] private LocalizationKey key;

    private TextMeshProUGUI textComponent;
    private Coroutine waitCoroutine;
    private bool subscribed;

    private void Awake()
    {
        textComponent = GetComponent<TextMeshProUGUI>();
    }

    private void OnEnable()
    {
        if (waitCoroutine != null)
            StopCoroutine(waitCoroutine);

        waitCoroutine = StartCoroutine(WaitForManager());
    }

    private void OnDisable()
    {
        if (waitCoroutine != null)
        {
            StopCoroutine(waitCoroutine);
            waitCoroutine = null;
        }

        Unsubscribe();
    }

    private IEnumerator WaitForManager()
    {
        yield return new WaitUntil(() => LocalizationManager.Instance != null);
        waitCoroutine = null;

        // Subscribe before checking IsInitialized so a language load that
        // finishes on the same frame cannot be missed.
        Subscribe();
        UpdateText();
    }

    private void Subscribe()
    {
        if (subscribed)
            return;

        LocalizationManager.Instance.OnLanguageChanged += UpdateText;
        subscribed = true;
    }

    private void Unsubscribe()
    {
        if (!subscribed)
            return;

        if (LocalizationManager.Instance != null)
            LocalizationManager.Instance.OnLanguageChanged -= UpdateText;
        subscribed = false;
    }

    private void UpdateText()
    {
        var manager = LocalizationManager.Instance;
        if (manager == null || !manager.IsInitialized || textComponent == null)
            return;

        textComponent.text = manager.GetText(key);
        textComponent.isRightToLeftText = manager.CurrentLanguage == Language.Urdu;

        if (manager.CurrentFontStyle != null)
            textComponent.font = manager.CurrentFontStyle;
    }
}
