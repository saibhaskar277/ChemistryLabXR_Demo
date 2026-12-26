using System;
using UnityEngine;

/// <summary>Voice settings shared by every platform implementation.</summary>
[Serializable]
public class SpeechSettings
{
    [Tooltip("BCP-47 language tag, e.g. en-US, en-IN, es-ES")]
    public string language = "en-US";
    [Tooltip("Fallback language if the first one has no voice installed")]
    public string fallbackLanguage = "en-US";
    [Tooltip("Optional exact voice name (Windows: e.g. 'Microsoft Heera Desktop'). Empty = pick automatically")]
    public string voiceName = "";
    public bool preferFemaleVoice = true;
    [Tooltip("1 = normal speed")]
    [Range(0.5f, 2f)] public float rate = 1f;
    [Tooltip("1 = normal pitch (Android / iOS)")]
    [Range(0.5f, 2f)] public float pitch = 1f;
    [Tooltip("Silence (seconds) after each sentence: after . ! ? and the Hindi danda । ॥. 0 = the engine's own pauses.")]
    [Range(0f, 1.5f)] public float sentencePause = 0.35f;

    [Header("Steady voice")]
    [Tooltip("On: she always speaks in the same voice she uses for topics and questions - no slower / louder / higher " +
             "stressed words and no excited (faster, higher, louder) \"!\" phrases. Pauses after commas and sentences stay. " +
             "Off: the stress and excitement settings below are used.")]
    public bool steadyVoice = true;

    [Header("Teacher-style stress (speech markup / SSML)")]
    [Tooltip("Stress the last word before , . ! ? । ॥ : a little slower and louder, rising on questions. " +
             "iOS 16+ and Windows always; Android when the phone's voice understands SSML (checked automatically).")]
    public bool stressPhraseEnd = true;
    [Tooltip("How much slower the stressed word is (0.12 = 12% slower).")]
    [Range(0f, 0.4f)] public float stressSlowdown = 0.12f;
    [Tooltip("How much louder the stressed word is, in dB.")]
    [Range(0f, 8f)] public float stressLoudnessDb = 3f;
    [Tooltip("Higher pitch on the stressed word before , . ; : (0.10 = 10% higher).")]
    [Range(0f, 0.3f)] public float stressPitchRise = 0.10f;
    [Tooltip("Pitch rise on the last word of a question (0.15 = 15% higher).")]
    [Range(0f, 0.4f)] public float questionRise = 0.15f;

    [Header("Excitement on ! phrases")]
    [Tooltip("Say a whole phrase ending in ! excitedly: faster, higher and louder. '!!' is stronger still.")]
    public bool exciteOnExclamation = true;
    [Tooltip("Overall strength of the excitement: 1 = as set below, 2 = double, 0.5 = half. Scales pitch, speed and loudness together.")]
    [Range(0f, 4f)] public float exciteStrength = 1f;
    [Tooltip("Pitch raise for an excited phrase (0.30 = 30% higher; '!!' gets 1.5x).")]
    [Range(0f, 1.2f)] public float excitePitch = 0.30f;
    [Tooltip("How much faster an excited phrase is (0.16 = 16% faster; '!!' gets 1.5x).")]
    [Range(0f, 0.8f)] public float exciteSpeedUp = 0.16f;
    [Tooltip("How much louder an excited phrase is, in dB (not on Windows; '!!' gets 1.5x).")]
    [Range(0f, 24f)] public float exciteLoudnessDb = 8f;
    [Tooltip("Short pause after commas (and ; :), seconds. 0 = none.")]
    [Range(0f, 0.6f)] public float commaPause = 0.2f;
}

/// <summary>Splits text into sentences, keeping each sentence's punctuation so the voice still sounds final.</summary>
public static class SentenceSplitter
{
    const string Enders = ".!?।॥";
    const string Closers = "\"'”’)]»";

    public static System.Collections.Generic.List<string> Split(string text)
    {
        var parts = new System.Collections.Generic.List<string>();
        if (string.IsNullOrEmpty(text)) return parts;
        int start = 0, i = 0;
        while (i < text.Length)
        {
            if (Enders.IndexOf(text[i]) >= 0)
            {
                int j = i + 1;
                while (j < text.Length && (Enders.IndexOf(text[j]) >= 0 || Closers.IndexOf(text[j]) >= 0)) j++;   // "?!", ."
                // a sentence ends only before whitespace or the end, so 3.5 and www.site.com stay whole
                if (j >= text.Length || char.IsWhiteSpace(text[j]))
                {
                    string s = text.Substring(start, j - start).Trim();
                    if (s.Length > 0) parts.Add(s);
                    start = j; i = j; continue;
                }
                i = j; continue;
            }
            i++;
        }
        string rest = text.Substring(start).Trim();
        if (rest.Length > 0) parts.Add(rest);
        return parts;
    }
}

/// <summary>
/// Platform-neutral text-to-speech interface: turns text into an AudioClip so the
/// caller can play it and keep UI/effects in sync. One subclass per platform.
/// All callbacks are delivered on Unity's main thread.
/// </summary>
public abstract class SpeechServiceBase : IDisposable
{
    public abstract string PlatformName { get; }
    public abstract bool SupportsTTS { get; }
    protected SpeechSettings Settings = new SpeechSettings();

    /// <summary>Prepare engines. onReady(true) when TTS can be used.</summary>
    public virtual void Initialize(SpeechSettings settings, Action<bool> onReady)
    {
        Settings = settings ?? new SpeechSettings();
        onReady?.Invoke(true);
    }

    /// <summary>Turn text into an AudioClip (not played - the caller plays it).</summary>
    public abstract void Synthesize(string text, Action<AudioClip> onReady, Action<string> onError);

    /// <summary>Installed voice names (for logging / picking).</summary>
    public virtual void ListVoices(Action<string[]> onVoices) { onVoices?.Invoke(new string[0]); }

    public virtual void Dispose() { }

    protected static void OnMain(Action a) { MainThreadDispatcher.Run(a); }
}
