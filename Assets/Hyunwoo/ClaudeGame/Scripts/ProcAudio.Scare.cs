using System;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 07에게 잡히는 순간과 07이 뛰어올 때의 합성음.
    //  · CaptureShriek: 얼굴이 덮칠 때 지르는 짧고 큰 비명 ("꽥"). 앞 0.3초에 몰아 두어 바로 끊겨도 다 들린다.
    //  · TvStatic: 비명이 끊기자마자 화면이 지지직거릴 때 나는 전기 잡음 ("지지지지직"). 잘게 끊기다가 끝에서 한 번 길게 찢어진다.
    //  · MonsterRun: 쫓아 뛰어올 때 바닥을 찍는 한 발. 묵직한 쿵, 맨발이 철썩 붙는 소리, 발톱 긁힘.
    public static partial class ProcAudio
    {
        public static AudioClip CaptureShriek => Get("CaptureShriek", MakeShriek);
        public static AudioClip TvStatic => Get("TvStatic", MakeTvStatic);
        public static AudioClip MonsterRun => Get("MonsterRun", MakeMonsterRun);

        private static float[] MakeShriek()
        {
            float[] d = Buffer(0.5f);
            var random = new System.Random(901);
            // '애'에 가까운 목소리 울림 자리 (Hz, 폭, 세기). 입을 찢어지게 벌린 비명이다.
            float[] formant = { 760f, 1750f, 2650f, 3600f };
            float[] width = { 140f, 200f, 260f, 420f };
            float[] strength = { 1f, 0.9f, 0.6f, 0.32f };
            float phase = 0f, low = 0f, jitter = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = T(i);
                // 확 치솟았다가 끝으로 갈수록 갈라지며 내려간다.
                float pitch = t < 0.035f
                    ? Mathf.Lerp(620f, 960f, t / 0.035f)
                    : Mathf.Lerp(960f, 600f, Mathf.Clamp01((t - 0.035f) / 0.42f));
                jitter = jitter * 0.994f + (float)(random.NextDouble() - 0.5) * 0.022f;
                float f = pitch * (1f + jitter + 0.04f * Mathf.Sin(2f * Mathf.PI * 37f * t));
                phase += f / Rate;
                low += f * 0.5f / Rate;

                float voice = 0f;
                int harmonics = Mathf.Min(14, (int)(10000f / f));
                for (int h = 1; h <= harmonics; h++)
                {
                    float hf = f * h, shape = 0.07f;
                    for (int k = 0; k < formant.Length; k++)
                    {
                        float x = (hf - formant[k]) / width[k];
                        shape += strength[k] * Mathf.Exp(-0.5f * x * x);
                    }
                    voice += Mathf.Sin(2f * Mathf.PI * phase * h) * shape / Mathf.Sqrt(h);
                }
                // 목이 긁히는 거친 울림: 반 옥타브 아래 톱니를 71Hz로 떨게 한다.
                float rasp = Saw(low) * 0.4f * (0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * 71f * t));
                float env = Mathf.Min(1f, t / 0.005f) * (t > 0.28f ? Mathf.Exp(-(t - 0.28f) * 13f) : 1f);
                d[i] = (voice + rasp) * env;
            }
            // 'ㄲ': 맨 앞의 짧고 날카로운 바람
            Burst(d, 0f, 0.035f, 110f, 2.4f, 902, 1800f, 7200f);
            for (int i = 0; i < d.Length; i++) d[i] = (float)Math.Tanh(d[i] * 1.7f);
            // 바로 앞으로 덮쳐 오는 둔탁한 충격
            Thump(d, 0f, 56f, 9f, 0.85f);
            float[] hiss = BandNoise(d.Length, 903, 2500f, 9000f);
            for (int i = 0; i < d.Length; i++) d[i] += hiss[i] * 0.2f * Mathf.Exp(-T(i) * 5f);
            Reverb(d, 0.16f, 0.42f);
            return Finish(d, 1f);
        }

        private static float[] MakeTvStatic()
        {
            float[] d = Buffer(1.6f);
            float[] hiss = BandNoise(d.Length, 911, 700f, 7600f);
            float[] grit = BandNoise(d.Length, 912, 2600f, 9800f);
            var random = new System.Random(913);

            // 잘게 끊기는 세기: 30~90ms 조각마다 세기가 다르고 가끔 아주 짧게 죽는다. 마지막 0.45초는 끊김 없이 크게 ("직").
            var gate = new float[d.Length];
            for (int at = 0; at < d.Length;)
            {
                bool tail = T(at) > 1.1f;
                int length = (int)((tail ? 0.6f : 0.03f + (float)random.NextDouble() * 0.06f) * Rate);
                float level = tail ? 1f : random.NextDouble() < 0.22 ? 0.1f : 0.55f + (float)random.NextDouble() * 0.45f;
                for (int i = at; i < at + length && i < d.Length; i++) gate[i] = level;
                at += Mathf.Max(1, length);
            }

            float g = 0f, smooth = Coef(450f), phase = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                g += smooth * (gate[i] - g);
                phase += 117f / Rate;
                // 전기 웅웅거림이 잡음을 조였다 풀어 '지' 하는 결을 낸다.
                float saw = Saw(phase);
                float buzz = 0.5f + 0.5f * saw;
                float hum = saw * 0.22f + Saw(phase * 2f) * 0.1f;
                d[i] = (hiss[i] * (0.4f + 0.8f * buzz) + grit[i] * 0.35f + hum) * g;
            }
            // 탁탁 튀는 잡음
            for (int k = 0; k < 80; k++)
            {
                int s = random.Next(d.Length);
                float amp = (0.5f + (float)random.NextDouble() * 0.9f) * (gate[s] > 0.2f ? 1f : 0.3f);
                for (int i = 0; i < 60 && s + i < d.Length; i++) d[s + i] += amp * Mathf.Exp(-i / 8f) * ((i & 1) == 0 ? 1f : -1f);
            }
            for (int i = 0; i < d.Length; i++) d[i] = (float)Math.Tanh(d[i] * 1.3f);
            return Finish(d, 0.95f);
        }

        private static float[] MakeMonsterRun()
        {
            float[] d = Buffer(0.38f);
            Thump(d, 0f, 46f, 15f, 1.2f);
            Thump(d, 0.004f, 94f, 30f, 0.5f);
            Burst(d, 0f, 0.09f, 52f, 0.9f, 921, 240f, 2600f);
            Burst(d, 0.02f, 0.16f, 22f, 0.22f, 922, 2400f, 6000f);
            LowPass(d, 4200f);
            return Finish(d, 0.95f);
        }
    }
}
