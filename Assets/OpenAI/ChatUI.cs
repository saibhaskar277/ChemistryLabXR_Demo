using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ChatUI : MonoBehaviour
{
    public OpenAIManager aiManager;
    public TMP_InputField inputField;
    public TMP_Text outputText;
    public Button sendBtn;

    private bool isRequestRunning;

    private void Awake()
    {
        if (sendBtn != null)
            sendBtn.onClick.AddListener(Send);
    }

    private void OnDestroy()
    {
        if (sendBtn != null)
            sendBtn.onClick.RemoveListener(Send);
    }

    private void OnDisable()
    {
        isRequestRunning = false;
    }

    public void Send()
    {
        if (isRequestRunning)
            return;

        if (aiManager == null || inputField == null)
        {
            Debug.LogWarning("[ChatUI] AI manager or input field is not assigned.", this);
            return;
        }

        string userText = inputField.text;
        if (string.IsNullOrWhiteSpace(userText))
            return;

        isRequestRunning = true;

        StartCoroutine(aiManager.SendMessage(userText, response =>
        {
            if (outputText != null)
                outputText.text = response;

            isRequestRunning = false;
        }));
    }
}
