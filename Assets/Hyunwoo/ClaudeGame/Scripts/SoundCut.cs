using System.Collections.Generic;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 받아 온 소리 파일을 게임에 맞게 다듬는다.
    // 앞의 무음을 자르고, 너무 작게 녹음된 것은 키우고, 발소리처럼 여러 번 나는 파일은 한 번씩 나눈다.
    // 파일을 읽으려면 가져오기 설정의 Load Type이 Decompress On Load여야 한다(기본값).
    internal static class SoundCut
    {
        private const float Window = 0.02f;
        private const float MaxGain = 16f;

        private sealed class Pcm
        {
            public float[] Data;
            public int Channels;
            public int Frequency;
            public float[] Rms;
            public float Peak;
            public int Frames => Data.Length / Channels;
            public int WindowFrames => Mathf.Max(1, Mathf.RoundToInt(Frequency * Window));
        }

        // 앞의 무음을 자르고 크기를 맞춘 소리 하나
        public static AudioClip Clean(AudioClip clip, float loudness, bool trimLead = true)
        {
            Pcm pcm = Read(clip);
            if (pcm == null) return clip;
            int start = trimLead ? Lead(pcm) : 0;
            return Make(clip.name, pcm, start, pcm.Frames, Gain(pcm, start, pcm.Frames, loudness), trimLead ? 0.004f : 0f, 0f);
        }

        // 큰 소리가 날 때마다 잘라 낸 조각들. 발소리, 쇳소리처럼 한 파일에 여러 번 든 것에 쓴다.
        public static List<AudioClip> Split(AudioClip clip, float minGap, float maxLength, float loudness)
        {
            var result = new List<AudioClip>();
            Pcm pcm = Read(clip);
            if (pcm == null)
            {
                if (clip != null) result.Add(clip);
                return result;
            }

            List<int> onsets = Onsets(pcm, minGap);
            int win = pcm.WindowFrames;
            int maxFrames = Mathf.RoundToInt(maxLength * pcm.Frequency);
            for (int i = 0; i < onsets.Count; i++)
            {
                int start = Mathf.Max(0, onsets[i] * win - win);
                int next = i + 1 < onsets.Count ? onsets[i + 1] * win - win : pcm.Frames;
                int end = Mathf.Min(next, start + maxFrames);
                if (end - start < win * 4) continue;
                float fade = Mathf.Min(0.08f, (end - start) / (float)pcm.Frequency * 0.25f);
                result.Add(Make($"{clip.name}_{i}", pcm, start, end, Gain(pcm, start, end, loudness), 0.003f, fade));
            }
            if (result.Count == 0) result.Add(Clean(clip, loudness));
            return result;
        }

        private static Pcm Read(AudioClip clip)
        {
            if (clip == null) return null;
            if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
            var pcm = new Pcm { Channels = clip.channels, Frequency = clip.frequency, Data = new float[clip.samples * clip.channels] };
            if (pcm.Channels <= 0 || pcm.Data.Length == 0 || !clip.GetData(pcm.Data, 0)) return null;

            int win = pcm.WindowFrames;
            int count = pcm.Frames / win;
            pcm.Rms = new float[count];
            for (int w = 0; w < count; w++)
            {
                double sum = 0;
                int from = w * win * pcm.Channels, to = from + win * pcm.Channels;
                for (int i = from; i < to; i++) sum += pcm.Data[i] * pcm.Data[i];
                pcm.Rms[w] = Mathf.Sqrt((float)(sum / (win * pcm.Channels)));
                pcm.Peak = Mathf.Max(pcm.Peak, pcm.Rms[w]);
            }
            return pcm.Peak > 0f ? pcm : null;
        }

        // 처음으로 들릴 만큼 커지는 곳 바로 앞
        private static int Lead(Pcm pcm)
        {
            for (int w = 0; w < pcm.Rms.Length; w++)
                if (pcm.Rms[w] >= pcm.Peak * 0.08f) return Mathf.Max(0, w - 1) * pcm.WindowFrames;
            return 0;
        }

        // 조용했다가 커지는 창 번호들. 붙어 있는 두 번은 하나로 본다.
        private static List<int> Onsets(Pcm pcm, float minGap)
        {
            var onsets = new List<int>();
            int gap = Mathf.Max(1, Mathf.RoundToInt(minGap / Window));
            bool quiet = true;
            for (int w = 0; w < pcm.Rms.Length; w++)
            {
                float v = pcm.Rms[w];
                if (quiet && v >= pcm.Peak * 0.35f)
                {
                    if (onsets.Count == 0 || w - onsets[^1] >= gap) onsets.Add(w);
                    quiet = false;
                }
                else if (!quiet && v < pcm.Peak * 0.12f) quiet = true;
            }
            return onsets;
        }

        // 구간에서 가장 큰 곳이 loudness(RMS)에 오도록. 찢어지지 않게 표본 최댓값도 본다.
        private static float Gain(Pcm pcm, int start, int end, float loudness)
        {
            if (loudness <= 0f) return 1f;
            int win = pcm.WindowFrames;
            float rms = 0f;
            for (int w = start / win; w < Mathf.Min(pcm.Rms.Length, end / win + 1); w++) rms = Mathf.Max(rms, pcm.Rms[w]);
            float sample = 0f;
            for (int i = start * pcm.Channels; i < end * pcm.Channels; i++) sample = Mathf.Max(sample, Mathf.Abs(pcm.Data[i]));
            if (rms <= 0f || sample <= 0f) return 1f;
            return Mathf.Clamp(Mathf.Min(loudness / rms, 0.95f / sample), 0.25f, MaxGain);
        }

        private static AudioClip Make(string name, Pcm pcm, int start, int end, float gain, float fadeIn, float fadeOut)
        {
            int frames = Mathf.Max(1, end - start);
            int ch = pcm.Channels;
            var data = new float[frames * ch];
            System.Array.Copy(pcm.Data, start * ch, data, 0, data.Length);
            int fin = Mathf.RoundToInt(fadeIn * pcm.Frequency);
            int fout = Mathf.RoundToInt(fadeOut * pcm.Frequency);
            for (int f = 0; f < frames; f++)
            {
                float g = gain;
                if (f < fin) g *= f / (float)fin;
                if (f >= frames - fout) g *= (frames - f) / (float)Mathf.Max(1, fout);
                for (int c = 0; c < ch; c++) data[f * ch + c] *= g;
            }
            AudioClip clip = AudioClip.Create(name, frames, ch, pcm.Frequency, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
