using System.Collections.Generic;
using System.IO;
using System.Linq;
using Hyunwoo.BloodPack;
using UnityEditor;
using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 팀이 디스코드 #사운드 포럼에 모은 소리를 씬에 연결한다.
    // 파일은 Sounds/<포럼 글 제목>/ 아래에 받아 두었고, 파일 이름 일부로 찾아 SoundBank 칸에 넣는다.
    public static partial class Claude2Builder
    {
        private const string SoundFolder = "Assets/Hyunwoo/ClaudeGame/Sounds";
        private const string SoundBankPath = SoundFolder + "/ClaudeSoundBank.asset";

        // SoundBank 칸 이름 → 파일 이름에 들어 있는 글자
        private static readonly (string field, string file)[] SoundFiles =
        {
            ("walk", "walking-sound-effect"),
            ("run", "person-running-loop"),
            ("outOfBreath", "out-of-breath-male"),
            ("breathingFast", "breathing-fast"),
            ("wallHit", "wall-hit"),
            ("heartbeat", "heartbeat-single"),
            ("tinnitus", "tinnitus"),
            ("paper", "maimai-paper"),
            ("doorOpen", "door-opening-454242"),
            ("slidingDoor", "sliding-door-opening-and-closing"),
            ("metalClangs", "three-low-metal-clangs"),
            ("pickup", "key-get"),
            ("click", "mouse-click"),
            ("lightSwitch", "light-switch-turn-on"),
            ("machine", "machine-working-sound"),
            ("ambience", "dungeon-air"),
            ("powerBuzz", "power-buzz"),
            ("airVent", "air-vent"),
            ("waterDrip", "water-dripping"),
            ("underwater", "underwater"),
            ("monsterBreath", "demon-breathing"),
            ("monsterSteps", "foot-steps-14426"),
            ("monsterGrowl", "dragon-studio-monster-growl"),
            ("monsterSpotted", "freesound_community-monster-growl"),
            ("monsterAppear", "monster-appearing"),
            ("monsterRoar", "deep-sea-monster-roar"),
            ("chase", "creepy-horror-background"),
            ("bloodWarning", "horror-warning"),
            ("missionComplete", "completed-notify"),
            ("mapUnfold", "unfold-a-map"),
            ("vesselOn", "appliance-button-12"),
            ("vesselOff", "appliance-button-1-"),
            ("gulp", "gulping"),
        };

        // 길게 반복만 하는 소리는 잘라 쓰지 않으니 메모리에 압축한 채로 둔다.
        private static readonly string[] StreamedSounds = { "ambience", "chase", "underwater", "airVent", "outOfBreath" };

        private static SoundBank SoundBankAsset()
        {
            var bank = AssetDatabase.LoadAssetAtPath<SoundBank>(SoundBankPath);
            if (bank == null)
            {
                bank = ScriptableObject.CreateInstance<SoundBank>();
                AssetDatabase.CreateAsset(bank, SoundBankPath);
            }

            string[] paths = AssetDatabase.FindAssets("t:AudioClip", new[] { SoundFolder })
                .Select(AssetDatabase.GUIDToAssetPath).ToArray();
            var so = new SerializedObject(bank);
            foreach ((string field, string file) in SoundFiles)
            {
                string path = paths.FirstOrDefault(p => Path.GetFileName(p).Contains(file));
                if (path == null)
                {
                    Report.AppendLine($"소리 없음: {field} ({file})");
                    continue;
                }
                so.FindProperty(field).objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                SetImport(path, StreamedSounds.Contains(field));
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(bank);
            AssetDatabase.SaveAssets();
            return bank;
        }

        private static void SetImport(string path, bool compressed)
        {
            if (AssetImporter.GetAtPath(path) is not AudioImporter importer) return;
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            // 잘라 쓰는 소리는 Decompress On Load여야 GetData로 읽을 수 있다.
            AudioClipLoadType load = compressed ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            if (settings.loadType == load && importer.loadInBackground == false) return;
            settings.loadType = load;
            importer.defaultSampleSettings = settings;
            importer.loadInBackground = false;
            importer.SaveAndReimport();
        }

        private static void SetupSound(Ctx2 c)
        {
            SoundBank bank = SoundBankAsset();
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
