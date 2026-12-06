using Hyunwoo._Scripts.RenderObjects;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 메인 홀을 다시 꾸민 것 (2026-12-05 사용자 요청). 그림은 IntroBuilder.HallDressArt.cs.
    // - 접수대: 높고 막혀 있던 ㄷ자 카운터를 낮은 일자 접수대로 바꿨다. 동쪽 끝이 트여 있어 안으로 들어갈 수 있다.
    // - 뒷벽: 무늬목 판에 '비상종합병원' 입체 글자 (RaisedLetters).
    // - 화장실: 칸막이 칸 셋(안에서 잠김), 남자 화장실은 소변기 셋, 세면대 둘과 거울은 겹치지 않게 칸마다 하나씩.
    // - 정문: 종이·사슬을 떼고 자동 유리문으로. 양옆 남쪽 벽에 창을 이어 단다.
    // 크기는 모두 m (맵 한 칸 = 2.1 m, 벽 높이 2.1 m, 눈높이 1.05 m).
    public static partial class IntroBuilder
    {
        // 설계 축(동 = +x, 남 = +y)에 맞춘 상자. 묶음 g는 FaceN으로 (gx, gy)에 둔다.
        // north/south는 그 쪽을 보는 면, eastWest는 양옆 면.
        private static RaycastBox2D AxisBox(Transform g, Vector2 origin, string name, float x0, float y0, float x1, float y1, float bottom, float h,
            Color32 color, Texture2D north, Texture2D south, Texture2D eastWest, Texture2D top)
        {
            float cx = ((x0 + x1) * 0.5f - origin.x) * Mpu;
            float cy = -((y0 + y1) * 0.5f - origin.y) * Mpu;
            return Box(g, name, cx, cy, Mathf.Abs(x1 - x0) * Mpu, Mathf.Abs(y1 - y0) * Mpu, bottom, h, color, north, south, eastWest, top);
        }

        #region 접수대와 병원 이름

        private static void BuildReception(Ctx c)
        {
            Texture2D front = T("rcp_front"), back = T("rcp_back"), top = T("rcp_top"), wood = T("rcp_wood");
            Color32 ivory = new(196, 190, 174, 255);

            // 일자 접수대 (6 m × 1 m). 손님 쪽 턱 0.875 m, 직원 작업대 0.73 m. 로컬 +y = 남쪽(대기석), +x = 서쪽.
            const float deskX = 24.5f, deskY = 7.4f;
            Transform desk = Group(c, "Reception Desk (원무과 접수대)", deskX, deskY, FaceS);
            for (int i = 0; i < 3; i++)
                Box(desk, "Box_Front" + (i + 1), (i - 1) * 2.0f, 0.355f, 2.0f, 0.29f, 0f, 0.84f, ivory, front, back, back, top);
            Box(desk, "Box_Ledge", 0f, 0.37f, 6.06f, 0.33f, 0.84f, 0.035f, ivory, top, top, top, top);
            Box(desk, "Box_WorkTop", 0f, -0.12f, 6.0f, 0.66f, 0.70f, 0.03f, ivory, wood, wood, wood, wood);
            // 양 끝 옆판과 서랍장 셋 (서랍은 직원 쪽을 본다)
            Box(desk, "Box_GableW", 2.99f, -0.06f, 0.04f, 0.78f, 0f, 0.73f, ivory, back, back, back, top);
            Box(desk, "Box_GableE", -2.99f, -0.06f, 0.04f, 0.78f, 0f, 0.73f, ivory, back, back, back, top);
            foreach (float lx in new[] { 2.45f, 0.4f, -1.6f })
                Box(desk, "Box_Drawers", lx, -0.15f, 0.42f, 0.55f, 0f, 0.68f, MetalC, back, PropTex("desk_drawers"), PropTex("desk_side"), wood);
            Solid(desk, 6.1f, 1.0f, 0f, 0.04f);
            Carve(desk.gameObject, 6.1f, 1.0f);

            // 작업대 위 (직원 쪽에서 앞): 모니터 셋, 전화, 서류, 바인더, 머그잔
            DeskThings(c, deskX, 7.343f, FaceN, 0.73f, (Thing.Pc, 1.95f), (Thing.Pc, 0.05f), (Thing.PcOff, -1.95f), (Thing.Phone, 0.95f),
                (Thing.Papers, -0.9f), (Thing.Mug, 2.55f), (Thing.Binders, -2.6f));
            // 카드 단말기와 영수증 인쇄기 (손님 쪽 턱 안쪽)
            Transform pay = Group(c, "Card Terminal (카드 단말기)", 23.62f, 7.47f, FaceS);
            Box(pay, "Box_Terminal", 0f, 0f, 0.09f, 0.18f, 0.875f, 0.05f, DarkC, PropTex("metal_dark"), PropTex("metal_dark"), PropTex("metal_dark"),
                PropTex("metal_dark"));
            Box(pay, "Box_Printer", -0.25f, -0.05f, 0.16f, 0.2f, 0.73f, 0.13f, DarkC, PropTex("metal_dark"), PropTex("metal_dark"), PropTex("metal_dark"),
                PropTex("metal_dark"));
            for (int i = 0; i < 3; i++) Chair(c, deskX + (1 - i) * 0.93f + 0.05f, 6.93f, FaceS + (i == 1 ? 18f : 0f));
            // 접수 서류 (기록물)는 손님 쪽 턱 위
            Paper(c, c.Records.Hospital.Reception, 24.35f, 7.576f, 0.88f, "paper_memo", Sheet, 100f);

            // 창구 위 천장에 매단 '접수 · 수납' 안내판 (양면)
            HangingSign(c, "Hanging Sign (접수 · 수납)", T("sign_hang_desk"), deskX, 7.9f, FaceS, 1.25f);

            // 뒷벽: 서류함 둘, 복합기, 바인더 책장, 시계
            F(c, RaycastPropKind.FileCabinet, 22.72f, 6.2f, FaceS, "Reception Files");
            F(c, RaycastPropKind.FileCabinet, 23.2f, 6.2f, FaceS, "Reception Files");
            Transform copier = Group(c, "Copier (복합기)", 26.0f, 6.18f, FaceS);
            Box(copier, "Box_Body", 0f, 0f, 0.6f, 0.62f, 0f, 1.0f, MetalC, T("copier_front"), back, back, T("copier_top"));
            Box(copier, "Box_Tray", 0.36f, 0.02f, 0.14f, 0.3f, 0.62f, 0.02f, MetalC, back, back, back, T("paper_stack"));
            Solid(copier, 0.62f, 0.64f);
            Carve(copier.gameObject, 0.62f, 0.64f);
            Bin(c, 26.5f, 6.25f, 0f, false);
            Bookcase(c, Case.Binders, 27.35f, 6.22f, FaceS);
            Decor(c, SeonhoArt("clock"), 26, 5, 'S', 0.1f, 0.78f, 0.15f, 0.15f);

            HospitalNameSign(c, 24.5f);
        }

        // 뒷벽의 무늬목 판과 그 위 '비상종합병원' 입체 글자. 글자는 판에서 1.2 cm 띄워 단 두께 5 cm 스테인리스.
        private static void HospitalNameSign(Ctx c, float centerX)
        {
            Transform wall = Group(c, "Hospital Name Wall (" + HospitalName + " 간판)", centerX, 6.0f, FaceS);
            const float panelT = 0.025f;
            Box(wall, "Box_Veneer", 0f, panelT * 0.5f, 3.8f, panelT, 0f, Mpu, new Color32(118, 84, 58, 255), T("veneer_wall"), T("veneer_wall"),
                T("rcp_back"), T("rcp_back"));

            bool[] mask = ReadMask(HospitalNameMask, out int w, out int h);
            Texture2D letters = T("name_letters");
            if (mask == null || letters == null)
            {
                Report.AppendLine("병원 이름 간판: 글자 모양이나 텍스처가 없어 판만 달았다.");
                return;
            }
            const float pixel = 0.02f; // 글자 높이 24칸 = 0.48 m, 폭 163칸 = 3.26 m (판 3.8 m)
            GameObject sign = Go("Raised Letters (" + HospitalName + ")", wall, (Vector2)wall.position + (Vector2)wall.up * (panelT / Mpu), wall.eulerAngles.z);
            var mesh = sign.AddComponent<RaycastMesh2D>();
            mesh.Texture = letters;
            var raised = sign.AddComponent<RaisedLetters>();
            raised.Setup(w, mask, pixel, 0.05f, 1.36f, 0.012f);
            raised.Bake();
            UnityEditor.EditorUtility.SetDirty(raised);

            // 간판을 위에서 비추는 등 (등기구 없이 빛만). 홀 불이 켜질 때 같이 켜진다.
            Lamp(c.HallLights, centerX, 6.35f, 0.34f, 2.0f, false, false, name: "Sign Wash Light (병원 이름)");
        }

        // 천장에서 줄 두 가닥으로 매단 양면 안내판. 아래끝 1.8 m.
        private static void HangingSign(Ctx c, string name, Texture2D face, float x, float y, float angle, float widthM)
        {
            if (face == null) return;
            float h = widthM * face.height / face.width;
            Transform g = Group(c, name, x, y, angle);
            Texture2D edge = PropTex("metal_dark");
            Box(g, "Box_Sign", 0f, 0f, widthM, 0.03f, 1.8f, h, new Color32(38, 62, 102, 255), face, face, edge, edge);
            foreach (float lx in new[] { -widthM * 0.4f, widthM * 0.4f })
                Box(g, "Box_Wire", lx, 0f, 0.008f, 0.008f, 1.8f + h, Mpu - 1.8f - h, DarkC, edge, edge, edge, edge);
        }

        #endregion

        #region 화장실

        // 남자 화장실 (x 29~31, y 11~14)과 여자 화장실 (x 32~34). 문은 북쪽 벽 왼쪽 칸 (29,10), (32,10).
        private static void BuildRestroom(Ctx c, bool men)
        {
            string tag = men ? "남" : "여";
            float x0 = men ? 29f : 32f, x1 = x0 + 2f;
            const float yA = 11.9f, yB = 14f;
            const int stalls = 3;
            float depth = 1.5f / Mpu;
            // 칸은 남자 화장실은 서쪽 벽, 여자 화장실은 동쪽 벽을 따라 선다. 세면대는 맞은편 벽 문 가까이.
            float wallX = men ? x0 : x1, inward = men ? 1f : -1f, frontX = wallX + inward * depth;
            float sinkWallX = men ? x1 : x0;
            float sinkFace = men ? FaceW : FaceE;
            float stallFace = men ? FaceE : FaceW;

            Texture2D side = T("stall_side"), stallFront = T("stall_front"), ceramic = T("ceramic_white"), steel = PropTex("metal_top");
            Color32 hpl = new(168, 166, 156, 255), white = new(212, 210, 202, 255);

            // ── 칸막이 칸 셋 ──
            var rowCenter = new Vector2((wallX + frontX) * 0.5f, (yA + yB) * 0.5f);
            Transform row = Group(c, "Toilet Stalls (" + tag + ")", rowCenter.x, rowCenter.y, FaceN);
            float stallW = (yB - yA) / stalls;
            float panelX0 = Mathf.Min(wallX, frontX), panelX1 = Mathf.Max(wallX, frontX);
            const float t = 0.025f / Mpu / 2f; // 판 두께 반
            for (int i = 0; i < stalls; i++)
            {
                float y = yA + i * stallW;
                AxisBox(row, rowCenter, "Box_Side" + i, panelX0, y - t, panelX1, y + t, 0.15f, 1.85f, hpl, side, side, side, side);
                AxisBox(row, rowCenter, "Box_Front" + i, frontX - t, y + t, frontX + t, y + stallW - t, 0.15f, 1.85f, hpl, side, side, stallFront, side);
                // 칸 안 변기 (아래 틈으로 밑동이 보인다)
                Transform toilet = Group(c, "Toilet (" + tag + " " + (i + 1) + ")", wallX, y + stallW * 0.5f, stallFace, row);
                Box(toilet, "Box_Tank", 0f, 0.1f, 0.42f, 0.18f, 0.42f, 0.36f, white, ceramic, ceramic, ceramic, ceramic);
                Box(toilet, "Box_Bowl", 0f, 0.42f, 0.36f, 0.5f, 0f, 0.4f, white, ceramic, ceramic, ceramic, ceramic);
                // 문은 안에서 잠겨 있다
                UseSpot spot = Use(c, "화장실 칸 (" + tag + " " + (i + 1) + ")", frontX + inward * 0.1f, y + stallW * 0.62f, "문 열기", null, 0.9f,
                    new[] { "wc_stall_open" });
                S(spot, "missingFlagMessage", "잠겨 있다.");
                S(spot, "oneShot", false);
            }
            Solid(row, depth * Mpu, (yB - yA) * Mpu);
            Carve(row.gameObject, depth * Mpu, (yB - yA) * Mpu);

            // ── 세면대 (하부장 + 도기 세면볼 둘, 꼭지, 칸마다 거울 하나) ──
            Transform vanity = Group(c, "Vanity (" + tag + " 세면대)", sinkWallX, 11.5f, sinkFace);
            Box(vanity, "Box_Cabinet", 0f, 0.275f, 1.9f, 0.55f, 0f, 0.82f, hpl, T("vanity_front"), T("vanity_front"), T("rcp_back"), T("vanity_top"));
            Box(vanity, "Box_Splash", 0f, 0.01f, 1.9f, 0.02f, 0.82f, 0.1f, hpl, T("vanity_top"), T("vanity_top"), T("vanity_top"), T("vanity_top"));
            foreach (float lx in new[] { -0.48f, 0.48f })
            {
                Box(vanity, "Box_Tap", lx, 0.07f, 0.05f, 0.05f, 0.82f, 0.2f, MetalC, steel, steel, steel, steel);
                Box(vanity, "Box_Spout", lx, 0.13f, 0.04f, 0.1f, 0.98f, 0.035f, MetalC, steel, steel, steel, steel);
                // 여자 화장실의 오른쪽 거울은 원선호가 그린 깨진 거울
                Texture2D glass = !men && lx > 0f && SeonhoArt("mirror_broken") != null ? SeonhoArt("mirror_broken") : T("mirror_wc");
                Box(vanity, "Box_Mirror", lx, 0.008f, 0.46f, 0.016f, 1.0f, 0.92f, MetalC, glass, steel, steel, steel);
            }
            Box(vanity, "Box_Soap", 0f, 0.05f, 0.1f, 0.08f, 1.02f, 0.18f, white, T("sanitizer_unit"), steel, steel, steel);
            Solid(vanity, 1.9f, 0.55f, 0f, 0.275f);
            Transform towel = Group(c, "Paper Towel (" + tag + ")", sinkWallX, 12.12f, sinkFace);
            Box(towel, "Box_Towel", 0f, 0.06f, 0.3f, 0.12f, 1.05f, 0.4f, MetalC, T("towel_front"), steel, steel, steel);
            Bin(c, sinkWallX - inward * 0.17f, 12.4f, 0f, false);

            if (men)
            {
                // ── 소변기 셋과 사이 가림판 (동쪽 벽) ──
                foreach (float y in new[] { 12.62f, 13.17f, 13.72f })
                {
                    Transform urinal = Group(c, "Urinal (소변기)", x1, y, FaceW);
                    Box(urinal, "Box_Body", 0f, 0.18f, 0.38f, 0.36f, 0.42f, 0.68f, white, T("urinal_front"), ceramic, ceramic, ceramic);
                    Box(urinal, "Box_Flush", 0f, 0.05f, 0.05f, 0.06f, 1.1f, 0.34f, MetalC, steel, steel, steel, steel);
                    Solid(urinal, 0.38f, 0.36f, 0f, 0.18f);
                }
                foreach (float y in new[] { 12.895f, 13.445f })
                {
                    Transform screen = Group(c, "Urinal Screen (가림판)", x1, y, FaceW);
                    Box(screen, "Box_Screen", 0f, 0.23f, 0.025f, 0.46f, 0.5f, 0.86f, hpl, side, side, side, side);
                }
            }
            else
            {
                // ── 기저귀 교환대 (접힌 것) ──
                Transform change = Group(c, "Baby Changing Table (기저귀 교환대)", x0, 12.85f, FaceE);
                Box(change, "Box_Unit", 0f, 0.06f, 0.86f, 0.12f, 0.78f, 0.56f, new Color32(204, 196, 178, 255), T("changing_front"), T("rcp_back"),
                    T("rcp_back"), T("rcp_back"));
            }

            // ── 북쪽 벽 (문 옆): 손 건조기, 비상 호출 ──
            int northCell = men ? 30 : 33;
            Transform dryer = Group(c, "Hand Dryer (" + tag + ")", northCell + 0.5f + (men ? -0.05f : 0.2f), 11.0f, FaceS);
            Box(dryer, "Box_Dryer", 0f, 0.1f, 0.28f, 0.2f, 1.1f, 0.38f, white, T("dryer_front"), ceramic, ceramic, ceramic);
            Decor(c, SeonhoArt("nurse_call"), northCell, 10, 'S', men ? -0.3f : -0.25f, 0.42f, 0.07f, 0.11f, null, "Nurse Call (" + tag + " 화장실)");

            Lamp(c.Lights, x0 + 1.0f, 12.4f, 0.3f, 1.5f, true, speed: 6f, name: "Restroom Lamp (" + tag + ")");
        }

        #endregion

        #region 정문과 창문

        // 남쪽 벽 가운데 (23,14)~(24,14)가 정문. 전원이 끊긴 자동 유리문이라 열리지 않는다.
        private static void BuildFrontEntrance(Ctx c)
        {
            Decor(c, T("door_auto_l"), 23, 14, 'N', 0f, 0f, 1.0f, 1.95f / Mpu, name: "Front Door (정문 자동문, 왼쪽)");
            Decor(c, T("door_auto_r"), 24, 14, 'N', 0f, 0f, 1.0f, 1.95f / Mpu, name: "Front Door (정문 자동문, 오른쪽)");
            Transform frame = Group(c, "Front Door Frame (정문 틀)", 24.0f, 14.0f, FaceN);
            Texture2D alu = T("alu_frame");
            Box(frame, "Box_Header", 0f, 0.075f, 4.32f, 0.15f, 1.95f, Mpu - 1.95f, MetalC, T("door_header"), alu, alu, alu);
            foreach (float lx in new[] { -2.13f, 2.13f })
                Box(frame, "Box_Jamb", lx, 0.04f, 0.07f, 0.08f, 0f, 1.95f, MetalC, alu, alu, alu, alu);
            UseSpot door = Use(c, "정문", 24.0f, 13.55f, "문 열기", null, 1.0f, new[] { "front_door_power" });
            S(door, "missingFlagMessage", "열리지 않는다.");
            S(door, "oneShot", false);

            HallWindows(c);

            // 정문 안쪽: 우산꽂이와 손소독제 받침대
            Transform umbrella = Group(c, "Umbrella Stand (우산꽂이)", 22.62f, 13.72f, FaceN);
            MeshProp(Child(umbrella, "Umbrella Stand Body", 0f, 0f), "mesh_umbrella_stand", LowPolyProp.Kind.Cylinder, new Vector3(0.3f, 0f, 0.55f), 0f,
                1f, 10, new Vector2(1f, 1f));
            Solid(umbrella, 0.3f, 0.3f);
            Transform sanitizer = Group(c, "Hand Sanitizer Stand (손소독제)", 25.42f, 13.62f, FaceN);
            Texture2D aluTex = T("alu_frame");
            Box(sanitizer, "Box_Base", 0f, 0f, 0.3f, 0.3f, 0f, 0.03f, MetalC, aluTex, aluTex, aluTex, aluTex);
            Box(sanitizer, "Box_Pole", 0f, 0f, 0.04f, 0.04f, 0.03f, 1.0f, MetalC, aluTex, aluTex, aluTex, aluTex);
            Box(sanitizer, "Box_Unit", 0f, 0.05f, 0.13f, 0.1f, 0.92f, 0.24f, new Color32(208, 208, 202, 255), T("sanitizer_unit"), aluTex, aluTex, aluTex);
            Solid(sanitizer, 0.3f, 0.3f);
        }

        // 정문 양옆 창 셋씩 (2026-12-06 다시 만듦). 예전에는 2.1 m 칸을 꽉 채운 유리가 벽 없이 이어져 띠처럼 보였다.
        // 이제 칸마다 유리 1.6 m × 1.3 m (창턱 0.85 m)를 가운데 두고 양옆에 벽을 남긴다.
        // 유리는 벽에 붙은 납작한 그림, 알루미늄 틀(위·아래·양옆 6 cm, 벽에서 7 cm 나옴)과 가운데 살, 돌 창턱은 상자다.
        // 하나는 가로 블라인드를 반쯤 내렸다. (19,14)는 예전 환풍구 자리였고 지금은 빈 벽이다.
        private const float HallGlassW = 1.6f, HallGlassH = 1.3f, HallGlassBottom = 0.85f;
        private const string HallWindowName = "Window (정문 옆 창)", HallWindowFrameName = "Window Frame (정문 옆 창틀)";

        private static readonly (int x, string tex)[] HallWindowCells =
        {
            (20, "window_night_b"), (21, "window_night_blind"), (22, "window_night"),
            (25, "window_night_b"), (26, "window_night"), (27, "window_night_blind")
        };

        private static void HallWindows(Ctx c)
        {
            Texture2D alu = T("alu_frame"), stone = T("sill_stone");
            const float bar = 0.06f, depth = 0.07f, top = HallGlassBottom + HallGlassH;
            foreach ((int x, string tex) in HallWindowCells)
            {
                Decor(c, T(tex), x, 14, 'N', 0f, HallGlassBottom / Mpu, HallGlassW / Mpu, HallGlassH / Mpu, name: HallWindowName);
                Transform g = Group(c, HallWindowFrameName, x + 0.5f, 14.0f, FaceN);
                float half = HallGlassW * 0.5f + bar * 0.5f;
                Box(g, "Box_Head", 0f, depth * 0.5f, HallGlassW + bar * 2f, depth, top, bar, MetalC, alu, alu, alu, alu);
                Box(g, "Box_BottomRail", 0f, depth * 0.5f, HallGlassW + bar * 2f, depth, HallGlassBottom - bar, bar, MetalC, alu, alu, alu, alu);
                Box(g, "Box_JambL", -half, depth * 0.5f, bar, depth, HallGlassBottom, HallGlassH, MetalC, alu, alu, alu, alu);
                Box(g, "Box_JambR", half, depth * 0.5f, bar, depth, HallGlassBottom, HallGlassH, MetalC, alu, alu, alu, alu);
                Box(g, "Box_Mullion", 0f, depth * 0.4f, 0.05f, depth * 0.8f, HallGlassBottom, HallGlassH, MetalC, alu, alu, alu, alu);
                // 돌 창턱: 틀 아래에서 방 쪽으로 18 cm 나온다
                Box(g, "Box_Sill", 0f, 0.09f, HallGlassW + 0.3f, 0.18f, HallGlassBottom - bar - 0.035f, 0.035f, MetalC, stone, stone, stone, stone);
            }
        }

        #endregion
    }
}
