#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Debug = UnityEngine.Debug;

/// <summary>
/// Windows: TTS with the built-in Windows voices (System.Speech via PowerShell -> WAV -> AudioClip).
/// Works in the Editor and in Windows builds, no extra DLLs.
/// Multi-language through SpeechSettings.language (e.g. en-US, es-ES, hi-IN).
/// </summary>
public class WindowsSpeechService : SpeechServiceBase
{
    public override string PlatformName => "Windows (built-in voices)";
    public override bool SupportsTTS => true;

    string tempDir;

    public override void Initialize(SpeechSettings settings, Action<bool> onReady)
    {
        Settings = settings ?? new SpeechSettings();
        tempDir = Path.Combine(Application.temporaryCachePath, "tts");
        Directory.CreateDirectory(tempDir);
        onReady?.Invoke(true);
    }

    // ------------------------------------------------------------------ TTS
    public override void Synthesize(string text, Action<AudioClip> onReady, Action<string> onError)
    {
        if (string.IsNullOrWhiteSpace(text)) { onError?.Invoke("empty text"); return; }
        string id = Guid.NewGuid().ToString("N");
        string txtPath = Path.Combine(tempDir, id + ".txt");
        string wavPath = Path.Combine(tempDir, id + ".wav");
        // with a sentence pause, each sentence goes to its own wav (id_0.wav, id_1.wav ...) and they are joined
        // with exact silence; one PowerShell run either way
        var sentences = Settings.sentencePause > 0f ? SentenceSplitter.Split(text) : new System.Collections.Generic.List<string>();
        bool markup = SpeechMarkup.Wanted(Settings);
        if (sentences.Count == 0) sentences.Add(text.Trim());
        bool split = sentences.Count > 1 || markup;
        // each part: "<ssml>\u001F<plain>" (plain is the fallback if SAPI rejects the markup)
        string payload = !split ? text : string.Join("\u001E", sentences.ConvertAll(x => markup ? SpeechMarkup.ToSsml(x, Settings, louder: false) + "\u001F" + x : x));
        File.WriteAllText(txtPath, payload, new UTF8Encoding(true));
        string script = BuildScript(txtPath, wavPath, Settings, split);

        Task.Run(() =>
        {
            string stdout, stderr; int code;
            RunPowerShell(script, out stdout, out stderr, out code);
            OnMain(() =>
            {
                try
                {
                    string first = split ? PartPath(wavPath, 0) : wavPath;
                    if (!File.Exists(first))
                    {
                        onError?.Invoke(stdout != null && stdout.Contains("NOVOICE") ? NoVoiceMessage(Settings.language) : "Windows TTS failed: " + stderr);
                        return;
                    }
                    AudioClip clip;
                    if (split)
                    {
                        var parts = new System.Collections.Generic.List<AudioClip>();
                        for (int i = 0; i < sentences.Count; i++)
                        {
                            string p = PartPath(wavPath, i);
                            if (File.Exists(p)) parts.Add(WavUtility.TrimSilence(WavUtility.ToAudioClip(File.ReadAllBytes(p), "tts_" + id + "_" + i)));
                        }
                        clip = WavUtility.Join(parts, Settings.sentencePause, "tts_" + id);
                    }
                    else clip = WavUtility.TrimSilence(WavUtility.ToAudioClip(File.ReadAllBytes(wavPath), "tts_" + id));
                    if (!string.IsNullOrEmpty(stdout)) Debug.Log("[WindowsSpeech] voice: " + stdout.Trim());
                    if (stderr != null)
                        foreach (var line in stderr.Split('\n'))
                            if (line.StartsWith("SSML")) Debug.Log("[WindowsSpeech] speech markup: " + line.Trim());
                    onReady?.Invoke(clip);
                }
                catch (Exception e) { onError?.Invoke(e.Message); }
                finally
                {
                    TryDelete(txtPath); TryDelete(wavPath);
                    for (int i = 0; split && i < sentences.Count; i++) TryDelete(PartPath(wavPath, i));
                }
            });
        });
    }

    public override void ListVoices(Action<string[]> onVoices)
    {
        const string script =
            "Add-Type -AssemblyName System.Speech; $s=New-Object System.Speech.Synthesis.SpeechSynthesizer; " +
            "$s.GetInstalledVoices() | ForEach-Object { $_.VoiceInfo.Name + ' | ' + $_.VoiceInfo.Culture.Name + ' | ' + $_.VoiceInfo.Gender + ' | enabled=' + $_.Enabled }";
        Task.Run(() =>
        {
            string o, e; int c;
            RunPowerShell(script, out o, out e, out c);
            var lines = (o ?? "").Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            OnMain(() => onVoices?.Invoke(lines));
        });
    }

    static string PartPath(string wavPath, int i) => Path.Combine(Path.GetDirectoryName(wavPath), Path.GetFileNameWithoutExtension(wavPath) + "_" + i + ".wav");

    static string Q(string s) => "'" + s.Replace("'", "''") + "'";

    static bool IsEnglish(string lang) => string.IsNullOrEmpty(lang) || lang.StartsWith("en");

    static string NoVoiceMessage(string lang)
    {
        if (lang != null && lang.StartsWith("hi"))
            return "No Hindi voice in Windows. Add it: Settings > Time & language > Language & region > Add Hindi (tick Text-to-speech). The Android build uses Google's Hindi voice.";
        if (lang != null && lang.StartsWith("kn"))
            return "Windows has no Kannada voice, so the editor can't speak Kannada. Kannada speaks in the Android build (Google TTS).";
        if (lang != null && !lang.StartsWith("en") && !lang.StartsWith("es"))
            return "No Windows voice installed for " + lang + ". Add the language in Settings > Time & language > Language & region (tick Text-to-speech). The Android build uses Google TTS regional voices.";
        return "No Windows voice for " + lang + ".";
    }

    static string BuildScript(string txtPath, string wavPath, SpeechSettings st, bool split = false)
    {
        string lang = st.language ?? "en-US";
        string fb = st.fallbackLanguage ?? "en-US";
        string gender = st.preferFemaleVoice ? "Female" : "Male";
        bool strict = !IsEnglish(lang);   // non-English: never read them with an English voice
        string two = lang.Length >= 2 ? lang.Substring(0, 2) : "en";
        // SAPI rate is -10..10 ; map 0.5..2 -> about -6..+6
        int rate = Mathf.Clamp(Mathf.RoundToInt(Mathf.Log(Mathf.Max(st.rate, 0.1f), 2f) * 6f), -10, 10);
        var sb = new StringBuilder();
        sb.Append("Add-Type -AssemblyName System.Speech; ");
        sb.Append("$s=New-Object System.Speech.Synthesis.SpeechSynthesizer; ");
        sb.Append("$vs=$s.GetInstalledVoices() | Where-Object { $_.Enabled } | ForEach-Object { $_.VoiceInfo }; ");
        sb.Append("$pick=$null; ");
        if (!string.IsNullOrEmpty(st.voiceName))
            sb.Append("$pick=$vs | Where-Object { $_.Name -eq " + Q(st.voiceName) + " -and $_.Culture.TwoLetterISOLanguageName -eq '" + two + "' } | Select-Object -First 1; ");
        foreach (var l in strict ? new[] { lang } : new[] { lang, fb })
        {
            sb.Append("if(-not $pick){ $pick=$vs | Where-Object { $_.Culture.Name -eq " + Q(l) + " -and $_.Gender -eq '" + gender + "' } | Select-Object -First 1 }; ");
            sb.Append("if(-not $pick){ $pick=$vs | Where-Object { $_.Culture.Name -eq " + Q(l) + " } | Select-Object -First 1 }; ");
        }
        sb.Append("if(-not $pick){ $pick=$vs | Where-Object { $_.Culture.TwoLetterISOLanguageName -eq '" + two + "' } | Select-Object -First 1 }; ");
        if (strict) sb.Append("if(-not $pick){ [Console]::WriteLine('NOVOICE'); exit }; ");
        sb.Append("if($pick){ $s.SelectVoice($pick.Name); $pick.Name + ' (' + $pick.Culture.Name + ')' }; ");
        sb.Append("$s.Rate=" + rate + "; $s.Volume=100; ");
        sb.Append("$fmt=New-Object System.Speech.AudioFormat.SpeechAudioFormatInfo(22050,[System.Speech.AudioFormat.AudioBitsPerSample]::Sixteen,[System.Speech.AudioFormat.AudioChannel]::Mono); ");
        sb.Append("$t=Get-Content -Raw -Encoding UTF8 " + Q(txtPath) + "; ");
        if (split)
        {
            // one wav per sentence: <name>_0.wav, <name>_1.wav ...
            string stem = Path.Combine(Path.GetDirectoryName(wavPath), Path.GetFileNameWithoutExtension(wavPath));
            sb.Append("$lang=$(if($pick){$pick.Culture.Name}else{" + Q(lang) + "}); ");
            sb.Append("$i=0; foreach($x in ($t -split [char]0x1E)){ $s.SetOutputToWaveFile(" + Q(stem) + " + '_' + $i + '.wav',$fmt); ");
            sb.Append("$pp=$x -split [char]0x1F; ");
            sb.Append("if($pp.Count -gt 1){ $m=$pp[0] -replace 'xml:lang=\"[^\"]*\"', ('xml:lang=\"' + $lang + '\"'); ");
            sb.Append("try { $s.SpeakSsml($m); if($i -eq 0){[Console]::Error.WriteLine('SSML ok')} } catch { [Console]::Error.WriteLine('SSML failed: ' + $_); $s.Speak($pp[1]) } } else { $s.Speak($x) }; $i++ }; ");
            sb.Append("$s.SetOutputToNull(); $s.Dispose()");
        }
        else
        {
            sb.Append("$s.SetOutputToWaveFile(" + Q(wavPath) + ",$fmt); ");
            sb.Append("$s.Speak($t); $s.Dispose()");
        }
        return sb.ToString();
    }

    static void RunPowerShell(string script, out string stdout, out string stderr, out int exitCode)
    {
        // -EncodedCommand avoids every quoting problem
        string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
        var psi = new ProcessStartInfo
        {
            FileName = "powershell.exe",
            Arguments = "-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand " + encoded,
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardOutput = true, RedirectStandardError = true
        };
        try
        {
            using (var p = Process.Start(psi))
            {
                stdout = p.StandardOutput.ReadToEnd();
                stderr = p.StandardError.ReadToEnd();
                p.WaitForExit(60000);
                exitCode = p.HasExited ? p.ExitCode : -1;
            }
        }
        catch (Exception e) { stdout = ""; stderr = e.Message; exitCode = -1; }
    }

    static void TryDelete(string p) { try { if (File.Exists(p)) File.Delete(p); } catch { } }

    public override void Dispose() { }
}
#endif
