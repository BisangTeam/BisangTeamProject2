using System.Linq;
using Hyunwoo._Scripts.Gameplay;
using Hyunwoo._Scripts.RenderCore;
using Hyunwoo.Raycasting2D.Scripts;
using Jun.Display;
using Jun.Enemies;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 07(JUN의 Enemy 1)을 플레이어 화면, 심장 소리, 숨은 숨소리, 전등, 왼쪽 화면(CRT)과 잇는다.
    //  · 07은 플레이어 화면에 자기가 보였는지로 눈이 마주쳤는지 잰다 (TemporaryMonsterAI.view).
    //  · MonsterPresence가 07 근처 전등을 흔들고 왼쪽 화면을 지직거리게 한다.
    //  · 심장 박동음(HeartbeatAudio)과 숨어서 참는 숨(PlayerSounds)이 07과의 거리·상태를 본다.
    //  · 07은 JUN이 만든 8방향 그림 그대로 보인다 (예전 입체 몸은 뗀다). 환풍구 속 플레이어를 쫓는 VentStalker도 여기서 붙인다.
    // 씬을 다시 지을 때 소리 설정 뒤에 부른다. 메뉴로 이것만 따로 다시 할 수도 있다 (씬의 다른 것은 건드리지 않는다).
    public static partial class IntroBuilder
    {
        [MenuItem("Tools/Claude Game/07 감각 연결만 다시 (Main)")]
        public static void RewireMonsterSensesMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Debug.Log(RewireMonsterSenses());
        }

        // 에디터를 닫은 채로: Unity -batchmode -executeMethod Hyunwoo.ClaudeGame.EditorTools.IntroBuilder.RewireMonsterSensesBatch
        public static void RewireMonsterSensesBatch() => Debug.Log(RewireMonsterSenses());

        private static string RewireMonsterSenses()
        {
            Report.Clear();
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            WireMonsterSenses(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Report.Insert(0, "07 감각 연결 완료\n");
            return Report.ToString();
        }

        private static void WireMonsterSenses(Scene scene)
        {
            GameObject enemy = Find(scene, "Left/Enemy");
            GameObject player = Find(scene, "Left/Map Player");
            GameObject view = Find(scene, "Left/Raycast Renderer");
            if (enemy == null || player == null) return;
            var monster = enemy.GetComponent<TemporaryMonsterAI>();
            if (monster == null)
            {
                Report.AppendLine("Left/Enemy에 TemporaryMonsterAI가 없다.");
                return;
            }

            if (view != null) S(monster, "view", view.GetComponent<RaycastRenderer2D>());

            // 심장 박동과 사물함이 쓰는 꺼 둔 눈(MonsterChase2D)의 거리를 07 시야에 맞춘다. 프리팹 값이 바뀌어도 따라간다.
            var sensor = enemy.GetComponent<MonsterChase2D>();
            if (sensor != null)
                S(sensor, "sightDistance", new SerializedObject(monster).FindProperty("sightRange").floatValue);

            var presence = Add<MonsterPresence>(enemy);
            LeftViewSignal crt = scene.GetRootGameObjects()
                .SelectMany(g => g.GetComponentsInChildren<LeftViewSignal>(true)).FirstOrDefault();
            S(presence, "signal", crt);
            if (crt == null) Report.AppendLine("LeftViewSignal(왼쪽 화면 CRT)을 못 찾아 화면 지직거림은 빠진다.");

            var breath = player.GetComponent<PlayerSounds>();
            if (breath != null) S(breath, "enemy", monster);

            GameObject director = Find(scene, DirectorName);
            var heart = director != null ? director.GetComponent<HeartbeatAudio>() : null;
            if (heart != null) S(heart, "enemy", monster);

            // JUN의 07 모습(8방향 그림)으로 돌리고, 환풍구 속 플레이어 쫓기를 붙인다 (IntroBuilder.Vents.cs)
            RemoveMonsterModel(enemy);
            CheckJunWiring(scene, enemy, player, monster);
            WireVentStalker(scene);
        }

        // JUN이 정한 연결 (Enemy 1 프리팹을 씬에 놓을 때 채우는 칸):
        //   TemporaryMonsterAI  Player → Map Player, Floor → 바닥 타일맵 Bottom
        //   MonsterCapture      Interactor → Map Player, Hand → Grip, Face → Face, Monitor → CRT Background
        // 비어 있는 칸만 채운다. 이미 누가 넣어 둔 값은 건드리지 않는다.
        private static void CheckJunWiring(Scene scene, GameObject enemy, GameObject player, TemporaryMonsterAI monster)
        {
            var interactor = player.GetComponent<PlayerInteractor>();
            FillIfEmpty(monster, "player", interactor, "TemporaryMonsterAI.Player");
            GameObject bottom = Find(scene, "Left/Raycast Map/Bottom");
            FillIfEmpty(monster, "floor", bottom != null ? bottom.GetComponent<UnityEngine.Tilemaps.Tilemap>() : null, "TemporaryMonsterAI.Floor");

            var capture = enemy.GetComponent<MonsterCapture>();
            if (capture == null)
            {
                Report.AppendLine("07: Left/Enemy에 MonsterCapture가 없다.");
                return;
            }
            Transform[] all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
            TPart Named<TPart>(string name) where TPart : Component =>
                all.Where(t => t.name == name).Select(t => t.GetComponent<TPart>()).FirstOrDefault(x => x != null);
            FillIfEmpty(capture, "interactor", interactor, "MonsterCapture.Interactor");
            FillIfEmpty(capture, "hand", Named<Animator>("Grip"), "MonsterCapture.Hand");
            FillIfEmpty(capture, "face", Named<Animator>("Face"), "MonsterCapture.Face");
            FillIfEmpty(capture, "monitor", Named<UnityEngine.UI.Image>("CRT Background"), "MonsterCapture.Monitor");
            // 이 씬에서 잡히면 짧게 끝난다: 07이 꽥 하고 한 번 지르고, 바로 화면이 지지직거리며 끊긴다 (2026-12-04).
            // 씬에 놓인 07에만 켠다. JUN의 프리팹과 JUN의 씬은 원래 연출 그대로다.
            S(capture, "quickScare", true);
            // 그 비명은 합성음 대신 사용자가 고른 녹음이다 (2026-12-04). 07의 숨소리와 같은 사람(pantoman)이 만든 '덮치는 비명'이라
            // 목소리 결이 07과 맞고, 첫 0.1초 안에 커져서 얼굴이 덮치는 0.24초 안에 다 들린다. 남은 꼬리는 지지직 소리 밑으로 잦아든다.
            // 원본(.mp3)이 작게 들려서 +6 dB 키우고 봉우리만 둥글게 누른 사본(-loud.wav)을 쓴다 (2026-12-04, 원본은 다시 만들 때 쓰려고 남겨 둔다).
            // 비어 있을 때만 넣는다: Inspector에서 다른 소리로 바꿨으면 그대로 둔다.
            FillIfEmpty(capture, "shriekSound", AssetDatabase.LoadAssetAtPath<AudioClip>(CaptureShriekClip), "MonsterCapture.Shriek Sound");
        }

        private const string CaptureShriekClip = "Assets/Hyunwoo/ClaudeGame/Sounds/괴물/pantoman-monster-jump-scare-487829-loud.wav";

        private static void FillIfEmpty(Object target, string field, Object value, string label)
        {
            var so = new SerializedObject(target);
            SerializedProperty property = so.FindProperty(field);
            if (property == null || property.objectReferenceValue != null) return;
            if (value == null)
            {
                Report.AppendLine($"07: {label} 칸이 비었는데 넣을 것을 못 찾았다.");
                return;
            }
            property.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
            Report.AppendLine($"07: 비어 있던 {label}에 {value.name}을(를) 넣었다.");
        }
    }
}
