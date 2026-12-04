using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 팀이 모은 소리가 없는 효과음은 코드로 합성한다. 처음 요청할 때 한 번만 만든다.
    public static partial class ProcAudio
    {
        private const int Rate = 22050;
        private static readonly Dictionary<string, AudioClip> Cache = new();

        public static AudioClip RoomTone => Team(b => b.Ambience, "RoomTone", MakeRoomTone);
        public static AudioClip PowerHum => Team(b => b.PowerBuzz, "PowerHum", MakePowerHum);
        public static AudioClip PowerUp => Get("PowerUp", MakePowerUp);
        public static AudioClip PowerDown => Get("PowerDown", MakePowerDown);
        public static AudioClip Clunk => Team(b => b.LightSwitch, "Clunk", MakeClunk);
        public static AudioClip Alarm => Get("Alarm", MakeAlarm);
        public static AudioClip DoorBang => Team(b => b.DoorOpen, "DoorBang", MakeDoorBang);
        public static AudioClip Slam => Team(b => b.Slam, "DoorBang", MakeDoorBang);
        public static AudioClip Rattle => Get("Rattle", MakeRattle);
        public static AudioClip MonsterBreath => Team(b => b.MonsterBreath, "MonsterBreath", MakeBreath);
        public static AudioClip MonsterStep => Team(b => b.MonsterStep, "MonsterStep", MakeMonsterStep);
        public static AudioClip Sniff => Get("Sniff", MakeSniff);
        public static AudioClip Growl => Team(b => b.MonsterGrowl, "Roar", MakeRoar);
        public static AudioClip Spotted => Team(b => b.MonsterSpotted, "Sting", MakeSting);
        public static AudioClip Roar => Team(b => b.MonsterRoar, "Roar", MakeRoar);
        public static AudioClip Sting => Team(b => b.MonsterAppear, "Sting", MakeSting);
        public static AudioClip Swell => Get("Swell", MakeSwell);
        public static AudioClip Footstep => Team(b => b.Step, "Footstep", MakeFootstep);
        public static AudioClip Creak => Get("Creak", MakeCreak);
        public static AudioClip Knock => Team(b => b.WallHit, "Knock", MakeKnock);
        public static AudioClip LightPop => Get("LightPop", MakeLightPop);
        public static AudioClip HeartThump => Team(b => b.Heartbeat, "HeartThump", MakeHeartThump);
        public static AudioClip Rumble => Team(b => b.GateOpen, "Rumble", MakeRumble);
        public static AudioClip Beep => Get("Beep", MakeBeep);
        public static AudioClip Pickup => Team(b => b.Pickup, "Pickup", MakePickup);
        public static AudioClip Buzz => Get("Buzz", MakeBuzz);
        public static AudioClip Accept => Get("Accept", MakeAccept);
        public static AudioClip KeyPress => Team(b => b.Click, "KeyPress", MakeKeyPress);
        public static AudioClip FuelPour => Get("FuelPour", MakeFuelPour);
        public static AudioClip GeneratorStart => Get("GeneratorStart", MakeGeneratorStart);
        public static AudioClip GeneratorRun => Team(b => b.Machine, "GeneratorRun", MakeGeneratorRun);
        public static AudioClip Pump => Get("Pump", MakePump);
        public static AudioClip ValveSqueal => Get("ValveSqueal", MakeValveSqueal);
        public static AudioClip DrawerSlide => Get("DrawerSlide", MakeDrawerSlide);
        public static AudioClip PhoneRing => Get("PhoneRing", MakePhoneRing);
        public static AudioClip Drip => Team(b => b.WaterDrip, "Drip", MakeDrip);
        public static AudioClip EngineAway => Get("EngineAway", MakeEngineAway);
        public static AudioClip ShutterSlam => Team(b => b.Clangs, "ShutterSlam", MakeShutterSlam);
        public static AudioClip VentCrawl => Get("VentCrawl", MakeVentCrawl);
        public static AudioClip DuctHand => Get("DuctHand", MakeDuctHand);
        public static AudioClip DuctPop => Get("DuctPop", MakeDuctPop);
        public static AudioClip GrillePry => Get("GrillePry", MakeGrillePry);
        public static AudioClip MonitorBeep => Get("MonitorBeep", MakeMonitorBeep);
        public static AudioClip WheelRoll => Get("WheelRoll", MakeWheelRoll);
        public static AudioClip PrinterRun => Get("PrinterRun", MakePrinterRun);
        public static AudioClip PhoneCall => Get("PhoneCall", MakePhoneCall);

        // 팀이 모은 소리(SoundBank)가 있으면 그것을, 없으면 합성음을 쓴다.
        private static AudioClip Team(Func<SoundBank, AudioClip> pick, string name, Func<float[]> make)
        {
            SoundBank bank = SoundBank.Active;
            AudioClip clip = bank != null ? pick(bank) : null;
            return clip != null ? clip : Get(name, make);
        }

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

        // 짧게 세 번 들이마시고 젖은 숨을 길게 내쉰다. 07이 멈춰 서서 냄새를 맡는 소리.
        private static float[] MakeSniff()
        {
            float[] d = Buffer(1.7f);
            float[] air = BandNoise(d.Length, 130, 1100f, 4200f);
            float[] wet = BandNoise(d.Length, 131, 180f, 900f);
            float[] starts = { 0f, 0.17f, 0.31f };
            float[] lengths = { 0.12f, 0.1f, 0.16f };
            var random = new System.Random(132);
            float phase = 0f, jitter = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = T(i), inhale = 0f;
                for (int k = 0; k < starts.Length; k++)
                {
                    float local = (t - starts[k]) / lengths[k];
                    if (local >= 0f && local <= 1f) inhale += Mathf.Sin(Mathf.PI * local) * (0.8f + k * 0.15f);
                }
                float exhale = t > 0.62f ? Mathf.Sin(Mathf.PI * Mathf.Clamp01((t - 0.62f) / 1.05f)) : 0f;
                if (i % 180 == 0) jitter = (float)(random.NextDouble() - 0.5) * 5f;
                phase += (49f + jitter) / Rate;
                d[i] = air[i] * inhale * 0.7f + wet[i] * exhale * 0.65f + Saw(phase) * exhale * 0.12f;
            }
            return Finish(d, 0.75f);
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

        private static float[] MakePickup()
        {
            // 천 주머니를 뒤지는 소리와 작은 쇳소리
            float[] d = Buffer(0.45f);
            Burst(d, 0f, 0.3f, 12f, 0.5f, 200, 900f, 4000f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = T(i);
                if (t < 0.12f) continue;
                float k = t - 0.12f;
                d[i] += (Mathf.Sin(2f * Mathf.PI * 2400f * k) + 0.6f * Mathf.Sin(2f * Mathf.PI * 3560f * k)) * Mathf.Exp(-k * 28f) * 0.25f;
            }
            return Finish(d, 0.6f);
        }

        private static float[] MakeBuzz()
        {
            float[] d = Buffer(0.4f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = T(i);
                float on = t < 0.34f ? 1f : 0f;
                d[i] = Saw(t * 140f) * on * 0.6f + Saw(t * 141.5f) * on * 0.3f;
            }
            LowPass(d, 1800f);
            return Finish(d, 0.5f);
        }

        private static float[] MakeAccept()
        {
            float[] d = Buffer(0.4f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = T(i);
                float freq = t < 0.12f ? 1046f : 1568f;
                float on = t < 0.1f || (t > 0.13f && t < 0.33f) ? 1f : 0f;
                d[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * on * 0.5f;
            }
            LowPass(d, 4000f);
            return Finish(d, 0.5f);
        }

        private static float[] MakeKeyPress()
        {
            float[] d = Buffer(0.12f);
            Burst(d, 0f, 0.03f, 200f, 0.8f, 210, 1500f, 6000f);
            Thump(d, 0f, 180f, 60f, 0.3f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = T(i);
                if (t > 0.015f && t < 0.075f) d[i] += Mathf.Sin(2f * Mathf.PI * 1760f * t) * 0.2f;
            }
            return Finish(d, 0.45f);
        }

        private static float[] MakeFuelPour()
        {
            // 통에서 꿀럭이며 쏟아지는 기름
            float[] d = Buffer(1.6f);
            float[] flow = BandNoise(d.Length, 220, 180f, 1400f);
            var random = new System.Random(221);
            float next = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = T(i);
                float env = Mathf.SmoothStep(0f, 1f, t / 0.15f) * (t > 1.4f ? Mathf.Exp(-(t - 1.4f) * 12f) : 1f);
                d[i] += flow[i] * 0.35f * env;
                if (t < next) continue;
                next = t + 0.09f + (float)random.NextDouble() * 0.12f;
                Thump(d, t, 110f + (float)random.NextDouble() * 90f, 30f, 0.45f * env);
            }
            LowPass(d, 1600f);
            return Finish(d, 0.7f);
        }

        private static float[] MakeGeneratorStart()
        {
            // 시동 모터가 두 번 헛돌고 세 번째에 붙는다
            float[] d = Buffer(3.2f);
            float[] starts = { 0f, 0.75f, 1.45f };
            for (int s = 0; s < starts.Length; s++)
            {
                float length = s < 2 ? 0.5f : 0.6f;
                int from = (int)(starts[s] * Rate);
                for (int i = 0; i < length * Rate && from + i < d.Length; i++)
                {
                    float t = T(i);
                    float rate = 11f + t * 6f;
                    float chug = Mathf.Pow(Mathf.Abs(Mathf.Sin(Mathf.PI * rate * t)), 6f);
                    d[from + i] += (Saw(t * 90f) * 0.3f + chug * 0.8f) * Mathf.Min(1f, (length - t) * 8f);
                }
            }
            int catchAt = (int)(2.05f * Rate);
            float phase = 0f;
            for (int i = catchAt; i < d.Length; i++)
            {
                float t = T(i - catchAt);
                phase += Mathf.Lerp(9f, 24f, Mathf.Clamp01(t / 0.6f)) / Rate;
                float pulse = Mathf.Pow(Mathf.Abs(Mathf.Sin(Mathf.PI * phase)), 5f);
                d[i] += pulse * Mathf.SmoothStep(0f, 1f, t / 0.15f) * 0.9f;
            }
            Burst(d, 2.05f, 0.5f, 6f, 0.6f, 230, 60f, 600f);
            LowPass(d, 900f);
            return Finish(d, 0.9f);
        }

        private static float[] MakeGeneratorRun()
        {
            float[] d = Buffer(2.4f);
            float[] n = BandNoise(d.Length, 240, 50f, 700f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = T(i);
                // 디젤 엔진: 초당 25번 툭툭, 사이사이 기계 소음
                float pulse = Mathf.Pow(Mathf.Abs(Mathf.Sin(Mathf.PI * 25f * t)), 4f);
                float wobble = 1f + 0.12f * Mathf.Sin(2f * Mathf.PI * 0.833f * t);
                d[i] = (pulse * 0.7f + n[i] * 0.45f + Mathf.Sin(2f * Mathf.PI * 50f * t) * 0.25f) * wobble;
            }
            LowPass(d, 1100f);
            return Finish(d, 0.6f, true);
        }

        private static float[] MakePump()
        {
            // 손펌프 한 번: 쇠가 끼익하고 기름이 꿀럭
            float[] d = Buffer(0.55f);
            float phase = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = T(i);
                phase += Mathf.Lerp(620f, 480f, Mathf.Clamp01(t / 0.3f)) / Rate;
                float env = t < 0.3f ? Mathf.Sin(Mathf.PI * t / 0.3f) : 0f;
                d[i] = Saw(phase) * env * 0.25f;
            }
            Burst(d, 0.3f, 0.2f, 18f, 0.6f, 250, 150f, 1200f);
            Thump(d, 0.3f, 95f, 22f, 0.6f);
            Reverb(d, 0.3f, 0.4f);
            return Finish(d, 0.8f);
        }

        private static float[] MakeValveSqueal()
        {
            float[] d = Buffer(2.6f);
            float[] grit = BandNoise(d.Length, 260, 1500f, 5000f);
            var random = new System.Random(261);
            float phase = 0f, jitter = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = T(i);
                if (i % 180 == 0) jitter = (float)(random.NextDouble() - 0.5) * 40f;
                // 돌릴 때마다 걸렸다가 풀리는 쇠 비명
                float stick = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 1.3f * t);
                phase += (Mathf.Lerp(720f, 980f, stick) + jitter) / Rate;
                float env = Mathf.SmoothStep(0f, 1f, t / 0.1f) * (t > 2.4f ? Mathf.Exp(-(t - 2.4f) * 20f) : 1f);
                d[i] = (Saw(phase) * 0.35f + Mathf.Sin(2f * Mathf.PI * phase * 2.01f) * 0.2f + grit[i] * 0.15f * stick) * env;
            }
            Reverb(d, 0.45f, 0.55f);
            return Finish(d, 0.7f);
        }

        private static float[] MakeDrawerSlide()
        {
            float[] d = Buffer(1.1f);
            float[] roll = BandNoise(d.Length, 270, 300f, 2600f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = T(i);
                float env = t < 0.8f ? Mathf.Sin(Mathf.PI * t / 0.8f) : 0f;
                float rumble = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 38f * t);
                d[i] = roll[i] * env * rumble * 0.6f;
            }
            Thump(d, 0.82f, 120f, 25f, 0.8f);
            Burst(d, 0.82f, 0.08f, 60f, 0.6f, 271, 1200f, 4000f);
            Reverb(d, 0.4f, 0.5f);
            return Finish(d, 0.8f);
        }

        private static float[] MakePhoneRing()
        {
            // 옛날 내선 전화. 벨 두 번.
            float[] d = Buffer(2.4f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = T(i);
                bool on = t < 0.4f || (t > 0.6f && t < 1.0f);
                if (!on) continue;
                float bell = Mathf.Sin(2f * Mathf.PI * 1180f * t) + 0.6f * Mathf.Sin(2f * Mathf.PI * 1420f * t);
                float hammer = 0.6f + 0.4f * Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 20f * t));
                d[i] = bell * hammer * 0.3f;
            }
            LowPass(d, 3500f);
            Reverb(d, 0.35f, 0.5f);
            return Finish(d, 0.6f);
        }

        private static float[] MakeDrip()
        {
            float[] d = Buffer(0.5f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = T(i);
                float freq = 900f + 1400f * Mathf.Exp(-t * 40f);
                d[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * Mathf.Exp(-t * 30f) * 0.6f;
            }
            Reverb(d, 0.6f, 0.6f);
            return Finish(d, 0.5f);
        }

        private static float[] MakeEngineAway()
        {
            // 차가 출발해 멀어진다
            float[] d = Buffer(7f);
            float phase = 0f;
            float[] n = BandNoise(d.Length, 280, 40f, 500f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = T(i);
                float rpm = t < 1.2f ? 28f : Mathf.Lerp(34f, 22f, Mathf.Clamp01((t - 1.2f) / 5f));
                phase += rpm / Rate;
                float pulse = Mathf.Pow(Mathf.Abs(Mathf.Sin(Mathf.PI * phase)), 3f);
                float away = t < 1.2f ? 1f : Mathf.Exp(-(t - 1.2f) * 0.75f);
                d[i] = (pulse * 0.7f + n[i] * 0.5f) * away;
            }
            LowPass(d, 700f);
            Reverb(d, 0.4f, 0.5f);
            return Finish(d, 0.8f);
        }

        private static float[] MakeShutterSlam()
        {
            float[] d = Buffer(2.6f);
            float[] rattle = BandNoise(d.Length, 290, 400f, 3000f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = T(i);
                float down = t < 1.4f ? 1f : 0f;
                float am = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 24f * t);
                d[i] = rattle[i] * am * down * 0.35f * Mathf.SmoothStep(0f, 1f, t / 0.2f);
            }
            Thump(d, 1.4f, 48f, 5f, 1.4f);
            Burst(d, 1.4f, 0.9f, 5f, 0.9f, 291, 50f, 1500f);
            Reverb(d, 0.55f, 0.65f);
            return Finish(d, 1f);
        }

        private static float[] MakeVentCrawl()
        {
            // 벽 속 환기 덕트를 무언가가 기어간다. 철판이 우그러지고 긁힌다.
            float[] d = Buffer(3.4f);
            var random = new System.Random(300);
            float[] scrape = BandNoise(d.Length, 301, 700f, 3200f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = T(i);
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 3.3f));
                d[i] = scrape[i] * (0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 2.1f * t)) * env * 0.25f;
            }
            for (float t = 0.05f; t < 3.2f; t += 0.25f + (float)random.NextDouble() * 0.35f)
            {
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 3.3f));
                Thump(d, t, 70f + (float)random.NextDouble() * 50f, 18f, 0.7f * env);
                Burst(d, t, 0.06f, 70f, 0.5f * env, 302 + (int)(t * 10f), 600f, 2500f);
            }
            LowPass(d, 2200f);
            Reverb(d, 0.6f, 0.62f);
            return Finish(d, 0.8f);
        }

        // 얇은 철판 덕트에 손바닥을 짚는다: 둔탁한 퉁 소리 뒤에 철판이 짧게 운다. 옷이 바닥을 쓴다.
        private static float[] MakeDuctHand()
        {
            float[] d = Buffer(0.5f);
            Thump(d, 0f, 95f, 26f, 0.8f);
            float[] partials = { 410f, 947f, 1563f, 2290f };
            for (int k = 0; k < partials.Length; k++)
            for (int i = 0; i < d.Length; i++)
            {
                float t = T(i);
                d[i] += Mathf.Sin(2f * Mathf.PI * partials[k] * t) * Mathf.Exp(-t * (14f + 9f * k)) * 0.11f / (1f + k);
            }
            Burst(d, 0.02f, 0.16f, 22f, 0.16f, 401, 900f, 4200f);
            LowPass(d, 3600f);
            Reverb(d, 0.35f, 0.55f);
            return Finish(d, 0.75f);
        }

        // 몸무게에 철판이 우그러졌다 펴진다 (덕트 '봉' 소리). 아래 방까지 울린다.
        private static float[] MakeDuctPop()
        {
            float[] d = Buffer(1.1f);
            float phase = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = T(i);
                phase += (150f + 70f * Mathf.Exp(-t * 9f)) / Rate;
                d[i] += Mathf.Sin(2f * Mathf.PI * phase) * Mathf.Exp(-t * 5.5f) * 0.55f;
                d[i] += Mathf.Sin(2f * Mathf.PI * phase * 2.71f) * Mathf.Exp(-t * 9f) * 0.18f;
            }
            Thump(d, 0f, 60f, 18f, 0.5f);
            Burst(d, 0f, 0.05f, 60f, 0.35f, 402, 1200f, 5000f);
            Reverb(d, 0.6f, 0.66f);
            return Finish(d, 0.8f);
        }

        // 환기구 철망을 손끝으로 비틀어 뗀다: 나사가 끽끽, 철망이 덜컹, 마지막에 떨어져 나간다.
        private static float[] MakeGrillePry()
        {
            float[] d = Buffer(1.3f);
            float[] squeal = BandNoise(d.Length, 403, 1800f, 3400f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = T(i);
                float env = Mathf.Clamp01((t - 0.08f) / 0.05f) * Mathf.Clamp01((0.55f - t) / 0.08f);
                d[i] += squeal[i] * env * (0.25f + 0.15f * Mathf.Sin(2f * Mathf.PI * 13f * t)) * 0.5f;
            }
            for (float t = 0.6f; t < 0.95f; t += 0.055f)
                Burst(d, t, 0.04f, 80f, 0.4f, 404 + (int)(t * 100f), 700f, 3800f);
            Thump(d, 1.0f, 130f, 20f, 0.6f);
            Burst(d, 1.0f, 0.12f, 30f, 0.45f, 405, 500f, 4500f);
            Reverb(d, 0.4f, 0.55f);
            return Finish(d, 0.8f);
        }

        private static float[] MakeMonitorBeep()
        {
            // 배터리로 아직 켜져 있는 환자 감시 장치. 1.5초마다 한 번.
            float[] d = Buffer(1.5f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = T(i);
                if (t < 0.11f) d[i] = Mathf.Sin(2f * Mathf.PI * 960f * t) * 0.5f;
            }
            return Finish(d, 0.4f, true);
        }

        private static float[] MakeWheelRoll()
        {
            // 바퀴 달린 철제 카트가 타일 위를 구른다. 반복 재생용. 바퀴 한 바퀴에 한 번 끼익, 타일 이음매마다 덜컥.
            float[] d = Buffer(2.1f);
            float[] rumble = BandNoise(d.Length, 310, 50f, 420f);
            float[] rattle = BandNoise(d.Length, 311, 1400f, 4200f);
            float squeak = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = T(i);
                float wobble = 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * 3f * t);
                float loose = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 11f * t);
                d[i] = rumble[i] * wobble * 0.7f + rattle[i] * loose * loose * 0.12f;
                // 마른 바퀴 축: 한 바퀴(1초)에 한 번, 짧게 걸렸다 풀린다
                float r = t % 1f;
                if (r > 0.32f && r < 0.5f)
                {
                    float k = (r - 0.32f) / 0.18f;
                    squeak += Mathf.Lerp(1520f, 1380f, k) / Rate;
                    d[i] += Mathf.Sin(2f * Mathf.PI * squeak) * Mathf.Sin(Mathf.PI * k) * 0.16f;
                }
            }
            foreach (float joint in new[] { 0.12f, 0.79f, 1.12f, 1.79f })
            {
                Thump(d, joint, 85f, 30f, 0.45f);
                Burst(d, joint, 0.05f, 80f, 0.25f, 312 + (int)(joint * 100f), 900f, 3500f);
            }
            LowPass(d, 3800f);
            return Finish(LoopCrossfade(d, 0.1f), 0.6f, true);
        }

        private static float[] MakePrinterRun()
        {
            // 도트 프린터가 한 줄씩 찍는다. 반복 재생용. 헤드가 지나가며 핀이 긁고, 줄 끝에서 용지 이송 모터가 짧게 돈다.
            float[] d = Buffer(1.3f);
            var random = new System.Random(320);
            float[] rasp = BandNoise(d.Length, 321, 1800f, 6000f);
            float gap = 1f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = T(i);
                float motor = Mathf.Sin(2f * Mathf.PI * 100f * t) * 0.08f;
                float line = t % 0.6f;
                if (line < 0.42f)
                {
                    // 글자 사이마다 핀이 잠깐 쉰다
                    if (i % 520 == 0) gap = random.NextDouble() < 0.2 ? 0.15f : 1f;
                    float pins = Mathf.Pow(Mathf.Abs(Mathf.Sin(Mathf.PI * 880f * t)), 12f);
                    float env = Mathf.SmoothStep(0f, 1f, line / 0.02f) * Mathf.SmoothStep(0f, 1f, (0.42f - line) / 0.02f);
                    d[i] = (pins * 0.5f + rasp[i] * 0.35f) * gap * env + motor;
                }
                else
                {
                    // 용지 이송: 스테핑 모터가 계단처럼 운다
                    float k = (line - 0.42f) / 0.18f;
                    float step = Mathf.Floor(k * 6f) / 6f;
                    float whine = Mathf.Sin(2f * Mathf.PI * (380f + step * 90f) * t);
                    d[i] = whine * Mathf.Sin(Mathf.PI * k) * 0.22f + motor;
                }
            }
            Burst(d, 0.42f, 0.03f, 90f, 0.4f, 322, 600f, 2500f);
            Burst(d, 1.02f, 0.03f, 90f, 0.4f, 323, 600f, 2500f);
            LowPass(d, 5200f);
            Reverb(d, 0.15f, 0.35f);
            return Finish(LoopCrossfade(d, 0.1f), 0.55f, true);
        }

        private static float[] MakePhoneCall()
        {
            // 받은 전화 너머: 오래된 선의 잡음 속에서 누군가 두 번 숨을 쉰다. 그리고 끊긴다. 통화 중 신호가 세 번.
            float[] d = Buffer(7.1f);
            float[] line = BandNoise(d.Length, 330, 300f, 3200f);
            float[] air = BandNoise(d.Length, 331, 250f, 1400f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = T(i);
                if (t >= 3.6f) break;
                float hum = Mathf.Sin(2f * Mathf.PI * 60f * t) * 0.03f;
                d[i] = line[i] * 0.07f * (0.85f + 0.15f * Mathf.Sin(2f * Mathf.PI * 0.7f * t)) + hum;
                // 들이쉬고(짧게) 내쉰다(길게). 수화기에 입을 바짝 댄 숨이다.
                float breath = Breath(t, 0.7f) + Breath(t, 2.15f) * 0.8f;
                d[i] += air[i] * breath * 0.32f;
            }
            Burst(d, 3.2f, 0.05f, 70f, 0.25f, 332, 400f, 2400f);
            Thump(d, 3.6f, 160f, 40f, 0.45f);
            Burst(d, 3.6f, 0.04f, 80f, 0.5f, 333, 800f, 3000f);
            for (int n = 0; n < 3; n++)
            {
                float start = 4.0f + n;
                for (int i = (int)(start * Rate); i < (int)((start + 0.5f) * Rate) && i < d.Length; i++)
                {
                    float t = T(i);
                    float k = t - start;
                    float edge = Mathf.Clamp01(k / 0.01f) * Mathf.Clamp01((0.5f - k) / 0.01f);
                    d[i] += (Mathf.Sin(2f * Mathf.PI * 480f * t) + Mathf.Sin(2f * Mathf.PI * 620f * t)) * 0.16f * edge;
                }
            }
            return Finish(d, 0.75f);
        }

        // start초에 시작하는 숨 한 번의 세기. 0.5초 들이쉬고 0.15초 멈췄다가 0.8초 내쉰다.
        private static float Breath(float t, float start)
        {
            float k = t - start;
            if (k < 0f || k > 1.45f) return 0f;
            if (k < 0.5f) return Mathf.Sin(Mathf.PI * k / 0.5f) * 0.6f;
            if (k < 0.65f) return 0f;
            return Mathf.Sin(Mathf.PI * (k - 0.65f) / 0.8f);
        }

        #endregion
    }
}
