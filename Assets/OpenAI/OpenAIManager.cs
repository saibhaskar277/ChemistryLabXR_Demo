using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Minimal OpenAI chat-completions client. Builds and parses JSON with
/// JsonUtility so user input can never break the request payload.
/// </summary>
public class OpenAIManager : MonoBehaviour
{
    [Header("API Settings")]
    [SerializeField] private string apiKey = "YOUR_API_KEY_HERE";

    private const string Url = "https://api.openai.com/v1/chat/completions";
    private const string Model = "gpt-4o-mini";

    [Serializable]
    private class ChatMessage
    {
        public string role;
        public string content;
    }

    [Serializable]
    private class ChatRequest
    {
        public string model;
        public ChatMessage[] messages;
    }

    [Serializable]
    private class ChatChoice
    {
        public ChatMessage message;
    }

    [Serializable]
    private class ChatResponse
    {
        public ChatChoice[] choices;
    }

    [Serializable]
    private class ErrorResponse
    {
        public ErrorDetail error;
    }

    [Serializable]
    private class ErrorDetail
    {
        public string message;
    }

    public IEnumerator SendMessage(string userInput, Action<string> callback)
    {
        if (string.IsNullOrWhiteSpace(apiKey) || apiKey == "YOUR_API_KEY_HERE")
        {
            callback?.Invoke("Error: API key is not configured.");
            yield break;
        }

        var payload = new ChatRequest
        {
            model = Model,
            messages = new[]
            {
                new ChatMessage { role = "user", content = userInput ?? string.Empty }
            }
        };

        string json = JsonUtility.ToJson(payload);

        using var request = new UnityWebRequest(Url, UnityWebRequest.kHttpVerbPOST);
        request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
        request.downloadHandler = new DownloadHandlerBuffer();
        request.SetRequestHeader("Content-Type", "application/json");
        request.SetRequestHeader("Authorization", "Bearer " + apiKey.Trim());
        request.timeout = 60;

        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError($"[OpenAIManager] Request failed: {request.error} {request.downloadHandler?.text}");
            callback?.Invoke("Error getting response");
            yield break;
        }

        string reply = ExtractContent(request.downloadHandler.text);
        callback?.Invoke(reply ?? "Error getting response");
    }

    private static string ExtractContent(string json)
    {
        if (string.IsNullOrEmpty(json))
            return null;

        try
        {
            var response = JsonUtility.FromJson<ChatResponse>(json);
            if (response?.choices != null && response.choices.Length > 0)
                return response.choices[0]?.message?.content;

            var errorResponse = JsonUtility.FromJson<ErrorResponse>(json);
            if (!string.IsNullOrEmpty(errorResponse?.error?.message))
                Debug.LogError($"[OpenAIManager] API error: {errorResponse.error.message}");
        }
        catch (Exception e)
        {
            Debug.LogError($"[OpenAIManager] Failed to parse response: {e.Message}");
        }

        return null;
    }
}
