using System.Collections.Generic;
using System.Linq;
using Hyunwoo._Scripts.Gameplay;
using Hyunwoo._Scripts.Lighting;
using Hyunwoo._Scripts.RenderCore;
using Hyunwoo._Scripts.RenderObjects;
using Hyunwoo._Scripts.Surfaces;
using Hyunwoo._Scripts.Write;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 2026-12-07 플레이 피드백을 JUN 씬(Assets/JUN/Scene/RealHyunzun_Main.unity)에 건다 (인수인계 Docs/Handoff/2026-12-07_play-feedback.md).
    // 메뉴: Tools/Claude Game/12-07 플레이 피드백 (JUN Main). 여러 번 눌러도 결과가 같다.
    //  · 엘리베이터: 내려가다 멈추는 연출(LiftStallScare + ScreenBreak)을 단다. 칸 안 뒷벽에 입체 버튼판을 달고 B2 버튼에 불을 넣는다.
    //  · B2 마지막 추격: 수용 구역 복도 등을 UndergroundFlow.holdingLamps로 넘긴다 (꺼졌다가 07이 문간에 선 순간 켜진다).
    //  · 히든 엔딩: 분전반 이름표, 비상 정지 레버가 걸린 까닭, 레버 자리, 07이 문간에 왔다 가는 길과 문간 등.
    //  · 헤맬 때 혼잣말 (StuckHints): 도입부 관리실 등 여러 곳.
    //  · 벽 타일: 방마다 바닥 구역(IF_X)에 맞는 벽 그림(IW_X)으로 면을 맞춘다 (RaycastWallFaceSkin2D 하나).
    // 새로 놓는 것은 모두 'Intro Level/Play Feedback (2026-12-07)' 아래에 둔다. 원래 있던 것은 끄고 이름 뒤에 [12-07]을 붙인다 (Retire).
    public static partial class IntroBuilder
    {
        private const string FeedbackRootName = "Play Feedback (2026-12-07)";

        [MenuItem("Tools/Claude Game/12-07 플레이 피드백 (JUN Main)")]
        public static void JunFeedbackPassFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Debug.Log(JunFeedbackPass());
        }

        public static void JunFeedbackPassBatch() => Debug.Log(JunFeedbackPass());

        public static string JunFeedbackPass()
        {
            Report.Clear();
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != Z2ScenePath) scene = EditorSceneManager.OpenScene(Z2ScenePath, OpenSceneMode.Single);

            var c = new Ctx { Scene = scene };
            FeedbackContext(c);

            PendingTextures.Clear();
            FeedbackArt();
            ImportPending();

            UndergroundFlow under = All<UndergroundFlow>(c).FirstOrDefault();
            if (under == null) Report.AppendLine("UndergroundFlow를 못 찾았다. 엘리베이터·B2·엔딩 연결을 건너뛴다.");
            else
            {
                FeedbackLiftScare(c, under);
                FeedbackLiftPanel(c, under);
                FeedbackHoldingLamps(c, under);
                FeedbackHiddenEnding(c, under);
            }
            FeedbackHints(c);
            UnifyWallSkins(c, c.Level);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Report.AppendLine(ArtPolicyCheck.Report(scene));
            Report.Insert(0, "JUN RealHyunzun_Main 12-07 플레이 피드백 완료\n");
            return Report.ToString();
        }

        private static void FeedbackContext(Ctx c)
        {
            c.Player = Find(c.Scene, "Left/Map Player");
            c.PlayerBody = c.Player.GetComponent<Rigidbody2D>();
            c.View = Find(c.Scene, "Left/Raycast Renderer").GetComponent<RaycastRenderer2D>();

            Transform level = Find(c.Scene, "Left/" + LevelName).transform;
            Transform old = level.Find(FeedbackRootName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            Transform root = Go(FeedbackRootName, level, Vector2.zero).transform;
            c.Level = root;
            c.Props = Go("Props", root, Vector2.zero).transform;
            c.Decor = c.Props;
            c.Lights = Go("Lights", root, Vector2.zero).transform;
            c.HallLights = c.Lights;
            c.Points = Go("Points", root, Vector2.zero).transform;
            c.Triggers = Go("Triggers", root, Vector2.zero).transform;
            c.Temp = c.Props;
        }

        private static T Named<T>(Ctx c, string name) where T : Component =>
            All<T>(c).FirstOrDefault(t => t.name == name || t.name == name + PolishMark);

        #region 그림 (엘리베이터 버튼판)

        // 버튼판: 0.4 × 0.62 m 솔 자국 난 스테인리스 판 (100픽셀/m). 위에 층 표시 창, 가운데 1 · B1 · B2 버튼, 아래 비상 호출 버튼.
        // 버튼은 사진 결 판 위에 턱(Relief)으로 올린 둥근 판이고, 글씨는 새긴 자국처럼 어둡게만 눌렀다. 외곽선 없음.
        internal const string LiftPanelTex = "lift_panel_b2", LiftButtonLitTex = "lift_button_b2_lit";
        private const int LiftPanelW = 40, LiftPanelH = 62;
        private static readonly (string label, int y)[] LiftButtons = { ("1", 41), ("B1", 31), ("B2", 21) };
        private const int LiftButtonX = 27;

        private static void FeedbackArt()
        {
            PixelCanvas p = PhotoSurface(LiftPanelW, LiftPanelH, Mat.Metal, Rgb(150, 152, 150), 9201, 0.75f, 0.15f);
            // 솔 자국: 가로로 아주 옅은 줄
            for (int y = 0; y < LiftPanelH; y += 2) ShadeRect(p, 0, y, LiftPanelW, 1, 0.97f + 0.02f * p.Rand());
            Relief(p, 0, 0, LiftPanelW, LiftPanelH, false, 0.14f);
            Relief(p, 2, 2, LiftPanelW - 4, LiftPanelH - 4, true, 0.06f);

            // 층 표시 창 (꺼진 붉은 숫자)
            PhotoRect(p, 9, 49, 22, 9, Mat.Plastic, Rgb(30, 24, 22), 9202, 0.4f);
            Relief(p, 9, 49, 22, 9, true, 0.18f);
            p.TextCentered(20, 51, "1", Rgb(150, 52, 38), 0.8f);

            Color32 ring = Rgb(112, 114, 112), face = Rgb(184, 186, 180), engrave = Rgb(58, 58, 56);
            foreach (var (label, y) in LiftButtons)
            {
                // 둥근 버튼: 둘레 턱 + 가운데 판. 빛은 왼쪽 위.
                for (int j = -5; j <= 5; j++)
                for (int i = -5; i <= 5; i++)
                {
                    float d = Mathf.Sqrt(i * i + j * j);
                    if (d > 4.6f) continue;
                    int x = LiftButtonX + i, yy = y + j;
                    Color32 baseC = p.Get(x, yy);
                    Color32 target = d > 3.3f ? ring : face;
                    float k = d > 3.3f ? (i - j < 0 ? 1.12f : 0.82f) : (i - j < 0 ? 0.95f : 1.05f);
                    p.Set(x, yy, new Color32(Byte8(Mathf.Lerp(baseC.r, target.r, 0.85f) * k), Byte8(Mathf.Lerp(baseC.g, target.g, 0.85f) * k),
                        Byte8(Mathf.Lerp(baseC.b, target.b, 0.85f) * k), 255));
                }
                p.Text(8, y - 2, label, engrave, 0.85f);
            }
            // B2 버튼 둘레에 손때
            p.Stain(LiftButtonX, 21, 6.5f, Rgb(92, 86, 74), 0.25f);

            // 비상 호출 버튼 (바랜 노랑)과 열쇠 구멍
            PhotoRect(p, 23, 7, 9, 7, Mat.Plastic, Rgb(168, 140, 64), 9203, 0.5f);
            Relief(p, 23, 7, 9, 7, false, 0.16f);
            PhotoRect(p, 10, 8, 3, 5, Mat.Metal, Rgb(40, 40, 38), 9204, 0.3f);
            // 나사 넷
            foreach (var (sx, sy) in new[] { (3, 3), (36, 3), (3, 58), (36, 58) })
            {
                p.Scale(sx, sy, 0.6f);
                p.Scale(sx + 1, sy + 1, 1.15f);
            }
            GrimeUp(p, 0.22f);
            Soften(p, 0.15f);
            SaveRaw(p, LiftPanelTex);

            // 불 들어온 B2 버튼 (12×12): 젖빛 플라스틱 안에서 번지는 주황 불빛
            PixelCanvas lit = PhotoSurface(12, 12, Mat.Plastic, Rgb(232, 150, 70), 9205, 0.35f, 0.1f);
            for (int j = 0; j < 12; j++)
            for (int i = 0; i < 12; i++)
            {
                float d = Mathf.Sqrt((i - 5.5f) * (i - 5.5f) + (j - 5.5f) * (j - 5.5f));
                if (d > 5.9f) lit.Set(i, j, Rgb(112, 114, 112));
                else lit.Scale(i, j, Mathf.Lerp(1.25f, 0.85f, d / 5.9f));
            }
            lit.TextCentered(6, 4, "B2", Rgb(120, 54, 24), 0.85f);
            Soften(lit, 0.2f);
            SaveRaw(lit, LiftButtonLitTex);
        }

        #endregion

        #region 엘리베이터 (멈추는 연출, 버튼판)

        private static void FeedbackLiftScare(Ctx c, UndergroundFlow under)
        {
            if (!under.TryGetComponent(out LiftStallScare _)) under.gameObject.AddComponent<LiftStallScare>();
            // 화면 밖 연출 (손가락, 머리 없는 몸, 깨지는 화면). 씬에 하나만 둔다.
            foreach (ScreenBreak old in All<ScreenBreak>(c).ToList())
                if (!Ours(c, old)) Object.DestroyImmediate(old.gameObject);
            string screen = HorrorScreenSetup.Build(c.Level);
            Report.AppendLine("엘리베이터: B2 버튼을 누르면 내려가다 멈추고, 어둠 속에서 머리 위 철판을 더듬다가 떨어지듯 내려간다 (LiftStallScare). " + screen);
        }

        private static void FeedbackLiftPanel(Ctx c, UndergroundFlow under)
        {
            // 칸 = 설계 x 47..49, y -16..-14. 뒷벽(북쪽) 면은 y = -16, 문은 남쪽. 손잡이는 가운데(x 48) 0.88 m.
            const float x = 47.38f, wall = -16f, w = 0.4f, h = 0.62f, bottom = 0.98f, depth = 0.035f;
            Transform g = Group(c, "Elevator Button Panel (B2, 입체)", x, wall, FaceS);
            Texture2D panel = T(LiftPanelTex), side = PropTex("metal_top") ?? PropTex("metal_dark");
            Box(g, "Box_Panel", 0f, depth * 0.5f, w, depth, bottom, h, MetalC, panel, side, side, side);

            // B2 버튼 위치 (그림 좌표 → m). 앞면 그림은 보는 쪽에서 왼쪽이 그림 왼쪽이라, 남쪽을 보는 묶음의 지역 x와는 반대다.
            float bx = -((LiftButtonX + 0.5f) / LiftPanelW * w - w * 0.5f);
            float by = bottom + (21 + 0.5f) / LiftPanelH * h;
            GameObject glow = Go("Lift B2 Glow (버튼 불빛)", g, Vector2.zero);
            glow.transform.localPosition = Vector3.zero;
            glow.transform.localRotation = Quaternion.identity;
            Box(glow.transform, "Box_LitButton", bx, depth + 0.004f, 0.11f, 0.008f, by - 0.055f, 0.11f, MetalC, T(LiftButtonLitTex), side, side, side);
            GameObject lightGo = new("Light");
            lightGo.transform.SetParent(glow.transform, false);
            lightGo.transform.localPosition = new Vector3(bx / Mpu, 0.25f, 0f);
            var light = lightGo.AddComponent<RaycastLight2D>();
            S(light, "brightness", 0.38f);
            S(light, "radius", 0.75f);
            SArray(under, "liftButtonGlow", new List<Object> { glow });

            // 예전 버튼판 (서쪽 벽에 붙은 작은 그림)은 끈다
            int retired = 0;
            foreach (RaycastWallDecoration2D d in All<RaycastWallDecoration2D>(c))
                if (d.name == "Elevator Panel (B2)" && d.gameObject.activeSelf)
                {
                    Retire(d.gameObject);
                    retired++;
                }

            // 누르는 자리를 버튼판 앞으로
            UseSpot spot = Named<UseSpot>(c, "Use · 엘리베이터 B2 버튼");
            if (spot != null)
            {
                spot.transform.position = P(x, wall + 0.42f);
                S(spot, "reach", 1.15f);
                S(spot, "prompt", "B2 버튼 누르기");
                S(spot, "missingFlagMessage", "문이 아직 열려 있다.");
            }
            Report.AppendLine($"엘리베이터 버튼판: 칸 안 뒷벽(들어서면 정면) 왼쪽에 0.4×0.62 m 입체 버튼판을 달았다 (높이 {bottom:0.00}~{bottom + h:0.00} m). " +
                              $"문이 닫히면 B2 버튼에 주황 불이 들어오고 삑 소리가 난다. 예전 그림 {retired}장을 껐다." +
                              (spot == null ? " B2 버튼 자리(UseSpot)를 못 찾았다." : " 누르는 자리를 버튼판 앞으로 옮겼다."));
        }

        #endregion

        #region B2 마지막 추격 (수용 구역 복도 등)

        private static void FeedbackHoldingLamps(Ctx c, UndergroundFlow under)
        {
            // 수용 구역 복도와 수용실 넷 (설계 x 116..127, y -38..-27). 회수 통로 유도등은 뺀다 (침입 때 켜는 등).
            var lamps = All<RaycastLight2D>(c).Where(l =>
            {
                if (!l.gameObject.activeInHierarchy || l.name.Contains("Guide Light")) return false;
                Vector2 d = PD(l.transform.position);
                return d.x >= 116f && d.x <= 127f && d.y >= -38f && d.y <= -27f;
            }).Select(l => l.gameObject).ToList();
            SArray(under, "holdingLamps", lamps.Cast<Object>().ToList());
            S(under, "cellBangs", 3);
            S(under, "breachStare", 1.8f);
            Report.AppendLine($"B2 마지막 추격: 수용 구역 안쪽 끝에 닿으면 전실 문이 닫히고 복도 등 {lamps.Count}개 ({string.Join(", ", lamps.Select(l => l.name))})가 " +
                              "깜빡이다 꺼지고 바탕 밝기도 0.1로 내려간다. 어둠 속에서 수용실 C 문을 안에서 세 번 치고, 문이 터지는 순간 등이 켜지며 07이 문간 앞 복도에 서서 1.8초 노려본 뒤 달려든다.");
        }

        #endregion

        #region 히든 엔딩

        private static readonly string[] BreakerLabels = { "조명", "환기", "주 전원", "예비 회로" };

        private static void FeedbackHiddenEnding(Ctx c, UndergroundFlow under)
        {
            var so = new SerializedObject(under);
            SerializedProperty breakers = so.FindProperty("breakers");
            int labeled = 0;
            for (int i = 0; i < breakers.arraySize; i++)
            {
                if (breakers.GetArrayElementAtIndex(i).objectReferenceValue is not BreakerSwitch b) continue;
                S(b, "label", BreakerLabels[Mathf.Clamp(b.Number - 1, 0, 3)]);
                labeled++;
            }

            UseSpot lever = Named<UseSpot>(c, "Use · 비상 정지 레버");
            if (lever != null)
                S(lever, "missingFlagMessage", "주 전원이 살아 있어 레버가 걸려 있다. 분전반에서 주 전원을 먼저 내려야 할 것 같다.");
            Transform leverBody = Named<Transform>(c, "Emergency Stop Lever (비상 정지 레버)");
            if (leverBody != null) S(under, "stopLever", leverBody);

            // 07이 왔다 가는 곳: 설비 통로 동쪽 (내부 조종실 쪽). 문간 바깥에 깜빡이는 등.
            Transform leave = Point(c.Points, "Hidden Ending Leave (07이 왔다 가는 곳, 설비 통로)", 125.2f, -21.0f);
            S(under, "hiddenLeave", leave);
            GameObject doorLight = Lamp(c.Lights, 121.5f, -19.95f, 0.9f, 2.2f, false, false, name: "Hidden Ending Door Light (설비실 문간 등)");
            S(under, "hiddenDoorLight", doorLight);

            Report.AppendLine($"히든 엔딩: 분전반 차단기 {labeled}개에 이름표(1 조명 · 2 환기 · 3 주 전원 · 4 예비 회로)를 달았다. " +
                              "3번(주 전원)을 내리면 예비 전원으로 넘어가며 잠시 뒤 비상 정지 레버 걸쇠가 빠지는 소리가 난다. 그 전에 레버를 당기면 '주 전원을 먼저 내려야 할 것 같다'고 뜬다. " +
                              "레버를 당기면 불이 하나씩 꺼지고, 문간 등이 깜빡이는 가운데 설비 통로에서 07이 걸어와 열린 문간에 서서 들여다보다 돌아간다." +
                              (lever == null ? " 레버 자리(UseSpot)를 못 찾았다." : "") + (leverBody == null ? " 레버 몸체를 못 찾았다." : ""));
        }

        #endregion

        #region 헤맬 때 혼잣말

        private static StuckHints.Hint Hint(string name, float seconds, string text, params Rect[] areas) =>
            new() { name = name, seconds = seconds, text = text, areas = areas, showSeconds = 5.5f };

        private static void FeedbackHints(Ctx c)
        {
            HospitalFlow flow = All<HospitalFlow>(c).FirstOrDefault();
            var hints = new List<StuckHints.Hint>();
            var lines = new List<string>();
            void Add(StuckHints.Hint h, string where)
            {
                hints.Add(h);
                lines.Add($"  · {where}: {h.seconds:0}초 → \"{h.text}\"" + (h.repeatAfter > 0f ? $" (못 풀면 {h.repeatAfter:0}초 뒤 한 번 더)" : ""));
            }

            // 1. 도입부 관리실: 숫자판 앞에서 번호를 못 찾을 때 (사용자 문구 그대로)
            var h1 = Hint("도입부 관리실 (숫자판)", 30f, "문 앞에 문 번호가 써있었던거 같다.", URect(13f, 15f, 16f, 18f));
            h1.untilFlag = "hall_unlocked";
            h1.repeatAfter = 45f;
            Add(h1, "도입부 관리실 안 (숫자판 방, 홀 문이 열리기 전까지)");

            // 2. 도입부 관리실 앞: 문이 안에서 걸려 있을 때
            var h2 = Hint("도입부 관리실 앞 (잠긴 문)", 25f, "관리실 문이 안쪽에서 걸려 있다. 탈의실에서 본 환풍구가 이쪽으로 이어질지도 모른다.",
                URect(11f, 12f, 12f, 18f), URect(12f, 12f, 16f, 13f));
            h2.untilFlag = "control_door_unlatched";
            h2.repeatAfter = 40f;
            Add(h2, "도입부 관리실 앞 통로 (관리실 문 걸쇠를 풀기 전까지)");

            // 3. 도입부 직원 전용 복도 끝 (메인 홀로 나가는 문)
            var h3 = Hint("도입부 메인 홀 문 앞", 40f, "이 문은 손으로 열리지 않는다. 관리실에 문을 여는 장치가 있을 것 같다.", URect(13f, 9f, 17f, 12f));
            h3.untilFlag = "hall_unlocked";
            Add(h3, "도입부 직원 전용 복도 동쪽 끝, 메인 홀로 나가는 문 앞 (홀 문이 열리기 전까지)");

            // 4·5. 1구역 환자 이송 통로 숫자판 두 곳
            var h4 = Hint("1구역 이송 통로 숫자판 (직원 전용 복도 쪽)", 30f, "숫자판이 달린 문이다. 번호는 원장실 어딘가에 적혀 있을 것 같다.", URect(23f, -9f, 25.6f, -6f));
            h4.untilFlag = "zone1_transfer_code_n";
            Add(h4, "1구역 직원 전용 복도 → 환자 이송 통로 숫자판 문 앞 (그 문을 열기 전까지)");
            var h5 = Hint("1구역 이송 통로 숫자판 (병동 입구 쪽)", 30f, "숫자판이 달린 문이다. 번호는 원장실 어딘가에 적혀 있을 것 같다.", URect(20f, 2.5f, 23.4f, 5f));
            h5.untilFlag = "zone1_transfer_code_s";
            Add(h5, "1구역 병동 입구 → 환자 이송 통로 숫자판 문 앞 (그 문을 열기 전까지)");

            // 6. 2구역 제한구역 통로: 엘리베이터 전실 문은 제어실 스위치로만 열린다
            UseSpot control = Named<UseSpot>(c, "Use · 제어실 스위치");
            var h6 = Hint("2구역 제한구역 통로 (원격 문)", 40f, "이 문은 여기서 열리지 않는다. 제어실에서 열 수 있을 것 같다.",
                URect(44f, -10f, 50f, -8f), URect(48f, -8f, 50f, 0f));
            h6.untilUsed = control;
            h6.untilFlag = "z2_control_switch";
            Add(h6, "2구역 제한구역 통로 (엘리베이터 전실 원격 문 앞, 제어실 스위치를 누르기 전까지)");

            // 7. 엘리베이터 칸: 문이 닫힌 뒤 B2를 안 누를 때
            UseSpot b2 = Named<UseSpot>(c, "Use · 엘리베이터 B2 버튼");
            var h7 = Hint("엘리베이터 칸 (B2 버튼)", 8f, "버튼판의 B2에 불이 들어와 있다. 눌러야 내려간다.", URect(47f, -16f, 49f, -13f));
            h7.onlyAfterFlag = UndergroundFlow.BoardedFlag;
            h7.untilUsed = b2;
            h7.repeatAfter = 15f;
            Add(h7, "2구역 엘리베이터 칸 안 (문이 닫힌 뒤, B2를 누르기 전까지)");

            // 8. B2 중앙 제어실: 수용 구역 문은 실험 관찰실 출입 장치로 연다
            StoryGate holding = Named<StoryGate>(c, "Door 수용 구역 (중앙 제어실 쪽)");
            var h8 = Hint("B2 중앙 제어실 (수용 구역 문)", 45f, "수용 구역 문은 여기서 열리지 않는다. 실험 관찰실 쪽에 출입 장치가 있었던 것 같다.",
                URect(106f, -37f, 114f, -29f));
            h8.untilFlag = "b2_holding_open";
            h8.untilUnlocked = holding;
            Add(h8, "B2 중앙 제어실 (수용 구역 잠금을 풀기 전까지)");

            // 9. 손으로 푸는 빗장 문마다 (도입부 제외): 빗장 쪽 문 앞 2칸 안에서 오래 머물면
            int bolts = 0;
            foreach (UseSpot u in All<UseSpot>(c))
            {
                if (!u.gameObject.activeInHierarchy || Ours(c, u)) continue;
                var uso = new SerializedObject(u);
                if (uso.FindProperty("hand").objectReferenceValue == null) continue;
                Vector2 d = PD(u.transform.position);
                if (d.x < 17f && d.y > 4f) continue; // 도입부
                if (u.name.Contains("비상 정지 레버")) continue; // 히든 엔딩은 숨긴다
                var hb = Hint("빗장 " + u.name, 25f, "빗장이 걸린 문이다. F를 길게 눌러 손으로 풀어야 한다. 손에 피가 모자라면 힘이 들어가지 않는다.",
                    URect(d.x - 1f, d.y - 1f, d.x + 1f, d.y + 1f));
                hb.untilUsed = u;
                hints.Add(hb);
                bolts++;
                lines.Add($"  · 빗장 문 ({d.x:0.#}, {d.y:0.#}) {u.name.Replace("Use · ", "")}: 25초 → \"{hb.text}\"");
            }

            GameObject host = Go("Stuck Hints (헤맬 때 혼잣말)", c.Level, Vector2.zero);
            var stuck = host.AddComponent<StuckHints>();
            stuck.Configure(c.PlayerBody, flow, hints.ToArray());
            EditorUtility.SetDirty(stuck);
            Report.AppendLine($"헤맬 때 혼잣말 {hints.Count}곳 (그 칸 안에 머문 시간을 더해 넘으면 화면 아래 한 줄. 풀면 다시 안 뜬다. 쫓기는 중·기록 읽는 중·환풍구 안에서는 세지 않는다):");
            foreach (string l in lines) Report.AppendLine(l);
            if (control == null) Report.AppendLine("  ! 제어실 스위치를 못 찾아 진행 표시(z2_control_switch)로만 멈춘다.");
            if (b2 == null) Report.AppendLine("  ! 엘리베이터 B2 버튼을 못 찾았다.");
            if (holding == null) Report.AppendLine("  ! 수용 구역 문(중앙 제어실 쪽)을 못 찾아 진행 표시(b2_holding_open)로만 멈춘다.");
        }

        #endregion

        #region 벽 타일 (바닥 구역에 맞춰 면마다)

        // 벽 칸은 그림이 하나뿐이라 두 방 사이 벽, 복도 둘레에 다른 구역 그림이 섞인다.
        // 방(문에서 끊김)마다 바닥 구역을 정하고(작은 방은 가장 많은 바닥, 큰 곳은 칸마다 제 바닥), 그 방을 보는 벽 면은 모두 그 구역의 벽 그림(IF_X → IW_X)으로 덮는다.
        // 도입부(설계 x 0..16, y 5..17)와 실내 정원, 셔터는 건드리지 않는다. 씬의 RaycastWallFaceSkin2D는 하나만 남긴다 (host에).
        private static void UnifyWallSkins(Ctx c, Transform host)
        {
            var so = new SerializedObject(c.View);
            var wallTM = so.FindProperty("wallTilemap").objectReferenceValue as Tilemap;
            var floorTM = so.FindProperty("floorTilemap").objectReferenceValue as Tilemap;
            var texOf = new Dictionary<TileBase, Texture2D>();
            var wallTexByZone = new Dictionary<string, Texture2D>();
            SerializedProperty list = so.FindProperty("wallTextures");
            for (int i = 0; i < list.arraySize; i++)
            {
                SerializedProperty e = list.GetArrayElementAtIndex(i);
                if (e.FindPropertyRelative("tile").objectReferenceValue is not TileBase tile ||
                    e.FindPropertyRelative("texture").objectReferenceValue is not Texture2D tex) continue;
                texOf[tile] = tex;
                if (tile.name.StartsWith("IW_")) wallTexByZone[tile.name.Substring(3)] = tex;
            }
            string Zone(Vector2Int p)
            {
                TileBase t = floorTM.GetTile((Vector3Int)p);
                return t != null && t.name.StartsWith("IF_") ? t.name.Substring(3) : null;
            }

            var doors = new HashSet<Vector2Int>();
            foreach (RaycastDoor2D door in All<RaycastDoor2D>(c))
            {
                Vector3Int cell = wallTM.WorldToCell(door.transform.position);
                doors.Add(new Vector2Int(cell.x, cell.y));
            }
            bool Floor(Vector2Int p) => floorTM.HasTile((Vector3Int)p) && !wallTM.HasTile((Vector3Int)p);
            bool Intro(Vector2Int p)
            {
                float dy = Top - p.y; // 설계 칸 y
                return p.x <= 16 && dy >= 5f && dy <= 17f;
            }

            // 칸 → 방 이름 (AreaNames의 칸 사각형)
            var areaRects = new List<(RectInt cells, string name)>();
            AreaNames names = All<AreaNames>(c).FirstOrDefault();
            if (names != null)
            {
                SerializedProperty areas = new SerializedObject(names).FindProperty("areas");
                for (int i = 0; i < areas.arraySize; i++)
                {
                    SerializedProperty e = areas.GetArrayElementAtIndex(i);
                    areaRects.Add((e.FindPropertyRelative("cells").rectIntValue, e.FindPropertyRelative("name").stringValue));
                }
            }
            string AreaOf(Vector2Int p)
            {
                foreach (var (cells, name) in areaRects)
                    if (cells.Contains(p)) return name;
                return null;
            }

            Vector2Int[] dirs = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };
            int[] faceOf = { 1, 0, 3, 2 };
            var table = new Dictionary<Vector3Int, Texture2D>();
            var seen = new HashSet<Vector2Int>();
            int rooms = 0;

            void Skin(Vector2Int q, string zone)
            {
                if (zone == null || zone == "Garden" || !wallTexByZone.TryGetValue(zone, out Texture2D want)) return;
                for (int k = 0; k < 4; k++)
                {
                    Vector2Int w = q + dirs[k];
                    TileBase tile = wallTM.GetTile((Vector3Int)w);
                    if (tile == null || !texOf.TryGetValue(tile, out Texture2D tex)) continue;
                    if (tex.name.Contains("shutter") || tile.name.Contains("Shutter")) continue;
                    var key = new Vector3Int(w.x, w.y, faceOf[k]);
                    if (tex == want) table.Remove(key);
                    else table[key] = want;
                }
            }

            foreach (Vector3Int p3 in floorTM.cellBounds.allPositionsWithin)
            {
                var start = new Vector2Int(p3.x, p3.y);
                if (seen.Contains(start) || doors.Contains(start) || !Floor(start)) continue;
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
                var own = cells.Where(q => !Intro(q)).ToList();
                if (own.Count == 0) continue;
                if (cells.Count <= 60)
                {
                    string zone = own.Select(Zone).Where(z => z != null).GroupBy(z => z).OrderByDescending(g => g.Count()).Select(g => g.Key).FirstOrDefault();
                    foreach (Vector2Int q in own) Skin(q, zone);
                }
                else
                    // 큰 곳(복도·홀이 이어진 곳): 방 이름(AreaNames)이 붙은 칸은 그 이름 안에서 가장 많은 바닥으로, 이름 없는 칸은 제 바닥으로.
                    foreach (var group in own.GroupBy(q => AreaOf(q) ?? $"#{q.x},{q.y}"))
                    {
                        string zone = group.Select(Zone).Where(z => z != null).GroupBy(z => z).OrderByDescending(g => g.Count()).Select(g => g.Key).FirstOrDefault();
                        foreach (Vector2Int q in group) Skin(q, zone);
                    }
            }
            // 문 칸 둘레 (문틀 옆 벽 면)는 문 칸의 바닥 구역을 따른다
            foreach (Vector2Int d in doors)
                if (!Intro(d) && floorTM.HasTile((Vector3Int)d)) Skin(d, Zone(d));

            foreach (RaycastWallFaceSkin2D old in All<RaycastWallFaceSkin2D>(c).ToList())
                Object.DestroyImmediate(old);
            Texture2D[] textures = table.Values.Distinct().ToArray();
            Vector3Int[] faces = table.Keys.ToArray();
            int[] index = faces.Select(f => System.Array.IndexOf(textures, table[f])).ToArray();
            var skin = host.gameObject.AddComponent<RaycastWallFaceSkin2D>();
            skin.Set(textures, faces, index);
            EditorUtility.SetDirty(skin);
            Report.AppendLine($"벽 타일: 방 {rooms}곳의 벽 면을 그 방 바닥 구역의 벽 그림으로 맞췄다 (면 {faces.Length}개를 덮음, 도입부·실내 정원·셔터 제외). " +
                              "예전 'Polish Pass' 면 표는 지우고 이것 하나만 남겼다.");
        }

        #endregion
    }
}
