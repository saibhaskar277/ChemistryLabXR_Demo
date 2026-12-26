using System.Collections.Generic;
using System.Globalization;
using System.Text;

/// <summary>
/// Turns plain text into SSML speech markup that sounds more like a teacher:
/// the last word of each phrase (before , ; : . ! ? । ॥) is said a little slower and louder,
/// a question's last word rises in pitch, and commas get a short pause.
///   "Each group has 5 sweets." ->
///   &lt;speak&gt;Each group has 5 &lt;prosody rate="88%" volume="+3dB"&gt;sweets.&lt;/prosody&gt;&lt;/speak&gt;
/// Works for English, Spanish, Hindi and Kannada (words are split on spaces).
/// </summary>
public static class SpeechMarkup
{
    const string SentenceEnders = ".!?।॥";
    const string CommaLike = ",;:،";
    const string Closers = "\"'”’)]»";

    /// <param name="sentenceBreak">Seconds of silence to insert after each sentence (0 = none; used where the
    /// text is spoken as one utterance, e.g. iOS).</param>
    /// <param name="globalRate">If set, wraps everything in prosody rate/pitch (iOS ignores the utterance's own
    /// rate and pitch once it is given SSML).</param>
    /// <param name="louder">Add volume="+NdB" to stressed words (SSML 1.1; Windows' SAPI rejects it).</param>
    public static string ToSsml(string text, SpeechSettings st, float sentenceBreak = 0f, float? globalRate = null, float? globalPitch = null, bool louder = true)
    {
        var sb = new StringBuilder();
        sb.Append("<speak version=\"1.0\" xmlns=\"http://www.w3.org/2001/10/synthesis\" xml:lang=\"").Append(Escape(st.language ?? "en-US")).Append("\">");
        bool outer = globalRate.HasValue || globalPitch.HasValue;
        if (outer)
        {
            sb.Append("<prosody");
            if (globalRate.HasValue) sb.Append(" rate=\"").Append(Pct(globalRate.Value)).Append('"');
            if (globalPitch.HasValue) sb.Append(" pitch=\"").Append(SignedPct(globalPitch.Value - 1f)).Append('"');
            sb.Append('>');
        }

        var phrases = Phrases(text ?? "");
        for (int n = 0; n < phrases.Count; n++)
        {
            var phrase = phrases[n];
            AppendPhrase(sb, phrase, st, louder);
            if (n == phrases.Count - 1) break;   // no pause after the last phrase
            char end = phrase.End;
            if (CommaLike.IndexOf(end) >= 0 && st.commaPause > 0.01f) Break(sb, st.commaPause);
            else if (SentenceEnders.IndexOf(end) >= 0 && sentenceBreak > 0.01f) Break(sb, sentenceBreak);
            else sb.Append(' ');
        }

        if (outer) sb.Append("</prosody>");
        sb.Append("</speak>");
        return sb.ToString();
    }

    struct Phrase { public string Text; public char End; public int Bangs; }

    /// <summary>Splits into phrases, each ending with its punctuation (End = that punctuation, or '\0').</summary>
    static List<Phrase> Phrases(string text)
    {
        var list = new List<Phrase>();
        int start = 0, i = 0;
        while (i < text.Length)
        {
            char c = text[i];
            bool ender = SentenceEnders.IndexOf(c) >= 0 || CommaLike.IndexOf(c) >= 0;
            if (ender)
            {
                int j = i + 1;
                while (j < text.Length && (SentenceEnders.IndexOf(text[j]) >= 0 || Closers.IndexOf(text[j]) >= 0)) j++;
                // only a real boundary before whitespace / end, so 3.5 and 1,000 stay whole
                if (j >= text.Length || char.IsWhiteSpace(text[j]))
                {
                    string p = text.Substring(start, j - start).Trim();
                    int bangs = 0; for (int k = i; k < j; k++) if (text[k] == '!') bangs++;
                    if (p.Length > 0) list.Add(new Phrase { Text = p, End = c, Bangs = bangs });
                    start = j; i = j; continue;
                }
                i = j; continue;
            }
            i++;
        }
        string rest = text.Substring(start).Trim();
        if (rest.Length > 0) list.Add(new Phrase { Text = rest, End = '\0' });
        return list;
    }

    static void AppendPhrase(StringBuilder sb, Phrase phrase, SpeechSettings st, bool louder)
    {
        string p = phrase.Text;

        // "Good morning children!!": the whole phrase is said excitedly (faster, higher, louder); !! is stronger
        bool excited = st.exciteOnExclamation && phrase.Bangs > 0;
        if (excited)
        {
            float k = (phrase.Bangs >= 2 ? 1.5f : 1f) * UnityEngine.Mathf.Max(0f, st.exciteStrength);
            sb.Append("<prosody");
            if (st.exciteSpeedUp > 0.005f) sb.Append(" rate=\"").Append(Pct(1f + st.exciteSpeedUp * k)).Append('"');
            if (st.excitePitch > 0.005f) sb.Append(" pitch=\"").Append(SignedPct(st.excitePitch * k)).Append('"');
            if (louder && st.exciteLoudnessDb > 0.05f) Db(sb, st.exciteLoudnessDb * k);
            sb.Append('>');
        }

        int cut = LastWordStart(p);
        bool stress = st.stressPhraseEnd && phrase.End != '\0' && cut > 0;   // needs at least two words
        if (!stress) sb.Append(Escape(p));
        else
        {
            // the word before the punctuation: a little slower, louder and higher ("below," "position.")
            sb.Append(Escape(p.Substring(0, cut)));
            sb.Append("<prosody");
            if (st.stressSlowdown > 0.005f) sb.Append(" rate=\"").Append(Pct(1f - st.stressSlowdown)).Append('"');
            if (louder && st.stressLoudnessDb > 0.05f) Db(sb, st.stressLoudnessDb);
            float rise = phrase.End == '?' ? st.questionRise : st.stressPitchRise;
            if (rise > 0.005f) sb.Append(" pitch=\"").Append(SignedPct(rise)).Append('"');
            sb.Append('>').Append(Escape(p.Substring(cut))).Append("</prosody>");
        }

        if (excited) sb.Append("</prosody>");
    }

    static void Db(StringBuilder sb, float db) =>
        sb.Append(" volume=\"+").Append(db.ToString("0.#", CultureInfo.InvariantCulture)).Append("dB\"");

    /// <summary>Index where the last word starts (0 if the phrase is a single word).</summary>
    static int LastWordStart(string p)
    {
        int k = p.Length - 1;
        while (k >= 0 && !char.IsWhiteSpace(p[k])) k--;
        return k + 1;
    }

    static void Break(StringBuilder sb, float seconds) =>
        sb.Append("<break time=\"").Append(UnityEngine.Mathf.RoundToInt(seconds * 1000f)).Append("ms\"/>");

    static string Pct(float k) => UnityEngine.Mathf.RoundToInt(k * 100f).ToString(CultureInfo.InvariantCulture) + "%";
    static string SignedPct(float k) { int v = UnityEngine.Mathf.RoundToInt(k * 100f); return (v >= 0 ? "+" : "") + v.ToString(CultureInfo.InvariantCulture) + "%"; }

    public static string Escape(string s) =>
        s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;").Replace("'", "&apos;");

    /// <summary>True if the settings ask for any markup at all.</summary>
    public static bool Wanted(SpeechSettings st) => st != null && (st.stressPhraseEnd || st.exciteOnExclamation || st.commaPause > 0.01f);
}
