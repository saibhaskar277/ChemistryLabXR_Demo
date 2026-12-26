using System;
using UnityEngine;

/// <summary>Minimal WAV (RIFF PCM 8/16/24/32-bit int, 32-bit float) -> AudioClip.</summary>
public static class WavUtility
{
    public static AudioClip ToAudioClip(byte[] wav, string name = "tts")
    {
        if (wav == null || wav.Length < 44 || wav[0] != 'R' || wav[1] != 'I' || wav[2] != 'F' || wav[3] != 'F')
            throw new Exception("Not a WAV file");

        int pos = 12, channels = 1, rate = 22050, bits = 16, format = 1, dataPos = -1, dataLen = 0;
        while (pos + 8 <= wav.Length)
        {
            string id = System.Text.Encoding.ASCII.GetString(wav, pos, 4);
            int size = BitConverter.ToInt32(wav, pos + 4);
            if (id == "fmt ")
            {
                format = BitConverter.ToInt16(wav, pos + 8);
                channels = BitConverter.ToInt16(wav, pos + 10);
                rate = BitConverter.ToInt32(wav, pos + 12);
                bits = BitConverter.ToInt16(wav, pos + 22);
                if (format == -2 && size >= 40) format = BitConverter.ToInt16(wav, pos + 32); // WAVE_FORMAT_EXTENSIBLE
            }
            else if (id == "data")
            {
                dataPos = pos + 8;
                dataLen = (size <= 0 || dataPos + size > wav.Length) ? wav.Length - dataPos : size;   // streamed WAVs may have size 0
                break;
            }
            pos += 8 + size + (size & 1);
        }
        if (dataPos < 0) throw new Exception("WAV has no data chunk");

        int bytesPer = bits / 8;
        int count = dataLen / bytesPer;
        var samples = new float[count];
        for (int i = 0; i < count; i++)
        {
            int o = dataPos + i * bytesPer;
            if (format == 3 && bits == 32) samples[i] = BitConverter.ToSingle(wav, o);
            else if (bits == 16) samples[i] = BitConverter.ToInt16(wav, o) / 32768f;
            else if (bits == 8) samples[i] = (wav[o] - 128) / 128f;
            else if (bits == 24) samples[i] = ((wav[o] | (wav[o + 1] << 8) | ((sbyte)wav[o + 2] << 16))) / 8388608f;
            else if (bits == 32) samples[i] = BitConverter.ToInt32(wav, o) / 2147483648f;
        }
        var clip = AudioClip.Create(name, count / Math.Max(channels, 1), channels, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    /// <summary>Joins clips into one, with exactly <paramref name="gapSeconds"/> of silence between them.
    /// Clips are resampled to the first clip's rate and channel count if they differ.</summary>
    public static AudioClip Join(System.Collections.Generic.IList<AudioClip> clips, float gapSeconds, string name = "tts")
    {
        if (clips == null || clips.Count == 0) return null;
        if (clips.Count == 1) return clips[0];
        int freq = clips[0].frequency, ch = clips[0].channels;
        int gap = Mathf.RoundToInt(Mathf.Max(0f, gapSeconds) * freq) * ch;
        var all = new System.Collections.Generic.List<float>();
        for (int c = 0; c < clips.Count; c++)
        {
            var clip = clips[c];
            if (clip == null) continue;
            var data = new float[clip.samples * clip.channels];
            clip.GetData(data, 0);
            if (clip.frequency != freq || clip.channels != ch) data = Convert(data, clip.frequency, clip.channels, freq, ch);
            if (all.Count > 0) all.AddRange(new float[gap]);
            all.AddRange(data);
        }
        var joined = AudioClip.Create(name, all.Count / ch, ch, freq, false);
        joined.SetData(all.ToArray(), 0);
        return joined;
    }

    static float[] Convert(float[] src, int srcFreq, int srcCh, int freq, int ch)
    {
        int srcFrames = src.Length / srcCh;
        int frames = Mathf.Max(1, (int)((long)srcFrames * freq / srcFreq));
        var dst = new float[frames * ch];
        for (int f = 0; f < frames; f++)
        {
            int sf = Mathf.Min(srcFrames - 1, (int)((long)f * srcFreq / freq));
            for (int c = 0; c < ch; c++) dst[f * ch + c] = src[sf * srcCh + Mathf.Min(c, srcCh - 1)];
        }
        return dst;
    }

    /// <summary>Length of trailing/leading near-silence is trimmed so speech starts crisply.</summary>
    public static AudioClip TrimSilence(AudioClip clip, float threshold = 0.004f)
    {
        var data = new float[clip.samples * clip.channels];
        clip.GetData(data, 0);
        int start = 0, end = data.Length - 1;
        while (start < data.Length && Mathf.Abs(data[start]) < threshold) start++;
        while (end > start && Mathf.Abs(data[end]) < threshold) end--;
        int pad = clip.frequency / 50 * clip.channels;           // keep 20 ms
        start = Mathf.Max(0, start - pad); end = Mathf.Min(data.Length - 1, end + pad);
        start -= start % clip.channels;
        int len = end - start + 1; len -= len % clip.channels;
        if (len <= 0 || len == data.Length) return clip;
        var trimmed = new float[len];
        Array.Copy(data, start, trimmed, 0, len);
        var c = AudioClip.Create(clip.name, len / clip.channels, clip.channels, clip.frequency, false);
        c.SetData(trimmed, 0);
        return c;
    }
}
