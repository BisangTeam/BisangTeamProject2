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
    // JUN 씬 2구역(ZonePlan 2026-12-07 평면)의 방 꾸미기, 제어실 철창과 스위치, 전용 승강기, 관찰창, 환풍구.
    // 좌표는 설계 좌표(x 오른쪽, y 아래, 한 칸 = 2.1 m). 칸 (x,y)는 x~x+1, y~y+1을 차지한다. 크기는 m.
    // 그림 방침: 가구·장치는 RaycastBox2D 상자와 LowPolyProp 메시로 세운다. 빌보드는 종이·핏자국 같은 납작한 것에만 쓴다.
    // 환풍구 입구 앞 칸, 문 앞 칸, 07이 격리실에서 나오는 길(격리실 x 30~31·y -16·x 36 줄)은 비워 둔다.
    public static partial class IntroBuilder
    {
        // 2구역 천장등 (12-07 다듬기 기준: 밝기 0.46, 반지름 2.6 이상)
        private static GameObject Z2Lamp(Ctx c, float x, float y, string name, bool flicker = false, float speed = 4f, float bright = 0.46f, float radius = 2.6f) =>
            Lamp(c.Lights, x, y, bright, radius, flicker, speed: speed, name: name);

        #region 문표

        private static void Z2DoorSigns(Ctx c, Z2 z)
        {
            var used = new HashSet<(Vector2Int, char)>();
            int placed = 0;
            foreach (var (door, (a, ca, b, cb)) in z.DoorRooms)
            {
                if (a is "바깥" || b is "바깥" || a == b || door == Z2LiftDoorWest) continue;
                bool corA = Z2IsCorridor(z, a), corB = Z2IsCorridor(z, b);
                // b 방 이름은 a 쪽(ca)에서 보이게, a 방 이름은 b 쪽(cb)에서 보이게. 방 안에서 복도 이름은 붙이지 않고, 승강기 칸 안에도 붙이지 않는다.
                if (!corB && a != "전용 승강기" && Z2SignAt(c, door, ca, b, used)) placed++;
                if (!corA && b != "전용 승강기" && Z2SignAt(c, door, cb, a, used)) placed++;
            }

            DecorFit(c, T("z2n_sign_staff_only"), 43, -11, 'N', 0.25f, 0.62f, 0.11f, "Sign 관계자 외 출입 금지 (제한구역 통로 문)");
            DecorFit(c, T("z2n_sign_to_restricted"), 42, -13, 'S', 0f, 0.62f, 0.11f, "Sign 제한구역 → (연구동 복도)");
            DecorFit(c, T("z2n_sign_iso_warn"), 35, -11, 'S', 0f, 0.62f, 0.11f, "Sign 격리 중 (격리실 문 앞)");
            Report.AppendLine($"문표: 방 이름 {placed}장, 경고·방향 표지 3장");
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
                float along = (across ? door.x - w.x : door.y - w.y) * 0.2f;
                DecorFit(c, T(sign.tex), w.x, w.y, face, along, 0.72f, 0.12f, "Sign " + room);
                return true;
            }
            return false;
        }

        #endregion

        #region 관찰창

        // 수술실 동쪽 관찰창 (평면의 ~, 철창 칸 제외). 세로로 이어진 칸을 한 창으로 묶는다.
        private static void Z2Windows(Ctx c, Z2 z)
        {
            var done = new HashSet<Vector2Int>();
            int made = 0;
            foreach (Vector2Int p in Z2Cells().OrderBy(q => q.x).ThenBy(q => q.y))
            {
                if (!Z2Glass(z.Plan, p.x, p.y) || done.Contains(p)) continue;
                bool vertical = z.Plan.Open(p.x - 1, p.y) || Z2Glass(z.Plan, p.x, p.y + 1);
                int end = vertical ? p.y : p.x;
                while (vertical ? Z2Glass(z.Plan, p.x, end + 1) : Z2Glass(z.Plan, end + 1, p.y)) end++;
                for (int i = vertical ? p.y : p.x; i <= end; i++) done.Add(vertical ? new Vector2Int(p.x, i) : new Vector2Int(i, p.y));
                Vector2Int side = vertical ? new Vector2Int(p.x - 1, p.y) : new Vector2Int(p.x, p.y - 1);
                string room = RoomName(z, side);
                if (vertical) ClearWindow(c, $"{room} ({p.x},{p.y}~{end})", p.x, p.y, p.x, end, "wall_or", "wall_or", true);
                else ClearWindow(c, $"{room} ({p.x}~{end},{p.y})", p.x, p.y, end, p.y, "wall_or", "wall_or");
                made++;
            }
            Report.AppendLine($"관찰창: {made}곳 (수술실 동쪽, 맑은 유리)");
        }

        #endregion

        #region 방 꾸미기

        private static void Z2Furnish(Ctx c, Z2 z)
        {
            Z2Isolation(c, z);
            Z2Research(c);
            Z2Morgue(c);
            Z2Treatment(c);
            Z2Icu(c);
            Z2LowerWing(c);
            Z2Surgeries(c);
            Z2Items(c);
            Z2MonsterPaths(c);
            Checkpoint(c, "특수검사실 (2구역 입구)", 27.5f, 0.5f, 1f, 1f, new Vector2(27.6f, 0.5f), FaceE);
            Checkpoint(c, "검사·수술부 복도 (환풍구 아래)", 32.5f, 4.0f, 3f, 2f, new Vector2(31.0f, 3.6f), FaceE);
            Report.AppendLine("꾸미기: 2구역 방 23곳과 복도 넷 (기록물 없음)");
        }

        // 격리실: 07이 갇힌 안 칸 (x 33~34, y -14~-12), 서쪽 줄 (x 30~31), 북쪽 줄 (y -16), 동쪽 줄 (x 36 → 문 (36,-12)).
        // 07이 나가는 길(안 칸 → 서쪽 줄 → 북쪽 줄 → 동쪽 줄)은 비운다.
        private static void Z2Isolation(Ctx c, Z2 z)
        {
            Texture2D dark = PropTex("metal_dark");
            // 안 칸 동쪽 벽에 박힌 쇠고리와 늘어진 사슬
            Transform ring = Group(c, "Wall Ring & Chain (격리실 안 칸)", 34.93f, -13.4f, FaceW);
            Box(ring, "Box_Plate", 0f, 0.01f, 0.16f, 0.02f, 0.9f, 0.16f, DarkC, dark, dark, dark, dark);
            Box(ring, "Box_Ring", 0f, 0.05f, 0.1f, 0.06f, 0.94f, 0.08f, DarkC, dark, dark, dark, dark);
            for (int i = 0; i < 5; i++)
                Box(ring, "Box_Chain " + i, 0.02f * i, 0.08f + 0.06f * i, 0.04f, 0.05f, 0.9f - 0.18f * i, 0.16f, DarkC, dark, dark, dark, dark);
            FloorDecal(c, T("blood_pool"), 33.8f, -11.9f, 0f, 0.7f, 0.5f);
            FloorDecal(c, T("blood_drag"), 32.2f, -12.5f, 90f, 0.36f, 1.4f);
            FloorDecal(c, T("blood_steps"), 31.0f, -14.6f, 0f, 0.4f, 0.9f);
            FloorDecal(c, T("blood_smear"), 35.6f, -15.5f, 30f, 0.6f, 0.5f);
            Decor(c, T("blood_smear"), 35, -13, 'W', 0.1f, 0.35f, 0.3f, 0.28f, null, "Blood (안 칸 벽 손자국)");
            // 서쪽 줄: 넘어진 링거대, 피 묻은 기구 카트, 바닥 배수구 옆 물. 07이 지나는 x 30 줄과 y -12.5 줄은 비운다
            // 07이 옆문 (29,-16)을 칠 때 서는 자리 (30.45,-15.5)와 철창으로 달려가는 줄 (y -12.5)을 피해 둔다. 넘어진 것이라 막지 않는다.
            Prop(c, RaycastPropKind.IVStand, 31.6f, -15.7f, 70f, "IV Stand (격리실, 넘어짐)", collider: false);
            Trolley(c, 30.35f, -11.6f, FaceN + 15f, true, "Instrument Trolley (격리실)");
            FloorDecal(c, T("puddle"), 30.9f, -13.2f, 0f, 0.8f, 0.6f);
            Z2Lamp(c, 34.0f, -12.5f, "Isolation Cell Lamp (안 칸, 깜박임)", true, 9f, 0.42f, 2.0f);
            Z2Lamp(c, 31.0f, -14.5f, "Isolation Lamp", true, 5f, 0.36f, 2.2f);
            Z2Lamp(c, 35.5f, -15.4f, "Isolation Lamp", false, 4f, 0.32f, 2.0f);
            z.IsoBreath = Z2Ambient(c, "Breathing (격리실 안 칸)", 34.1f, -12.5f, ProcLoopClip.MonsterBreath, 0.55f, 7f);

            // ── 격리 구역 복도 (x 26~30, y -9 / x 30~36, y -10 / x 36, y -11) ──
            F(c, RaycastPropKind.Stretcher, 33.4f, -9.22f, FaceE, "Stretcher (격리 구역 복도, 보호대)");
            WallPoster(c, "poster_hands", 32, -11, 'S');
            FloorDecal(c, T("blood_steps"), 35.4f, -9.6f, -90f, 0.4f, 0.9f);
            Z2Lamp(c, 28.2f, -8.5f, "Isolation Wing Lamp");
            Z2Lamp(c, 31.2f, -9.5f, "Isolation Wing Lamp", true, 6f);
            Z2Lamp(c, 35.0f, -9.5f, "Isolation Wing Lamp");
        }

        // 연구 구역: 기밀문서실, 연구책임자실, 연구동 복도, 제한구역 통로
        private static void Z2Research(Ctx c)
        {
            // ── 기밀문서실 (x 38~39, y -16~-14): 남쪽 벽 환풍구 앞 (39,-14)는 비운다. 동쪽 빗장 문 (40,-16)은 이쪽에서 푼다 ──
            F(c, RaycastPropKind.FileCabinet, 38.17f, -15.55f, FaceE, "File Cabinet (기밀문서실)");
            F(c, RaycastPropKind.FileCabinet, 38.17f, -14.95f, FaceE, "File Cabinet (기밀문서실)");
            Bookcase(c, Case.Archive, 39.45f, -15.88f, FaceS, "Archive Rack (기밀문서실)");
            Block(c, "Document Boxes (서류 상자)", 38.55f, -13.3f, FaceN, 0.45f, 0.36f, 0.32f, PropTex("crate_side"), PropTex("crate_side"), PropTex("crate_top"),
                carve: false);
            Block(c, "Document Boxes (서류 상자, 위)", 38.57f, -13.31f, FaceN + 8f, 0.42f, 0.33f, 0.28f, PropTex("crate_side"), PropTex("crate_side"),
                PropTex("crate_top"), 0.32f, false);
            FloorDecal(c, PropTex("decal_papers"), 38.9f, -14.4f, 20f, 0.8f, 0.6f);
            Z2Lamp(c, 38.9f, -14.9f, "Secret Archive Lamp", true, 3f, 0.4f, 2.2f);

            // ── 연구책임자실 (x 41~44, y -16~-14): 서쪽 빗장 문 (40,-16), 남쪽 문 (44,-13) ──
            F(c, RaycastPropKind.Desk, 42.6f, -15.83f, FaceS, "Chief Desk (연구책임자 책상)");
            DeskThings(c, 42.6f, -15.83f, FaceS, DeskTop, (Thing.Pc, -0.3f), (Thing.Lamp, 0.42f), (Thing.Binders, 0.05f));
            Chair(c, 42.6f, -15.38f, FaceN);
            Bookcase(c, Case.Dark, 44.88f, -15.5f, FaceW, "Bookcase (연구책임자실)");
            Prop(c, RaycastPropKind.WallSafe, 41.09f, -14.6f, FaceE, "Wall Safe (연구책임자실)");
            F(c, RaycastPropKind.Bench, 42.3f, -13.11f, FaceN, "Sofa Bench (연구책임자실)");
            PlantDead(c, 41.3f, -13.3f);
            CoatRack(c, 41.3f, -15.7f);
            Z2Lamp(c, 42.8f, -14.6f, "Chief Office Lamp");

            // ── 연구동 복도 (x 38~44, y -12 / x 38, y -11~-5) ──
            Wheelchair2(c, 40.3f, -11.3f, FaceN + 160f, "연구동 복도");
            Cylinders(c, 38.78f, -8.0f, FaceW, true, 2);
            Hamper(c, 38.85f, -6.6f, FaceW);
            FloorDecal(c, T("blood_drag"), 38.5f, -9.0f, 0f, 0.36f, 1.5f);
            Z2Lamp(c, 40.5f, -11.5f, "Research Corridor Lamp");
            Z2Lamp(c, 43.3f, -11.5f, "Research Corridor Lamp", true, 5f);
            Z2Lamp(c, 38.5f, -9.6f, "Research Corridor Lamp");
            Z2Lamp(c, 38.5f, -6.4f, "Research Corridor Lamp");

            // ── 제한구역 통로 (x 44~49, y -10~-9 / x 48~49, y -8~-1): 환풍구 앞 (44,-9)는 비운다 ──
            Cylinders(c, 46.1f, -9.72f, FaceS, true, 2);
            F(c, RaycastPropKind.Stretcher, 49.78f, -5.2f, FaceN, "Stretcher (제한구역 통로, 보호대)");
            Pipe(c, "제한구역 통로 천장", 44.0f, -9.9f, 50.0f, -9.9f, 2.0f, 0.1f);
            Pipe(c, "제한구역 통로 천장 (세로)", 49.9f, -10.0f, 49.9f, 0.0f, 2.0f, 0.1f);
            FloorDecal(c, T("blood_drag"), 48.6f, -6.0f, 0f, 0.36f, 1.6f);
            FloorDecal(c, PropTex("decal_drag"), 48.5f, -9.4f, 90f, 0.5f, 1.4f);
            Z2Lamp(c, 46.0f, -9.5f, "Restricted Way Lamp");
            Z2Lamp(c, 48.9f, -6.5f, "Restricted Way Lamp", true, 6f);
            Z2Lamp(c, 48.9f, -2.6f, "Restricted Way Lamp");
            Ambient(c, "Restricted Way Air (제한구역 통로)", 48.9f, -5.0f, ProcLoopClip.AirVent, 0.14f, 6f);
        }

        // 안치실과 화장로실
        private static void Z2Morgue(Ctx c)
        {
            // ── 안치실 (x 40~42, y -10~-6 + (40,-5)·(42,-5)): 환풍구 앞 (41,-10)·(41,-6)은 비운다 ──
            F(c, RaycastPropKind.MorgueBank, 40.19f, -8.0f, FaceE, "Morgue Bank (시신 냉장고, 서쪽)");
            F(c, RaycastPropKind.MorgueBank, 42.81f, -8.3f, FaceW, "Morgue Bank (시신 냉장고, 동쪽)");
            F(c, RaycastPropKind.OperatingTable, 41.5f, -7.8f, FaceN, "Autopsy Table (부검대)");
            Prop(c, RaycastPropKind.BodyBag, 41.5f, -7.8f, FaceN, "Body Bag (부검대 위)", elevation: 0.9f, collider: false);
            FloorDecal(c, T("puddle"), 41.6f, -6.9f, 0f, 0.8f, 0.6f);
            FloorDecal(c, T("blood_drops"), 41.3f, -8.9f, 40f, 0.4f, 0.4f);
            Z2Lamp(c, 41.5f, -8.6f, "Morgue Lamp", false, 4f, 0.42f, 2.4f);
            Z2Lamp(c, 41.5f, -5.9f, "Morgue Lamp", true, 7f, 0.36f, 2.0f);
            Ambient(c, "Morgue Cooler (시신 냉장고)", 40.2f, -8.0f, ProcLoopClip.PowerHum, 0.12f, 4f);

            // ── 화장로실 (x 44~46, y -7~-5): 서쪽 환풍구 앞 (44,-7)은 비운다 ──
            Texture2D metal = PropTex("metal_top"), dark = PropTex("metal_dark");
            Transform furnace = Block(c, "Cremation Furnace (화장로)", 46.68f, -5.55f, FaceW, 1.6f, 1.3f, 2.0f, T("z2n_furnace_front"), T("z2n_furnace_side"),
                metal);
            Box(furnace, "Box_Flue", 0f, -0.3f, 0.36f, 0.36f, 2.0f, CeilingM - 2.0f, DarkC, dark, dark, dark, dark);
            Transform cart = Block(c, "Charging Trolley (장입 대차)", 45.42f, -5.55f, FaceW, 0.62f, 1.6f, 0.78f, dark, metal, metal);
            Box(cart, "Box_Rail L", -0.29f, 0f, 0.03f, 1.6f, 0.78f, 0.06f, MetalC, metal, metal, metal, metal);
            Box(cart, "Box_Rail R", 0.29f, 0f, 0.03f, 1.6f, 0.78f, 0.06f, MetalC, metal, metal, metal, metal);
            F(c, RaycastPropKind.Drum, 46.65f, -4.33f, 0f, "Ash Drum (재 통)");
            FloorDecal(c, PropTex("decal_drag"), 45.0f, -5.5f, 90f, 0.5f, 1.2f);
            Z2Lamp(c, 45.2f, -6.2f, "Cremation Room Lamp", true, 6f, 0.4f, 2.4f);
            Ambient(c, "Furnace Hum (화장로)", 46.4f, -5.55f, ProcLoopClip.GeneratorRun, 0.1f, 5f);
        }

        // 처치부: 특수 처치실, 특수검사실, 약품 보관실, 처치부 복도
        private static void Z2Treatment(Ctx c)
        {
            // ── 특수 처치실 (x 26~29, y -7~-5 + x 26, y -4~-3): 남서쪽 빗장 문 (27,-3)은 이쪽(서쪽)에서 푼다 ──
            F(c, RaycastPropKind.OperatingTable, 28.3f, -5.6f, FaceE, "Procedure Table (처치대, 보호대)");
            OrLamp(c, "Procedure Light (처치등)", 28.3f, -5.6f, false, 10f);
            Trolley(c, 29.4f, -6.62f, FaceS, true, "Instrument Trolley (특수 처치실, 피 묻음)");
            SupplyCabinet(c, 26.12f, -6.3f, FaceE, true, "Supply Cabinet (특수 처치실)");
            Bin(c, 29.7f, -4.3f, 0f, true);
            FloorDecal(c, T("blood_pool"), 28.0f, -5.2f, 0f, 0.8f, 0.6f);
            FloorDecal(c, T("blood_drag"), 26.5f, -3.9f, 0f, 0.36f, 1.4f);
            HideLocker(c, 29.85f, -6.6f, FaceW, "Locker (특수 처치실)");
            Z2Lamp(c, 27.8f, -5.6f, "Procedure Room Lamp", true, 5f);

            // ── 특수검사실 (x 27~29, y -1~1 + 북쪽 (28~29,-3)·(29,-2)): 남쪽 벽 환풍구 앞 (28,1)은 비운다 ──
            ExamCouch(c, "특수검사실", 29.75f, 0.0f, FaceN);
            Transform unit = Group(c, "Special Exam Unit (특수 검사 장비)", 27.45f, -0.6f, FaceE);
            Box(unit, "Box_Cart", 0f, 0f, 0.55f, 0.5f, 0.08f, 0.95f, WhiteC, PropTex("console_side"), PropTex("metal_dark"), PropTex("console_side"),
                PropTex("console_top"));
            Monitor(unit, 0f, -0.08f, 1.03f, PropTex("console_off"), "Monitor (특수 검사 장비)");
            Solid(unit, 0.55f, 0.5f);
            Drawers(c, 27.12f, 1.5f, FaceE, "Drawer Unit (특수검사실)");
            BedMonitor(c, 29.45f, -1.3f, FaceW, true);
            Z2Lamp(c, 28.6f, 0.0f, "Special Exam Lamp");
            Ambient(c, "ECG Beep (특수검사실)", 29.45f, -1.3f, ProcLoopClip.MonitorBeep, 0.2f, 5f);

            // ── 약품 보관실 (x 32~36, y -8 + x 35~36, y -7): 환풍구 앞 (32,-8)은 비운다 ──
            Bookcase(c, Case.Medical, 33.6f, -7.88f, FaceS, "Supply Shelf (약품 보관실)");
            Bookcase(c, Case.Reagents, 34.6f, -7.88f, FaceS, "Drug Shelf (약품 보관실)");
            Bookcase(c, Case.Medical, 35.6f, -7.88f, FaceS, "Supply Shelf (약품 보관실)");
            Block(c, "Medicine Fridge (약품 냉장고)", 36.8f, -6.5f, FaceW, 0.68f, 0.66f, 1.78f, T("fridge_front"), T("fridge_side"), T("fridge_top"));
            SupplyCabinet(c, 35.4f, -6.12f, FaceN, true, "Drug Cabinet (약품장)");
            Z2Lamp(c, 34.4f, -7.5f, "Drug Store Lamp");

            // ── 처치부 복도 (x 31~33, y -6~-4 + x 34~38, y -5) ──
            F(c, RaycastPropKind.Bench, 33.88f, -5.9f, FaceW, "Bench (처치부 복도)");
            WaterCooler(c, 31.3f, -3.3f);
            PlantDead(c, 33.6f, -3.3f);
            WallPoster(c, "poster_quiet", 31, -7, 'S');
            Wheelchair2(c, 37.0f, -4.6f, FaceW + 20f, "처치부 복도");
            Z2Lamp(c, 32.5f, -5.0f, "Treatment Corridor Lamp");
            Z2Lamp(c, 36.0f, -4.5f, "Treatment Corridor Lamp", true, 4f);
        }

        // 중환자실과 환자 인계실
        private static void Z2Icu(Ctx c)
        {
            // ── 중환자실 (x 31~38, y -2~1 + x 35~38, y -3): 동쪽 환풍구 앞 (38,-3)은 비운다. 남쪽 빗장 문 (31,2)은 이쪽(북쪽)에서 푼다 ──
            float[] bedX = { 32.9f, 34.5f, 36.1f };
            for (int i = 0; i < bedX.Length; i++)
            {
                Bed(c, bedX[i], 1.45f, FaceN, "Bed 중환자실 " + (i + 1), i == 1);
                BedMonitor(c, bedX[i] + 0.55f, 1.78f, FaceN, i != 1);
                Prop(c, RaycastPropKind.IVStand, bedX[i] - 0.45f, 1.2f, 0f, "IV Stand (중환자실)");
            }
            Bed(c, 34.0f, -1.45f, FaceS, "Bed 중환자실 4", true);
            CurtainRun(c, "중환자실 1·2 사이", 33.7f, 2.0f, 33.7f, 0.9f, 1);
            CurtainRun(c, "중환자실 2·3 사이", 35.3f, 2.0f, 35.3f, 0.9f, 2);
            F(c, RaycastPropKind.Counter, 36.4f, -2.55f, FaceS, "Nurse Counter (중환자실)");
            CrashCart(c, 38.72f, -0.4f, FaceW);
            Wheelchair2(c, 31.6f, -1.4f, FaceS + 20f, "중환자실");
            HideLocker(c, 31.12f, -0.6f, FaceE, "Locker (중환자실)");
            FloorDecal(c, T("blood_drops"), 35.0f, 0.4f, 0f, 0.4f, 0.4f);
            Z2Lamp(c, 33.0f, 0.0f, "ICU Lamp");
            Z2Lamp(c, 36.3f, 0.0f, "ICU Lamp", true, 3f);
            Z2Lamp(c, 37.0f, -2.4f, "ICU Lamp");
            Ambient(c, "ECG Beep (중환자실 1번 침대)", 33.45f, 1.78f, ProcLoopClip.MonitorBeep, 0.24f, 6f);

            // ── 환자 인계실 (x 40~46, y -3~-2 + x 44~46, y -1): 서쪽 환풍구 앞 (46,-3)은 비운다 ──
            F(c, RaycastPropKind.Stretcher, 41.1f, -2.8f, FaceE, "Stretcher (환자 인계실)");
            F(c, RaycastPropKind.Gurney, 43.3f, -2.62f, FaceE, "Gurney (환자 인계실)");
            Prop(c, RaycastPropKind.BodyBag, 43.3f, -2.62f, FaceE, "Body Bag (인계 대기)", elevation: 0.86f, collider: false);
            F(c, RaycastPropKind.Desk, 45.3f, -0.17f, FaceN, "Handover Desk (인계 책상)");
            DeskThings(c, 45.3f, -0.17f, FaceN, DeskTop, (Thing.PcOff, -0.3f), (Thing.Papers, 0.25f));
            Chair(c, 45.3f, -0.62f, FaceS);
            Wheelchair2(c, 40.5f, -1.5f, FaceE, "환자 인계실");
            HideLocker(c, 40.12f, -2.6f, FaceE, "Locker (환자 인계실)");
            Z2Lamp(c, 42.0f, -2.0f, "Handover Lamp");
            Z2Lamp(c, 45.5f, -1.4f, "Handover Lamp", true, 4f);
        }

        // 아래쪽: 화장실, 주사실, X선 촬영실, 응급실, CT 검사실, 채혈실과 검사·수술부 복도
        private static void Z2LowerWing(Ctx c)
        {
            Texture2D dark = PropTex("metal_dark");

            // ── 화장실 (x 26~28, y 3~4): 서쪽 환풍구 앞 (26,3)은 비운다 ──
            Z2Stalls(c, 26.95f, 28.95f, 5f, 3);
            Prop(c, RaycastPropKind.Sink, 27.6f, 3.11f, FaceS, "Sink (화장실)");
            Prop(c, RaycastPropKind.Sink, 28.35f, 3.11f, FaceS, "Sink (화장실)", custom: SeonhoArt("mirror_broken"));
            FloorDecal(c, T("puddle"), 27.1f, 3.8f, 0f, 0.8f, 0.6f);
            Z2Lamp(c, 27.5f, 3.8f, "Restroom Lamp (2구역)", true, 6f, 0.42f, 2.0f);
            Ambient(c, "Drip (2구역 화장실)", 27.6f, 3.11f, ProcLoopClip.WaterDrip, 0.26f, 4f);

            // ── 검사·수술부 복도 위쪽 (x 30~36, y 3~4): 환풍구 앞 (35,3)은 비운다. 메인 홀 문 (31,5) 빗장은 이쪽에서 푼다 ──
            F(c, RaycastPropKind.WaitingChairs, 33.2f, 3.13f, FaceS, "Waiting Chairs (검사·수술부 복도)");
            WaterCooler(c, 30.25f, 4.7f);
            Bin(c, 33.9f, 4.72f, 0f, false);
            Z2Lamp(c, 31.8f, 4.0f, "Lower Corridor Lamp");
            Z2Lamp(c, 35.6f, 4.6f, "Lower Corridor Lamp");

            // ── 메인 홀 동쪽 벽을 따라 (x 35~37, y 5~10): 홀로 나가는 빗장 문 (34,7)·(34,8)은 이쪽(동쪽)에서 푼다 ──
            F(c, RaycastPropKind.Stretcher, 37.8f, 8.6f, FaceN, "Stretcher (검사·수술부 복도)");
            Handrails(c, 'E', new Vector2Int(34, 6), new Vector2Int(34, 9), new Vector2Int(34, 10));
            HideLocker(c, 37.85f, 10.55f, FaceW, "Locker (검사·수술부 복도)");
            Z2Lamp(c, 36.0f, 6.2f, "Lower Corridor Lamp");
            Z2Lamp(c, 36.0f, 9.2f, "Lower Corridor Lamp", true, 4f);

            // ── 아래 가로 복도 (x 35~43, y 11~12 / x 44~49, y 12) ──
            F(c, RaycastPropKind.WaitingChairs, 38.4f, 11.13f, FaceS, "Waiting Chairs (응급실 앞)");
            Wheelchair2(c, 42.4f, 11.4f, FaceS, "응급실 앞");
            Bin(c, 36.0f, 12.7f, 0f, false);
            WallPoster(c, "poster_flu", 38, 10, 'S');
            Z2Lamp(c, 36.6f, 11.9f, "Lower Corridor Lamp");
            Z2Lamp(c, 40.0f, 12.0f, "Lower Corridor Lamp");
            Z2Lamp(c, 44.6f, 12.5f, "Lower Corridor Lamp", true, 5f);
            Z2Lamp(c, 48.6f, 12.8f, "Lower Corridor Lamp");

            // ── 동쪽 복도 (x 40~42, y 0 / x 40~49, y 1 / x 43, y 2~10 / x 49, y 1~12) ──
            F(c, RaycastPropKind.Stretcher, 49.78f, 8.2f, FaceN, "Stretcher (수술실 앞 복도)");
            Wheelchair2(c, 43.5f, 6.6f, FaceN + 180f, "동쪽 복도");
            WallPoster(c, "poster_hands", 43, 0, 'W');
            Z2Lamp(c, 41.0f, 1.0f, "East Corridor Lamp");
            Z2Lamp(c, 45.4f, 1.5f, "East Corridor Lamp");
            Z2Lamp(c, 43.5f, 4.2f, "East Corridor Lamp");
            Z2Lamp(c, 43.5f, 8.2f, "East Corridor Lamp", true, 3f);
            Z2Lamp(c, 49.5f, 3.6f, "OR Corridor Lamp");
            Z2Lamp(c, 49.5f, 7.0f, "OR Corridor Lamp", true, 5f);
            Z2Lamp(c, 49.5f, 10.4f, "OR Corridor Lamp");

            // ── 주사실 (x 38~41, y 3~4): 동쪽 문 (42,4) ──
            Z2DrawChair(c, "Injection Chair (주사 의자)", 39.0f, 3.35f, FaceS);
            Z2DrawChair(c, "Injection Chair (주사 의자)", 40.2f, 3.35f, FaceS);
            LabBench(c, 39.6f, 4.82f, FaceN, 1.2f, "Injection Bench (주사 준비대)");
            DeskThings(c, 39.6f, 4.82f, FaceN, 0.9f, (Thing.Sharps, -0.35f), (Thing.Tubes, 0.3f));
            Block(c, "Vaccine Fridge (약품 냉장고)", 38.3f, 4.55f, FaceE, 0.6f, 0.6f, 0.85f, T("fridge_front"), T("fridge_side"), T("fridge_top"));
            Z2Lamp(c, 40.0f, 4.0f, "Injection Room Lamp");

            // ── X선 촬영실 (x 39~41, y 6~9): 서쪽 환풍구 앞 (39,6)은 비운다 ──
            Texture2D metal = PropTex("metal_top");
            Transform table = Group(c, "X-ray Table (X선 촬영대)", 40.9f, 7.7f, FaceN);
            Box(table, "Box_Base", 0f, 0f, 0.5f, 1.5f, 0f, 0.62f, WhiteC, T("mri_side"), T("mri_side"), T("mri_side"), dark);
            Box(table, "Box_Top", 0f, 0f, 0.8f, 2.1f, 0.62f, 0.08f, WhiteC, T("scan_table_side"), T("scan_table_side"), T("scan_table_side"),
                PropTex("sheet_top"));
            Solid(table, 0.8f, 2.1f);
            Carve(table.gameObject, 0.8f, 2.1f);
            Transform tube = Group(c, "X-ray Tube (천장 X선관)", 40.9f, 7.5f, FaceS);
            Box(tube, "Box_Column", 0f, 0f, 0.1f, 0.1f, 1.55f, CeilingM - 1.55f, MetalC, metal, metal, metal);
            Box(tube, "Box_Tube", 0f, 0f, 0.46f, 0.28f, 1.3f, 0.25f, WhiteC, T("xray_tube"), T("xray_tube"), T("mri_side"), T("mri_side"));
            Transform bucky = Group(c, "Wall Bucky (벽 촬영대)", 41.55f, 6.06f, FaceS);
            Box(bucky, "Box_Post", -0.32f, -0.02f, 0.1f, 0.1f, 0f, 2.0f, MetalC, metal, metal, metal);
            Box(bucky, "Box_Detector", 0f, 0f, 0.46f, 0.12f, 0.2f, 1.6f, WhiteC, T("xray_bucky"), dark, T("mri_side"), T("mri_side"));
            Transform screen = Group(c, "Lead Screen (차폐 칸막이)", 39.55f, 8.75f, FaceE);
            Box(screen, "Box_Panel", 0f, 0f, 1.0f, 0.05f, 0.08f, 1.85f, MetalC, T("mri_side"), T("mri_side"), metal, metal);
            Box(screen, "Box_Window", 0f, 0.03f, 0.36f, 0.01f, 1.3f, 0.32f, DarkC, T("glass"), T("glass"), dark, dark);
            Solid(screen, 1.0f, 0.06f);
            Block(c, "X-ray Console (촬영 조작대)", 39.3f, 9.55f, FaceE, 0.8f, 0.5f, 1.0f, PropTex("console_side"), PropTex("console_side"),
                PropTex("console_top"));
            HideLocker(c, 41.85f, 9.4f, FaceW, "Locker (X선 촬영실)");
            DecorFit(c, T("sign_xray_warn"), 41, 10, 'N', 0f, 0.72f, 0.12f, "Sign X선 주의");
            Z2Lamp(c, 40.5f, 7.8f, "X-ray Lamp");

            // ── 응급실 (x 35~41, y 14~17): 남쪽 환풍구 앞 (41,17)은 비운다 ──
            float[] erX = { 36.0f, 37.5f, 39.0f, 40.3f };
            for (int i = 0; i < erX.Length; i++)
            {
                if (i == 3) F(c, RaycastPropKind.Gurney, erX[i], 17.47f, FaceN, "Gurney 응급실 4");
                else Bed(c, erX[i], 17.45f, FaceN, "Bed 응급실 " + (i + 1), i == 0);
                if (i < 3) BedMonitor(c, erX[i] + 0.55f, 17.8f, FaceN, i == 1);
            }
            CurtainRun(c, "응급실 1·2 사이", 36.75f, 18.0f, 36.75f, 16.75f, 1);
            CurtainRun(c, "응급실 2·3 사이", 38.25f, 18.0f, 38.25f, 16.75f, 2);
            CurtainRun(c, "응급실 3·4 사이", 39.65f, 18.0f, 39.65f, 16.75f, 0);
            CrashCart(c, 41.75f, 15.2f, FaceW);
            F(c, RaycastPropKind.Desk, 35.14f, 15.6f, FaceE, "Nurse Desk (응급실)");
            DeskThings(c, 35.14f, 15.6f, FaceE, DeskTop, (Thing.PcOff, -0.3f), (Thing.Phone, 0.3f));
            Chair(c, 35.6f, 15.6f, FaceW);
            Prop(c, RaycastPropKind.IVStand, 38.4f, 15.2f, 0f, "IV Stand (응급실)");
            Wheelchair2(c, 38.0f, 14.5f, FaceE, "응급실");
            HideLocker(c, 35.15f, 17.4f, FaceE, "Locker (응급실)");
            FloorDecal(c, T("blood_drag"), 37.0f, 15.6f, 90f, 0.36f, 1.6f);
            FloorDecal(c, T("blood_pool"), 39.0f, 16.6f, 0f, 0.7f, 0.5f);
            Z2Lamp(c, 37.0f, 15.5f, "ER Lamp");
            Z2Lamp(c, 40.0f, 15.6f, "ER Lamp", true, 5f);
            Z2Lamp(c, 38.5f, 17.1f, "ER Lamp");
            Ambient(c, "ECG Beep (응급실)", 38.05f, 17.8f, ProcLoopClip.MonitorBeep, 0.22f, 6f);

            // ── CT 검사실 (x 43~44, y 14 + x 43~46, y 15~17): 서쪽 환풍구 앞 (43,14)는 비운다 ──
            CtScanner(c, 44.6f, 17.77f, FaceN);
            F(c, RaycastPropKind.Desk, 45.6f, 15.17f, FaceS, "CT Console Desk (CT 검사실)");
            Transform ct = Group(c, "CT Console Screens", 45.6f, 15.17f, FaceS);
            Monitor(ct, 0.2f, -0.17f, DeskTop, T("monitor_ct"), "Monitor (CT)");
            Chair(c, 45.6f, 15.62f, FaceN);
            FloorDecal(c, T("blood_drops"), 44.0f, 15.6f, 20f, 0.4f, 0.4f);
            Z2Lamp(c, 44.5f, 16.0f, "CT Lamp", true, 4f);
            Ambient(c, "CT Gantry Hum (CT 장비)", 44.6f, 17.77f, ProcLoopClip.PowerHum, 0.12f, 4f);

            // ── 채혈실 (x 48~49, y 15~17): 남쪽 환풍구 앞 (48,17)은 비운다 ──
            Z2DrawChair(c, "Blood Draw Chair (채혈 의자)", 49.45f, 16.1f, FaceW);
            F(c, RaycastPropKind.Desk, 49.83f, 17.35f, FaceW, "Desk (채혈실)");
            Block(c, "Specimen Fridge (검체 냉장고)", 49.66f, 15.33f, FaceW, 0.6f, 0.6f, 0.85f, T("fridge_front"), T("fridge_side"), T("fridge_top"));
            FloorDecal(c, T("blood_drops"), 49.0f, 16.4f, 15f, 0.36f, 0.36f);
            Z2Lamp(c, 49.0f, 16.3f, "Blood Draw Lamp");
        }

        // 수술실 셋 (x 45~47). 문과 문 사이 (x 47 줄)는 비운다. 동쪽은 복도로 난 관찰창 (x 48).
        private static void Z2Surgeries(Ctx c)
        {
            Texture2D dark = PropTex("metal_dark"), metal = PropTex("metal_top");
            (string name, float yc, bool bloody)[] rooms = { ("제3수술실", 4.0f, false), ("제2수술실", 7.0f, false), ("제1수술실", 10.0f, true) };
            foreach (var (name, yc, bloody) in rooms)
            {
                F(c, RaycastPropKind.OperatingTable, 45.95f, yc + 0.05f, FaceE, "Operating Table (" + name + ")");
                OrLamp(c, "OR Light (" + name + ")", 45.95f, yc + 0.05f, false, bloody ? 22f : 8f);
                Block(c, "Anesthesia Machine (" + name + ")", 45.32f, yc - 0.85f, FaceS, 0.6f, 0.55f, 1.35f, T("anesth_front"), dark, metal);
                Trolley(c, 46.55f, yc + 0.68f, FaceN + 20f, bloody, "Instrument Trolley (" + name + ")");
                BedMonitor(c, 45.2f, yc + 0.72f, FaceN, false);
                Z2Lamp(c, 46.2f, yc, "OR Lamp (" + name + ")", bloody, 6f, 0.44f, 2.4f);
            }
            FloorDecal(c, T("blood_pool"), 46.0f, 10.5f, 0f, 0.8f, 0.6f);
            FloorDecal(c, T("blood_drag"), 47.5f, 10.4f, 0f, 0.36f, 1.2f);
            FloorDecal(c, T("blood_steps"), 47.5f, 7.4f, 0f, 0.4f, 0.9f);
            Bin(c, 45.3f, 3.25f, 0f, true);
        }

        // 화장실 칸막이 칸 (남쪽 벽을 따라 x0~x1). 칸마다 변기, 앞판. 가운데 칸은 문짝이 떨어져 있다.
        private static void Z2Stalls(Ctx c, float x0, float x1, float wallY, int stalls)
        {
            Texture2D side = T("stall_side"), front = T("stall_front"), ceramic = T("ceramic_white");
            Color32 hpl = new(168, 166, 156, 255), white = new(212, 210, 202, 255);
            float depth = 1.5f / Mpu, frontY = wallY - depth;
            var origin = new Vector2((x0 + x1) * 0.5f, (frontY + wallY) * 0.5f);
            Transform row = Group(c, "Toilet Stalls (2구역 화장실)", origin.x, origin.y, FaceN);
            float w = (x1 - x0) / stalls;
            const float t = 0.025f / Mpu / 2f;
            for (int i = 0; i <= stalls; i++)
            {
                float x = x0 + i * w;
                AxisBox(row, origin, "Box_Side" + i, x - t, frontY, x + t, wallY, 0.15f, 1.85f, hpl, side, side, side, side);
            }
            for (int i = 0; i < stalls; i++)
            {
                float x = x0 + i * w;
                if (i != 1) AxisBox(row, origin, "Box_Front" + i, x + t, frontY - t, x + w - t, frontY + t, 0.15f, 1.85f, hpl, front, side, side, side);
                Transform toilet = Group(c, "Toilet (2구역 " + (i + 1) + ")", x + w * 0.5f, wallY, FaceN, row);
                Box(toilet, "Box_Tank", 0f, 0.1f, 0.42f, 0.18f, 0.42f, 0.36f, white, ceramic, ceramic, ceramic, ceramic);
                Box(toilet, "Box_Bowl", 0f, 0.42f, 0.36f, 0.5f, 0f, 0.4f, white, ceramic, ceramic, ceramic, ceramic);
            }
            Solid(row, (x1 - x0) * Mpu, depth * Mpu);
            Carve(row.gameObject, (x1 - x0) * Mpu, depth * Mpu);
        }

        // 채혈·주사 의자 (팔걸이가 넓은 의자)
        private static void Z2DrawChair(Ctx c, string name, float x, float y, float face)
        {
            Texture2D dark = PropTex("metal_dark"), seat = PropTex("chair_seat");
            Transform chair = Group(c, name, x, y, face);
            Box(chair, "Box_Base", 0f, 0f, 0.5f, 0.5f, 0f, 0.42f, DarkC, dark, dark, dark, dark);
            Box(chair, "Box_Seat", 0f, 0f, 0.56f, 0.52f, 0.42f, 0.1f, DarkC, seat, seat, seat, seat);
            Box(chair, "Box_Back", 0f, -0.24f, 0.56f, 0.08f, 0.52f, 0.72f, DarkC, PropTex("chair_back"), dark, dark, dark);
            Box(chair, "Box_Arm", 0.34f, 0.1f, 0.14f, 0.62f, 0.66f, 0.06f, DarkC, seat, seat, seat, seat);
            Solid(chair, 0.62f, 0.6f);
        }

        // 바닥에 둔 진찰대 (흰 천을 씌운 낮은 대)
        private static void ExamCouch(Ctx c, string where, float x, float y, float face) =>
            Block(c, "Exam Couch (" + where + ")", x, y, face, 0.62f, 1.9f, 0.68f, T("scan_table_side"), T("scan_table_side"), PropTex("sheet_top"));

        // 혈액팩·주사기 (12-07 다듬기와 같은 7:3, 같은 집기 그림)
        private static void Z2Items(Ctx c)
        {
            (float x, float y, float elev, float angle, bool syringe, string where)[] spots =
            {
                (27.12f, 1.42f, 0.8f, 30f, false, "특수검사실 서랍장"),
                (38.72f, -0.35f, 0.95f, 70f, true, "중환자실 응급 카트"),
                (35.4f, -6.15f, 1.02f, 15f, false, "약품 보관실 약품장"),
                (35.14f, 15.75f, DeskTop, 80f, false, "응급실 책상"),
                (39.9f, 4.82f, 0.9f, 10f, true, "주사실 준비대"),
                (42.3f, -15.85f, DeskTop, -20f, false, "연구책임자 책상"),
                (45.55f, -0.17f, DeskTop, 100f, false, "환자 인계실 책상"),
                (49.83f, 17.2f, DeskTop, 40f, true, "채혈실 책상"),
                (46.6f, 4.68f, 0.9f, 25f, false, "제3수술실 기구 카트")
            };
            foreach (var s in spots) PolishItem(c, s.syringe, s.x, s.y, s.elev, s.angle);
            Report.AppendLine($"아이템: 2구역 {spots.Length}곳 (주사기 {spots.Count(s => s.syringe)}, 혈액팩 {spots.Count(s => !s.syringe)})");
        }

        // 07이 2구역에서 돌아다니는 지점 (격리실·엘리베이터 전실·승강기·기밀문서실은 바닥으로 닿지 않아 뺀다)
        private static void Z2MonsterPaths(Ctx c)
        {
            Waypoints(c, "Z2",
                new Vector2(27.5f, -8.5f), new Vector2(31.5f, -9.5f), new Vector2(35.5f, -9.5f), new Vector2(38.5f, -11.5f), new Vector2(42.0f, -11.5f),
                new Vector2(38.5f, -8.0f), new Vector2(38.5f, -5.5f), new Vector2(41.5f, -8.0f), new Vector2(45.2f, -6.0f),
                new Vector2(46.0f, -9.5f), new Vector2(48.9f, -5.5f), new Vector2(48.9f, -1.5f), new Vector2(42.5f, -14.5f), new Vector2(27.5f, -13.5f),
                new Vector2(28.0f, -5.0f), new Vector2(32.5f, -5.0f), new Vector2(34.5f, -7.5f), new Vector2(28.5f, 0.0f),
                new Vector2(32.0f, -0.5f), new Vector2(36.5f, -0.5f), new Vector2(42.0f, -2.0f), new Vector2(45.5f, -1.5f),
                new Vector2(27.5f, 3.8f), new Vector2(33.0f, 4.0f), new Vector2(36.0f, 7.5f), new Vector2(39.5f, 11.8f), new Vector2(44.0f, 12.5f),
                new Vector2(41.0f, 1.0f), new Vector2(45.5f, 1.5f), new Vector2(43.5f, 5.5f), new Vector2(43.5f, 9.5f), new Vector2(49.5f, 4.5f),
                new Vector2(49.5f, 9.5f), new Vector2(40.0f, 3.9f), new Vector2(46.2f, 4.0f), new Vector2(46.2f, 7.0f), new Vector2(46.2f, 10.0f),
                new Vector2(40.4f, 7.8f), new Vector2(37.5f, 15.5f), new Vector2(40.5f, 16.0f), new Vector2(44.0f, 16.0f), new Vector2(49.0f, 16.0f));
        }

        #endregion

        #region 제어실

        // 제어실 (x 26~28, y -16~-11). 남쪽 문 (27,-10)으로 들어온다. 동쪽 (29,-14~-12)은 고정 철창, 그 너머가 격리실이다.
        // 스위치 앞 (28.3,-12.5)에서 동쪽을 보면 책상 너머 철창 사이로 격리실 안 칸 (33~34,-13)에 선 07이 마주 보인다 (y -12.5 줄은 비운다).
        // 북동쪽 문 (29,-16)은 격리실 쪽에 빗장이 걸려 있어 끝까지 열리지 않는다.
        private static void Z2ControlRoom(Ctx c, Z2 z)
        {
            Texture2D dark = PropTex("metal_dark");

            // ── 고정 철창: 칸 (29,-14~-12) 가운데에 세운 창살 (팀의 IronGrille 그림). 보이고 들리지만 지나갈 수 없다 ──
            Transform bars = Group(c, "Fixed Bars (제어실 동쪽 고정 철창)", 29.5f, -12.5f, FaceE);
            Texture2D Grille(string file) => AssetDatabase.LoadAssetAtPath<Texture2D>(GrilleTex + file + ".png");
            Texture2D jambL = Grille("LeftJamb"), jambR = Grille("RightJamb"), ret = Grille("JambReturn");
            Texture2D head = Grille("HeadRail"), sill = Grille("Sill"), stock = Grille("StockEnd");
            Texture2D[] pickets = { Grille("PicketA"), Grille("PicketB"), Grille("PicketC"), Grille("PicketD") };
            if (head == null || pickets[0] == null) Report.AppendLine("제어실: IronGrille 철창 그림을 못 찾았다 (" + GrilleTex + ").");
            const float span = 3f * Mpu;
            Box(bars, "Sill", 0f, 0f, span, 0.08f, 0f, 0.06f, DarkC, sill, sill, ret, head);
            Box(bars, "Mid rail", 0f, 0f, span, 0.05f, 1.0f, 0.05f, DarkC, head, head, ret, sill);
            Box(bars, "Head rail", 0f, 0f, span, 0.08f, 1.98f, 0.06f, DarkC, head, head, ret, sill);
            Box(bars, "Top jamb", -span * 0.5f + 0.04f, 0f, 0.08f, 0.1f, 0f, CeilingM, DarkC, jambL, jambR, ret, stock);
            Box(bars, "Bottom jamb", span * 0.5f - 0.04f, 0f, 0.08f, 0.1f, 0f, CeilingM, DarkC, jambR, jambL, ret, stock);
            int count = Mathf.RoundToInt((span - 0.16f) / 0.2f);
            for (int i = 1; i < count; i++)
            {
                float bx = -span * 0.5f + 0.08f + i * (span - 0.16f) / count;
                Texture2D p = pickets[i % pickets.Length], q = pickets[(i + 1) % pickets.Length];
                Box(bars, "Bar " + i, bx, 0f, 0.035f, 0.035f, 0.06f, 1.92f, DarkC, p, q, ret, stock);
            }
            Solid(bars, span, 0.12f);
            Carve(bars.gameObject, span, 0.4f);

            // ── 낮은 제어 책상: 철창 바로 안쪽. 남쪽에 원격 화면, 북쪽에 승강기 감시 화면, 가운데 스위치 ──
            Transform desk = Group(c, "Control Desk (제어실 스위치 책상)", 28.8f, -12.5f, FaceW);
            Box(desk, "Box_Body", 0f, 0f, 2.4f, 0.7f, 0f, 0.78f, MetalC, PropTex("console_side"), PropTex("console_side"), PropTex("console_side"),
                PropTex("console_top"));
            ConsoleScreen screen = Screen(c, desk, -0.8f, -0.12f, 0.8f, new[] { "monitor_remote_0", "monitor_remote_1" }, 28.6f, -12.1f);
            z.SwitchScreen = screen;
            Monitor(desk, 0.8f, -0.12f, 0.78f, T("monitor_cam_lift"), "Monitor (승강기 감시)");
            Box(desk, "Box_SwitchBox", 0f, 0.06f, 0.24f, 0.18f, 0.78f, 0.1f, DarkC, T("lever_stop"), dark, dark, dark);
            Texture2D label = T("z2n_sign_switch");
            float labelW = label != null && label.height > 0 ? 0.07f * label.width / label.height : 0.5f;
            Box(desk, "Box_Label", 0f, 0.355f, labelW, 0.01f, 0.62f, 0.07f, DarkC, label, dark, dark, dark);
            Solid(desk, 2.4f, 0.7f);
            Carve(desk.gameObject, 2.4f, 0.7f);

            // ── 방 안: 서쪽 벽 서버 랙 둘, 북쪽 벽 감시 책상, 남서쪽 비품함과 서류장 ──
            ServerRack(c, 26.22f, -15.3f, FaceE);
            ServerRack(c, 26.22f, -14.6f, FaceE);
            F(c, RaycastPropKind.CctvDesk, 27.55f, -15.8f, FaceS, "CCTV Desk (제어실)");
            Chair(c, 27.55f, -15.3f, FaceN + 20f);
            // 격리실로 난 옆문 (29,-16) 안쪽을 막은 쓰러진 비품장. 07이 문을 부수면 안으로 밀려난다 (UndergroundFlow.breakBlocker).
            z.BreakBlocker = SupplyCabinet(c, 28.55f, -15.5f, FaceN, false, "Fallen Cabinet (제어실 옆문을 막은 비품장)");
            F(c, RaycastPropKind.FileCabinet, 26.17f, -11.6f, FaceE, "File Cabinet (제어실)");
            HideLocker(c, 28.72f, -10.15f, FaceN, "Locker (제어실)");
            FloorDecal(c, PropTex("decal_papers"), 27.2f, -13.8f, 30f, 0.8f, 0.6f);
            Z2Lamp(c, 27.5f, -14.3f, "Control Room Lamp");
            Z2Lamp(c, 27.4f, -11.3f, "Control Room Lamp", true, 3f, 0.4f, 2.4f);
            Ambient(c, "Control Room Hum (제어실 장비)", 26.4f, -15.0f, ProcLoopClip.PowerHum, 0.22f, 5f);
            z.ControlPoint = Point(c.Points, "Checkpoint · 제어실 (승강기 대기)", 27.6f, -13.5f, FaceE);

            // ── 격리실 문 (36,-12) 옆 잠금 표시등 (복도 쪽). 스위치를 올리면 초록으로 바뀌고 안의 숨소리는 07과 함께 나온다 ──
            ConsoleScreen isoLamp = DoorLamp(c, "Isolation Door Lamp (격리실 잠금 표시등)", 36.97f, -10.6f, FaceW);

            // ── 스위치 ──
            UseSpot spot = Use(c, "제어실 스위치", 28.3f, -12.5f, "제한구역 해제 · 승강기 호출", null, 1.0f, doneFlag: "z2_control_switch", noise: 3f);
            z.Switch = spot;
            OnUseInt(spot, "onUsed", screen.Show, 1);
            OnUseInt(spot, "onUsed", isoLamp.Show, 1);
            if (z.IsoBreath != null) OnUseBool(spot, "onUsed", z.IsoBreath.SetActive, false);
            StoryGate restricted = z.Gate(48, -11);
            if (restricted != null) OnUseBool(spot, "onUsed", restricted.Unlock, true);
            else Report.AppendLine("제어실: 원격 문 (48,-11)을 못 찾았다.");
            Report.AppendLine("제어실: 철창·스위치 책상·스위치 (승강기 호출은 Z2Elevator에서 잇는다).");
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

        #region 전용 승강기

        // 제한구역 통로 → 원격 문 (48,-11) → 엘리베이터 전실 (x 46~49, y -13~-12) → 두 칸 너비 승강기 문 (47~48,-14) → 칸 (x 47~48, y -16~-15).
        private static void Z2Elevator(Ctx c, Z2 z)
        {
            Texture2D metal = PropTex("metal_top");

            // 원격 문 옆 (통로 쪽) 잠금 표시등
            z.RestrictedLamp = DoorLamp(c, "Restricted Door Lamp (원격 문 잠금 표시등)", 47.7f, -9.97f, FaceS);

            // ── 엘리베이터 전실: 문 서쪽에 층 표시, 동쪽에 호출 화면, 그 위 경광등 ──
            ConsoleScreen indicator = PanelScreen(c, "Floor Indicator (층 표시)", 46.75f, -12.97f, FaceS, 1.85f, 0.3f, 0.17f,
                new[] { "ind_b2", "ind_b1", "ind_1" });
            Transform callBox = Group(c, "Elevator Call Panel (호출 화면)", 49.3f, -12.96f, FaceS);
            ConsoleScreen call = Screen(c, callBox, 0f, 0f, 1.0f, new[] { "call_0", "call_1" }, 49.3f, -12.6f);
            Decor(c, T("siren_red"), 49, -14, 'S', 0.2f, 0.86f, 0.12f, 0.08f, null, "Siren (승강기 경광등)");
            var alarms = new List<GameObject>
            {
                Lamp(c.Lights, 48.0f, -12.3f, 0.55f, 2.6f, true, false, 11f, "Elevator Alarm Light"),
                Lamp(c.Lights, 48.5f, -9.5f, 0.4f, 2.4f, true, false, 9f, "Elevator Alarm Light")
            };
            F(c, RaycastPropKind.Bench, 46.7f, -11.11f, FaceN, "Bench (엘리베이터 전실)");
            Z2Lamp(c, 47.2f, -12.2f, "Elevator Lobby Lamp", false, 4f, 0.4f, 2.2f);

            // ── 승강기 칸: 침대째 싣는 큰 칸 ──
            DecorFit(c, T("elev_panel"), 46, -15, 'E', -0.15f, 0.42f, 0.2f, "Elevator Panel (B2)");
            Transform rail = Group(c, "Elevator Handrail (손잡이)", 48.0f, -15.95f, FaceS);
            Box(rail, "Box_Rail", 0f, 0.06f, 3.6f, 0.04f, 0.88f, 0.04f, MetalC, metal, metal, metal, metal);
            Z2Lamp(c, 48.0f, -15.0f, "Elevator Car Lamp", false, 4f, 0.4f, 1.8f);
            c.H.LiftButton = Use(c, "엘리베이터 B2 버튼", 47.3f, -15.1f, "B2 누르기", null, 1.0f, flags: new[] { "zone3_ready" }, noise: 1f);

            AudioSource motor = Speaker(c, "Elevator Shaft (승강로 모터)", 48.0f, -15.0f, 14f, 0f);
            GameObject liftGo = Go("Elevator Arrival (전용 승강기)", c.Level, P(48.0f, -15.0f));
            var arrival = liftGo.AddComponent<ElevatorArrival>();
            z.Lift = arrival;
            S(arrival, "indicator", indicator);
            S(arrival, "callScreen", call);
            S(arrival, "secondsPerFloor", 15f);
            S(arrival, "motor", motor);
            SArray(arrival, "alarmLights", alarms.ConvertAll(a => (Object)a));
            StoryGate liftDoor = z.Gate(48, -14);
            if (liftDoor != null) S(arrival, "door", liftDoor);
            else Report.AppendLine("엘리베이터: 문 (48,-14)을 못 찾았다.");

            if (z.Switch != null)
            {
                OnUseInt(z.Switch, "onUsed", z.RestrictedLamp.Show, 1);
                OnUse(z.Switch, "onUsed", arrival.Call);
            }
            else Report.AppendLine("엘리베이터: 제어실 스위치가 없어 호출을 잇지 못했다.");
        }

        #endregion

        #region 환풍구

        private const string Z2VentChars = "=NESWnesw+O";

        private static bool Z2VentArea(int x, int y) => Z2Cell(x, y) || (x == 25 && y >= -17 && y <= 4);

        private static char Z2VentChar(Z2Plan plan, int x, int y)
        {
            if (!Z2VentArea(x, y)) return ' ';
            char ch = plan.VentAt(x, y);
            return Z2VentChars.IndexOf(ch) >= 0 ? ch : ' ';
        }

        private static Vector2Int Z2Dir(char face) => char.ToUpperInvariant(face) switch
        {
            'N' => new Vector2Int(0, -1), 'S' => new Vector2Int(0, 1), 'E' => new Vector2Int(1, 0), _ => new Vector2Int(-1, 0)
        };

        // 문서 [환풍구]의 2구역 덕트를 이웃한 두 칸씩 묶은 줄. 메인 홀 다듬기(JunHallPass)가 지우지 말아야 할 덕트로 쓴다.
        private static IEnumerable<(string name, Vector2Int[] run)> Z2DuctRuns
        {
            get
            {
                Z2Plan plan = ReadZ2Plan();
                if (plan == null) yield break;
                for (int y = -17; y <= 18; y++)
                for (int x = 25; x <= 50; x++)
                {
                    if (Z2VentChar(plan, x, y) == ' ') continue;
                    var p = new Vector2Int(x, y);
                    yield return ("2구역", new[] { p, p });
                    if (Z2VentChar(plan, x + 1, y) != ' ') yield return ("2구역", new[] { p, p + Vector2Int.right });
                    if (Z2VentChar(plan, x, y + 1) != ' ') yield return ("2구역", new[] { p, new Vector2Int(x, y + 1) });
                }
            }
        }

        // 덕트 덩어리마다 드나드는 입구(철창 아닌 N E S W)의 방 쪽 칸들. 확인(Z2Checks)에서 환풍구로 건너가는 길로 쓴다.
        private static Dictionary<Vector2Int, List<Vector2Int>> Z2VentLinks(Z2 z)
        {
            var blobOf = new Dictionary<Vector2Int, int>();
            int blobs = 0;
            for (int y = -17; y <= 18; y++)
            for (int x = 25; x <= 50; x++)
            {
                var s = new Vector2Int(x, y);
                if (Z2VentChar(z.Plan, x, y) == ' ' || blobOf.ContainsKey(s)) continue;
                var open = new Queue<Vector2Int>();
                open.Enqueue(s);
                blobOf[s] = blobs;
                while (open.Count > 0)
                {
                    Vector2Int p = open.Dequeue();
                    foreach (Vector2Int d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                    {
                        Vector2Int q = p + d;
                        if (blobOf.ContainsKey(q) || Z2VentChar(z.Plan, q.x, q.y) == ' ') continue;
                        blobOf[q] = blobs;
                        open.Enqueue(q);
                    }
                }
                blobs++;
            }
            var fronts = new Dictionary<int, List<Vector2Int>>();
            foreach (var (p, b) in blobOf)
            {
                char ch = Z2VentChar(z.Plan, p.x, p.y);
                if ("NESW".IndexOf(ch) < 0) continue;
                if (!fronts.TryGetValue(b, out var list)) fronts[b] = list = new List<Vector2Int>();
                list.Add(p + Z2Dir(ch));
            }
            var links = new Dictionary<Vector2Int, List<Vector2Int>>();
            foreach (List<Vector2Int> list in fronts.Values)
            foreach (Vector2Int a in list)
                links[a] = list.Where(b => b != a).ToList();
            return links;
        }

        // 2구역 덕트 (문서 [환풍구]의 = 와 입구 글자). 덕트끼리 이어진 칸은 붙인다. 07은 덕트에 들어오지 않는다.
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
            byte[] cells = Z2RegridVents(old, w, h, origin, size);
            if (cells == null)
            {
                Report.AppendLine($"환풍구: 씬의 덕트 격자({w}×{h}, {origin}, {size})가 빌더 값과 달라 2구역 덕트를 깔지 못했다.");
                return;
            }
            w = VentW;
            h = VentH;

            // 1) 2구역과 옛 2구역 자리, 그리고 x 25 줄 가운데 이번에 덕트가 지나는 칸의 덕트를 지운다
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

            // 4) 문서의 덕트: 이웃한 덕트 칸끼리 잇는다
            int ductCells = 0;
            for (int y = -17; y <= 18; y++)
            for (int x = 25; x <= 50; x++)
            {
                if (Z2VentChar(z.Plan, x, y) == ' ') continue;
                ductCells++;
                var p = new Vector2Int(x, y);
                MarkDuct(cells, p, p);
                foreach (Vector2Int d in new[] { Vector2Int.right, new Vector2Int(0, 1) })
                    if (Z2VentChar(z.Plan, x + d.x, y + d.y) != ' ')
                        MarkDuct(cells, p, p + d);
                if (Z2VentChar(z.Plan, x, y) == '+')
                {
                    Vector2Int g = VentCellOf(p);
                    cells[g.y * w + g.x] = (byte)VentNetwork.Cell.Grate;
                }
            }

            // 5) 입구와 철창
            Transform mine = Go("Vents (2구역 환풍구 입구)", c.Level, Vector2.zero).transform;
            int built = 0, barred = 0;
            var blobFronts = new List<string>();
            for (int y = -17; y <= 18; y++)
            for (int x = 25; x <= 50; x++)
            {
                char ch = Z2VentChar(z.Plan, x, y);
                if ("NESWnesw".IndexOf(ch) < 0) continue;
                char face = char.ToUpperInvariant(ch);
                Vector2Int front = new Vector2Int(x, y) + Z2Dir(face);
                string room = RoomName(z, front);
                Vector2Int v = VentCellOf(new Vector2Int(x, y));
                if (!VentIn(v) || cells[v.y * w + v.x] == (byte)VentNetwork.Cell.Solid)
                {
                    Report.AppendLine($"환풍구: 입구 ({x},{y}) {room}에 덕트가 닿지 않는다.");
                    continue;
                }
                cells[v.y * w + v.x] = (byte)VentNetwork.Cell.Mouth;
                bool bars = char.IsLower(ch);
                VentMouth mouth = bars ? BuildVentBars(c, mine, x, y, face, room) : BuildVentMouth(c, mine, x, y, face, room);
                mouths.Add(mouth);
                z.Mouths.Add(mouth);
                if (bars) barred++;
                else built++;
            }

            network.Setup(c.View, VentOrigin, VentCellSize, VentW, VentH, cells, mouths);
            network.SetExtras(notes, below);
            EditorUtility.SetDirty(network);

            // 6) 확인: 덩어리마다 드나드는 입구 수
            blob = Z2VentBlobs(cells, w, h, out _);
            var perBlob = new Dictionary<int, List<string>>();
            foreach (VentMouth m in z.Mouths)
            {
                Vector2 at = (Vector2)ventPoint!.GetValue(m);
                Vector2Int vc = new(Mathf.FloorToInt((at.x - VentOrigin.x) / VentCellSize), Mathf.FloorToInt((at.y - VentOrigin.y) / VentCellSize));
                if (!VentIn(vc)) continue;
                int id = blob[vc.y * w + vc.x];
                if (!perBlob.TryGetValue(id, out var names)) perBlob[id] = names = new List<string>();
                names.Add(m.Barred ? m.RoomName + "(철창)" : m.RoomName);
            }
            foreach (var names in perBlob.Values) blobFronts.Add(string.Join("↔", names));
            Report.AppendLine($"환풍구: 2구역·옛 2구역 자리 덕트 {cleared}칸을 지우고, 입구 잃은 구멍 {orphanMouths}칸을 막다른 덕트로, 입구 없는 덩어리 {dropped}개({droppedCells}칸)를 지웠다.");
            Report.AppendLine($"환풍구: 문서 덕트 {ductCells}칸 · 입구 {built}개 · 철창 {barred}개, 덩어리 {perBlob.Count}개 — " + string.Join(" / ", blobFronts));
        }

        // 씬의 덕트 칸을 빌더 격자(VentOrigin, VentW×VentH)로 옮겨 담는다. 폭·칸 크기가 같고 원점이 칸 단위로 위아래만 다를 때만.
        private static byte[] Z2RegridVents(byte[] old, int w, int h, Vector2 origin, float size)
        {
            if (old == null || old.Length != w * h || w != VentW || !Mathf.Approximately(size, VentCellSize) ||
                !Mathf.Approximately(origin.x, VentOrigin.x)) return null;
            float shift = (origin.y - VentOrigin.y) / VentCellSize;
            int dy = Mathf.RoundToInt(shift);
            if (!Mathf.Approximately(shift, dy)) return null;
            if (dy == 0 && h == VentH) return (byte[])old.Clone();
            var cells = Enumerable.Repeat((byte)VentNetwork.Cell.Solid, VentW * VentH).ToArray();
            int lost = 0;
            for (int vy = 0; vy < h; vy++)
            for (int vx = 0; vx < w; vx++)
            {
                byte b = old[vy * w + vx];
                if (b == (byte)VentNetwork.Cell.Solid) continue;
                int ny = vy + dy;
                if (ny < 0 || ny >= VentH) lost++;
                else cells[ny * VentW + vx] = b;
            }
            Report.AppendLine($"환풍구: 씬의 덕트 격자를 {w}×{h}(원점 {origin})에서 {VentW}×{VentH}(원점 {VentOrigin})로 옮겼다" +
                (lost > 0 ? $" — 격자 밖으로 밀린 덕트 {lost}칸." : "."));
            return cells;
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
