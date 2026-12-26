using System;
using UnityEngine;

/// <summary>
/// Text-to-speech facade for the lab. Uses the phone's / PC's own TTS
/// (Android, Windows) through SpeechServiceBase: lightweight, offline,
/// multi-language, with sentence pauses and teacher-style markup.
/// Keeps voice settings in sync with LocalizationManager.
/// </summary>
public class Speech : MonoBehaviour
{
    [SerializeField] private VoiceDatabaseSO voiceDatabase;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private SpeechSettings settings = new SpeechSettings();

    private VoiceProfile currentProfile;
    private LocalizationManager subscribedLocalization;
    private SpeechServiceBase service;
    private int requestId;

    private void Awake()
    {
        MainThreadDispatcher.Ensure();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;     // 2D voice; set to 1 for 3D positional sound
        }
        if (settings == null)
            settings = new SpeechSettings();
        service = SpeechServiceFactory.Create();
        Debug.Log("[Speech] Service: " + service.PlatformName);
        service.Initialize(settings, ok =>
        {
            Debug.Log("[Speech] TTS ready: " + ok + "  (language " + settings.language + ")");
        });
    }

    private void Start()
    {
        var manager = LocalizationManager.Instance;
        if (manager != null)
        {
            subscribedLocalization = manager;
            manager.OnLanguageChanged += OnLanguageChanged;
            ApplyVoice(manager.CurrentLanguage);
        }
    }

    private void OnEnable()
    {
        EventManager.ListenEvent<OnSpeechPlayEvent>(PlaySpeech);
        EventManager.ListenEvent<OnSpeechStopEvent>(StopSpeech);
        EventManager.ListenEvent<OnSpeechLocalizationKeyEvent>(PlayLocalizedSpeech);
    }

    private void OnDisable()
    {
        EventManager.StopListening<OnSpeechPlayEvent>(PlaySpeech);
        EventManager.StopListening<OnSpeechStopEvent>(StopSpeech);
        EventManager.StopListening<OnSpeechLocalizationKeyEvent>(PlayLocalizedSpeech);
    }

    private void OnDestroy()
    {
        if (subscribedLocalization != null)
            subscribedLocalization.OnLanguageChanged -= OnLanguageChanged;

        service?.Dispose();
        service = null;
    }

    private void OnLanguageChanged()
    {
        if (subscribedLocalization != null)
            ApplyVoice(subscribedLocalization.CurrentLanguage);
    }

    private void PlaySpeech(OnSpeechPlayEvent e)
    {
        Speak(e?.text);
    }

    private void StopSpeech(OnSpeechStopEvent e)
    {
        Stop();
    }

    private void PlayLocalizedSpeech(OnSpeechLocalizationKeyEvent e)
    {
        if (e == null)
            return;

        var manager = LocalizationManager.Instance;
        if (manager != null)
            Speak(manager.GetText(e.key));
    }

    public void ApplyVoice(Language language)
    {
        currentProfile = voiceDatabase != null ? voiceDatabase.Get(language) : null;

        settings.language = LanguageTags.Tag(language);
        settings.fallbackLanguage = "en-US";
        if (currentProfile != null)
        {
            settings.rate = currentProfile.speechRate;
            settings.pitch = currentProfile.pitch;
        }
        else
        {
            settings.rate = 1f;
            settings.pitch = 1f;
            Debug.LogWarning($"[Speech] No voice profile found for {language}; using default voice settings.");
        }
    }

    public void Speak(LocalizationKey key)
    {
        var manager = LocalizationManager.Instance;
        if (manager != null)
            Speak(manager.GetText(key));
    }

    public void Speak(string text)
    {
        if (string.IsNullOrWhiteSpace(text) || service == null)
            return;

        Stop();
        int id = ++requestId;

        service.Synthesize(text, clip =>
        {
            if (id != requestId)
                return;     // stopped or replaced while synthesizing
            Play(clip);
        }, err =>
        {
            if (id != requestId)
                return;
            Debug.LogWarning("[Speech] " + err);
        });
    }

    private void Play(AudioClip clip)
    {
        if (clip == null || audioSource == null)
            return;

        audioSource.Stop();
        audioSource.clip = clip;
        audioSource.Play();
    }

    public void Stop()
    {
        requestId++;
        if (audioSource != null)
            audioSource.Stop();
    }
}

/// <summary>BCP-47 tags for every language the lab supports.</summary>
public static class LanguageTags
{
    public static string Tag(Language language) => language switch
    {
        Language.Spanish => "es-ES",
        Language.Hindi => "hi-IN",
        Language.Kannada => "kn-IN",
        Language.Tamil => "ta-IN",
        Language.Telugu => "te-IN",
        Language.Malayalam => "ml-IN",
        Language.Marathi => "mr-IN",
        Language.Bengali => "bn-IN",
        Language.Gujarati => "gu-IN",
        Language.Punjabi => "pa-IN",
        Language.Odia => "or-IN",
        Language.Assamese => "as-IN",
        Language.Urdu => "ur-IN",
        _ => "en-US",
    };
}
