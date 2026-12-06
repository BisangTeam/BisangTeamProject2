using System.Collections.Generic;
using System.Linq;
using Hyunwoo.BloodPack;
using UnityEditor;
using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 구 씬을 다시 지을 때도 병원과 같은 효과음 모음을 연결한다.
    public static partial class Claude2Builder
    {
        private const string SoundBankPath = "Assets/Hyunwoo/ClaudeGame/Sounds/ClaudeSoundBank.asset";

        private static void SetupSound(Ctx2 c)
        {
            SoundBank bank = AssetDatabase.LoadAssetAtPath<SoundBank>(SoundBankPath);
            GameObject directorGo = c.Director.gameObject;
            S(directorGo.GetComponent<AudioHub>(), "bank", bank);

            var player = Add<PlayerSounds>(c.Player);
            S(player, "stalker", c.Stalker);

            var body = Add<BodySounds>(directorGo);
            var director = new SerializedObject(c.Director);
            SerializedProperty sockets = director.FindProperty("sockets");
            var list = new List<Object>();
            for (int i = 0; i < sockets.arraySize; i++) list.Add(sockets.GetArrayElementAtIndex(i).objectReferenceValue);
            SArray(body, "sockets", list);
            BloodSyringe syringe = c.Scene.GetRootGameObjects()
                .SelectMany(g => g.GetComponentsInChildren<BloodSyringe>(true)).FirstOrDefault();
            S(body, "syringe", syringe);

            // 방마다 깔리는 물소리와 환기구 소리
            Transform root = Go("Ambient Sounds", c.Points, Vector2.zero).transform;
            Ambient(root, "Drip (샤워실)", 15.5f, 29.5f, ProcLoopClip.WaterDrip, 0.55f, 7f);
            Ambient(root, "Drip (배관실)", 69.5f, 2.5f, ProcLoopClip.WaterDrip, 0.6f, 8f);
            Ambient(root, "Drip (보일러실)", 57.5f, 16.5f, ProcLoopClip.WaterDrip, 0.4f, 6f);
            Ambient(root, "Vent (지하 복도)", 72.5f, 11.5f, ProcLoopClip.AirVent, 0.5f, 9f);
            Ambient(root, "Vent (세탁실)", 68.5f, 15.5f, ProcLoopClip.AirVent, 0.45f, 7f);
            Ambient(root, "Vent (서버실)", 19.5f, 41.5f, ProcLoopClip.AirVent, 0.4f, 7f);
        }

        private static void Ambient(Transform root, string name, float x, float y, ProcLoopClip clip, float volume, float range)
        {
            GameObject go = Go(name, root, new Vector2(x, y));
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 1f;
            source.maxDistance = range;
            source.dopplerLevel = 0f;
            source.volume = volume;
            S(go.AddComponent<ProcLoop>(), "clip", (int)clip);
        }
    }
}
