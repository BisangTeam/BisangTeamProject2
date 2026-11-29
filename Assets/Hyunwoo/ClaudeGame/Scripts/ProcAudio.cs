using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 소리 에셋이 거의 없어서 효과음을 코드로 합성한다. 처음 요청할 때 한 번만 만든다.
    public static class ProcAudio
    {
        private const int Rate = 22050;
        private static readonly Dictionary<string, AudioClip> Cache = new();

        public static AudioClip RoomTone => Get("RoomTone", MakeRoomTone);
        public static AudioClip PowerHum => Get("PowerHum", MakePowerHum);
        public static AudioClip PowerUp => Get("PowerUp", MakePowerUp);
        public static AudioClip PowerDown => Get("PowerDown", MakePowerDown);
        public static AudioClip Clunk => Get("Clunk", MakeClunk);
        public static AudioClip Alarm => Get("Alarm", MakeAlarm);
        public static AudioClip DoorBang => Get("DoorBang", MakeDoorBang);
        public static AudioClip Rattle => Get("Rattle", MakeRattle);
        public static AudioClip MonsterBreath => Get("MonsterBreath", MakeBreath);
        public static AudioClip MonsterStep => Get("MonsterStep", MakeMonsterStep);
        public static AudioClip Roar => Get("Roar", MakeRoar);
        public static AudioClip Sting => Get("Sting", MakeSting);
        public static AudioClip Swell => Get("Swell", MakeSwell);
        public static AudioClip Footstep => Get("Footstep", MakeFootstep);
        public static AudioClip Creak => Get("Creak", MakeCreak);
        public static AudioClip Knock => Get("Knock", MakeKnock);
        public static AudioClip LightPop => Get("LightPop", MakeLightPop);
        public static AudioClip HeartThump => Get("HeartThump", MakeHeartThump);
        public static AudioClip Rumble => Get("Rumble", MakeRumble);
        public static AudioClip Beep => Get("Beep", MakeBeep);

        private static AudioClip Get(string name, Func<float[]> make)
        {
            if (Cache.TryGetValue(name, out AudioClip clip) && clip != null) return clip;
            float[] data = make();
            clip = AudioClip.Create("Proc_" + name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            Cache[name] = clip;
            return clip;
        }

        #region 도구

        private static float[] Buffer(float seconds) => new float[Mathf.CeilToInt(seconds * Rate)];
        private static float T(int i) => i / (float)Rate;

        private static float Coef(float cutoff) => 1f - Mathf.Exp(-2f * Mathf.PI * cutoff / Rate);

        private static void LowPass(float[] d, float cutoff)
        {
            float a = Coef(cutoff), y = 0f;
            for (int i = 0; i < d.Length; i++) { y += a * (d[i] - y); d[i] = y; }
        }

        private static void HighPass(float[] d, float cutoff)
        {
            float a = Coef(cutoff), y = 0f;
            for (int i = 0; i < d.Length; i++) { y += a * (d[i] - y); d[i] -= y; }
        }

        private static float[] Noise(int length, int seed)
        {
            var random = new System.Random(seed);
            var d = new float[length];
            for (int i = 0; i < d.Length; i++) d[i] = (float)(random.NextDouble() * 2.0 - 1.0);
            return d;
        }

        private static float[] BandNoise(int length, int seed, float low, float high)
        {
            float[] d = Noise(length, seed);
            HighPass(d, low);
            LowPass(d, high);
            return d;
        }

        // 멀리서 울리는 느낌을 내는 간단한 콤 필터 잔향
        private static void Reverb(float[] d, float wet, float feedback)
        {
            int[] delays = { (int)(0.037f * Rate), (int)(0.053f * Rate), (int)(0.071f * Rate), (int)(0.097f * Rate) };
            var output = new float[d.Length];
            foreach (int delay in delays)
            {
                var line = new float[d.Length];
                for (int i = 0; i < d.Length; i++)
                {
                    float back = i >= delay ? line[i - delay] : 0f;
                    line[i] = d[i] + back * feedback;
                    output[i] += back;
                }
            }
            for (int i = 0; i < d.Length; i++) d[i] = d[i] * (1f - wet) + output[i] * wet * 0.25f;
        }

        private static float[] Finish(float[] d, float gain = 1f, bool loop = false)
        {
            float peak = 0.0001f;
            foreach (float v in d) peak = Mathf.Max(peak, Mathf.Abs(v));
            float scale = gain / peak;
            int fade = loop ? 0 : (int)(0.005f * Rate);
            for (int i = 0; i < d.Length; i++)
            {
                float env = 1f;
                if (fade > 0)
                {
                    if (i < fade) env = i / (float)fade;
                    else if (i > d.Length - fade) env = (d.Length - i) / (float)fade;
                }
                d[i] *= scale * env;
            }
            return d;
        }

        // 끝부분을 앞부분에 겹쳐서 끊김 없이 반복되게 한다.
        private static float[] LoopCrossfade(float[] d, float overlapSeconds)
        {
            int overlap = (int)(overlapSeconds * Rate);
            int length = d.Length - overlap;
            var result = new float[length];
            Array.Copy(d, result, length);
            for (int i = 0; i < overlap; i++)
            {
                float w = i / (float)overlap;
                result[i] = d[i] * w + d[length + i] * (1f - w);
            }
            return result;
        }

        private static float Saw(float phase) => 2f * (phase - Mathf.Floor(phase + 0.5f));

        private static void Thump(float[] d, float start, float freq, float decay, float amp)
        {
            int s = (int)(start * Rate);
            float phase = 0f;
            for (int i = s; i < d.Length; i++)
            {
                float t = T(i - s);
                float env = Mathf.Exp(-t * decay);
                if (env < 0.001f) break;
                phase += (freq * (1f + 0.6f * Mathf.Exp(-t * 30f))) / Rate;
                d[i] += Mathf.Sin(2f * Mathf.PI * phase) * env * amp;
            }
        }

        private static void Burst(float[] d, float start, float length, float decay, float amp, int seed, float low, float high)
        {
            int s = (int)(start * Rate);
            float[] n = BandNoise((int)(length * Rate), seed, low, high);
            for (int i = 0; i < n.Length && s + i < d.Length; i++)
                d[s + i] += n[i] * Mathf.Exp(-T(i) * decay) * amp;
        }

        #endregion

        #region 소리

        private static float[] MakeRoomTone()
        {
            float[] d = Buffer(8.6f);
            var random = new System.Random(11);
            float brown = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                brown = brown * 0.996f + (float)(random.NextDouble() * 2.0 - 1.0) * 0.06f;
                d[i] = brown;
            }
            LowPass(d, 380f);
            float[] hiss = BandNoise(d.Length, 12, 3000f, 6000f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = T(i);
                float swell = 0.5f + 0.5f * Mathf.Sin(t * 2f * Mathf.PI * 0.11f);
                d[i] += Mathf.Sin(t * 2f * Mathf.PI * 55f) * 0.05f * swell + hiss[i] * 0.004f;
            }
            return Finish(LoopCrossfade(d, 0.6f), 0.6f, true);
        }

        private static float[] MakePowerHum()
        {
            float[] d = Buffer(2f);
            float[] n = BandNoise(d.Length, 21, 200f, 2500f);
            for (int i = 0; i < d.Length; i++)
            {
                float w = 2f * Mathf.PI * 60f * T(i);
                d[i] = Mathf.Sin(w) + 0.55f * Mathf.Sin(2f * w) + 0.35f * Mathf.Sin(3f * w) + 0.18f * Mathf.Sin(5f * w)
                       + n[i] * 0.08f;
            }
            return Finish(d, 0.5f, true);
        }

        private static float[] MakePowerUp()
        {
            float[] d = Buffer(3.4f);
            float phase = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = T(i);
                float k = Mathf.Clamp01(t / 2.8f);
                float freq = 38f + 150f * k * k;
                phase += freq / Rate;
                float env = Mathf.SmoothStep(0f, 1f, t / 0.6f) * (t > 3f ? Mathf.Exp(-(t - 3f) * 8f) : 1f);
                float p = 2f * Mathf.PI * phase;
                d[i] = (Mathf.Sin(p) + 0.5f * Mathf.Sin(2f * p) + 0.3f * Saw(phase * 3f)) * env * 0.5f;
            }
            float[] clicks = { 0.25f, 0.62f, 0.98f, 1.41f, 1.8f, 2.22f, 2.55f };
            for (int c = 0; c < clicks.Length; c++) Burst(d, clicks[c], 0.03f, 140f, 0.9f, 30 + c, 1200f, 5000f);
            Thump(d, 2.95f, 70f, 7f, 1.3f);
            Burst(d, 2.95f, 0.3f, 16f, 0.6f, 40, 80f, 900f);
            return Finish(d, 0.9f);
        }

        private static float[] MakePowerDown()
        {
            float[] d = Buffer(2.8f);
            float phase = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = T(i);
                float k = Mathf.Clamp01(t / 2.4f);
                float freq = 180f - 150f * Mathf.Sqrt(k);
                phase += freq / Rate;
                float env = (1f - k) * (1f - k);
                float p = 2f * Mathf.PI * phase;
                d[i] = (Mathf.Sin(p) + 0.4f * Mathf.Sin(2f * p)) * env * 0.6f;
            }
            Burst(d, 0.02f, 0.04f, 120f, 0.8f, 50, 1000f, 5000f);
            Thump(d, 0.02f, 80f, 10f, 0.8f);
            return Finish(d, 0.8f);
        }

        private static float[] MakeClunk()
        {
            float[] d = Buffer(0.5f);
            Thump(d, 0f, 90f, 16f, 1f);
            Burst(d, 0f, 0.02f, 160f, 0.9f, 60, 1500f, 4500f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = T(i);
                d[i] += (Mathf.Sin(2f * Mathf.PI * 1830f * t) * Mathf.Exp(-t * 30f) * 0.18f +
                         Mathf.Sin(2f * Mathf.PI * 2710f * t) * Mathf.Exp(-t * 45f) * 0.1f);
            }
            return Finish(d, 0.9f);
        }

        private static float[] MakeAlarm()
        {
            float[] d = Buffer(2f);
            int segment = d.Length / 4;
            for (int i = 0; i < d.Length; i++)
            {
                int s = i / segment;
                float freq = s % 2 == 0 ? 880f : 660f;
                float w = 2f * Mathf.PI * freq * T(i);
                float v = Mathf.Sin(w) + Mathf.Sin(3f * w) / 3f + Mathf.Sin(5f * w) / 5f;
                int inSegment = i % segment;
                float ramp = Mathf.Min(1f, Mathf.Min(inSegment, segment - inSegment) / (0.004f * Rate));
                d[i] = v * ramp;
            }
            LowPass(d, 2600f);
            return Finish(d, 0.55f, true);
        }

        private static float[] MakeDoorBang()
        {
            float[] d = Buffer(0.8f);
            Burst(d, 0f, 0.6f, 11f, 1f, 70, 60f, 900f);
            Thump(d, 0f, 62f, 9f, 1f);
            float[] rattle = BandNoise(d.Length, 71, 800f, 3500f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = T(i);
                float am = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 31f * t);
                d[i] += rattle[i] * am * Mathf.Exp(-t * 7f) * 0.35f;
            }
            Reverb(d, 0.35f, 0.45f);
            return Finish(d, 0.95f);
        }

        private static float[] MakeRattle()
        {
            float[] d = Buffer(0.5f);
            float[] at = { 0f, 0.07f, 0.12f, 0.21f, 0.27f };
            for (int i = 0; i < at.Length; i++)
            {
                Burst(d, at[i], 0.03f, 90f, 0.8f - i * 0.1f, 80 + i, 900f, 3800f);
                Thump(d, at[i], 140f, 40f, 0.25f);
            }
            return Finish(d, 0.8f);
        }

        private static float[] MakeBreath()
        {
            float[] d = Buffer(4f);
            float[] air = BandNoise(d.Length, 90, 250f, 1300f);
            float[] rasp = BandNoise(d.Length, 91, 700f, 2400f);
            var random = new System.Random(92);
            float phase = 0f, jitter = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = T(i);
                float cycle = t % 2f;
                bool second = t >= 2f;
                float inhale = cycle < 0.85f ? Mathf.Sin(Mathf.PI * cycle / 0.85f) : 0f;
                float exhale = cycle > 0.95f && cycle < 1.9f ? Mathf.Sin(Mathf.PI * (cycle - 0.95f) / 0.95f) : 0f;
                if (second) exhale *= 1.25f;
                if (i % 200 == 0) jitter = (float)(random.NextDouble() - 0.5) * 6f;
                phase += (58f + jitter) / Rate;
                float growl = Saw(phase) * exhale * 0.22f;
                d[i] = air[i] * (inhale * 0.55f + exhale * 0.75f) + rasp[i] * exhale * 0.3f + growl;
            }
            return Finish(d, 0.7f, true);
        }

        private static float[] MakeMonsterStep()
        {
            float[] d = Buffer(0.55f);
            Thump(d, 0f, 52f, 13f, 1f);
            Burst(d, 0f, 0.25f, 18f, 0.5f, 100, 60f, 400f);
            float[] scrape = BandNoise(d.Length, 101, 1200f, 3200f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = T(i);
                float env = t > 0.06f && t < 0.42f ? Mathf.Sin(Mathf.PI * (t - 0.06f) / 0.36f) : 0f;
                d[i] += scrape[i] * env * 0.12f;
            }
            return Finish(d, 0.85f);
        }

        private static float[] MakeRoar()
        {
            float[] d = Buffer(3.6f);
            float phase = 0f;
            float[] throat = BandNoise(d.Length, 110, 350f, 1900f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = T(i);
                float freq = Mathf.Lerp(128f, 66f, Mathf.Clamp01(t / 2.6f)) * (1f + 0.045f * Mathf.Sin(2f * Mathf.PI * 6.3f * t));
                phase += freq / Rate;
                float env = Mathf.SmoothStep(0f, 1f, t / 0.3f) * (t > 2.2f ? Mathf.Exp(-(t - 2.2f) * 2.4f) : 1f);
                float tone = 0f;
                for (int h = 1; h <= 10; h++) tone += Mathf.Sin(2f * Mathf.PI * phase * h) / h;
                d[i] = ((float)Math.Tanh(tone * 1.8f) * 0.7f + throat[i] * 0.6f) * env;
            }
            LowPass(d, 1700f);
            Reverb(d, 0.55f, 0.62f);
            return Finish(d, 0.95f);
        }

        private static float[] MakeSting()
        {
            float[] d = Buffer(1.8f);
            float[] freqs = { 311f, 329.6f, 466f, 493.9f, 698f };
            float[] n = BandNoise(d.Length, 120, 200f, 4000f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = T(i);
                float env = Mathf.Exp(-t * 2.2f) * Mathf.Min(1f, t / 0.01f);
                float v = 0f;
                foreach (float f in freqs) v += Mathf.Sin(2f * Mathf.PI * f * t * (1f - 0.02f * t));
                d[i] = v * env * 0.25f + n[i] * Mathf.Exp(-t * 5f) * 0.5f;
            }
            Thump(d, 0f, 44f, 3f, 1.2f);
            Reverb(d, 0.4f, 0.55f);
            return Finish(d, 1f);
        }

        private static float[] MakeSwell()
        {
            float[] d = Buffer(2.6f);
            float[] n = Noise(d.Length, 130);
            float y = 0f, phase = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = T(i);
                float k = Mathf.Clamp01(t / 2.2f);
                y += Coef(Mathf.Lerp(150f, 2200f, k * k)) * (n[i] - y);
                phase += Mathf.Lerp(46f, 82f, k) / Rate;
                float env = k * k * (t > 2.2f ? Mathf.Exp(-(t - 2.2f) * 30f) : 1f);
                d[i] = (y * 0.8f + Mathf.Sin(2f * Mathf.PI * phase) * 0.6f) * env;
            }
            return Finish(d, 0.85f);
        }

        private static float[] MakeFootstep()
        {
            float[] d = Buffer(0.2f);
            Thump(d, 0f, 115f, 38f, 0.7f);
            Burst(d, 0f, 0.15f, 34f, 0.6f, 140, 300f, 1600f);
            return Finish(d, 0.5f);
        }

        private static float[] MakeCreak()
        {
            float[] d = Buffer(1.8f);
            float[] friction = BandNoise(d.Length, 150, 500f, 2000f);
            float phase = 0f;
            var random = new System.Random(151);
            float jitter = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = T(i);
                if (i % 300 == 0) jitter = (float)(random.NextDouble() - 0.5) * 12f;
                phase += (Mathf.Lerp(190f, 140f, t / 1.8f) + jitter) / Rate;
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 1.5f));
                float am = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * (27f + 8f * Mathf.Sin(t * 3f)) * t);
                d[i] = (Saw(phase) * 0.5f + friction[i] * am) * env;
            }
            LowPass(d, 1400f);
            Reverb(d, 0.5f, 0.6f);
            return Finish(d, 0.7f);
        }

        private static float[] MakeKnock()
        {
            float[] d = Buffer(1.6f);
            float[] at = { 0f, 0.31f, 0.78f };
            for (int i = 0; i < at.Length; i++)
            {
                Thump(d, at[i], 75f, 14f, 1f);
                Burst(d, at[i], 0.15f, 25f, 0.5f, 160 + i, 80f, 1100f);
            }
            LowPass(d, 1200f);
            Reverb(d, 0.55f, 0.6f);
            return Finish(d, 0.85f);
        }

        private static float[] MakeLightPop()
        {
            float[] d = Buffer(0.6f);
            Burst(d, 0f, 0.08f, 60f, 1f, 170, 2000f, 8000f);
            var random = new System.Random(171);
            for (int k = 0; k < 6; k++)
            {
                float start = 0.03f + (float)random.NextDouble() * 0.35f;
                float freq = 3200f + (float)random.NextDouble() * 2400f;
                int s = (int)(start * Rate);
                for (int i = s; i < d.Length; i++)
                {
                    float t = T(i - s);
                    d[i] += Mathf.Sin(2f * Mathf.PI * freq * t) * Mathf.Exp(-t * 55f) * 0.25f;
                }
            }
            return Finish(d, 0.7f);
        }

        private static float[] MakeHeartThump()
        {
            float[] d = Buffer(0.35f);
            Thump(d, 0f, 50f, 16f, 1f);
            Thump(d, 0.015f, 38f, 12f, 0.6f);
            LowPass(d, 260f);
            return Finish(d, 0.9f);
        }

        private static float[] MakeRumble()
        {
            float[] d = Buffer(2.4f);
            float[] low = BandNoise(d.Length, 180, 25f, 220f);
            float[] clatter = BandNoise(d.Length, 181, 600f, 2600f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = T(i);
                float env = Mathf.SmoothStep(0f, 1f, t / 0.25f) * (t > 1.9f ? Mathf.Exp(-(t - 1.9f) * 9f) : 1f);
                float am = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 17f * t);
                d[i] = (low[i] * 1.2f + clatter[i] * am * 0.35f + Mathf.Sin(2f * Mathf.PI * 41f * t) * 0.3f) * env;
            }
            Thump(d, 2.0f, 60f, 10f, 0.8f);
            return Finish(d, 0.85f);
        }

        private static float[] MakeBeep()
        {
            float[] d = Buffer(0.32f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = T(i);
                float on = t < 0.12f || (t > 0.18f && t < 0.3f) ? 1f : 0f;
                d[i] = Mathf.Sin(2f * Mathf.PI * 1320f * t) * on * 0.5f;
            }
            LowPass(d, 3000f);
            return Finish(d, 0.5f);
        }

        #endregion
    }
}
