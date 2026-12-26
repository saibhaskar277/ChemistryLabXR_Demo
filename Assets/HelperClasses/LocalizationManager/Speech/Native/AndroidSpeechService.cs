#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Android: TTS with android.speech.tts.TextToSpeech (synthesizeToFile -> WAV -> AudioClip).
/// Multi-language through SpeechSettings.language (e.g. en-US, es-ES, hi-IN, kn-IN).
/// </summary>
public class AndroidSpeechService : SpeechServiceBase
{
    public override string PlatformName => "Android (native TTS)";
    public override bool SupportsTTS => true;

    AndroidJavaObject activity, tts;
    bool ttsReady;
    string appliedLanguage;   // language currently set on the TTS engine
    float appliedRate = -1f, appliedPitch = -1f;
    string tempDir;
    readonly Dictionary<string, Action> pendingDone = new Dictionary<string, Action>();

    // ---------------- Java callback proxies ----------------
    class InitListener : AndroidJavaProxy
    {
        readonly Action<int> cb;
        public InitListener(Action<int> cb) : base("android.speech.tts.TextToSpeech$OnInitListener") { this.cb = cb; }
        public override AndroidJavaObject Invoke(string methodName, AndroidJavaObject[] args)
        {
            if (methodName == "onInit") cb(args[0].Call<int>("intValue"));
            return null;
        }
    }

    class UtteranceDoneListener : AndroidJavaProxy
    {
        readonly Action<string> cb;
        public UtteranceDoneListener(Action<string> cb) : base("android.speech.tts.TextToSpeech$OnUtteranceCompletedListener") { this.cb = cb; }
        public override AndroidJavaObject Invoke(string methodName, AndroidJavaObject[] args)
        {
            if (methodName == "onUtteranceCompleted") cb(args[0].Call<string>("toString"));
            return null;
        }
    }

    // ---------------- init ----------------
    public override void Initialize(SpeechSettings settings, Action<bool> onReady)
    {
        Settings = settings ?? new SpeechSettings();
        tempDir = Path.Combine(Application.temporaryCachePath, "tts");
        Directory.CreateDirectory(tempDir);
        activity = new AndroidJavaClass("com.unity3d.player.UnityPlayer").GetStatic<AndroidJavaObject>("currentActivity");
        tts = new AndroidJavaObject("android.speech.tts.TextToSpeech", activity, new InitListener(status => OnMain(() =>
        {
            ttsReady = status == 0;
            if (ttsReady)
            {
                int res = tts.Call<int>("setLanguage", Locale(Settings.language));
                Debug.Log("[AndroidSpeech] TTS ready. setLanguage(" + Settings.language + ") = " + res + (res < 0 ? " (not available)" : ""));
                if (res < 0) { int r2 = tts.Call<int>("setLanguage", Locale(Settings.fallbackLanguage)); Debug.Log("[AndroidSpeech] fallback " + Settings.fallbackLanguage + " = " + r2); }
                else appliedLanguage = Settings.language;
                tts.Call<int>("setSpeechRate", Settings.rate);
                tts.Call<int>("setPitch", Settings.pitch);
                appliedRate = Settings.rate;
                appliedPitch = Settings.pitch;
                tts.Call<int>("setOnUtteranceCompletedListener", new UtteranceDoneListener(id => OnMain(() =>
                {
                    Action a; if (pendingDone.TryGetValue(id, out a)) { pendingDone.Remove(id); a(); }
                })));
            }
            if (!ttsReady) Debug.LogWarning("[AndroidSpeech] TTS engine failed to start (status " + status + ")");
            onReady?.Invoke(ttsReady);
        })));
    }

    static AndroidJavaObject Locale(string tag) =>
        new AndroidJavaClass("java.util.Locale").CallStatic<AndroidJavaObject>("forLanguageTag", tag ?? "en-US");

    // ---------------- TTS ----------------
    public override void Synthesize(string text, Action<AudioClip> onReady, Action<string> onError)
    {
        if (!ttsReady) { onError?.Invoke("Android TTS not ready"); return; }
        if (appliedLanguage != Settings.language)
        {
            // Language buttons switch at runtime: set the voice for the new language.
            int res = tts.Call<int>("setLanguage", Locale(Settings.language));
            Debug.Log("[AndroidSpeech] setLanguage(" + Settings.language + ") = " + res);
            if (res < 0)
            {
                appliedLanguage = null;
                onError?.Invoke("No " + Settings.language + " voice on this phone. Install it in Settings > Text-to-speech > Speech Services by Google > Install voice data.");
                return;
            }
            appliedLanguage = Settings.language;
        }
        // voice profile rate/pitch can change without the language changing (e.g. English voice asset)
        if (!Mathf.Approximately(appliedRate, Settings.rate) || !Mathf.Approximately(appliedPitch, Settings.pitch))
        {
            tts.Call<int>("setSpeechRate", Settings.rate);
            tts.Call<int>("setPitch", Settings.pitch);
            appliedRate = Settings.rate;
            appliedPitch = Settings.pitch;
        }
        // speech markup (stress, comma pauses): first find out once whether this phone's voice understands SSML
        if (SpeechMarkup.Wanted(Settings) && ssmlState == 0)
        {
            waitingForProbe.Add(() => Synthesize(text, onReady, onError));
            if (!probing) RunSsmlProbe();
            return;
        }
        var sentences = Settings.sentencePause > 0f ? SentenceSplitter.Split(text) : null;
        if (sentences != null && sentences.Count > 1) { SynthesizeSentences(sentences, onReady, onError); return; }
        SynthesizeOne(text, onReady, onError);
    }

    /// <summary>All sentences are queued at once (the engine renders them in order), then joined with exact silence.</summary>
    void SynthesizeSentences(List<string> sentences, Action<AudioClip> onReady, Action<string> onError)
    {
        var clips = new AudioClip[sentences.Count];
        int left = sentences.Count;
        bool failed = false;
        for (int i = 0; i < sentences.Count; i++)
        {
            int index = i;
            SynthesizeOne(sentences[i], clip =>
            {
                if (failed) return;
                clips[index] = clip;
                if (--left == 0) onReady?.Invoke(WavUtility.Join(clips, Settings.sentencePause, "tts_joined"));
            }, err =>
            {
                if (failed) return;
                failed = true;
                onError?.Invoke(err);
            });
            if (failed) return;
        }
    }

    // ---------------- SSML support check ----------------
    // Android has no official SSML API; Google's voice understands it, other engines may ignore the tags or
    // even read them aloud. So: say "Hello there." plain and with a 700 ms <break/> in the middle.
    //   about 0.7 s longer  -> markup works        ->  use it
    //   same length         -> tags are ignored    ->  plain text
    //   much longer         -> tags read aloud     ->  plain text
    int ssmlState;            // 0 = not checked yet, 1 = works, -1 = don't use
    bool probing;
    readonly List<Action> waitingForProbe = new List<Action>();
    const float ProbeBreak = 0.7f;

    void RunSsmlProbe()
    {
        probing = true;
        Action<int, string> finish = (state, why) =>
        {
            ssmlState = state; probing = false;
            Debug.Log("[AndroidSpeech] speech markup (SSML): " + (state > 0 ? "on" : "off") + " - " + why);
            var waiting = waitingForProbe.ToArray(); waitingForProbe.Clear();
            foreach (var a in waiting) a();
        };
        SynthesizeOne("Hello there.", plain =>
            SynthesizeOne("<speak>Hello<break time=\"" + Mathf.RoundToInt(ProbeBreak * 1000) + "ms\"/>there.</speak>", marked =>
            {
                float extra = marked.length - plain.length;
                if (extra > ProbeBreak * 0.5f && extra < ProbeBreak + 1.0f) finish(1, "the voice honoured a test pause (+" + extra.ToString("0.00") + " s)");
                else if (extra <= ProbeBreak * 0.5f) finish(-1, "the voice ignores SSML tags (+" + extra.ToString("0.00") + " s)");
                else finish(-1, "the voice reads SSML tags aloud (+" + extra.ToString("0.00") + " s)");
            }, err => finish(-1, "test failed: " + err), raw: true),
            err => finish(-1, "test failed: " + err), raw: true);
    }

    void SynthesizeOne(string text, Action<AudioClip> onReady, Action<string> onError, bool raw = false)
    {
        if (!raw && ssmlState > 0 && SpeechMarkup.Wanted(Settings)) text = SpeechMarkup.ToSsml(text, Settings);
        string id = Guid.NewGuid().ToString("N");
        string path = Path.Combine(tempDir, id + ".wav");
        bool finished = false;
        Action load = () =>
        {
            if (finished) return; finished = true;
            try
            {
                var clip = WavUtility.TrimSilence(WavUtility.ToAudioClip(File.ReadAllBytes(path), "tts_" + id));
                onReady?.Invoke(clip);
            }
            catch (Exception e) { onError?.Invoke("Android TTS file: " + e.Message); }
            finally { try { File.Delete(path); } catch { } }
        };
        pendingDone[id] = load;

        var file = new AndroidJavaObject("java.io.File", path);
        var bundle = new AndroidJavaObject("android.os.Bundle");
        bundle.Call("putString", "utteranceId", id);
        int r = tts.Call<int>("synthesizeToFile", text, bundle, file, id);
        if (r != 0) { pendingDone.Remove(id); onError?.Invoke("synthesizeToFile returned " + r); return; }
        Debug.Log("[AndroidSpeech] synthesizing " + text.Length + " chars...");
        // safety net if the completion callback never arrives: wait for the file to stop growing
        MainThreadDispatcher.StartRoutine(WaitForFile(path, () => { pendingDone.Remove(id); load(); }, () => finished));
    }

    IEnumerator WaitForFile(string path, Action done, Func<bool> alreadyDone)
    {
        float t = 0; long last = -1; float stable = 0;
        while (t < 30f && !alreadyDone())
        {
            yield return new WaitForSeconds(0.2f); t += 0.2f;
            if (!File.Exists(path)) continue;
            long len = new FileInfo(path).Length;
            stable = (len == last && len > 44) ? stable + 0.2f : 0f;
            last = len;
            if (stable >= 0.6f) { done(); yield break; }
        }
    }

    public override void Dispose()
    {
        try
        {
            if (tts != null) { tts.Call<int>("stop"); tts.Call("shutdown"); tts = null; }
        }
        catch { }
    }
}
#endif
