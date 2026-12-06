using System.Collections.Generic;
using System.Text;
using Hyunwoo._Scripts.RenderObjects;
using Hyunwoo.Raycasting2D.Scripts;

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 그림 방침: 실사 로우폴리 (저장소 맨 위 AGENTS.md, 예외 없음).
    // 여러 씬이 같이 쓰는 저폴리 입체 소품과, 옛 씬에 남은 빌보드를 입체로 바꾸는 도구.
    //
    // 병원 맵(IntroBuilder), RealHyunzun_Claude(ClaudeGameBuilder), RealHyunzun_Claude 2(Claude2Builder)가 모두 여기를 부른다.
    // 새 빌더나 새 씬에서 천장등·무영등·카트 같은 것을 세울 때도 여기 것을 쓴다. 빌보드(RaycastSprite2D) 한 장으로 세우지 않는다.
    // 그림(메시 아틀라스)은 병원 맵 빌더가 Intro/Textures에 만든다 (IntroBuilder.MeshProps.cs).
    internal static class LowPolyFixtures
    {
        internal const string MeshTex = "Assets/Hyunwoo/ClaudeGame/Intro/Textures/";
        private const string OldLamp = "Assets/Hyunwoo/Raycasting2D/Textures/CeilingLamp.png";
        private const float Mpu = 2.1f; // 맵 한 칸 = 2.1 m, 벽 높이도 1칸
        private const float CeilingM = 2.1f;
        private const float LightThick = 0.07f;

        private static readonly Color32 SteelC = new(150, 154, 152, 255);
        private static readonly Color32 DarkC = new(52, 58, 60, 255);

        internal static Texture2D Tex(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>(MeshTex + name + ".png");

        #region 소품

        // go에 저폴리 메시 소품을 붙인다. 크기·높이는 m.
        internal static LowPolyProp Mesh(GameObject go, string texture, LowPolyProp.Kind kind, Vector3 sizeM, float elevationM,
            float glow = 1f, int sides = 8, Vector2? shoulder = null, float tilt = 0f)
        {
            var mesh = go.AddComponent<RaycastMesh2D>();
            S(mesh, "texture", Tex(texture));
            var prop = go.AddComponent<LowPolyProp>();
            S(prop, "kind", (int)kind);
            S(prop, "size", sizeM);
            S(prop, "elevation", elevationM);
            S(prop, "sides", sides);
            if (shoulder != null) S(prop, "shoulder", shoulder.Value);
            S(prop, "glow", glow);
            S(prop, "tilt", tilt);
            return prop;
        }

        // 천장에 붙인 형광등 상자 (1.2 m × 0.3 m, 두께 7 cm). broken이면 한쪽이 떨어져 비스듬히 매달리고 덮개가 깨져 있다.
        internal static LowPolyProp CeilingLight(GameObject go, bool broken, float ceilingM = CeilingM)
        {
            if (broken)
                return Mesh(go, "mesh_ceiling_light_broken", LowPolyProp.Kind.CeilingLight, new Vector3(1.2f, 0.3f, LightThick),
                    ceilingM - LightThick - 0.04f, 1.25f, tilt: 34f);
            return Mesh(go, "mesh_ceiling_light", LowPolyProp.Kind.CeilingLight, new Vector3(1.2f, 0.3f, LightThick), ceilingM - LightThick, 1.9f);
        }

        // 단위 m. 부모 기준 위치, 앞 = +up
        internal static RaycastBox2D Box(Transform parent, string name, float cx, float cy, float w, float l, float bottom, float h,
            Color32 color, Texture2D front, Texture2D back = null, Texture2D side = null, Texture2D top = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(cx / Mpu, cy / Mpu, 0f);
            var box = go.AddComponent<RaycastBox2D>();
            box.Configure(new Vector2(w, l) / Mpu, bottom / Mpu, h / Mpu, color, front, back, side, top, top != null);
            return box;
        }

        internal static GameObject Child(Transform parent, string name, float lx, float ly)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(lx / Mpu, ly / Mpu, 0f);
            return go;
        }

        // 무영등: 천장에서 내려온 기둥과 팔, 넓은 갓. lit이면 렌즈가 빛난다.
        internal static void SurgicalLamp(Transform g, bool lit, float tilt = 0f)
        {
            Texture2D metal = Tex("steel_brushed");
            Box(g, "Box_Column", 0f, 0f, 0.08f, 0.08f, 1.82f, CeilingM - 1.82f, SteelC, metal, metal, metal, metal);
            Box(g, "Box_Arm", 0.18f, 0f, 0.42f, 0.06f, 1.78f, 0.06f, SteelC, metal, metal, metal, metal);
            Mesh(Child(g, "Lamp Head", 0.38f, 0f), lit ? "mesh_or_lamp" : "mesh_or_lamp_off", LowPolyProp.Kind.Shade,
                new Vector3(0.68f, 0.3f, 0.16f), 1.6f, lit ? 1.8f : 1f, 10, tilt: tilt);
        }

        // 스테인리스 드레싱 카트 (0.6 × 0.42 m, 높이 0.9 m): 바퀴, 다리 넷, 선반 둘, 손잡이, 위 선반에 곡반과 병 둘.
        // 앞(+up)이 긴 면이다. 선반 윗면은 드레싱 카트 사진(HospitalFurniture/DressingTrolley.png)에서 떼어 온 그림이다.
        internal static void DressingTrolley(Transform g)
        {
            Texture2D steel = Tex("steel_brushed"), shelf = Tex("trolley_shelf"), lip = Tex("trolley_lip"), dark = Tex("rubber_dark");
            const float w = 0.6f, l = 0.42f, legH = 0.84f;
            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2 == 0 ? -1f : 1f) * (w * 0.5f - 0.02f), y = (i < 2 ? -1f : 1f) * (l * 0.5f - 0.02f);
                Box(g, "Box_Caster" + i, x, y, 0.035f, 0.07f, 0f, 0.075f, DarkC, dark, dark, dark, dark);
                Box(g, "Box_Leg" + i, x, y, 0.024f, 0.024f, 0.075f, legH, SteelC, steel, steel, steel, steel);
            }
            foreach (float h in new[] { 0.28f, 0.8f })
            {
                Box(g, h < 0.5f ? "Box_ShelfLow" : "Box_ShelfTop", 0f, 0f, w - 0.03f, l - 0.03f, h, 0.025f, SteelC, lip, lip, lip, shelf);
            }
            Box(g, "Box_Handle", -w * 0.5f - 0.03f, 0f, 0.022f, l - 0.06f, 0.92f, 0.022f, SteelC, steel, steel, steel, steel);
            Box(g, "Box_Dish", 0.08f, 0.02f, 0.22f, 0.12f, 0.825f, 0.035f, SteelC, steel, steel, steel, Tex("dish_top"));
            Mesh(Child(g, "Bottle", -0.17f, 0.08f), "mesh_bottle_clear", LowPolyProp.Kind.Cylinder, new Vector3(0.07f, 0f, 0.15f), 0.825f, 1f, 7,
                new Vector2(0.68f, 0.45f));
            Mesh(Child(g, "Bottle 2", -0.08f, 0.12f), "mesh_bottle_brown", LowPolyProp.Kind.Cylinder, new Vector3(0.06f, 0f, 0.12f), 0.825f, 1f, 7,
                new Vector2(0.7f, 0.42f));
        }

        #endregion

        #region 옛 빌보드 바꾸기

        // 옛 빌보드 그림 이름 → 바꿀 입체. 사진·기록물·바닥 자국·캐릭터 그림은 그대로 둔다.
        private enum Swap
        {
            None,
            CeilingLight,
            BrokenLight,
            SurgicalLamp,
            Trolley,
            Plant
        }

        private static Swap SwapFor(RaycastSprite2D sprite)
        {
            if (sprite == null || sprite.Image == null || sprite.Document != null) return Swap.None;
            string path = AssetDatabase.GetAssetPath(sprite.Image).Replace('\\', '/');
            string name = sprite.Image.name.ToLowerInvariant();
            if (path == OldLamp) return Swap.CeilingLight;
            if (name == "lamp_broken") return Swap.BrokenLight;
            if (name == "surgical_lamp") return Swap.SurgicalLamp;
            if (name == "dressingtrolley") return Swap.Trolley;
            if (name == "plant") return Swap.Plant;
            return Swap.None;
        }

        // 씬 안의 옛 빌보드(천장등, 깨진 등, 무영등, 드레싱 카트, 화분 잎)를 저폴리 입체로 바꾼다.
        // 빛(RaycastLight2D)과 오브젝트 이름·위치는 그대로 두고, 그림 컴포넌트만 바꾼다. 바꾼 개수를 돌려준다.
        internal static int ReplaceBillboards(Scene scene, StringBuilder log)
        {
            int count = 0;
            var sprites = new List<RaycastSprite2D>();
            foreach (GameObject root in scene.GetRootGameObjects())
                sprites.AddRange(root.GetComponentsInChildren<RaycastSprite2D>(true));
            foreach (RaycastSprite2D sprite in sprites)
            {
                Swap swap = SwapFor(sprite);
                if (swap == Swap.None) continue;
                GameObject go = sprite.gameObject;
                // 높이는 유니티 단위. 벽 높이 = 1칸 = 2.1 m
                float topM = (sprite.Elevation + sprite.Height) * Mpu, baseM = sprite.Elevation * Mpu, heightM = sprite.Height * Mpu;
                float ceilingM = topM > CeilingM * 0.85f ? CeilingM : topM + 0.02f;
                Undo.DestroyObjectImmediate(sprite);
                // 같은 오브젝트에 메시가 이미 있으면 자식에 붙인다
                GameObject host = go.GetComponent<RaycastMesh2D>() == null ? go : Child(go.transform, "Low Poly", 0f, 0f);
                switch (swap)
                {
                    case Swap.CeilingLight:
                        CeilingLight(host, false, ceilingM);
                        break;
                    case Swap.BrokenLight:
                        CeilingLight(host, true, ceilingM);
                        break;
                    case Swap.SurgicalLamp:
                        SurgicalLamp(go.transform, true); // 옛 씬의 무영등 자리에는 늘 빛이 따로 있다
                        break;
                    case Swap.Trolley:
                        DressingTrolley(go.transform);
                        break;
                    case Swap.Plant:
                        var mesh = host.AddComponent<RaycastMesh2D>();
                        S(mesh, "texture", Tex("plant_atlas_green"));
                        var plant = host.AddComponent<LowPolyPlant>();
                        S(plant, "kind", (int)LowPolyPlant.Kind.Bush);
                        float radius = Mathf.Clamp(heightM * 0.42f, 0.12f, 0.6f);
                        S(plant, "radius", new Vector2(radius, radius) / Mpu);
                        S(plant, "height", heightM / Mpu);
                        S(plant, "elevation", baseM / Mpu);
                        S(plant, "seed", 4800 + Mathf.RoundToInt(go.transform.position.x * 7f + go.transform.position.y * 13f));
                        S(plant, "tile", Mathf.Clamp(radius / Mpu, 0.08f, 0.4f));
                        break;
                }
                EditorUtility.SetDirty(go);
                count++;
            }
            if (count > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                log?.AppendLine($"{scene.path}: 빌보드 {count}개를 저폴리 입체로 바꿈");
            }
            return count;
        }

        [MenuItem("Tools/Claude Game/그림 방침/열린 씬의 옛 빌보드를 입체로")]
        private static void ReplaceInOpenScenes()
        {
            var log = new StringBuilder();
            for (int i = 0; i < SceneManager.sceneCount; i++) ReplaceBillboards(SceneManager.GetSceneAt(i), log);
            Debug.Log(log.Length > 0 ? log.ToString() : "바꿀 옛 빌보드가 없습니다.");
        }

        // 자기 폴더(Assets/Hyunwoo)의 씬만 바꾼다. 팀원 폴더(JUN, Seonho, Seokmin, PSW)의 씬은 담당자 허락 없이 고치지 않는다.
        [MenuItem("Tools/Claude Game/그림 방침/Hyunwoo 폴더 씬 전부: 옛 빌보드를 입체로")]
        internal static void ReplaceInHyunwooScenes()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Debug.Log(ReplaceInScenes("Assets/Hyunwoo"));
        }

        // 씬을 하나씩 따로(Single) 연다. 다른 씬 위에 겹쳐(Additive) 열면, 같은 NavMesh 에셋을 쓰는 NavMeshSurface가
        // "Duplicating NavMeshSurface..." 경고와 함께 참조를 비우고, 그대로 저장하면 그 씬의 NavMesh가 끊긴다.
        internal static string ReplaceInScenes(string folder)
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    return "저장하지 않은 씬이 열려 있어 멈췄습니다. 먼저 저장하세요.";
            var log = new StringBuilder();
            string active = SceneManager.GetActiveScene().path;
            foreach (string guid in AssetDatabase.FindAssets("t:Scene", new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                if (ReplaceBillboards(scene, log) > 0) EditorSceneManager.SaveScene(scene);
            }
            if (!string.IsNullOrEmpty(active)) EditorSceneManager.OpenScene(active, OpenSceneMode.Single);
            return log.Length > 0 ? log.ToString() : "바꿀 옛 빌보드가 없습니다.";
        }

        #endregion
    }
}
