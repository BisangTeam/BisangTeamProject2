using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Hyunwoo._Scripts.Gameplay;
using Hyunwoo._Scripts.RenderObjects;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEditor;
using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // JUN 씬 2구역(ZonePlan)의 방 꾸미기, 제어실 스위치, 전용 엘리베이터, 환풍구.
    // 좌표는 설계 좌표(x 오른쪽, y 아래, 한 칸 = 2.1 m). 크기는 m.
    // 그림 방침: 가구·장치는 RaycastBox2D 상자와 LowPolyProp 메시로 세운다. 빌보드는 종이·핏자국 같은 납작한 것에만 쓴다.
    public static partial class IntroBuilder
    {
        #region 문표

        // 복도처럼 지나가는 곳. 복도 쪽에서만 방 이름을 보여 준다 (방 안에서 복도 이름은 붙이지 않는다).
        private static readonly HashSet<string> Z2Corridors = new()
        {
            "검사 복도", "격리실 앞 복도", "환자 이송 복도", "직원 통로", "중앙 통로", "환자 이송 통로", "의료진 복도", "이송 통로", "엘리베이터 홀",
            "검사 대기실"
        };

        private static void Z2DoorSigns(Ctx c, Z2 z)
        {
            var used = new HashSet<(Vector2Int, char)>();
            int placed = 0;
            foreach (var (door, (a, ca, b, cb)) in z.DoorRooms)
            {
                if (a is "바깥" or "?" || b is "바깥" or "?") continue;
                bool corA = Z2Corridors.Contains(a), corB = Z2Corridors.Contains(b);
                // 방 안에서 복도 이름은 붙이지 않는다. 엘리베이터 칸 안에도 붙이지 않는다.
                if (!(corB && !corA) && a != "전용 엘리베이터" && Z2SignAt(c, door, ca, b, used)) placed++;
                if (!(corA && !corB) && b != "전용 엘리베이터" && Z2SignAt(c, door, cb, a, used)) placed++;
            }

            // 전용 엘리베이터 방향 표지 (문서 [표지]): 약품 준비실 문 앞과 중앙 통로 교차점. 둘 다 환자 이송 복도 벽이다.
            DecorFit(c, T("z2n_sign_to_lift_r"), 43, -11, 'W', 0f, 0.6f, 0.11f, "Sign 전용 엘리베이터 → (약품 준비실 문 앞)");
            DecorFit(c, T("z2n_sign_to_lift_l"), 40, 0, 'E', 0f, 0.6f, 0.11f, "Sign ← 전용 엘리베이터 (중앙 통로 교차점)");
            DecorFit(c, T("z2n_sign_staff_only"), 45, 12, 'S', 0f, 0.62f, 0.11f, "Sign 관계자 외 출입 금지 (엘리베이터 홀)");
            Report.AppendLine($"문표: 방 이름 {placed}장, 방향·경고 표지 3장");
        }

        // 문 (door) 옆 벽에 viewer 칸 쪽을 보는 방 이름판을 붙인다. 문 양옆 벽 가운데 비어 있는 쪽을 쓴다.
        private static bool Z2SignAt(Ctx c, Vector2Int door, Vector2Int viewer, string room, HashSet<(Vector2Int, char)> used)
        {
            if (!Z2SignText.TryGetValue(room, out var sign))
            {
                Report.AppendLine("문표: 그림이 없는 방 " + room);
                return false;
            }
            Vector2Int n = viewer - door;
            char face = n.y < 0 ? 'N' : n.y > 0 ? 'S' : n.x > 0 ? 'E' : 'W';
            bool across = n.x == 0;
            Vector2Int[] walls = across
                ? new[] { new Vector2Int(door.x - 1, door.y), new Vector2Int(door.x + 1, door.y) }
                : new[] { new Vector2Int(door.x, door.y - 1), new Vector2Int(door.x, door.y + 1) };
            foreach (Vector2Int w in walls)
            {
                Vector2Int u = Cell(w.x, w.y), f = Cell(w.x + n.x, w.y + n.y);
                if (!IsWall(c.Grid, u.x, u.y) || !IsFloor(c.Grid, f.x, f.y) || used.Contains((w, face))) continue;
                used.Add((w, face));
                // 문 쪽으로 조금 당긴다 (along: N/S 면이면 +x, E/W 면이면 +설계 y)
                float along = (across ? door.x - w.x : door.y - w.y) * 0.2f;
                DecorFit(c, T(sign.tex), w.x, w.y, face, along, 0.72f, 0.12f, "Sign " + room);
                return true;
            }
            return false;
        }

        #endregion

        #region 방 꾸미기

        private static void Z2Furnish(Ctx c, Z2 z, Z2RecordSet r)
        {
            Z2Imaging(c, r);
            Z2ExamRooms(c);
            Z2Surgery(c, r);
            Z2Lobby(c, r);
            Z2Isolation(c, r);
            Z2SouthWing(c, r);
            Z2MonsterPaths(c);
            Checkpoint(c, "검사 대기실 (2구역 입구)", 29.5f, 0.5f, 1f, 1f, new Vector2(29.6f, 0.5f), FaceE);
            Report.AppendLine("꾸미기: 2구역 방 30곳");
        }

        // 북쪽 줄: X선 촬영실, CT 검사실, 회복실, 약품 준비실 + 검사 복도
        private static void Z2Imaging(Ctx c, Z2RecordSet r)
        {
            Texture2D dark = PropTex("metal_dark"), metal = PropTex("metal_top");

            // ── X선 촬영실 (x 26~28, y -16~-13): 남쪽 문 (27,-12) ──
            Transform table = Group(c, "X-ray Table (X선 촬영대)", 28.0f, -14.7f, FaceN);
            Box(table, "Box_Base", 0f, 0f, 0.5f, 1.5f, 0f, 0.62f, WhiteC, T("mri_side"), T("mri_side"), T("mri_side"), dark);
            Box(table, "Box_Top", 0f, 0f, 0.8f, 2.1f, 0.62f, 0.08f, WhiteC, T("scan_table_side"), T("scan_table_side"), T("scan_table_side"),
                PropTex("sheet_top"));
            Solid(table, 0.8f, 2.1f);
            Carve(table.gameObject, 0.8f, 2.1f);
            Transform tube = Group(c, "X-ray Tube (천장 X선관)", 28.0f, -14.9f, FaceS);
            Box(tube, "Box_Column", 0f, 0f, 0.1f, 0.1f, 1.55f, CeilingM - 1.55f, MetalC, metal, metal, metal);
            Box(tube, "Box_Tube", 0f, 0f, 0.46f, 0.28f, 1.3f, 0.25f, WhiteC, T("xray_tube"), T("xray_tube"), T("mri_side"), T("mri_side"));
            Transform bucky = Group(c, "Wall Bucky (벽 촬영대)", 26.7f, -15.94f, FaceS);
            Box(bucky, "Box_Post", -0.32f, -0.02f, 0.1f, 0.1f, 0f, 2.0f, MetalC, metal, metal, metal);
            Box(bucky, "Box_Detector", 0f, 0f, 0.46f, 0.12f, 0.2f, 1.6f, WhiteC, T("xray_bucky"), dark, T("mri_side"), T("mri_side"));
            CoatRack(c, 26.4f, -12.6f);
            HideLocker(c, 28.5f, -12.15f, FaceN, "Locker (X선 촬영실)");
            DecorFit(c, T("sign_xray_warn"), 28, -12, 'S', -0.2f, 0.72f, 0.12f, "Sign X선 주의");
            Lamp(c.Lights, 27.5f, -14.2f, 0.24f, 1.9f, false, name: "X-ray Lamp");

            // ── CT 검사실 (x 30~32, y -16~-13): 남쪽 문 (31,-12) ──
            CtScanner(c, 31.5f, -15.69f, FaceS);
            F(c, RaycastPropKind.Desk, 32.6f, -12.17f, FaceN, "CT Console Desk (CT 검사실)");
            Transform ct = Group(c, "CT Console Screens", 32.6f, -12.17f, FaceN);
            Monitor(ct, 0.2f, -0.17f, DeskTop, T("monitor_ct"), "Monitor (CT)");
            Box(ct, "Box_Keyboard", 0.1f, 0.06f, 0.42f, 0.14f, DeskTop, 0.025f, DarkC, dark, dark, dark, dark);
            Chair(c, 32.6f, -12.62f, FaceS + 12f);
            Prop(c, RaycastPropKind.IVStand, 30.4f, -14.8f, 0f, "Contrast Injector (조영제 주입기)");
            FloorDecal(c, T("blood_drops"), 31.0f, -13.6f, 20f, 0.4f, 0.4f);
            Lamp(c.Lights, 31.5f, -13.4f, 0.22f, 2.0f, true, speed: 4f, name: "CT Lamp");
            Ambient(c, "CT Gantry Hum (CT 장비)", 31.5f, -15.69f, ProcLoopClip.PowerHum, 0.12f, 4f);

            // ── 회복실 (x 34~37, y -16~-13): 남쪽 문 (36,-12)은 끝까지 잠겨 있고, 동쪽 문 (38,-14)이 약품 준비실로 간다 ──
            // 남서쪽 (34,-13)은 수술 준비실·내시경실로 가는 벽 아래 환기구 앞이라 비워 둔다.
            float[] bedX = { 34.7f, 35.95f, 37.2f };
            for (int i = 0; i < bedX.Length; i++) Bed(c, bedX[i], -15.45f, FaceS, "Bed 회복실 " + (i + 1), i == 2);
            CurtainRun(c, "회복실 1·2 사이", 35.33f, -16f, 35.33f, -14.75f, 1);
            BedMonitor(c, 36.58f, -15.72f, FaceS, true);
            Prop(c, RaycastPropKind.IVStand, 35.4f, -14.75f, 0f, "IV Stand (회복실)");
            Drawers(c, 37.7f, -15.75f, FaceW, "Drawer Unit (회복실)");
            Paper(c, r.Recovery, 37.7f, -15.72f, 0.8f, "paper_clipboard", Sheet, 74f);
            Trolley(c, 35.6f, -13.9f, FaceN + 10f, false);
            HideLocker(c, 37.7f, -12.15f, FaceN, "Locker (회복실)");
            DecorFit(c, T("notice_recovery"), 38, -15, 'W', 0f, 0.36f, 0.3f, "Notice 회복실");
            Lamp(c.Lights, 35.6f, -14.6f, 0.2f, 2.0f, false, name: "Recovery Lamp");
            Lamp(c.Lights, 37.2f, -13.2f, 0.18f, 1.8f, true, speed: 3f, name: "Recovery Lamp");
            Ambient(c, "ECG Beep (회복실 2번 침대)", 36.58f, -15.72f, ProcLoopClip.MonitorBeep, 0.28f, 6f);

            // ── 약품 준비실 (x 39~42, y -16~-13): 서쪽 문 (38,-14), 남쪽 문 (41,-12). 동쪽 벽 아래 환기구 앞 (42,-15)은 비운다 ──
            Bookcase(c, Case.Medical, 39.6f, -15.88f, FaceS, "Supply Shelf (약품 준비실)");
            Bookcase(c, Case.Reagents, 40.65f, -15.88f, FaceS, "Drug Shelf (약품 준비실)");
            Block(c, "Medicine Fridge (약품 냉장고)", 39.17f, -12.5f, FaceE, 0.68f, 0.66f, 1.78f, T("fridge_front"), T("fridge_side"), T("fridge_top"));
            LabBench(c, 40.1f, -12.2f, FaceN, 1.2f, "Prep Bench (약품 준비대)");
            DeskThings(c, 40.1f, -12.2f, FaceN, 0.9f, (Thing.Glassware, -0.35f), (Thing.Sharps, 0.3f));
            Paper(c, r.DrugLog, 40.15f, -12.12f, 0.9f, "paper_sheet", Sheet, 96f);
            BloodPack(c, 39.75f, -12.1f, 0.9f, 30f);
            Cart(c, 40.6f, -14.4f, FaceE, "Supply Cart (약품 카트)", true);
            Bin(c, 42.7f, -12.3f, 0f, true);
            FloorDecal(c, T("blood_drops"), 42.3f, -14.6f, 50f, 0.36f, 0.36f);
            Lamp(c.Lights, 40.8f, -14.0f, 0.26f, 2.0f, false, name: "Pharmacy Lamp");

            // ── 검사 복도 (x 26~32, y -11 + x 29, y -10~-3) ──
            F(c, RaycastPropKind.WaitingChairs, 27.3f, -10.15f, FaceN, "Waiting Chairs (검사 복도)");
            F(c, RaycastPropKind.Stretcher, 32.5f, -10.45f, FaceE, "Stretcher (검사 복도 끝)");
            WallPoster(c, "poster_hands", 31, -10, 'N');
            WallPoster(c, "poster_quiet", 29, -12, 'S');
            WetFloorSign(c, 29.5f, -6.4f);
            FloorDecal(c, T("blood_steps"), 29.5f, -4.6f, 0f, 0.4f, 0.9f);
            Lamp(c.Lights, 27.5f, -10.5f, 0.22f, 1.8f, false, name: "Exam Corridor Lamp");
            Lamp(c.Lights, 31.5f, -10.5f, 0.2f, 1.8f, true, speed: 5f, name: "Exam Corridor Lamp");
            Lamp(c.Lights, 29.5f, -7.5f, 0.18f, 1.8f, false, name: "Exam Corridor Lamp");
            Lamp(c.Lights, 29.5f, -3.6f, 0.2f, 1.8f, true, speed: 2.5f, name: "Exam Corridor Lamp");
        }

        // 서쪽 검사실: 초음파실, 내시경실, 심전도실, 채혈실 (검사 복도 양옆)
        private static void Z2ExamRooms(Ctx c)
        {
            Texture2D dark = PropTex("metal_dark");

            // ── 초음파실 (x 26~27, y -9~-7): 동쪽 문 (28,-8) ──
            ExamCouch(c, "초음파실", 26.25f, -7.5f, FaceN);
            Transform us = Group(c, "Ultrasound Machine (초음파 장비)", 26.85f, -8.55f, FaceE);
            Box(us, "Box_Cart", 0f, 0f, 0.48f, 0.55f, 0.08f, 0.82f, WhiteC, PropTex("console_side"), dark, PropTex("console_side"), PropTex("console_top"));
            Monitor(us, 0f, -0.1f, 0.9f, PropTex("console_off"), "Monitor (초음파)");
            Solid(us, 0.48f, 0.55f);
            Drawers(c, 27.6f, -6.11f, FaceN, "Drawer Unit (초음파실)");
            HideLocker(c, 27.6f, -8.88f, FaceS, "Locker (초음파실)");
            Lamp(c.Lights, 27.0f, -7.4f, 0.18f, 1.6f, false, name: "Ultrasound Lamp");

            // ── 내시경실 (x 31~32, y -9~-7): 서쪽 문 (30,-8). 동쪽 벽 아래 환기구 앞 (32,-9)은 비운다 ──
            F(c, RaycastPropKind.Gurney, 32.0f, -6.9f, FaceN, "Gurney (내시경실)");
            Transform tower = Group(c, "Endoscopy Tower (내시경 장비)", 31.3f, -6.13f, FaceN);
            Box(tower, "Box_Cart", 0f, 0f, 0.55f, 0.5f, 0.08f, 1.0f, WhiteC, PropTex("console_side"), dark, PropTex("console_side"), PropTex("console_top"));
            Monitor(tower, 0f, -0.08f, 1.08f, PropTex("console_off"), "Monitor (내시경)");
            Solid(tower, 0.55f, 0.5f);
            Prop(c, RaycastPropKind.Sink, 32.6f, -6.12f, FaceN, "Sink (내시경실)");
            Lamp(c.Lights, 31.8f, -7.8f, 0.18f, 1.6f, true, speed: 3f, name: "Endoscopy Lamp");

            // ── 심전도실 (x 26~27, y -5~-3): 동쪽 문 (28,-4) ──
            ExamCouch(c, "심전도실", 26.25f, -3.5f, FaceN);
            BedMonitor(c, 26.75f, -4.75f, FaceE, true);
            Drawers(c, 27.6f, -2.11f, FaceN, "Drawer Unit (심전도실)");
            HideLocker(c, 27.6f, -4.88f, FaceS, "Locker (심전도실)");
            Lamp(c.Lights, 27.0f, -3.4f, 0.18f, 1.6f, false, name: "ECG Lamp");
            Ambient(c, "ECG Beep (심전도실)", 26.75f, -4.75f, ProcLoopClip.MonitorBeep, 0.2f, 5f);

            // ── 채혈실 (x 31~32, y -5~-3): 서쪽 문 (30,-4). 동쪽 벽 아래 환기구 앞 (32,-4)은 비운다 ──
            Transform chair = Group(c, "Blood Draw Chair (채혈 의자)", 31.6f, -4.7f, FaceE);
            Box(chair, "Box_Base", 0f, 0f, 0.5f, 0.5f, 0f, 0.42f, DarkC, dark, dark, dark, dark);
            Box(chair, "Box_Seat", 0f, 0f, 0.56f, 0.52f, 0.42f, 0.1f, DarkC, PropTex("chair_seat"), PropTex("chair_seat"), PropTex("chair_seat"),
                PropTex("chair_seat"));
            Box(chair, "Box_Back", 0f, -0.24f, 0.56f, 0.08f, 0.52f, 0.72f, DarkC, PropTex("chair_back"), dark, dark, dark);
            Box(chair, "Box_Arm", 0.34f, 0.1f, 0.14f, 0.62f, 0.66f, 0.06f, DarkC, PropTex("chair_seat"), PropTex("chair_seat"), PropTex("chair_seat"),
                PropTex("chair_seat"));
            Solid(chair, 0.62f, 0.6f);
            F(c, RaycastPropKind.Desk, 32.4f, -2.17f, FaceN, "Desk (채혈실)");
            DeskThings(c, 32.4f, -2.17f, FaceN, DeskTop, (Thing.Tubes, -0.3f), (Thing.Sharps, 0.25f));
            BloodPack(c, 32.45f, -2.3f, DeskTop, 70f);
            Chair(c, 32.4f, -2.62f, FaceS);
            Block(c, "Specimen Fridge (검체 냉장고)", 31.25f, -2.2f, FaceN, 0.6f, 0.6f, 0.85f, T("fridge_front"), T("fridge_side"), T("fridge_top"));
            FloorDecal(c, T("blood_drops"), 31.9f, -4.4f, 15f, 0.36f, 0.36f);
            Lamp(c.Lights, 31.8f, -3.4f, 0.2f, 1.6f, false, name: "Blood Draw Lamp");
        }

        // 바닥에 둔 진찰대 (흰 천을 씌운 낮은 대)
        private static void ExamCouch(Ctx c, string where, float x, float y, float face) =>
            Block(c, "Exam Couch (" + where + ")", x, y, face, 0.62f, 1.9f, 0.68f, T("scan_table_side"), T("scan_table_side"), PropTex("sheet_top"));

        // 수술부: 수술 준비실, 수술실, 직원 통로, 중앙 통로
        private static void Z2Surgery(Ctx c, Z2RecordSet r)
        {
            Texture2D dark = PropTex("metal_dark"), metal = PropTex("metal_top");

            // ── 수술 준비실 (x 34~37, y -11~-9): 북쪽 문 (36,-12) 잠김, 동쪽 문 (38,-10), 남쪽 문 (36,-8). 북서쪽 (35,-11)은 환기구 앞 ──
            Block(c, "Scrub Trough (손 세척대)", 34.17f, -9.4f, FaceE, 1.5f, 0.6f, 1.05f, T("scrub_trough"), PropTex("metal_top"), PropTex("metal_top"));
            F(c, RaycastPropKind.Gurney, 36.6f, -10.75f, FaceE, "Gurney (수술 준비실)");
            CoatRack(c, 37.7f, -10.65f);
            Bookcase(c, Case.Medical, 37.55f, -8.1f, FaceN, "Supply Shelf (수술 준비실)");
            HideLocker(c, 34.3f, -8.14f, FaceN, "Locker (수술 준비실)");
            DecorFit(c, T("notice_or_rule"), 37, -12, 'S', 0f, 0.4f, 0.3f, "Notice 수술 준비실");
            Lamp(c.Lights, 36.0f, -9.6f, 0.22f, 1.9f, false, name: "Pre-op Lamp");

            // ── 수술실 (x 34~37, y -7~-3): 북쪽 문 (36,-8), 동쪽 문 (38,-5). 서쪽 벽 아래 환기구 앞 (34,-5)는 비운다 ──
            F(c, RaycastPropKind.OperatingTable, 36.5f, -4.6f, FaceS, "Operating Table (수술실)");
            OrLamp(c, "OR Light (무영등, 꺼짐)", 36.32f, -4.6f, false, 18f);
            Block(c, "Anesthesia Machine (마취기)", 37.3f, -5.6f, FaceW, 0.6f, 0.55f, 1.35f, T("anesth_front"), dark, metal);
            Trolley(c, 35.6f, -3.4f, FaceN + 35f, true, "Instrument Trolley (수술실, 피 묻음)");
            Trolley(c, 35.6f, -6.3f, FaceS, false, "Back Table (기구대)");
            Paper(c, r.Surgery, 35.55f, -6.25f, 0.9f, "paper_sheet", Sheet, 15f);
            BedMonitor(c, 37.45f, -3.4f, FaceW, false);
            Bin(c, 34.3f, -2.3f, 0f, true);
            FloorDecal(c, T("blood_pool"), 36.4f, -4.2f, 0f, 0.8f, 0.6f);
            FloorDecal(c, T("blood_drag"), 36.5f, -7.1f, 0f, 0.36f, 1.4f);
            FloorDecal(c, T("blood_steps"), 37.6f, -5.4f, -90f, 0.4f, 0.9f);
            Lamp(c.Lights, 36.5f, -5.6f, 0.22f, 2.2f, true, speed: 6f, name: "OR Lamp (깜박임)");
            Lamp(c.Lights, 35.2f, -3.0f, 0.14f, 1.6f, false, name: "OR Lamp");

            // ── 직원 통로 (x 39, y -10~-1) ──
            Hamper(c, 39.82f, -7.5f, FaceW);
            Cylinders(c, 39.8f, -9.85f, FaceW, true, 2);
            FloorDecal(c, T("blood_drag"), 39.5f, -6.0f, 0f, 0.36f, 1.5f);
            Lamp(c.Lights, 39.5f, -8.2f, 0.2f, 1.8f, false, name: "Staff Passage Lamp");
            Lamp(c.Lights, 39.5f, -3.2f, 0.18f, 1.8f, true, speed: 4f, name: "Staff Passage Lamp");

            // ── 중앙 통로 (x 35~37, y -1) ──
            F(c, RaycastPropKind.WaitingChairs, 36.6f, -0.87f, FaceS, "Waiting Chairs (중앙 통로)");
            Lamp(c.Lights, 36.5f, -0.5f, 0.22f, 1.8f, false, name: "Central Passage Lamp");
        }

        // 검사 대기실과 그 서쪽 (환자 이송 통로, 환자 탈의실), 의료진 탈의실
        private static void Z2Lobby(Ctx c, Z2RecordSet r)
        {
            // ── 검사 대기실 (x 29~33, y -1~4): 서쪽 문 (28,0)·(28,3), 북쪽 문 (29,-2), 동쪽 문 (34,-1), 남쪽 (31,5) 메인 홀 문 ──
            F(c, RaycastPropKind.Counter, 32.9f, 2.6f, FaceW, "Exam Reception Counter (검사 접수대)");
            DeskThings(c, 32.9f, 2.6f, FaceW, 0.755f, (Thing.PcOff, -0.35f), (Thing.Phone, 0.3f));
            Chair(c, 33.55f, 2.6f, FaceW);
            Paper(c, r.ExamDesk, 32.82f, 2.2f, 1.12f, "paper_memo", Sheet, 80f);
            foreach (float x in new[] { 30.6f, 31.5f })
            foreach (float y in new[] { 1.4f, 3.3f })
                F(c, RaycastPropKind.WaitingChairs, x, y, FaceE, "Waiting Chairs (검사 대기실)");
            DecorFit(c, T("queue_board"), 34, 2, 'W', 0f, 0.66f, 0.26f, "Queue Board (번호 안내판)");
            WaterCooler(c, 29.25f, 4.7f);
            PlantDead(c, 33.6f, 4.65f);
            WallPoster(c, "poster_flu", 32, -2, 'S');
            Lamp(c.Lights, 31.0f, 0.4f, 0.26f, 2.0f, false, name: "Exam Waiting Lamp");
            Lamp(c.Lights, 31.6f, 3.2f, 0.22f, 2.0f, true, speed: 2f, name: "Exam Waiting Lamp");

            // ── 환자 이송 통로 (x 26~27, y 0): 1구역에서 들어오는 문 (25,0) ──
            Wheelchair2(c, 26.7f, 0.74f, FaceE + 25f, "환자 이송 통로");
            Lamp(c.Lights, 27.0f, 0.5f, 0.2f, 1.6f, true, speed: 3f, name: "Patient Way Lamp");

            // ── 환자 탈의실 (x 26~27, y 2~4): 동쪽 문 (28,3) ──
            F(c, RaycastPropKind.Bench, 26.14f, 3.5f, FaceE, "Bench (환자 탈의실)");
            HideLocker(c, 27.7f, 4.88f, FaceN, "Locker (환자 탈의실)");
            Hamper(c, 26.3f, 2.11f, FaceS);
            CoatRack(c, 27.6f, 2.35f);
            Lamp(c.Lights, 27.0f, 3.4f, 0.18f, 1.6f, false, name: "Patient Dressing Lamp");

            // ── 의료진 탈의실 (x 35~39, y 1~3): 북쪽 문 (35,0), 남쪽 문 (38,4). 동쪽 벽 아래 환기구 앞 (39,2)는 비운다 ──
            for (int i = 0; i < 5; i++)
            {
                float x = 36.4f + i * 0.22f;
                if (i == 2) HideLocker(c, x, 1.12f, FaceS, "Locker (의료진 탈의실)");
                else F(c, RaycastPropKind.Locker, x, 1.12f, FaceS, "Locker (의료진 탈의실)");
            }
            F(c, RaycastPropKind.Bench, 37.0f, 2.45f, FaceN, "Bench (의료진 탈의실)");
            Prop(c, RaycastPropKind.Sink, 36.0f, 3.89f, FaceN, "Sink (의료진 탈의실)");
            Hamper(c, 35.3f, 3.85f, FaceN);
            Lamp(c.Lights, 37.2f, 2.2f, 0.2f, 1.8f, false, name: "Staff Dressing Lamp");
        }

        // 격리실 앞 복도, 격리 처치실, 환자 이송 복도
        private static void Z2Isolation(Ctx c, Z2RecordSet r)
        {
            // ── 환자 이송 복도 (x 41~42, y -11~1) ──
            F(c, RaycastPropKind.Stretcher, 41.3f, -8.0f, FaceN, "Stretcher (환자 이송 복도, 보호대)");
            Wheelchair2(c, 42.6f, -5.2f, FaceN + 160f, "환자 이송 복도");
            FloorDecal(c, T("blood_drag"), 42.5f, -2.2f, 90f - 20f, 0.36f, 1.6f);
            Handrails(c, 'E', new Vector2Int(40, -7), new Vector2Int(40, -6), new Vector2Int(40, -4));
            Lamp(c.Lights, 41.5f, -9.4f, 0.22f, 1.8f, false, name: "Transfer Corridor Lamp");
            Lamp(c.Lights, 41.5f, -4.5f, 0.18f, 1.8f, true, speed: 4f, name: "Transfer Corridor Lamp");
            Lamp(c.Lights, 41.5f, 0.2f, 0.24f, 1.8f, false, name: "Transfer Corridor Lamp");

            // ── 격리실 앞 복도 (x 44~49, y -11~-10 / x 49, y -9~-1 / x 44~48, y -1) ──
            FloorDecal(c, T("blood_smear"), 46.5f, -9.6f, 0f, 0.7f, 0.5f);
            FloorDecal(c, T("blood_steps"), 47.6f, -10.3f, 70f, 0.4f, 0.9f);
            Paper(c, r.Control, 48.55f, -10.4f, 0f, "paper_sheet", Sheet, 205f);
            DecorFit(c, T("z2n_sign_iso_warn"), 47, -9, 'N', -0.1f, 0.6f, 0.11f, "Sign 격리 중");
            Bin(c, 49.75f, -4.0f, FaceW, false);
            Lamp(c.Lights, 46.5f, -10.5f, 0.2f, 2.0f, true, speed: 7f, name: "Isolation Corridor Lamp");
            Lamp(c.Lights, 49.5f, -5.0f, 0.14f, 1.6f, false, name: "Isolation Corridor Lamp");
            Lamp(c.Lights, 46.0f, -0.5f, 0.2f, 1.8f, true, speed: 3f, name: "Isolation Corridor Lamp");

            // ── 격리 처치실 (x 44~47, y -8~-3): 북쪽 문 (46,-9) 잠김. 07이 나오는 곳 (45.5,-5.0)은 비운다 ──
            Bed(c, 47.4f, -6.6f, FaceS, "Bed 격리 처치실 (시트 없음)", true);
            Trolley(c, 44.6f, -3.0f, FaceN + 63f, true, "Instrument Trolley (격리 처치실, 밀려남)");
            Prop(c, RaycastPropKind.IVStand, 47.6f, -7.6f, 0f, "IV Stand (격리 처치실)");
            FloorDecal(c, T("blood_pool"), 46.9f, -5.7f, 0f, 0.7f, 0.6f);
            FloorDecal(c, T("blood_splat"), 44.6f, -7.4f, 25f, 0.6f, 0.6f);
            FloorDecal(c, T("blood_drag"), 46.5f, -8.3f, 0f, 0.36f, 1.2f);
            Lamp(c.Lights, 45.8f, -5.2f, 0.12f, 1.6f, true, speed: 9f, name: "Isolation Room Lamp (깜박임)");
        }

        // 아래쪽 날개: 이송 대기실, 이송 통로, 이송 장비실, 책임자 사무실, 의료진 복도, 청소 도구실
        private static void Z2SouthWing(Ctx c, Z2RecordSet r)
        {
            // ── 이송 대기실 (x 44~49, y 1~5): 서쪽 문 (43,1), 남쪽 문 (49,6). 서쪽 벽 아래 환기구 앞 (44,2)는 비운다 ──
            F(c, RaycastPropKind.Gurney, 46.0f, 1.53f, FaceS, "Gurney (이송 대기실, 보호대)");
            F(c, RaycastPropKind.Gurney, 47.2f, 1.53f, FaceS, "Gurney (이송 대기실, 보호대)");
            Wheelchair2(c, 48.6f, 1.6f, FaceW, "이송 대기실");
            F(c, RaycastPropKind.WaitingChairs, 44.2f, 4.2f, FaceE, "Waiting Chairs (이송 대기실)");
            Block(c, "Transport Crate (B2 이송 상자)", 48.6f, 3.6f, FaceW, 0.9f, 0.7f, 0.75f, PropTex("crate_transport"), PropTex("crate_side"),
                PropTex("crate_top"));
            DecorFit(c, T("notice_transfer"), 50, 3, 'W', 0f, 0.36f, 0.32f, "Notice 이송 대기실");
            Lamp(c.Lights, 46.5f, 2.6f, 0.22f, 2.0f, false, name: "Transfer Waiting Lamp");
            Lamp(c.Lights, 46.8f, 4.6f, 0.18f, 1.8f, true, speed: 3.5f, name: "Transfer Waiting Lamp");

            // ── 이송 통로 (x 44~49, y 7 / x 44, y 8~11). (44,9) 천장에 덕트 철망 ──
            F(c, RaycastPropKind.Stretcher, 46.0f, 7.18f, FaceE, "Stretcher (이송 통로)");
            Pipe(c, "이송 통로 천장", 44.0f, 7.12f, 50.0f, 7.12f, 2.0f, 0.1f);
            Lamp(c.Lights, 47.0f, 7.5f, 0.2f, 1.8f, false, name: "Transfer Way Lamp");
            Lamp(c.Lights, 44.5f, 10.5f, 0.16f, 1.6f, true, speed: 5f, name: "Transfer Way Lamp");

            // ── 이송 장비실 (x 46~49, y 9~11): 북쪽 문 (47,8). 서쪽 벽 아래 환기구 앞 (46,9)는 비운다 ──
            Cylinders(c, 49.72f, 9.4f, FaceW, true, 3);
            Cart(c, 48.3f, 10.35f, FaceN + 8f, "Transport Cart (이송 장비실)", true);
            F(c, RaycastPropKind.Shelf, 49.89f, 11.2f, FaceW, "Equipment Shelf (이송 장비실)", T("shelf_medical"));
            LabBench(c, 48.0f, 11.83f, FaceN, 1.2f, "Work Bench (이송 장비실)");
            Paper(c, r.Equipment, 47.85f, 11.85f, 0.9f, "paper_clipboard", Sheet, 172f);
            HideLocker(c, 46.3f, 11.85f, FaceN, "Locker (이송 장비실)");
            Lamp(c.Lights, 47.6f, 10.2f, 0.2f, 1.8f, false, name: "Equipment Room Lamp");

            // ── 책임자 사무실 (x 37~41, y 7~9): 서쪽 문 (36,8), 남쪽 문 (39,10). 동쪽 벽 아래 환기구 앞 (41,9)는 비운다 ──
            F(c, RaycastPropKind.Desk, 39.5f, 7.9f, FaceN, "Chief Desk (책임자 책상)");
            DeskThings(c, 39.5f, 7.9f, FaceN, DeskTop, (Thing.Pc, -0.3f), (Thing.Lamp, 0.42f), (Thing.Binders, 0.05f));
            Chair(c, 39.5f, 7.45f, FaceS);
            Paper(c, r.Transfer, 39.2f, 7.98f, DeskTop, "paper_sheet", Sheet, 12f);
            Paper(c, r.Lift, 39.82f, 7.95f, DeskTop, "paper_sheet", Sheet, -9f);
            Bookcase(c, Case.Dark, 38.0f, 7.09f, FaceS, "Bookcase (책임자 사무실)");
            Bookcase(c, Case.Dark, 40.6f, 7.09f, FaceS, "Bookcase (책임자 사무실)");
            F(c, RaycastPropKind.FileCabinet, 37.17f, 9.6f, FaceE, "File Cabinet (책임자 사무실)");
            PlantDead(c, 41.7f, 7.3f);
            DecorFit(c, T("board_plan"), 42, 8, 'W', 0f, 0.28f, 0.5f, "Floor Plan Board (책임자 사무실)");
            Lamp(c.Lights, 39.5f, 8.6f, 0.2f, 1.8f, false, name: "Chief Office Lamp");

            // ── 의료진 복도 (x 35, y 5~11 / x 35~40, y 11 / x 40, y 12~14) ──
            WallPoster(c, "poster_staff", 34, 7, 'E');
            Handrails(c, 'E', new Vector2Int(34, 9), new Vector2Int(34, 10));
            Lamp(c.Lights, 35.5f, 5.8f, 0.2f, 1.8f, false, name: "Staff Corridor Lamp");
            Lamp(c.Lights, 35.5f, 9.0f, 0.16f, 1.8f, true, speed: 4f, name: "Staff Corridor Lamp");
            Lamp(c.Lights, 38.0f, 11.5f, 0.18f, 1.8f, false, name: "Staff Corridor Lamp");
            Lamp(c.Lights, 40.5f, 13.2f, 0.18f, 1.8f, false, name: "Staff Corridor Lamp");

            // ── 청소 도구실 (x 36~38, y 13~15): 동쪽 문 (39,14) ──
            HideLocker(c, 36.3f, 13.12f, FaceS, "Locker (청소 도구실)");
            F(c, RaycastPropKind.Locker, 36.55f, 13.12f, FaceS, "Locker (청소 도구실)");
            Prop(c, RaycastPropKind.Sink, 37.2f, 15.89f, FaceN, "Utility Sink (청소 도구실)");
            F(c, RaycastPropKind.Shelf, 38.9f, 15.6f, FaceW, "Cleaning Shelf (청소 도구실)", T("shelf_medical"));
            Transform bucket = Block(c, "Mop Bucket (걸레 양동이)", 37.9f, 13.4f, FaceN, 0.4f, 0.32f, 0.36f, T("bin_gray"), T("bin_gray"),
                PropTex("metal_top"), carve: false);
            Box(bucket, "Box_MopHandle", 0.08f, 0f, 0.03f, 0.03f, 0.2f, 1.25f, DarkC, PropTex("metal_dark"), PropTex("metal_dark"), PropTex("metal_dark"),
                PropTex("metal_dark"));
            WetFloorSign(c, 37.0f, 14.6f);
            FloorDecal(c, T("puddle"), 37.3f, 15.2f, 0f, 0.8f, 0.6f);
            Lamp(c.Lights, 37.5f, 14.4f, 0.16f, 1.6f, true, speed: 8f, name: "Janitor Lamp (깜박임)");
            Ambient(c, "Drip (청소 도구실 개수대)", 37.2f, 15.89f, ProcLoopClip.WaterDrip, 0.3f, 4f);

            // ── 엘리베이터 홀 (x 42~45, y 13~15) ──
            F(c, RaycastPropKind.Bench, 43.0f, 15.89f, FaceN, "Bench (엘리베이터 홀)");
            Wheelchair2(c, 42.5f, 13.45f, FaceS - 20f, "엘리베이터 홀");
            DecorFit(c, T("notice_lift_b2"), 45, 16, 'N', 0f, 0.4f, 0.32f, "Notice 엘리베이터 (B2)");
            FloorDecal(c, PropTex("decal_drag"), 44.6f, 13.6f, 90f, 0.5f, 1.4f);
            Pipe(c, "엘리베이터 홀 천장", 42.0f, 13.1f, 46.0f, 13.1f, 2.0f, 0.1f);
            Lamp(c.Lights, 43.2f, 14.2f, 0.22f, 1.8f, false, name: "Elevator Hall Lamp");
            Lamp(c.Lights, 45.3f, 13.6f, 0.18f, 1.6f, true, speed: 5f, name: "Elevator Hall Lamp");
            Ambient(c, "Elevator Hall Air (엘리베이터 홀)", 44.0f, 14.5f, ProcLoopClip.AirVent, 0.14f, 6f);
        }

        // 07이 2구역에서 돌아다니는 지점 (제어실은 바닥으로 닿지 않아 뺀다)
        private static void Z2MonsterPaths(Ctx c)
        {
            Waypoints(c, "Z2",
                new Vector2(27.2f, -13.3f), new Vector2(30.6f, -13.3f), new Vector2(35.5f, -13.4f), new Vector2(41.6f, -14.6f),
                new Vector2(28.0f, -10.6f), new Vector2(31.2f, -10.6f), new Vector2(29.5f, -7.0f), new Vector2(29.5f, -3.5f),
                new Vector2(27.0f, -7.6f), new Vector2(31.5f, -7.6f), new Vector2(27.0f, -3.6f), new Vector2(31.9f, -3.3f),
                new Vector2(35.6f, -9.6f), new Vector2(35.0f, -6.0f), new Vector2(37.2f, -2.8f), new Vector2(39.5f, -9.0f), new Vector2(39.5f, -4.0f),
                new Vector2(36.5f, -0.5f), new Vector2(31.0f, 0.2f), new Vector2(30.2f, 4.4f), new Vector2(27.0f, 3.2f), new Vector2(37.6f, 3.0f),
                new Vector2(41.5f, -10.2f), new Vector2(41.5f, -5.0f), new Vector2(41.5f, 0.5f),
                new Vector2(46.5f, -10.5f), new Vector2(49.5f, -5.0f), new Vector2(46.0f, -0.5f), new Vector2(45.5f, -4.2f),
                new Vector2(46.5f, 3.4f), new Vector2(46.8f, 7.6f), new Vector2(44.5f, 10.2f), new Vector2(47.4f, 10.6f),
                new Vector2(39.0f, 9.2f), new Vector2(35.5f, 7.0f), new Vector2(37.5f, 11.5f), new Vector2(40.5f, 13.4f), new Vector2(37.5f, 14.4f),
                new Vector2(43.5f, 14.4f));
        }

        #endregion

        #region 제어실

        // 제어실 (x 44~49, y -16~-13). 바닥으로는 닿지 않는다: 문 (49,-12)은 안쪽에서 막혔고, 남쪽 (45~47,-12)은 고정 철창이다.
        // 약품 준비실 벽 아래 환기구 (43,-15) → 덕트 → 제어실 벽 아래 환기구 (43,-14)로만 들어온다.
        // 스위치 앞 (46.5,-12.7)에서 남쪽을 보면 책상 너머로 철창, 격리실 앞 복도, 격리 처치실 문 (46,-9)이 한 줄로 보인다 (x 46.5 줄은 비운다).
        private static void Z2ControlRoom(Ctx c, Z2 z)
        {
            Texture2D dark = PropTex("metal_dark"), metal = PropTex("metal_top");

            // ── 고정 철창: 칸 (45~47,-12) 가운데에 세운 창살 (팀의 IronGrille 그림). 보이고 들리지만 지나갈 수 없다 ──
            Transform bars = Group(c, "Fixed Bars (제어실 남쪽 고정 철창)", 46.5f, -11.5f, FaceN);
            Texture2D Grille(string file) => AssetDatabase.LoadAssetAtPath<Texture2D>(GrilleTex + file + ".png");
            Texture2D jambL = Grille("LeftJamb"), jambR = Grille("RightJamb"), ret = Grille("JambReturn");
            Texture2D head = Grille("HeadRail"), sill = Grille("Sill"), stock = Grille("StockEnd");
            Texture2D[] pickets = { Grille("PicketA"), Grille("PicketB"), Grille("PicketC"), Grille("PicketD") };
            if (head == null || pickets[0] == null) Report.AppendLine("제어실: IronGrille 철창 그림을 못 찾았다 (" + GrilleTex + ").");
            const float span = 3f * Mpu;
            Box(bars, "Sill", 0f, 0f, span, 0.08f, 0f, 0.06f, DarkC, sill, sill, ret, head);
            Box(bars, "Mid rail", 0f, 0f, span, 0.05f, 1.0f, 0.05f, DarkC, head, head, ret, sill);
            Box(bars, "Head rail", 0f, 0f, span, 0.08f, 1.98f, 0.06f, DarkC, head, head, ret, sill);
            Box(bars, "Left jamb", -span * 0.5f + 0.04f, 0f, 0.08f, 0.1f, 0f, CeilingM, DarkC, jambL, jambR, ret, stock);
            Box(bars, "Right jamb", span * 0.5f - 0.04f, 0f, 0.08f, 0.1f, 0f, CeilingM, DarkC, jambR, jambL, ret, stock);
            int count = Mathf.RoundToInt((span - 0.16f) / 0.2f);
            for (int i = 1; i < count; i++)
            {
                float bx = -span * 0.5f + 0.08f + i * (span - 0.16f) / count;
                Texture2D p = pickets[i % pickets.Length], q = pickets[(i + 1) % pickets.Length];
                Box(bars, "Bar " + i, bx, 0f, 0.035f, 0.035f, 0.06f, 1.92f, DarkC, p, q, ret, stock);
            }
            Solid(bars, span, 0.12f);
            Carve(bars.gameObject, span, 0.4f);

            // ── 낮은 제어 책상: 철창 바로 안쪽. 왼쪽에 원격 화면, 오른쪽에 엘리베이터 감시 화면, 가운데 스위치 ──
            Transform desk = Group(c, "Control Desk (제어실 스위치 책상)", 46.5f, -12.22f, FaceN);
            Box(desk, "Box_Body", 0f, 0f, 2.4f, 0.7f, 0f, 0.78f, MetalC, PropTex("console_side"), PropTex("console_side"), PropTex("console_side"),
                PropTex("console_top"));
            ConsoleScreen screen = Screen(c, desk, -0.8f, -0.12f, 0.8f, new[] { "monitor_remote_0", "monitor_remote_1" }, 46.12f, -12.5f);
            z.SwitchScreen = screen;
            Monitor(desk, 0.8f, -0.12f, 0.78f, T("monitor_cam_lift"), "Monitor (엘리베이터 감시)");
            Box(desk, "Box_SwitchBox", 0f, 0.06f, 0.24f, 0.18f, 0.78f, 0.1f, DarkC, T("lever_stop"), dark, dark, dark);
            Texture2D label = T("z2n_sign_switch");
            float labelW = label != null && label.height > 0 ? 0.07f * label.width / label.height : 0.5f;
            Box(desk, "Box_Label", 0f, 0.355f, labelW, 0.01f, 0.62f, 0.07f, DarkC, label, dark, dark, dark);
            Solid(desk, 2.4f, 0.7f);
            Carve(desk.gameObject, 2.4f, 0.7f);

            // ── 방 안: 북쪽 벽 서버 랙 둘, 엘리베이터 감시 책상, 문 앞에 쓰러진 비품함 ──
            ServerRack(c, 45.0f, -15.78f, FaceS);
            ServerRack(c, 45.8f, -15.78f, FaceS);
            F(c, RaycastPropKind.CctvDesk, 48.5f, -15.6f, FaceS, "CCTV Desk (제어실)");
            Chair(c, 48.5f, -15.05f, FaceN + 20f);
            SupplyCabinet(c, 49.5f, -12.3f, FaceE, false, "Supply Cabinet (제어실 문 앞, 쓰러짐)");
            FloorDecal(c, PropTex("decal_papers"), 48.2f, -13.4f, 30f, 0.8f, 0.6f);
            Lamp(c.Lights, 46.8f, -14.3f, 0.24f, 2.0f, false, name: "Control Room Lamp");
            Ambient(c, "Control Room Hum (제어실 장비)", 45.4f, -15.6f, ProcLoopClip.PowerHum, 0.22f, 5f);
            z.ControlPoint = Point(c.Points, "Checkpoint · 제어실 (엘리베이터 대기)", 46.5f, -14.5f, FaceS);

            // ── 격리 처치실 문 옆 잠금 표시등과 안에서 나는 숨소리 (스위치를 올리면 초록으로 바뀌고 숨소리는 07과 함께 나온다) ──
            ConsoleScreen isoLamp = DoorLamp(c, "Isolation Door Lamp (격리 처치실 잠금 표시등)", 45.65f, -9.03f, FaceN);
            z.IsoBreath = Z2Ambient(c, "Breathing (격리 처치실 안)", 45.8f, -5.5f, ProcLoopClip.MonsterBreath, 0.55f, 7f);

            // ── 스위치 ──
            UseSpot spot = Use(c, "제어실 스위치", 46.5f, -12.72f, "제한구역 해제 · 엘리베이터 호출", null, 1.0f, doneFlag: "z2_control_switch",
                noise: 3f);
            z.Switch = spot;
            OnUseInt(spot, "onUsed", screen.Show, 1);
            OnUseInt(spot, "onUsed", isoLamp.Show, 1);
            OnUseBool(spot, "onUsed", z.IsoBreath.SetActive, false);
            StoryGate restricted = z.Gate(46, 13);
            if (restricted != null) OnUseBool(spot, "onUsed", restricted.Unlock, true);
            else Report.AppendLine("제어실: 제한구역 문 (46,13)을 못 찾았다.");
            Report.AppendLine("제어실: 철창·스위치 책상·스위치 (엘리베이터 호출은 Z2Elevator에서 잇는다).");
        }

        // 소리 하나 (ProcLoop). 끄고 켤 수 있게 GameObject를 돌려준다.
        private static GameObject Z2Ambient(Ctx c, string name, float x, float y, ProcLoopClip clip, float volume, float range)
        {
            GameObject go = Go(name, c.Sounds, P(x, y));
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 1f;
            source.maxDistance = range;
            source.dopplerLevel = 0f;
            source.volume = volume;
            S(go.AddComponent<ProcLoop>(), "clip", (int)clip);
            return go;
        }

        #endregion

        #region 전용 엘리베이터

        // 엘리베이터 홀 (x 42~45, y 13~15) → 제한구역 문 (46,13) → 엘리베이터 전실 (x 47~49, y 13~14) → 엘리베이터 문 (48,15) → 칸 (x 47~49, y 16~17).
        private static void Z2Elevator(Ctx c, Z2 z)
        {
            Texture2D metal = PropTex("metal_top");

            // 제한구역 문 옆 (홀 쪽) 잠금 표시등
            z.RestrictedLamp = DoorLamp(c, "Restricted Door Lamp (제한구역 잠금 표시등)", 45.97f, 14.35f, FaceW);

            // ── 엘리베이터 전실: 문 서쪽에 층 표시, 동쪽에 호출 화면, 그 위 경광등 ──
            ConsoleScreen indicator = PanelScreen(c, "Floor Indicator (층 표시)", 47.75f, 14.97f, FaceN, 1.85f, 0.3f, 0.17f,
                new[] { "ind_b2", "ind_b1", "ind_1" });
            Transform callBox = Group(c, "Elevator Call Panel (호출 화면)", 49.3f, 14.96f, FaceN);
            ConsoleScreen call = Screen(c, callBox, 0f, 0f, 1.0f, new[] { "call_0", "call_1" }, 49.3f, 14.6f);
            Decor(c, T("siren_red"), 49, 15, 'N', 0.2f, 0.86f, 0.12f, 0.08f, null, "Siren (엘리베이터 경광등)");
            var alarms = new List<GameObject>
            {
                Lamp(c.Lights, 48.5f, 14.4f, 0.55f, 2.6f, true, false, 11f, "Elevator Alarm Light"),
                Lamp(c.Lights, 44.0f, 14.5f, 0.4f, 2.4f, true, false, 9f, "Elevator Alarm Light")
            };
            Lamp(c.Lights, 48.4f, 13.7f, 0.16f, 1.6f, false, name: "Elevator Lobby Lamp");

            // ── 엘리베이터 칸: 침대째 싣는 큰 칸 ──
            DecorFit(c, T("elev_panel"), 46, 16, 'E', -0.15f, 0.42f, 0.2f, "Elevator Panel (B2)");
            Transform rail = Group(c, "Elevator Handrail (손잡이)", 49.95f, 17.0f, FaceW);
            Box(rail, "Box_Rail", 0f, 0.06f, 3.6f, 0.04f, 0.88f, 0.04f, MetalC, metal, metal, metal, metal);
            F(c, RaycastPropKind.Stretcher, 49.4f, 16.95f, FaceN, "Stretcher (엘리베이터 안, 보호대)");
            Lamp(c.Lights, 48.4f, 17.0f, 0.34f, 1.8f, false, name: "Elevator Car Lamp");
            c.H.LiftButton = Use(c, "엘리베이터 B2 버튼", 47.25f, 16.5f, "B2 누르기", null, 1.0f, flags: new[] { "zone3_ready" }, noise: 1f);

            AudioSource motor = Speaker(c, "Elevator Shaft (승강로 모터)", 48.5f, 17.0f, 14f, 0f);
            GameObject liftGo = Go("Elevator Arrival (전용 엘리베이터)", c.Level, P(48.5f, 17.0f));
            var arrival = liftGo.AddComponent<ElevatorArrival>();
            z.Lift = arrival;
            S(arrival, "indicator", indicator);
            S(arrival, "callScreen", call);
            S(arrival, "secondsPerFloor", 15f);
            S(arrival, "motor", motor);
            SArray(arrival, "alarmLights", alarms.ConvertAll(a => (Object)a));
            StoryGate liftDoor = z.Gate(48, 15);
            if (liftDoor != null) S(arrival, "door", liftDoor);
            else Report.AppendLine("엘리베이터: 문 (48,15)을 못 찾았다.");

            if (z.Switch != null)
            {
                OnUseInt(z.Switch, "onUsed", z.RestrictedLamp.Show, 1);
                OnUse(z.Switch, "onUsed", arrival.Call);
            }
            else Report.AppendLine("엘리베이터: 제어실 스위치가 없어 호출을 잇지 못했다.");
        }

        #endregion

        #region 환풍구

        // 2구역 덕트 다섯 (문서 [환풍구]). 서로 이어지지 않는다. 07은 덕트에 들어오지 않는다.
        private static readonly (string name, Vector2Int[] run)[] Z2DuctRuns =
        {
            ("약품 준비실 ↔ 제어실", Run((43, -15), (43, -14))),
            ("회복실 ↔ 수술 준비실 ↔ 내시경실", Run((35, -12), (33, -12), (33, -9))),
            ("채혈실 ↔ 수술실", Run((33, -4), (33, -5))),
            ("의료진 탈의실 ↔ 이송 대기실", Run((40, 2), (43, 2))),
            ("책임자 사무실 ↔ 이송 장비실", Run((42, 9), (45, 9)))
        };

        // 입구: 벽 칸, 철망이 보는 쪽(방 쪽), 방. 한 벽 칸에 입구 하나 (같은 벽을 두 방이 나눠 쓰면 옆 칸으로 옮겼다).
        private static readonly (int x, int y, char face, string room)[] Z2MouthSpecs =
        {
            (43, -15, 'W', "약품 준비실"), (43, -14, 'E', "제어실"),
            (34, -12, 'N', "회복실"), (35, -12, 'S', "수술 준비실"), (33, -9, 'W', "내시경실"),
            (33, -4, 'W', "채혈실"), (33, -5, 'E', "수술실"),
            (40, 2, 'W', "의료진 탈의실"), (43, 2, 'E', "이송 대기실"),
            (42, 9, 'W', "책임자 사무실"), (45, 9, 'E', "이송 장비실")
        };

        private static void Z2Vents(Ctx c, Z2 z)
        {
            GameObject rootGo = Find(c.Scene, "Left/" + LevelName + "/" + Z2VentRootName);
            VentNetwork network = rootGo != null ? rootGo.GetComponent<VentNetwork>() : null;
            if (network == null)
            {
                Report.AppendLine("환풍구: Intro Level/" + Z2VentRootName + "(VentNetwork)을 못 찾았다. 2구역 덕트를 깔지 못했다.");
                return;
            }
            var so = new SerializedObject(network);
            int w = so.FindProperty("width").intValue, h = so.FindProperty("height").intValue;
            Vector2 origin = so.FindProperty("origin").vector2Value;
            float size = so.FindProperty("cellSize").floatValue;
            const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
            var old = typeof(VentNetwork).GetField("cells", flags)!.GetValue(network) as byte[];
            if (w != VentW || h != VentH || origin != VentOrigin || !Mathf.Approximately(size, VentCellSize) || old == null || old.Length != w * h)
            {
                Report.AppendLine($"환풍구: 씬의 덕트 격자({w}×{h}, {origin}, {size})가 빌더 값과 달라 2구역 덕트를 깔지 못했다.");
                return;
            }
            var cells = (byte[])old.Clone();

            // 1) 2구역과 옛 2구역 자리의 덕트를 지운다
            int cleared = 0;
            for (int vy = 0; vy < h; vy++)
            for (int vx = 0; vx < w; vx++)
            {
                if (cells[vy * w + vx] == (byte)VentNetwork.Cell.Solid) continue;
                Vector2 center = VentOrigin + new Vector2(vx + 0.5f, vy + 0.5f) * VentCellSize;
                if (!Z2Gone(center)) continue;
                cells[vy * w + vx] = (byte)VentNetwork.Cell.Solid;
                cleared++;
            }

            // 2) 남은 입구·쪽지 (지운 오브젝트는 빠진다). 입구가 사라진 구멍 칸은 막다른 덕트로 돌린다.
            var mouths = ((List<VentMouth>)typeof(VentNetwork).GetField("mouths", flags)!.GetValue(network) ?? new List<VentMouth>())
                .Where(m => m != null).ToList();
            var notes = ((List<VentNote>)typeof(VentNetwork).GetField("notes", flags)!.GetValue(network) ?? new List<VentNote>())
                .Where(n => n != null).ToList();
            var below = ((List<RaycastSprite2D>)typeof(VentNetwork).GetField("seenBelow", flags)!.GetValue(network) ?? new List<RaycastSprite2D>())
                .Where(s => s != null).ToList();
            FieldInfo ventPoint = typeof(VentMouth).GetField("ventPoint", flags);
            var mouthCells = new HashSet<int>();
            foreach (VentMouth m in mouths)
            {
                Vector2 at = (Vector2)ventPoint!.GetValue(m);
                Vector2Int v = new(Mathf.FloorToInt((at.x - VentOrigin.x) / VentCellSize), Mathf.FloorToInt((at.y - VentOrigin.y) / VentCellSize));
                if (VentIn(v)) mouthCells.Add(v.y * w + v.x);
            }
            int orphanMouths = 0;
            for (int i = 0; i < cells.Length; i++)
                if (cells[i] == (byte)VentNetwork.Cell.Mouth && !mouthCells.Contains(i))
                {
                    cells[i] = (byte)VentNetwork.Cell.Duct;
                    orphanMouths++;
                }

            // 3) 입구가 하나도 없는 덕트 덩어리 (옛 2구역 입구를 잃고 남은 조각)는 지운다
            int[] blob = Z2VentBlobs(cells, w, h, out int blobCount);
            var hasMouth = new bool[blobCount];
            for (int i = 0; i < cells.Length; i++)
                if (blob[i] >= 0 && cells[i] == (byte)VentNetwork.Cell.Mouth)
                    hasMouth[blob[i]] = true;
            int dropped = 0, droppedCells = 0;
            for (int b = 0; b < blobCount; b++)
            {
                if (hasMouth[b]) continue;
                dropped++;
                for (int i = 0; i < cells.Length; i++)
                    if (blob[i] == b)
                    {
                        cells[i] = (byte)VentNetwork.Cell.Solid;
                        droppedCells++;
                    }
            }

            // 4) 2구역 덕트 다섯과 이송 통로 천장 철망 (44,9)
            foreach (var (_, run) in Z2DuctRuns)
                for (int i = 1; i < run.Length; i++)
                    MarkDuct(cells, run[i - 1], run[i]);
            Vector2Int grate = VentCellOf(new Vector2Int(44, 9));
            if (cells[grate.y * w + grate.x] == (byte)VentNetwork.Cell.Duct) cells[grate.y * w + grate.x] = (byte)VentNetwork.Cell.Grate;
            else Report.AppendLine("환풍구: 철망 (44,9)이 덕트 위에 있지 않다.");

            Transform mine = Go("Vents (2구역 환풍구 입구)", c.Level, Vector2.zero).transform;
            int built = 0;
            foreach (var (x, y, face, room) in Z2MouthSpecs)
            {
                Vector2Int v = VentCellOf(new Vector2Int(x, y));
                if (!VentIn(v) || cells[v.y * w + v.x] == (byte)VentNetwork.Cell.Solid)
                {
                    Report.AppendLine($"환풍구: 입구 ({x},{y}) {room}에 덕트가 닿지 않는다.");
                    continue;
                }
                cells[v.y * w + v.x] = (byte)VentNetwork.Cell.Mouth;
                VentMouth mouth = BuildVentMouth(c, mine, x, y, face, room);
                mouths.Add(mouth);
                z.Mouths.Add(mouth);
                built++;
            }

            network.Setup(c.View, VentOrigin, VentCellSize, VentW, VentH, cells, mouths);
            network.SetExtras(notes, below);
            EditorUtility.SetDirty(network);

            // 5) 확인: 다섯 덕트가 서로 다른 덩어리이고, 덩어리마다 입구가 두 개 넘게 있다
            blob = Z2VentBlobs(cells, w, h, out _);
            var ids = new List<string>();
            var seen = new HashSet<int>();
            bool separate = true;
            foreach (var (name, run) in Z2DuctRuns)
            {
                Vector2Int v = VentCellOf(run[0]);
                int id = blob[v.y * w + v.x];
                if (id < 0 || !seen.Add(id)) separate = false;
                int mouthsIn = 0;
                for (int i = 0; i < cells.Length; i++)
                    if (blob[i] == id && cells[i] == (byte)VentNetwork.Cell.Mouth)
                        mouthsIn++;
                ids.Add($"{name} 입구 {mouthsIn}");
            }
            Report.AppendLine($"환풍구: 2구역·옛 2구역 자리 덕트 {cleared}칸을 지우고, 입구 잃은 구멍 {orphanMouths}칸을 막다른 덕트로, 입구 없는 덩어리 {dropped}개({droppedCells}칸)를 지웠다.");
            Report.AppendLine($"환풍구: 2구역 덕트 {Z2DuctRuns.Length}개 · 입구 {built}개 — " + string.Join(", ", ids) +
                              (separate ? " (서로 이어지지 않음)" : " (서로 이어진 덕트가 있다!)"));
        }

        // 덕트 칸 덩어리 번호 (막힌 칸은 -1)
        private static int[] Z2VentBlobs(byte[] cells, int w, int h, out int count)
        {
            var id = Enumerable.Repeat(-1, cells.Length).ToArray();
            count = 0;
            var open = new Queue<int>();
            for (int start = 0; start < cells.Length; start++)
            {
                if (cells[start] == (byte)VentNetwork.Cell.Solid || id[start] >= 0) continue;
                id[start] = count;
                open.Enqueue(start);
                while (open.Count > 0)
                {
                    int i = open.Dequeue();
                    int x = i % w, y = i / w;
                    foreach (int j in new[] { x > 0 ? i - 1 : -1, x < w - 1 ? i + 1 : -1, y > 0 ? i - w : -1, y < h - 1 ? i + w : -1 })
                    {
                        if (j < 0 || id[j] >= 0 || cells[j] == (byte)VentNetwork.Cell.Solid) continue;
                        id[j] = count;
                        open.Enqueue(j);
                    }
                }
                count++;
            }
            return id;
        }

        #endregion
    }
}
