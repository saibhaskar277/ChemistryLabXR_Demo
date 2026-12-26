using System;
using UnityEngine;

/// <summary>Picks the speech implementation for the platform the app is running on.</summary>
public static class SpeechServiceFactory
{
    public static SpeechServiceBase Create()
    {
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
        return new WindowsSpeechService();
#elif UNITY_ANDROID && !UNITY_EDITOR
        return new AndroidSpeechService();
#else
        return new NullSpeechService();
#endif
    }
}

/// <summary>Fallback for platforms without an implementation yet (Mac editor, WebGL, ...): silent.</summary>
public class NullSpeechService : SpeechServiceBase
{
    public override string PlatformName => "None (" + Application.platform + ")";
    public override bool SupportsTTS => false;
    public override void Synthesize(string text, Action<AudioClip> onReady, Action<string> onError) => onError?.Invoke("No TTS on this platform");
}
