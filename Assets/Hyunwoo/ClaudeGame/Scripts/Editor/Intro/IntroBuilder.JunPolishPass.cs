using System.Collections.Generic;
using System.Linq;
using Hyunwoo._Scripts.Gameplay;
using Hyunwoo._Scripts.Lighting;
using Hyunwoo._Scripts.RenderCore;
using Hyunwoo._Scripts.RenderObjects;
using Hyunwoo._Scripts.Surfaces;
using Hyunwoo._Scripts.Write;
using Hyunwoo._Scripts.Save;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // JUN 씬(Assets/JUN/Scene/RealHyunzun_Main.unity)을 2026-12-07 사용자 요청대로 다듬는다 (인수인계 Docs/Handoff/2026-12-07_polish-pass.md).
    // 메뉴: Tools/Claude Game/12-07 다듬기 (JUN Main). 여러 번 눌러도 결과가 같다.
    // 새로 놓는 것은 모두 'Intro Level/Polish Pass (2026-12-07)' 아래에 둔다. 씬에 원래 있던 것을 바꿔야 할 때는
    //  - 지우지 않고 끄고 이름 뒤에 [12-07]을 붙인다 (다시 돌릴 때 그것을 보고 같은 것을 새로 짓는다),
    //  - 값만 바꾸는 것(조명 밝기, 문 미는 쪽, 장식 자리 따위)은 이미 바뀌어 있으면 그대로 둔다.
    public static partial class IntroBuilder
    {
        private const string PolishRootName = "Polish Pass (2026-12-07)";
        private const string PolishMark = " [12-07]";

        [MenuItem("Tools/Claude Game/12-07 다듬기 (JUN Main)")]
        public static void JunPolishPassFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Debug.Log(JunPolishPass());
        }

        public static void JunPolishPassBatch() => Debug.Log(JunPolishPass());

        public static string JunPolishPass()
        {
            Report.Clear();
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != Z2ScenePath) scene = EditorSceneManager.OpenScene(Z2ScenePath, OpenSceneMode.Single);

            var c = new Ctx { Scene = scene };
            PolishContext(c);

            PendingTextures.Clear();
            PolishArt();
            ImportPending();
            PolishRecords records = PolishWriteRecords();

            PolishGameplay(c);
            PolishItems(c);
            PolishRecordsPlace(c, records);
            PolishWallBoxes(c);
            PolishBins(c);
            PolishCleaningRoom(c);
            PolishStaffDressing(c);
            PolishTransferWaiting(c);
            PolishPhysio(c);
            PolishStalls(c);
            PolishOfficeMap(c);
            PolishLinenCart(c);
            PolishDecorOverlaps(c);
            PolishDoors(c);
            UnifyWallSkins(c, c.Level); // 12-07 플레이 피드백: 바닥 구역에 맞춰 면을 모두 맞춘다 (예전 PolishWallSkins 대신)
            PolishLights(c);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Report.AppendLine(ArtPolicyCheck.Report(scene));
            Report.Insert(0, "JUN RealHyunzun_Main 12-07 다듬기 완료\n");
            return Report.ToString();
        }

        private static void PolishContext(Ctx c)
        {
            c.Player = Find(c.Scene, "Left/Map Player");
            c.PlayerBody = c.Player.GetComponent<Rigidbody2D>();
            c.Inventory = c.Player.GetComponent<PlayerInventory>();
            c.Reader = Find(c.Scene, "Left/MapCanvas/Map Panel/Map View").GetComponent<RaycastDocumentReader>();
            c.View = Find(c.Scene, "Left/Raycast Renderer").GetComponent<RaycastRenderer2D>();

            Transform level = Find(c.Scene, "Left/" + LevelName).transform;
            Transform old = level.Find(PolishRootName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            Transform root = Go(PolishRootName, level, Vector2.zero).transform;
            c.Level = root;
            c.Props = Go("Props", root, Vector2.zero).transform;
            c.Decor = Go("Wall Decor", root, Vector2.zero).transform;
            c.Lights = Go("Lights", root, Vector2.zero).transform;
            c.HallLights = c.Lights;
            c.Paper = Go("Records", root, Vector2.zero).transform;
            c.Items = Go("Items", root, Vector2.zero).transform;
            c.Points = Go("Points", root, Vector2.zero).transform;
            c.Temp = c.Props;
        }

        #region 공통

        // 유니티 좌표 → 설계 좌표 (y 아래쪽)
        private static Vector2 PD(Vector3 p) => new(p.x, Top + 1 - p.y);

        private static IEnumerable<T> All<T>(Ctx c) where T : Component =>
            c.Scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<T>(true));

        private static bool Ours(Ctx c, Component t) => t.transform.IsChildOf(c.Level);

        // 원래 있던 것을 끄고 표시를 단다
        private static void Retire(GameObject go)
        {
            if (!go.name.EndsWith(PolishMark)) go.name += PolishMark;
            go.SetActive(false);
        }

        private static bool Retired(GameObject go) => go.name.EndsWith(PolishMark);

        private static Texture2D JunTex(string path) => AssetDatabase.LoadAssetAtPath<Texture2D>(path);

        private static (Tilemap wall, Tilemap floor) PolishTilemaps(Ctx c)
        {
            var so = new SerializedObject(c.View);
            return (so.FindProperty("wallTilemap").objectReferenceValue as Tilemap, so.FindProperty("floorTilemap").objectReferenceValue as Tilemap);
        }

        #endregion

        #region 게임 값 (환풍구 빠르기, 빗장, 액자)

        private static void PolishGameplay(Ctx c)
        {
            int vents = 0;
            foreach (VentCrawler v in All<VentCrawler>(c))
            {
                S(v, "emptySpeed", 0.12f);
                vents++;
            }
            Report.AppendLine($"환풍구: 손에 피가 없을 때 빠르기를 0.12로 낮췄다 ({vents}곳).");

            var latches = new List<string>();
            foreach (UseSpot u in All<UseSpot>(c))
            {
                var so = new SerializedObject(u);
                if (so.FindProperty("hand").objectReferenceValue == null) continue;
                string prompt = so.FindProperty("prompt").stringValue;
                so.FindProperty("holdSeconds").floatValue = 2.5f;
                so.FindProperty("handBloodCost").floatValue = 30f;
                so.FindProperty("needHandBlood").floatValue = 8f;
                so.FindProperty("holdPrompt").stringValue = prompt.Contains("빗장") ? "F를 길게 눌러 빗장 풀기" : "F를 길게 눌러 " + prompt;
                so.ApplyModifiedPropertiesWithoutUndo();
                latches.Add($"{u.name} ({prompt})");
            }
            Report.AppendLine($"손으로 푸는 장치 {latches.Count}곳: F를 2.5초 꾹 눌러야 풀리고, 누르는 동안 손의 피가 30 빠진다 — " + string.Join(", ", latches));

            int frames = 0;
            foreach (PictureFrame f in All<PictureFrame>(c))
            {
                var so = new SerializedObject(f);
                if (!so.FindProperty("dropOnApproach").boolValue) continue;
                so.FindProperty("seenDistance").floatValue = 4.5f;
                so.FindProperty("shakeSeconds").floatValue = 0.35f;
                so.ApplyModifiedPropertiesWithoutUndo();
                frames++;
            }
            Report.AppendLine($"떨어지는 액자 {frames}개: 4.5칸 앞에서 바라보면 떨어진다 (흔들림 0.35초).");
        }

        #endregion

        #region 혈액팩·주사기 (7:3으로 번갈아)

        // 진행 순서(1구역 → 2구역 → B2)대로 늘어놓은 자리. old = 씬에 원래 있던 자리 (설계 좌표).
        private static readonly (float x, float y, float elevM, float angle, bool old, string where)[] PolishItemSpots =
        {
            (17.16f, -2.15f, 0.91f, -15f, true, "1구역 간호사실"),
            (22.86f, -1.30f, 0.99f, 35f, true, "1구역 준비실"),
            (22.86f, 2.00f, 0.99f, 20f, true, "1구역 처치실"),
            (13.87f, -7.28f, 0.725f, 60f, false, "106호 침대 옆 탁자"),
            (5.87f, -7.28f, 0.725f, 25f, false, "104호 침대 옆 탁자"),
            (9.62f, -12.62f, 0f, 20f, true, "102호 앞 들것 옆 바닥"),
            (8.13f, -15.78f, 0.725f, 80f, false, "102호 침대 옆 탁자"),
            (6.87f, -14.56f, 0.725f, 10f, false, "101호 침대 옆 탁자"),
            (32.45f, -2.30f, DeskTop, 70f, true, "2구역 접수대"),
            (37.62f, 2.45f, 0.475f, 15f, false, "2구역 의료진 탈의실 의자"),
            (39.75f, -12.10f, 0.90f, 30f, true, "2구역 약품 준비대"),
            (109.95f, -45.30f, 0f, 40f, true, "B2 실험실 바닥"),
            (118.40f, -45.70f, 0f, 110f, true, "B2 관찰실 바닥")
        };

        // i번째 자리가 주사기인가: 열에 셋이 되도록 고르게 섞는다 (1, 4, 8, 11번째 ...).
        private static bool SyringeAt(int i) => Mathf.FloorToInt((i + 1) * 0.3f + 0.5f) - Mathf.FloorToInt(i * 0.3f + 0.5f) == 1;

        private static void PolishItems(Ctx c)
        {
            // 원래 자리의 것은 끄고 새로 놓는다 (주사기·혈액팩을 바꿔야 하는 자리가 있어서).
            int retired = 0;
            foreach (SupplyPickup s in All<SupplyPickup>(c).ToList())
            {
                if (Ours(c, s)) continue;
                Vector2 d = PD(s.transform.position);
                if (!PolishItemSpots.Any(p => p.old && (new Vector2(p.x, p.y) - d).sqrMagnitude < 0.09f)) continue;
                if (s.gameObject.activeSelf) retired++;
                Retire(s.gameObject);
            }
            int syringes = 0;
            var lines = new List<string>();
            for (int i = 0; i < PolishItemSpots.Length; i++)
            {
                var p = PolishItemSpots[i];
                bool syringe = SyringeAt(i);
                if (syringe) syringes++;
                PolishItem(c, syringe, p.x, p.y, p.elevM, p.angle);
                lines.Add((syringe ? "주사기 " : "혈액팩 ") + p.where);
            }
            Report.AppendLine($"아이템: 원래 것 {retired}개를 끄고 {PolishItemSpots.Length}곳에 다시 놓았다 (주사기 {syringes}, 혈액팩 {PolishItemSpots.Length - syringes}) — " +
                              string.Join(", ", lines));
        }

        private static void PolishItem(Ctx c, bool syringe, float x, float y, float elevM, float angle)
        {
            Texture2D tex = syringe ? JunTex("Assets/JUN/Map/Textures/jun_item_syringe.png") : T("item_bloodpack");
            if (tex == null) Report.AppendLine("아이템 그림 없음: " + (syringe ? "jun_item_syringe" : "item_bloodpack"));
            GameObject look = Prop(c, RaycastPropKind.Paper, x, y, angle, syringe ? "Syringe (주사기)" : "Blood Pack (혈액팩)",
                syringe ? new Vector2(0.10f, 0.26f) : new Vector2(0.24f, 0.34f), elevM, tex, false, c.Items);
            var supply = look.AddComponent<SupplyPickup>();
            S(supply, "inventory", c.Inventory);
            S(supply, "itemId", syringe ? "syringe" : "blood-pack");
            S(supply, "amount", 1);
            S(supply, "prompt", syringe ? "주사기 챙기기" : "혈액팩 챙기기");
            S(supply, "takenMessage", syringe ? "주사기를 챙겼다." : "");
            S(supply, "fullPrompt", syringe ? "주사기 (더 들 수 없다)" : "혈액팩 (더 들 수 없다)");
            S(supply, "fullMessage", syringe ? "주사기를 더 들 수 없다." : "혈액팩을 더 들 수 없다.");
            S(supply, "reach", 1.3f);
            SArray(supply, "hideWhenTaken", new List<Object> { look });
        }

        #endregion

        #region 기록물

        private static void PolishRecordsPlace(Ctx c, PolishRecords r)
        {
            int desks = 0, boards = 0;
            void Desk(RecordLinkSO record, float x, float y, float elevM, string look, float angle)
            {
                if (record == null) return;
                Paper(c, record, x, y, elevM, look, Sheet, angle);
                desks++;
            }

            // 1구역 병실·휴게실·물리치료실
            Desk(OldRec("H_03_NurseLog"), 3.13f, -8.56f, 0.725f, "paper_clipboard", 70f); // 104호
            Desk(OldRec("H_31_Observation"), 9.87f, -8.56f, 0.725f, "paper_sheet", 105f); // 105호
            Desk(r.Ward101, 4.13f, -13.34f, 0.725f, "paper_memo", 20f); // 101호
            Desk(r.Ward102, 10.87f, -14.56f, 0.725f, "paper_sheet", 75f); // 102호
            Desk(r.Dayroom, 22.78f, -8.95f, 0.725f, "paper_memo", 12f); // 환자 휴게실 탁자
            Desk(OldRec("H_32_StaffDoubt"), 3.55f, 1.72f, 0.765f, "paper_memo", -8f); // 물리치료사 책상
            // 2구역
            Desk(OldRec("H_11_Imaging"), 32.85f, -12.27f, 0.765f, "paper_sheet", 6f); // CT 콘솔
            Desk(OldRec("H_09_ClinicMemo"), 40.35f, -12.3f, 0.91f, "paper_memo", 84f); // 약품 준비대
            Desk(r.Equipment, 48.2f, 11.75f, 0.91f, "paper_clipboard", 4f); // 이송 장비실 작업대
            Desk(r.Cctv, 48.25f, -15.5f, 0.765f, "paper_sheet", 170f); // 제어실 CCTV 책상
            Desk(r.TransferList, 47.1f, 5.74f, 0.935f, "paper_clipboard", 180f); // 이송 대기실 담요 선반
            // B2
            Desk(r.ResearchB, 98.27f, -31.2f, 0.765f, "paper_sheet", 260f); // 연구원 책상 B
            Desk(r.Intake, 99.7f, -29.26f, 0.765f, "paper_clipboard", 8f); // 연구원 책상 C
            Desk(OldRec("H_13_BloodStudy"), 105.27f, -43.4f, 0.91f, "paper_sheet", 255f); // 실험대
            Desk(r.LabNote, 106.78f, -41.26f, 0.91f, "paper_memo", 14f); // 실험대 (물건 옆)
            Desk(r.Observe07, 116.76f, -44.5f, 1.205f, "paper_clipboard", 95f); // 관찰대
            Desk(r.DutyHandover, 127.25f, -23.4f, 0.765f, "paper_memo", 275f); // 내부 조종실 책상

            // 게시판 자체를 읽을 수 있게 한다 (게시판에 붙은 종이를 읽는다).
            void Board(RecordLinkSO record, string image, float x, float y)
            {
                RaycastWallDecoration2D board = All<RaycastWallDecoration2D>(c).FirstOrDefault(d =>
                    d.gameObject.activeInHierarchy && (PD(d.transform.position) - new Vector2(x, y)).sqrMagnitude < 0.01f &&
                    new SerializedObject(d).FindProperty("image").objectReferenceValue is Texture2D t && t.name == image);
                if (board == null)
                {
                    Report.AppendLine($"게시판 못 찾음: {image} ({x},{y})");
                    return;
                }
                var pickup = board.GetComponent<RecordPickup>() ?? board.gameObject.AddComponent<RecordPickup>();
                S(pickup, "record", record);
                S(pickup, "reader", c.Reader);
                S(pickup, "prompt", "게시물 읽기");
                S(pickup, "reach", 1.4f);
                S(pickup, "focusOffset", new Vector2(0f, 0.06f));
                boards++;
            }
            Board(r.WardBoard, "bulletin", 6.5f, -3.988f);
            Board(r.LostFound, "bulletin", 16.5f, -11.01f);
            Board(r.StatusBoard, "board_ward", 20.6f, 1.01f);
            Board(r.LabCork, "board_cork", 98.012f, -31.5f);
            Report.AppendLine($"기록물: 책상·탁자 {desks}곳에 놓고 게시판 {boards}개를 읽을 수 있게 했다 (도입부는 손대지 않았다).");
        }

        #endregion

        #region 벽에 붙은 함 (소화전함, 소화기함, 자동심장충격기함)

        private static readonly Dictionary<string, (float depthM, string side)> WallBoxKinds = new()
        {
            ["hydrant"] = (0.2f, "cabinet_red_side"),
            ["extinguisher_box"] = (0.17f, "cabinet_red_side"),
            ["aed_box"] = (0.15f, "cabinet_white_side")
        };

        private static void PolishWallBoxes(Ctx c)
        {
            int made = 0;
            foreach (RaycastWallDecoration2D d in All<RaycastWallDecoration2D>(c).ToList())
            {
                if (Ours(c, d)) continue;
                if (!d.gameObject.activeSelf && !Retired(d.gameObject)) continue;
                var so = new SerializedObject(d);
                var image = so.FindProperty("image").objectReferenceValue as Texture2D;
                if (image == null || !WallBoxKinds.TryGetValue(image.name, out var kind)) continue;
                if (d.GetComponent<RecordPickup>() != null) continue;
                float w = so.FindProperty("width").floatValue * Mpu;
                float h = so.FindProperty("height").floatValue * Mpu;
                float e = so.FindProperty("elevation").floatValue * Mpu;
                Transform t = d.transform;
                Transform g = Go("Wall Box " + image.name + " (입체)", c.Props, t.position, t.eulerAngles.z).transform;
                Texture2D side = T(kind.side);
                // 장식은 벽 앞 0.012칸에 붙어 있다. 상자 뒷면이 벽에 닿게 앞으로 뺀다.
                Box(g, "Box_Cabinet", 0f, kind.depthM * 0.5f - 0.012f * Mpu, w, kind.depthM, e, h, MetalC, image, side, side, side);
                Retire(d.gameObject);
                made++;
            }
            Report.AppendLine($"벽에 붙은 함 {made}개를 깊이 있는 상자로 바꿨다 (앞면은 원래 그림, 옆·윗면은 사진 결 칠 철판).");
        }

        #endregion

        #region 쓰레기통·걸레 양동이 (상자 그림 → 입체)

        private static void PolishBins(Ctx c)
        {
            var groups = new HashSet<Transform>();
            foreach (RaycastBox2D box in All<RaycastBox2D>(c))
            {
                if (Ours(c, box)) continue;
                var front = new SerializedObject(box).FindProperty("frontTexture").objectReferenceValue as Texture2D;
                if (front == null || front.name != "bin_gray") continue;
                Transform g = box.transform.parent;
                if (g == null || (!g.gameObject.activeSelf && !Retired(g.gameObject))) continue;
                groups.Add(g);
            }
            int bins = 0, buckets = 0;
            foreach (Transform g in groups)
            {
                Vector2 d = PD(g.position);
                float face = g.eulerAngles.z;
                if (g.name.Contains("Mop") || g.name.Contains("양동이"))
                {
                    MopBucket(c, d.x, d.y, face);
                    buckets++;
                }
                else
                {
                    TrashBin(c, d.x, d.y, face);
                    bins++;
                }
                Retire(g.gameObject);
            }
            Report.AppendLine($"쓰레기통 {bins}개와 걸레 양동이 {buckets}개를 입체로 바꿨다 (예전에는 쓰레기통 그림을 두른 상자였다).");
        }

        // 페달 달린 회색 플라스틱 쓰레기통 (지름 0.34 m, 높이 0.52 m)
        private static Transform TrashBin(Ctx c, float x, float y, float face)
        {
            Transform g = Group(c, "Trash Bin (쓰레기통, 입체)", x, y, face);
            MeshProp(Child(g, "Bin", 0f, 0f), "mesh_trash_bin", LowPolyProp.Kind.Cylinder, new Vector3(0.34f, 0f, 0.52f), 0f, 1f, 10);
            Texture2D dark = PropTex("metal_dark");
            Box(g, "Box_Pedal", 0f, 0.19f, 0.12f, 0.06f, 0.02f, 0.03f, DarkC, dark, dark, dark, dark);
            Solid(g, 0.34f, 0.34f);
            return g;
        }

        // 노란 걸레 양동이: 통, 짜개, 대걸레 자루
        private static Transform MopBucket(Ctx c, float x, float y, float face)
        {
            Transform g = Group(c, "Mop Bucket (걸레 양동이, 입체)", x, y, face);
            Texture2D side = T("mop_bucket_side"), dark = PropTex("metal_dark");
            Box(g, "Box_Bucket", 0f, 0.03f, 0.42f, 0.3f, 0.05f, 0.3f, TileC, side, side, side, T("mop_bucket_top"));
            Box(g, "Box_Wringer", 0f, -0.1f, 0.3f, 0.12f, 0.35f, 0.16f, DarkC, T("mop_wringer"), T("mop_wringer"), T("mop_wringer"), T("mop_wringer"));
            for (int i = 0; i < 4; i++)
                Box(g, "Box_Caster" + i, i % 2 == 0 ? -0.17f : 0.17f, i < 2 ? -0.11f : 0.17f, 0.04f, 0.04f, 0f, 0.05f, DarkC, dark, dark, dark, dark);
            Box(g, "Box_MopHandle", 0.08f, 0.08f, 0.03f, 0.03f, 0.2f, 1.15f, MetalC, T("mop_handle"), T("mop_handle"), T("mop_handle"), T("mop_handle"));
            Box(g, "Box_MopHead", 0.08f, 0.08f, 0.16f, 0.14f, 0.3f, 0.08f, PaperC, T("mop_strands"), T("mop_strands"), T("mop_strands"), T("mop_strands"));
            Solid(g, 0.44f, 0.36f);
            return g;
        }

        #endregion

        #region 방 꾸미기

        // 벽에 붙인 철제 선반 (폭 w m, 깊이 0.4 m, 높이 1.7 m). stacks: 칸마다(아래부터) 올릴 천 더미 그림.
        private static Transform OpenShelf(Ctx c, string name, float x, float y, float face, float w, params string[] stacks)
        {
            Transform g = Group(c, name, x, y, face);
            Texture2D metal = PropTex("metal_top"), dark = PropTex("metal_dark");
            const float depth = 0.4f;
            Box(g, "Box_PostL", -w * 0.5f + 0.015f, 0f, 0.03f, depth, 0f, 1.7f, DarkC, dark, dark, dark, dark);
            Box(g, "Box_PostR", w * 0.5f - 0.015f, 0f, 0.03f, depth, 0f, 1.7f, DarkC, dark, dark, dark, dark);
            float[] levels = { 0.08f, 0.5f, 0.9f, 1.3f, 1.66f };
            for (int i = 0; i < levels.Length; i++)
                Box(g, "Box_Board" + i, 0f, 0f, w - 0.06f, depth, levels[i], 0.025f, MetalC, metal, metal, metal, metal);
            for (int i = 0; i < stacks.Length && i < levels.Length - 1; i++)
            {
                if (string.IsNullOrEmpty(stacks[i])) continue;
                Texture2D tex = T(stacks[i]);
                float h = i == 0 ? 0.28f : 0.2f;
                int n = w > 0.8f ? 2 : 1;
                for (int k = 0; k < n; k++)
                {
                    float lx = n == 1 ? 0f : (k == 0 ? -w * 0.22f : w * 0.22f);
                    Box(g, $"Box_Stack{i}_{k}", lx + (k == 1 ? 0.02f : 0f), 0.02f * k, w * 0.38f, depth * 0.8f, levels[i] + 0.025f, h - 0.03f * k, PaperC,
                        tex, tex, tex, tex);
                }
            }
            Solid(g, w, depth);
            Carve(g.gameObject, w, depth);
            return g;
        }

        // 청소 도구실: 걸레 양동이(PolishBins), 세워 둔 대걸레·비, 약품 통, 휴지 상자
        private static void PolishCleaningRoom(Ctx c)
        {
            Transform tools = Group(c, "Mops and Broom (대걸레·비, 청소 도구실)", 37.25f, 13.07f, FaceS);
            Texture2D handle = T("mop_handle"), strands = T("mop_strands"), bristle = T("broom_bristle");
            // 북쪽 벽에 기대 세운 자루 셋 (앞 = 남쪽, 방 안)
            float[] lx = { -0.32f, 0f, 0.3f };
            for (int i = 0; i < 3; i++)
            {
                Box(tools, "Box_Handle" + i, lx[i], 0.02f, 0.028f, 0.028f, 0.05f, 1.3f, MetalC, handle, handle, handle, handle);
                if (i < 2) Box(tools, "Box_MopHead" + i, lx[i], 0.04f, 0.17f, 0.12f, 0f, 0.28f, PaperC, strands, strands, strands, strands);
                else Box(tools, "Box_BroomHead", lx[i], 0.03f, 0.3f, 0.07f, 0f, 0.12f, DarkC, bristle, bristle, bristle, bristle);
            }
            Solid(tools, 0.9f, 0.16f);

            Transform jugs = Group(c, "Chemical Jugs (약품 통, 청소 도구실)", 36.35f, 15.75f, FaceN);
            MeshProp(Child(jugs, "Jug 0", -0.1f, 0f), "mesh_chem_jug", LowPolyProp.Kind.Cylinder, new Vector3(0.2f, 0f, 0.34f), 0f, 1f, 8,
                new Vector2(0.85f, 0.22f));
            MeshProp(Child(jugs, "Jug 1", 0.14f, 0.05f), "mesh_chem_jug", LowPolyProp.Kind.Cylinder, new Vector3(0.17f, 0f, 0.28f), 0f, 1f, 8,
                new Vector2(0.85f, 0.22f));
            Solid(jugs, 0.42f, 0.24f);

            CrateBox(c, 36.3f, 14.3f, FaceE, "Toilet Paper Cartons (휴지 상자, 청소 도구실)", false);
            Report.AppendLine("청소 도구실: 걸레 양동이를 입체로 바꾸고, 대걸레 둘·비 하나, 약품 통 둘, 휴지 상자를 더 놓았다.");
        }

        // 의료진 탈의실: 사물함 넷을 더 잇고, 가운 걸이와 수술복 선반을 둔다. 환풍구 앞 (39,2)는 비워 둔다.
        private static void PolishStaffDressing(Ctx c)
        {
            float[] xs = { 37.50f, 37.72f, 37.94f, 38.16f };
            for (int i = 0; i < xs.Length; i++) Locker(c, xs[i], 1.12f, FaceS, false, "Locker (의료진 탈의실, 12-07)");
            CoatRack(c, 39.55f, 1.42f);
            OpenShelf(c, "Scrub Shelf (수술복 선반, 의료진 탈의실)", 38.45f, 3.89f, FaceN, 0.9f, "towel_stack", "scrub_stack", "scrub_stack", "towel_stack");
            Report.AppendLine("의료진 탈의실: 사물함 넷, 가운 걸이, 수술복·수건 선반을 더 놓았다.");
        }

        // 이송 대기실: 수액 걸이, 산소통, 담요 선반, 휠체어 하나, 활력징후 감시기 받침
        private static void PolishTransferWaiting(Ctx c)
        {
            F(c, RaycastPropKind.IVStand, 46.62f, 2.35f, FaceS, "IV Stand (이송 대기실)");
            Cylinders(c, 45.45f, 5.86f, FaceN, true, 3);
            OpenShelf(c, "Blanket Shelf (담요 선반, 이송 대기실)", 47.1f, 5.79f, FaceN, 1.0f, "blanket_stack", "blanket_stack", "towel_stack", "blanket_stack");
            F(c, RaycastPropKind.Wheelchair, 49.35f, 5.35f, FaceW, "Wheelchair (이송 대기실 2)");

            Transform mon = Group(c, "Vital Monitor Stand (활력징후 감시기)", 45.35f, 1.45f, FaceS);
            Texture2D dark = PropTex("metal_dark");
            Box(mon, "Box_Base", 0f, 0f, 0.42f, 0.42f, 0f, 0.05f, DarkC, dark, dark, dark, dark);
            Box(mon, "Box_Pole", 0f, 0f, 0.035f, 0.035f, 0.05f, 1.0f, MetalC, dark, dark, dark, dark);
            Monitor(mon, 0f, 0.02f, 1.05f, T("ecg_screen") ?? PropTex("monitor_off") ?? dark, "Box_Monitor");
            Solid(mon, 0.42f, 0.42f);
            Report.AppendLine("이송 대기실: 수액 걸이, 산소통 셋, 담요 선반(위에 이송 대기 명단), 휠체어, 활력징후 감시기를 더 놓았다.");
        }

        // 물리치료실: 칸을 꽉 채운 보행 거울 두 장 → 벽에 붙인 늑목 두 틀
        private static void PolishPhysio(Ctx c)
        {
            int mirrors = 0;
            foreach (Transform t in All<Transform>(c).ToList())
            {
                if (!t.name.StartsWith("Gait Mirror (보행 거울)") || Ours(c, t)) continue;
                if (t.gameObject.activeSelf) mirrors++;
                Retire(t.gameObject);
            }
            Texture2D wood = T("wallbar_wood");
            foreach (float y in new[] { -0.5f, 0.5f })
            {
                Transform g = Group(c, "Wall Bars (늑목, 물리치료실)", 1.0f, y, FaceE);
                Box(g, "Box_PostL", -0.42f, 0.05f, 0.06f, 0.09f, 0f, 2.0f, WoodC, wood, wood, wood, wood);
                Box(g, "Box_PostR", 0.42f, 0.05f, 0.06f, 0.09f, 0f, 2.0f, WoodC, wood, wood, wood, wood);
                for (int i = 0; i < 12; i++)
                    Box(g, "Box_Rung" + i, 0f, 0.05f, 0.8f, 0.035f, 0.16f + i * 0.15f, 0.035f, WoodC, wood, wood, wood, wood);
            }
            Report.AppendLine($"물리치료실: 보행 거울 {mirrors}장을 걷고 늑목 두 틀을 달았다.");
        }

        // 1구역 화장실 칸막이: 마지막 칸 동쪽 옆판이 없었다.
        private static void PolishStalls(Ctx c)
        {
            Transform stalls = All<Transform>(c).FirstOrDefault(t => t.name == "Toilet Stalls (1구역 화장실)" && t.gameObject.activeInHierarchy);
            if (stalls == null)
            {
                Report.AppendLine("화장실 칸막이를 못 찾았다.");
                return;
            }
            Texture2D side = T("stall_side");
            // 칸막이 묶음은 90° 돌아 있다: 지역 (0, ±1.05)가 설계 x ∓1.05. 옆판은 (0, 1.05), (0, 0.35), (0, -0.35)에만 있다.
            Vector2 at = PD(stalls.TransformPoint(new Vector3(0f, -1.05f, 0f)));
            Transform g = Group(c, "Toilet Stall Side (마지막 칸 옆판)", at.x, at.y, stalls.eulerAngles.z);
            Box(g, "Box_Side3", 0f, 0f, 0.714f * Mpu, 0.025f, 0.071f * Mpu, 0.881f * Mpu, new Color32(168, 166, 156, 255), side, side, side, side);
            Report.AppendLine($"1구역 화장실: 마지막 칸 동쪽 옆판을 더했다 ({at.x:F2}, {at.y:F2}).");
        }

        // 책임자 사무실의 도입부 평면도 → 1층 안내도 사본 (현위치 = 책임자 사무실)
        private static void PolishOfficeMap(Ctx c)
        {
            Texture2D map = T("floor_map_office");
            RaycastWallDecoration2D board = All<RaycastWallDecoration2D>(c).FirstOrDefault(d => d.name.StartsWith("Floor Plan Board (책임자 사무실)"));
            if (board == null || map == null)
            {
                Report.AppendLine("책임자 사무실 안내도를 바꾸지 못했다 (게시판이나 그림이 없다).");
                return;
            }
            float h = 0.5f;
            S(board, "image", map);
            S(board, "height", h);
            S(board, "width", h * map.width / map.height);
            Report.AppendLine("책임자 사무실: 도입부 평면도를 1층 안내도(현위치 = 책임자 사무실)로 바꿨다.");
        }

        // 102호 앞 들것과 린넨 카트 사이가 플레이어 몸(0.4칸)보다 좁았다. 카트를 104호와 105호 문 사이 벽으로 옮긴다.
        private static void PolishLinenCart(Ctx c)
        {
            Transform cart = All<Transform>(c).FirstOrDefault(t => t.name.StartsWith("Linen Cart (린넨 카트)") && t.parent != null && t.parent.name == "Props" &&
                                                                    (PD(t.position) - new Vector2(9.45f, -10.15f)).sqrMagnitude < 0.25f);
            if (cart == null)
            {
                Report.AppendLine("린넨 카트: 옛 자리에 없다 (이미 옮겼다).");
                return;
            }
            cart.position = new Vector3(6.5f, cart.position.y, cart.position.z);
            Report.AppendLine("린넨 카트: 102호 앞 들것 옆에서 104호·105호 문 사이 벽 앞 (6.5, -10.15)으로 옮겼다.");
        }

        #endregion

        #region 겹친 벽 장식

        private static readonly string[] OverlapSkip = { "handrail", "scrawl", "blood", "stain", "crack", "mold", "drip", "vent", "smear" };

        private static void PolishDecorOverlaps(Ctx c)
        {
            var items = new List<(RaycastWallDecoration2D d, Vector2 n, float plane, float along, float w, float e, float h)>();
            foreach (RaycastWallDecoration2D d in All<RaycastWallDecoration2D>(c))
            {
                if (!d.gameObject.activeInHierarchy) continue;
                var so = new SerializedObject(d);
                var image = so.FindProperty("image").objectReferenceValue as Texture2D;
                if (image == null || OverlapSkip.Any(s => image.name.ToLowerInvariant().Contains(s))) continue;
                Vector2 n = d.transform.up;
                n = Mathf.Abs(n.x) > Mathf.Abs(n.y) ? new Vector2(Mathf.Sign(n.x), 0f) : new Vector2(0f, Mathf.Sign(n.y));
                Vector2 p = d.transform.position;
                float plane = Vector2.Dot(p, n);
                float along = n.x != 0f ? p.y : p.x;
                items.Add((d, n, plane, along, so.FindProperty("width").floatValue, so.FindProperty("elevation").floatValue, so.FindProperty("height").floatValue));
            }
            bool Hit(int a, int b) =>
                items[a].n == items[b].n && Mathf.Abs(items[a].plane - items[b].plane) < 0.06f &&
                Mathf.Abs(items[a].along - items[b].along) < (items[a].w + items[b].w) * 0.5f - 0.01f &&
                items[a].e < items[b].e + items[b].h - 0.01f && items[b].e < items[a].e + items[a].h - 0.01f;

            var (wallTM, _) = PolishTilemaps(c);
            // 자리를 옮긴 장식의 양 끝이 같은 벽(앞이 트인 벽 칸)에 있는가
            bool OnWall(int i, float along)
            {
                var it = items[i];
                Vector2 tangent = new(Mathf.Abs(it.n.y), Mathf.Abs(it.n.x));
                Vector2 basePoint = it.n * it.plane;
                foreach (float s in new[] { -0.5f, 0f, 0.5f })
                {
                    Vector2 p = basePoint + tangent * (along + s * (it.w - 0.02f));
                    Vector3Int wall = wallTM.WorldToCell(p - it.n * 0.3f);
                    Vector3Int front = wallTM.WorldToCell(p + it.n * 0.3f);
                    if (!wallTM.HasTile(wall) || wallTM.HasTile(front)) return false;
                }
                return true;
            }

            int moved = 0;
            var fails = new List<string>();
            for (int a = 0; a < items.Count; a++)
            for (int b = a + 1; b < items.Count; b++)
            {
                if (!Hit(a, b)) continue;
                // 작은 쪽부터 옮겨 보고, 자리가 없으면 큰 쪽을 옮긴다
                int small = items[a].w * items[a].h <= items[b].w * items[b].h ? a : b;
                float gap = (items[a].w + items[b].w) * 0.5f + 0.03f;
                bool done = false;
                int m = small;
                var tries = new List<(int, float)>();
                foreach (int mover in new[] { small, a + b - small })
                    for (float extra = 0f; extra <= 1.2f; extra += 0.05f)
                    {
                        tries.Add((mover, gap + extra));
                        tries.Add((mover, -(gap + extra)));
                    }
                foreach ((int mover, float sign) in tries)
                {
                    m = mover;
                    int o = a + b - m;
                    float target = items[o].along + sign;
                    if (!OnWall(m, target)) continue;
                    var old = items[m];
                    items[m] = (old.d, old.n, old.plane, target, old.w, old.e, old.h);
                    if (Enumerable.Range(0, items.Count).Any(k => k != m && Hit(k, m)))
                    {
                        items[m] = old;
                        continue;
                    }
                    Vector3 pos = old.d.transform.position;
                    old.d.transform.position = old.n.x != 0f ? new Vector3(pos.x, target, pos.z) : new Vector3(target, pos.y, pos.z);
                    done = true;
                    moved++;
                    break;
                }
                if (!done) fails.Add(items[small].d.name);
            }
            Report.AppendLine($"겹친 벽 장식 {moved}개를 옆으로 비켜 붙였다." + (fails.Count > 0 ? " 못 옮긴 것: " + string.Join(", ", fails) : ""));
        }

        #endregion

        #region 미닫이 문

        // 열린 문짝이 벽 속이 아니라 옆 방·복도로 밀려 나오던 문은 미는 쪽을 뒤집는다.
        private static void PolishDoors(Ctx c)
        {
            var (wallTM, _) = PolishTilemaps(c);
            var flipped = new List<string>();
            var stuck = new List<string>();
            var trimmed = new List<string>();
            foreach (RaycastDoor2D door in All<RaycastDoor2D>(c))
            {
                if (!door.gameObject.activeInHierarchy) continue;
                var so = new SerializedObject(door);
                SerializedProperty slide = so.FindProperty("slideOffset");
                Vector2 off = slide.vector2Value;
                if (off.sqrMagnitude < 0.01f) continue;
                Vector2 dir = door.transform.rotation * (Vector3)off.normalized;
                var step = new Vector3Int(Mathf.RoundToInt(dir.x), Mathf.RoundToInt(dir.y), 0);
                if (step == Vector3Int.zero) continue;
                Vector3Int cell = wallTM.WorldToCell(door.transform.position);
                if (wallTM.HasTile(cell + step))
                {
                    // 벽이 한 칸뿐인데 1.02칸을 밀면 문 끝이 옆 방 쪽으로 2 cm 삐져나온다. 벽 안에서 멈추게 한다.
                    if (!wallTM.HasTile(cell + step * 2) && off.magnitude > 0.996f)
                    {
                        slide.vector2Value = off.normalized * 0.995f;
                        so.ApplyModifiedPropertiesWithoutUndo();
                        trimmed.Add(door.name);
                    }
                    continue;
                }
                if (wallTM.HasTile(cell - step))
                {
                    slide.vector2Value = -off;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    flipped.Add(door.name);
                }
                else stuck.Add(door.name);
            }
            Report.AppendLine($"미닫이 문 {flipped.Count}개가 벽 쪽으로 열리게 뒤집었다" + (flipped.Count > 0 ? ": " + string.Join(", ", flipped) : "") + "." +
                              (stuck.Count > 0 ? " 양쪽에 벽이 없어 그대로 둔 문: " + string.Join(", ", stuck) : "") +
                              $" 열린 끝이 옆 방으로 삐져나오던 문 {trimmed.Count}개는 벽 안에서 멈추게 했다" +
                              (trimmed.Count > 0 ? ": " + string.Join(", ", trimmed) : "") + ".");
        }

        #endregion

        #region 벽 타일 고르게 (면마다 그림)

        // 벽 칸은 그림이 하나라서, 두 방 사이 벽에 다른 구역 타일이 섞이면 한 방 안에서 벽 그림이 들쭉날쭉했다.
        // 문으로 나뉜 방마다 벽 면을 모아, 작은 방은 가장 많은 그림 하나로, 큰 곳(복도·홀)은 둘레 몇 칸에서 혼자 튀는 면만 맞춘다.
        // 결과는 RaycastWallFaceSkin2D 하나에 (칸, 면) → 그림 표로 넣는다. 타일맵은 건드리지 않는다.
        private static void PolishWallSkins(Ctx c)
        {
            var (wallTM, floorTM) = PolishTilemaps(c);
            var so = new SerializedObject(c.View);
            var texOf = new Dictionary<TileBase, Texture2D>();
            SerializedProperty list = so.FindProperty("wallTextures");
            for (int i = 0; i < list.arraySize; i++)
            {
                SerializedProperty e = list.GetArrayElementAtIndex(i);
                if (e.FindPropertyRelative("tile").objectReferenceValue is TileBase tile && e.FindPropertyRelative("texture").objectReferenceValue is Texture2D tex)
                    texOf[tile] = tex;
            }

            var doors = new HashSet<Vector2Int>();
            foreach (RaycastDoor2D door in All<RaycastDoor2D>(c))
            {
                Vector3Int cell = wallTM.WorldToCell(door.transform.position);
                doors.Add(new Vector2Int(cell.x, cell.y));
            }
            bool Floor(Vector2Int p) => floorTM.HasTile((Vector3Int)p) && !wallTM.HasTile((Vector3Int)p);

            Vector2Int[] dirs = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };
            // 방 칸에서 dirs[k] 쪽 벽 칸의 면 번호: 동쪽 벽은 서쪽(-x)을 본다 → 1, ...
            int[] faceOf = { 1, 0, 3, 2 };

            var seen = new HashSet<Vector2Int>();
            var faces = new List<Vector3Int>();
            var target = new List<Texture2D>();
            BoundsInt b = floorTM.cellBounds;
            int rooms = 0, small = 0;
            foreach (Vector3Int p3 in b.allPositionsWithin)
            {
                var start = new Vector2Int(p3.x, p3.y);
                if (seen.Contains(start) || doors.Contains(start) || !Floor(start)) continue;
                // 한 방 (문 칸에서 끊긴다)
                var cells = new List<Vector2Int>();
                var queue = new Queue<Vector2Int>();
                queue.Enqueue(start);
                seen.Add(start);
                while (queue.Count > 0)
                {
                    Vector2Int q = queue.Dequeue();
                    cells.Add(q);
                    foreach (Vector2Int d in dirs)
                    {
                        Vector2Int n = q + d;
                        if (seen.Contains(n) || doors.Contains(n) || !Floor(n)) continue;
                        seen.Add(n);
                        queue.Enqueue(n);
                    }
                }
                rooms++;
                var roomFaces = new List<(Vector2Int wall, int face, Texture2D tex)>();
                foreach (Vector2Int q in cells)
                    for (int k = 0; k < 4; k++)
                    {
                        Vector2Int w = q + dirs[k];
                        TileBase tile = wallTM.GetTile((Vector3Int)w);
                        if (tile == null || !texOf.TryGetValue(tile, out Texture2D tex)) continue;
                        if (tex.name.Contains("shutter")) continue;
                        roomFaces.Add((w, faceOf[k], tex));
                    }
                if (roomFaces.Count == 0) continue;

                if (cells.Count <= 48)
                {
                    var best = roomFaces.GroupBy(f => f.tex).OrderByDescending(gp => gp.Count()).First();
                    if (best.Count() * 2 < roomFaces.Count) continue;
                    small++;
                    foreach (var f in roomFaces)
                        if (f.tex != best.Key)
                        {
                            faces.Add(new Vector3Int(f.wall.x, f.wall.y, f.face));
                            target.Add(best.Key);
                        }
                    continue;
                }
                // 큰 곳: 둘레 2칸 안의 면들 가운데 혼자 튀는 면만
                foreach (var f in roomFaces)
                {
                    var near = roomFaces.Where(g => Mathf.Abs(g.wall.x - f.wall.x) <= 2 && Mathf.Abs(g.wall.y - f.wall.y) <= 2).ToList();
                    var best = near.GroupBy(g => g.tex).OrderByDescending(gp => gp.Count()).First();
                    int own = near.Count(g => g.tex == f.tex);
                    if (best.Key == f.tex || best.Count() < 3 || own > 2) continue;
                    faces.Add(new Vector3Int(f.wall.x, f.wall.y, f.face));
                    target.Add(best.Key);
                }
            }

            Texture2D[] textures = target.Distinct().ToArray();
            int[] index = target.Select(t => System.Array.IndexOf(textures, t)).ToArray();
            var skin = c.Level.gameObject.AddComponent<RaycastWallFaceSkin2D>();
            skin.Set(textures, faces.ToArray(), index);
            EditorUtility.SetDirty(skin);
            Report.AppendLine($"벽 타일: 방 {rooms}곳 가운데 작은 방 {small}곳은 한 그림으로 맞추고, 큰 곳은 혼자 튀는 면만 맞췄다 (면 {faces.Count}개를 다른 그림으로 덮음).");
        }

        #endregion

        #region 조명 (2구역·B2)

        private static readonly (int index, float level)[] PolishAmbient =
        {
            (4, 0.40f), (5, 0.38f), (6, 0.40f), (7, 0.42f),
            (8, 0.37f), (9, 0.39f), (10, 0.38f), (11, 0.36f), (12, 0.37f), (13, 0.37f), (14, 0.42f), (15, 0.37f), (16, 0.42f), (17, 0.39f), (18, 0.37f)
        };

        private static bool DarkArea(Vector2 d) => (d.x >= 25f && d.x <= 51f && (d.y <= 5f || d.x >= 34f)) || d.x >= 95f;

        private static void PolishLights(Ctx c)
        {
            // 1) 구역마다 바탕 밝기 (HospitalFlow). 낮추지는 않는다.
            HospitalFlow flow = All<HospitalFlow>(c).FirstOrDefault();
            if (flow != null)
            {
                var so = new SerializedObject(flow);
                SerializedProperty levels = so.FindProperty("ambientLevels");
                foreach (var (i, level) in PolishAmbient)
                    if (i < levels.arraySize)
                        levels.GetArrayElementAtIndex(i).floatValue = Mathf.Max(levels.GetArrayElementAtIndex(i).floatValue, level);
                so.ApplyModifiedPropertiesWithoutUndo();
                Report.AppendLine("바탕 밝기: 2구역 0.27~0.32 → 0.38~0.42, B2 0.27~0.36 → 0.36~0.42.");
            }
            else Report.AppendLine("바탕 밝기: HospitalFlow를 못 찾았다.");

            // 2) 원래 있던 천장등을 조금 밝고 넓게 (화면 빛 같은 작은 빛은 그대로)
            var points = new List<Vector2>();
            int raised = 0;
            foreach (RaycastLight2D light in All<RaycastLight2D>(c))
            {
                if (!light.gameObject.activeInHierarchy || Ours(c, light)) continue;
                var so = new SerializedObject(light);
                float r = so.FindProperty("radius").floatValue;
                if (r < 1.2f) continue;
                Vector2 d = PD(light.transform.position);
                if (DarkArea(d))
                {
                    float bright = so.FindProperty("brightness").floatValue;
                    float nb = Mathf.Max(bright, 0.46f), nr = Mathf.Max(r, 2.6f);
                    if (nb > bright + 0.001f || nr > r + 0.001f)
                    {
                        so.FindProperty("brightness").floatValue = nb;
                        so.FindProperty("radius").floatValue = nr;
                        so.ApplyModifiedPropertiesWithoutUndo();
                        raised++;
                    }
                    r = nr;
                }
                points.Add(light.transform.position);
            }

            // 3) 빛이 닿지 않는 바닥에 천장등을 더한다
            var (wallTM, floorTM) = PolishTilemaps(c);
            var doors = new HashSet<Vector3Int>(All<RaycastDoor2D>(c).Select(dr => wallTM.WorldToCell(dr.transform.position)));
            int added = 0;
            foreach (Vector3Int cell in floorTM.cellBounds.allPositionsWithin)
            {
                if (!floorTM.HasTile(cell) || wallTM.HasTile(cell) || doors.Contains(cell)) continue;
                Vector2 center = new(cell.x + 0.5f, cell.y + 0.5f);
                Vector2 d = PD(center);
                if (!DarkArea(d)) continue;
                if (points.Any(pt => (pt - center).sqrMagnitude < 2.5f * 2.5f)) continue;
                Lamp(c.Lights, d.x, d.y, 0.44f, 2.8f, false, true, name: "Lamp (12-07 보강)");
                points.Add(center);
                added++;
            }
            Report.AppendLine($"조명: 2구역·B2 천장등 {raised}개를 밝기 0.46·반지름 2.6 이상으로 올리고, 빛이 닿지 않던 곳에 {added}개를 더 달았다.");
        }

        #endregion
    }
}
