using System.Collections.Generic;
using Hyunwoo.Raycasting2D.Scripts;
using Seonho._09.SO.Scripts;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 서관 병동, 북측 복도, 관제동, 연구동.
    public static partial class Claude2Builder
    {
        // 벽에 붙은 기록물: 장식 이미지 + 읽기
        private static RecordPickup WallRecord(Ctx2 c, DocumentWritingDataSO record, string texturePath, int wx, int wy, Vector2Int face,
            float along, float elevation, float width, float height)
        {
            GameObject go = WallDecor(c, texturePath, wx, wy, face, along, elevation, width, height);
            go.name = "Record " + record.name;
            go.transform.SetParent(c.Paper, true);
            var pickup = go.AddComponent<RecordPickup>();
            S(pickup, "record", record);
            S(pickup, "reader", c.Reader);
            S(pickup, "prompt", "읽기");
            S(pickup, "focusOffset", new Vector2(0f, 0.05f));
            return pickup;
        }

        #region 서관

        private static void BuildWard(Ctx2 c)
        {
            // 복도
            Prop(c, RaycastPropKind.Stretcher, 9.6f, 18.5f, 90f);
            FloorDecal(c, "decal_drag", 12.5f, 28.6f, 0f, 0.6f, 2.2f);
            FloorDecal(c, "decal_blood", 12.5f, 30.2f, 60f, 0.8f, 0.8f);
            FloorDecal(c, "decal_papers", 12.5f, 21.5f, 10f, 1.0f, 1.0f);
            Sign(c, "sign_201", 11, 22, Right, 0f, 0.76f, 0.24f, 0.12f);
            Sign(c, "sign_202", 13, 22, Left, 0f, 0.76f, 0.24f, 0.12f);
            TeamDecor(c, "04_sign_room_203", 11, 26, Right, 0f, 0.72f, 0.3f, 0.15f);
            TeamDecor(c, "07_sign_isolation_room", 11, 27, Right, 0f, 0.7f, 0.42f, 0.21f);
            TeamDecor(c, "23_warning_subject_isolation", 11, 24, Right, 0f, 0.45f, 0.3f, 0.24f);
            Sign(c, "sign_nurse", 13, 26, Left, 0f, 0.76f, 0.32f, 0.12f);
            Sign(c, "sign_205", 11, 30, Right, 0f, 0.76f, 0.24f, 0.12f);
            Sign(c, "sign_shower", 13, 30, Left, 0f, 0.76f, 0.26f, 0.12f);
            Sign(c, "sign_linen", 11, 33, Right, 0f, 0.76f, 0.32f, 0.12f);
            TeamDecor(c, "11_poster_anatomy", 13, 20, Left, 0f, 0.32f, 0.28f, 0.37f);
            TeamDecor(c, "12_poster_circulation", 11, 31, Right, 0.1f, 0.32f, 0.3f, 0.35f);
            TeamDecor(c, "14_wall_clock", 13, 32, Left, 0f, 0.63f, 0.22f, 0.22f);
            TeamDecor(c, "27_decal_mold_water_damage", 11, 28, Right, 0f, 0.5f, 0.6f, 0.38f);
            TeamDecor(c, "20_nurse_call_button", 13, 23, Left, 0f, 0.4f, 0.18f, 0.14f);
            WallRecord(c, c.Records.Schedule, DocDir + "img_timetable.png", 13, 27, Left, 0f, 0.36f, 0.42f, 0.27f);
            foreach (var (x, y) in new[] { (15.5f, 18.5f), (12.5f, 21.5f), (12.5f, 26.5f), (12.5f, 31.5f) })
                c.WardLights.Add(Lamp(c.Powered, x, y, 0.85f, 2.2f, true, true, 4f + x * 0.1f));
            Lamp(c.Emergency, 12.5f, 24.0f, 0.4f, 1.4f, true, false, 2f);

            // 201호: 12번이 쓰던 방. 북쪽 벽 너머가 203호다.
            Bed(c, 8.4f, 22.45f, -90f, "Bed 12");
            Bed(c, 8.4f, 20.55f, -90f, "Bed 201-2");
            Paper(c, c.Records.Chart12, 8.6f, 22.45f, 0.7f, "paper_clipboard", new Vector2(0.24f, 0.34f), -84f);
            Prop(c, RaycastPropKind.Curtain, 8.5f, 21.5f, 0f, "Curtain", new Vector2(2.2f, 0f));
            Prop(c, RaycastPropKind.Locker, 10.907f, 22.75f, 90f);
            Prop(c, RaycastPropKind.IVStand, 9.6f, 20.3f, 0f);
            FloorDecal(c, "decal_papers", 9.8f, 22.6f, 200f, 0.7f, 0.7f);
            Lamp(c.Powered, 9.5f, 21.5f, 0.6f, 1.6f, false);

            // 202호
            Bed(c, 16.61f, 22.45f, 90f, "Bed 202-1");
            Bed(c, 16.61f, 20.55f, 90f, "Bed 202-2");
            Locker(c, 14.093f, 22.7f, -90f, true);
            Prop(c, RaycastPropKind.Curtain, 16.5f, 21.5f, 0f, "Curtain", new Vector2(2.2f, 0f));
            Lamp(c.Powered, 15.5f, 21.5f, 0.55f, 1.6f, true);

            // 203호 격리실: 07의 방. 불이 없다.
            Bed(c, 8.4f, 25.6f, -90f, "Bed 07 (구속대)");
            Paper(c, c.Records.Chart07, 8.6f, 25.6f, 0.7f, "paper_clipboard", new Vector2(0.24f, 0.34f), -96f);
            WallRecord(c, c.Records.Drawing, DocDir + "img_drawing.png", 7, 24, Right, 0.15f, 0.4f, 0.5f, 0.37f);
            Sign(c, "graffiti_12", 9, 23, Up, 0f, 0.2f, 0.8f, 0.36f);
            TeamDecor(c, "26_decal_scratches", 9, 27, Down, 0f, 0.3f, 0.35f, 0.35f);
            TeamDecor(c, "26_decal_scratches", 11, 26, Left, 0f, 0.1f, 0.35f, 0.35f);
            TeamDecor(c, "03_window_barred", 7, 26, Right, 0f, 0.3f, 0.5f, 0.5f);
            FloorDecal(c, "decal_blood", 9.6f, 24.5f, 120f, 0.8f, 0.8f);

            // 간호사실
            HideDesk(c, 15.5f, 26.885f, 180f, "Nurse Desk");
            Paper(c, c.Records.HeadNurse, 15.4f, 26.88f, DeskTop, "paper_memo", new Vector2(0.2f, 0.24f), 190f);
            Supply(c, Prop(c, RaycastPropKind.FileCabinet, 16.882f, 24.4f, 90f, "Blood Fridge"));
            Sign(c, "board_roster", 15, 23, Up, 0f, 0.4f, 0.36f, 0.27f);
            Sign(c, "board_cork", 13, 24, Right, 0f, 0.35f, 0.48f, 0.32f);
            Sign(c, "sign_dayroom", 17, 26, Left, 0f, 0.76f, 0.4f, 0.12f);
            c.WardLights.Add(Lamp(c.Powered, 15.5f, 25.5f, 0.7f, 1.8f, false));

            // 205호
            Bed(c, 8.4f, 29.5f, -90f, "Bed 205");
            Locker(c, 8.093f, 28.3f, -90f, true);
            Prop(c, RaycastPropKind.Crate, 10.4f, 30.6f, 20f);
            Lamp(c.Emergency, 9.5f, 29.5f, 0.35f, 1.2f, true, false, 7f);

            // 샤워실: 당직 경비의 시신과 관리자 키
            Prop(c, RaycastPropKind.Curtain, 16.1f, 28.7f, 90f, "Shower Curtain", new Vector2(2.4f, 0f));
            Prop(c, RaycastPropKind.Curtain, 16.1f, 30.25f, 90f, "Shower Curtain", new Vector2(2.4f, 0f));
            Prop(c, RaycastPropKind.Sink, 14.6f, 28.08f, 0f);
            Prop(c, RaycastPropKind.Sink, 15.4f, 28.08f, 0f);
            Locker(c, 14.093f, 30.6f, -90f, true);
            Prop(c, RaycastPropKind.BodyBag, 16.55f, 30.35f, 18f, "Guard (최용수)", new Vector2(1f, 1f), 0f);
            FloorDecal(c, "decal_blood", 16.0f, 30.2f, 0f, 1.0f, 1.0f);
            FloorDecal(c, "decal_drag", 14.8f, 29.5f, 70f, 0.6f, 1.6f);
            ItemPickup guardKey = KeyItem(c, "guard_key", "관리자 키", null, "item_keyring", 15.75f, 29.95f, 0.004f,
                new Vector2(0.16f, 0.16f), 30f, "열쇠 줍기");
            S(guardKey, "attachedRecord", c.Records.GuardNote);
            OnUse(guardKey, "onTaken", c.Director.OnGuardKeyTaken);
            Lamp(c.Emergency, 15.2f, 29.0f, 0.4f, 1.3f, true, false, 8f);

            // 린넨 창고
            Prop(c, RaycastPropKind.Shelf, 9.0f, 33.93f, 180f);
            Prop(c, RaycastPropKind.Shelf, 10.3f, 33.93f, 180f);
            Locker(c, 8.093f, 32.4f, -90f, true);
            Prop(c, RaycastPropKind.Crate, 10.3f, 32.3f, 0f);

            // 환자 휴게실
            Prop(c, RaycastPropKind.Desk, 19.5f, 23.0f, 0f, "Day Room Table");
            Paper(c, c.Records.Letter, 19.45f, 23.02f, DeskTop, "paper_sheet", Sheet, 14f);
            Prop(c, RaycastPropKind.Bench, 19.5f, 20.23f, 0f);
            Prop(c, RaycastPropKind.Bench, 19.5f, 26.84f, 180f);
            Prop(c, RaycastPropKind.Wheelchair, 18.5f, 25.5f, 160f);
            TeamDecor(c, "01_window_normal", 21, 22, Left, 0f, 0.3f, 0.6f, 0.55f);
            TeamDecor(c, "01_window_normal", 21, 24, Left, 0f, 0.3f, 0.6f, 0.55f);
            Lamp(c.Powered, 19.5f, 23.0f, 0.55f, 1.8f, false);
        }

        #endregion

        #region 북측 복도 · 관제동

        private static void BuildNorth(Ctx2 c)
        {
            Lamp(c.Powered, 27.5f, 25.0f, 0.7f, 2.0f, false);
            Lamp(c.Powered, 27.5f, 31.0f, 0.7f, 2.0f, true, true, 5f);
            TeamDecor(c, "18_exit_sign", 28, 30, Left, 0f, 0.78f, 0.36f, 0.2f);
            TeamDecor(c, "24_decal_dried_stain", 26, 27, Right, 0f, 0.04f, 0.5f, 0.38f);
            foreach (float x in new[] { 15.5f, 22.0f, 31.0f }) Lamp(c.Powered, x, 35.5f, 0.75f, 2.2f, x > 30f);
            TeamDecor(c, "03_window_barred", 18, 34, Up, 0f, 0.3f, 0.5f, 0.5f);
            TeamDecor(c, "03_window_barred", 24, 34, Up, 0f, 0.3f, 0.5f, 0.5f);
            Sign(c, "sign_research", 33, 36, Down, 0f, 0.75f, 0.5f, 0.12f);

            // 서관 뒷문: 북쪽에서만 빗장을 뽑을 수 있다.
            UseSpot bar = Use(c, "Ward Back Door Bar (빗장)", 12.5f, 35.25f, "빗장 뽑기", 1.0f);
            S(bar, "opensDoor", true);
            S(bar, "noise", 4f);
            OnUse(bar, "onUsed", c.Director.OnWardBackDoor);

            // 관제동 출입문: 카드 리더
            Sign(c, "sign_control", 19, 36, Down, 0f, 0.75f, 0.5f, 0.12f);
            Sign(c, "card_reader", 21, 36, Down, -0.2f, 0.4f, 0.09f, 0.13f);
            UseSpot reader = Use(c, "Card Reader (관제동)", 20.6f, 35.45f, "출입 카드 대기", 1.0f);
            S(reader, "opensDoor", true);
            S(reader, "needsPower", true);
            S(reader, "noPowerMessage", "카드 리더가 꺼져 있다.");
            S(reader, "requiredItem", "pi_card");
            S(reader, "missingItemMessage", "카드 리더에 빨간 불. 연구동 사람의 출입 카드가 필요하다.");
            S(reader, "doneFlag", "control_open");
            S(reader, "consumeItem", true);
            OnUse(reader, "onUsed", c.Director.OnControlDoor);

            // 전실
            Locker(c, 17.093f, 37.6f, -90f, true);
            Prop(c, RaycastPropKind.Bench, 21.4f, 37.165f, 0f);
            Sign(c, "sign_controlroom", 23, 39, Left, 0f, 0.75f, 0.5f, 0.12f);
            Sign(c, "sign_server", 20, 39, Down, 0f, 0.75f, 0.28f, 0.12f);
            Sign(c, "sign_relay", 16, 38, Right, 0f, 0.75f, 0.28f, 0.12f);
            Lamp(c.Powered, 20.0f, 38.0f, 0.7f, 2.0f, false);
            Lamp(c.Powered, 15.5f, 40.5f, 0.5f, 1.6f, true);

            // 배전실: 차단기 넷. 3번만 번호표가 찢겨 있다.
            for (int n = 1; n <= 4; n++)
            {
                float x = 10.2f + (n - 1) * 0.7f;
                GameObject unit = Prop(c, RaycastPropKind.Breaker, x, 41.978f, 180f, "Breaker " + n, custom: PropTex("breaker_" + n), collider: false);
                var breaker = unit.AddComponent<BreakerSwitch>();
                S(breaker, "number", n);
                S(breaker, "lever", unit.transform.Find("Box_Lever").GetComponent<RaycastBox2D>());
                S(breaker, "leverDrop", 0.065f);
                S(breaker, "focusOffset", new Vector2(0f, 0.06f));
                S(breaker, "reach", 1.1f);
                c.Breakers.Add(breaker);
            }
            TeamDecor(c, "17_electrical_panel", 8, 39, Right, 0f, 0.36f, 0.3f, 0.29f);
            TeamDecor(c, "22_warning_no_entry", 8, 38, Right, 0f, 0.45f, 0.24f, 0.23f);
            Prop(c, RaycastPropKind.Pipe, 9.1f, 37.1f, 0f);
            Prop(c, RaycastPropKind.Pipe, 13.9f, 41.9f, 0f);
            FloorDecal(c, "decal_papers", 11.5f, 39.5f, 0f, 0.4f, 0.4f);
            Lamp(c.Powered, 11.5f, 39.5f, 0.6f, 2.0f, true, true, 7f);

            // 서버실
            foreach (float x in new[] { 18.0f, 19.4f, 20.8f, 22.2f }) Prop(c, RaycastPropKind.Shelf, x, 42.93f, 180f, "Rack");
            Prop(c, RaycastPropKind.Desk, 21.8f, 40.115f, 0f, "Server Desk");
            Paper(c, c.Records.Comms, 21.7f, 40.12f, DeskTop, "paper_sheet", Sheet, 6f);
            Fuel(c, 17.4f, 40.4f, -20f);
            Lamp(c.Powered, 19.5f, 41.5f, 0.55f, 1.8f, false);

            // 중앙 관제실: 원격 제어 설비
            GameObject console = Prop(c, RaycastPropKind.Console, 28.0f, 42.85f, 180f, "Remote Control Console (원격 제어 설비)");
            c.FacilityB = ScreenOn(c, console, "Box_Screen", new[] { "console_off", "console_on", "console_nocarrier" }, new Vector2(28.0f, 42.3f), 0.6f);
            UseSpot facility = Use(c, "Facility B (원격 제어 설비)", 28.0f, 42.3f, "원격 제어 설비 가동", 1.1f);
            S(facility, "needsPower", true);
            S(facility, "noPowerMessage", "설비가 꺼져 있다. 발전기가 멈췄다.");
            OnUse(facility, "onUsed", c.Director.OnFacilityB);
            HideDesk(c, 31.885f, 39.5f, 90f, "Operator Desk");
            Paper(c, c.Records.Fax, 31.88f, 39.5f, DeskTop, "paper_sheet", Sheet, 84f);
            Prop(c, RaycastPropKind.Desk, 24.115f, 41.5f, -90f, "Operator Desk 2");
            Paper(c, c.Records.ControlSpec, 24.12f, 41.5f, DeskTop, "paper_folder", new Vector2(0.28f, 0.36f), -94f);
            Locker(c, 31.907f, 37.4f, 90f, true);
            WallRecord(c, c.Records.Wiring, DocDir + "img_wiring.png", 25, 43, Down, 0f, 0.35f, 0.6f, 0.42f);
            WallDecor(c, PropDir + "cctv_on.png", 30, 43, Down, 0f, 0.9f, 0.9f, 0.22f);
            Prop(c, RaycastPropKind.Gurney, 26.0f, 38.5f, 70f, "Gurney (덮인 시신)");
            FloorDecal(c, "decal_blood", 27.0f, 40.5f, 30f, 1.2f, 1.2f);
            TeamDecor(c, "26_decal_scratches", 32, 41, Left, 0f, 0.3f, 0.35f, 0.35f);
            Lamp(c.Powered, 26.0f, 40.0f, 0.8f, 2.4f, false);
            Lamp(c.Powered, 30.0f, 40.0f, 0.8f, 2.4f, true, true, 3f);
        }

        #endregion

        #region 연구동

        private static void BuildResearch(Ctx2 c)
        {
            foreach (float x in new[] { 38f, 42f, 47f, 52f }) c.NorthLights.Add(Lamp(c.Powered, x, 35.5f, 0.75f, 2.2f, x > 50f));
            Sign(c, "sign_lab", 36, 36, Down, 0f, 0.75f, 0.32f, 0.12f);
            Sign(c, "sign_or", 43, 36, Down, 0f, 0.75f, 0.36f, 0.16f);
            Sign(c, "sign_pi", 50, 36, Down, 0f, 0.75f, 0.42f, 0.12f);
            Sign(c, "sign_specimen", 54, 36, Down, 0f, 0.75f, 0.42f, 0.12f);
            Sign(c, "sign_observation", 48, 34, Up, 0f, 0.75f, 0.36f, 0.12f);
            Sign(c, "board_poster", 39, 34, Up, 0f, 0.3f, 0.3f, 0.42f);

            // 실험실
            foreach (float x in new[] { 34.0f, 34.45f, 34.9f })
            {
                Prop(c, RaycastPropKind.Desk, x, 39.4f, 0f, "Lab Bench");
                Prop(c, RaycastPropKind.Desk, x, 39.86f, 180f, "Lab Bench");
            }
            Paper(c, c.Records.LabLog, 34.45f, 39.4f, DeskTop, "paper_sheet", Sheet, 8f);
            Paper(c, c.Records.SafeHint, 34.95f, 39.86f, DeskTop, "paper_memo", new Vector2(0.16f, 0.16f), 200f);
            Prop(c, RaycastPropKind.Shelf, 36.5f, 41.93f, 180f);
            Prop(c, RaycastPropKind.Shelf, 37.9f, 41.93f, 180f);
            Prop(c, RaycastPropKind.FileCabinet, 38.882f, 37.6f, 90f);
            Prop(c, RaycastPropKind.IVStand, 36.6f, 38.0f, 0f);
            Sign(c, "board_poster", 32, 39, Right, 0f, 0.3f, 0.3f, 0.42f);
            FloorDecal(c, "decal_papers", 36.5f, 39.0f, 30f, 1.4f, 1.4f);
            Lamp(c.Powered, 36.0f, 39.5f, 0.85f, 2.4f, false);

            // 수술실
            Prop(c, RaycastPropKind.OperatingTable, 42.5f, 39.5f, 0f);
            Billboard(c, "Surgical Lamp", DecorDir + "surgical_lamp.png", 42.5f, 39.5f, 0.12f, 0.8f);
            Billboard(c, "Dressing Trolley", "Assets/Hyunwoo/Raycasting2D/Textures/HospitalFurniture/DressingTrolley.png", 41.1f, 38.3f, 0.36f, 0f);
            Prop(c, RaycastPropKind.Desk, 44.885f, 41.2f, 90f, "OR Side Desk");
            Paper(c, c.Records.Surgery, 44.88f, 41.2f, DeskTop, "paper_form", Sheet, 92f);
            Prop(c, RaycastPropKind.Sink, 40.6f, 37.08f, 0f);
            FloorDecal(c, "decal_blood", 42.5f, 39.0f, 0f, 1.4f, 1.4f);
            FloorDecal(c, "decal_blood", 43.6f, 38.0f, 70f, 0.8f, 0.8f);
            FloorDecal(c, "decal_drag", 42.4f, 37.6f, 0f, 0.6f, 1.4f);
            Lamp(c.Powered, 42.5f, 39.5f, 1.0f, 2.2f, true, false, 3f);

            // 책임연구원실: 금고 (0611)
            Prop(c, RaycastPropKind.Desk, 49.5f, 40.2f, 180f, "PI Desk");
            Paper(c, c.Records.FamilyPhoto, 49.25f, 40.2f, DeskTop, "img_family_front", new Vector2(0.16f, 0.13f), 174f);
            Paper(c, c.Records.PiMemo, 49.8f, 40.25f, DeskTop, "paper_memo", new Vector2(0.16f, 0.14f), 160f);
            Prop(c, RaycastPropKind.Shelf, 47.07f, 41.0f, -90f);
            Prop(c, RaycastPropKind.Shelf, 47.07f, 39.6f, -90f);
            Locker(c, 51.907f, 37.5f, 90f, true);
            TeamDecor(c, "01_window_normal", 52, 40, Left, 0f, 0.3f, 0.6f, 0.55f);
            Sign(c, "graffiti_sorry", 51, 43, Down, 0f, 0.2f, 0.45f, 0.2f);
            BuildSafe(c);
            Lamp(c.Powered, 49.5f, 40.0f, 0.7f, 2.0f, false);

            // 표본 보관실
            foreach (float x in new[] { 54.0f, 55.4f, 56.8f }) Prop(c, RaycastPropKind.Shelf, x, 40.93f, 180f);
            Prop(c, RaycastPropKind.FileCabinet, 57.882f, 37.6f, 90f, "Cold Storage");
            Prop(c, RaycastPropKind.BigCrate, 53.7f, 37.5f, 0f, "Specimen Crate", custom: PropTex("crate_transport"));
            Fuel(c, 55.5f, 37.4f, 10f);
            Lamp(c.Powered, 55.5f, 39.0f, 0.5f, 1.8f, true, true, 6f);

            // 관찰 병실: 07과 12의 침대가 나란히
            Bed(c, 45.2f, 33.61f, 180f, "Observation Bed 07");
            Bed(c, 49.6f, 33.61f, 180f, "Observation Bed 12");
            Prop(c, RaycastPropKind.Crate, 47.3f, 31.6f, 0f, "Monitor Cart");
            Paper(c, c.Records.EcgSync, 47.3f, 31.62f, 0.745f, "paper_sheet", new Vector2(0.3f, 0.2f), 4f);
            Supply(c, Prop(c, RaycastPropKind.FileCabinet, 50.882f, 28.4f, 90f, "Blood Fridge"));
            Locker(c, 44.093f, 28.6f, -90f, true);
            Prop(c, RaycastPropKind.Stretcher, 48.5f, 29.3f, 80f);
            TeamDecor(c, "02_window_broken", 43, 29, Right, 0f, 0.3f, 0.6f, 0.55f);
            TeamDecor(c, "23_warning_subject_isolation", 51, 31, Left, 0f, 0.45f, 0.3f, 0.24f);
            Lamp(c.Powered, 47.5f, 31.0f, 0.75f, 2.4f, false);

            // 처치 준비실
            foreach (float x in new[] { 39.0f, 39.8f, 40.6f }) Prop(c, RaycastPropKind.Sink, x, 33.92f, 180f);
            Prop(c, RaycastPropKind.Shelf, 38.07f, 30.5f, -90f);
            Prop(c, RaycastPropKind.Stretcher, 41.5f, 30.5f, 0f);
            Prop(c, RaycastPropKind.BodyBag, 41.5f, 30.5f, 0f, "Body Bag", new Vector2(1f, 1f), 0.69f);
            Locker(c, 42.907f, 29.4f, 90f, true);
            Lamp(c.Powered, 40.5f, 31.5f, 0.6f, 1.8f, false);
        }

        private static void Billboard(Ctx2 c, string name, string texture, float x, float y, float height, float elevation)
        {
            GameObject go = Go(name, c.Props, new Vector2(x, y));
            var sprite = go.AddComponent<RaycastSprite2D>();
            S(sprite, "image", AssetDatabase.LoadAssetAtPath<Texture2D>(texture));
            S(sprite, "height", height);
            S(sprite, "elevation", elevation);
        }

        // 벽 금고: 번호를 맞추면 문이 사라지고 출입 카드와 마지막 기록이 드러난다.
        private static void BuildSafe(Ctx2 c)
        {
            GameObject safe = Prop(c, RaycastPropKind.WallSafe, 50.5f, 42.933f, 180f, "PI Wall Safe (금고)");
            var keypad = safe.AddComponent<Keypad>();
            S(keypad, "code", "0611");
            S(keypad, "title", "금고 번호 (네 자리)");
            S(keypad, "prompt", "금고 번호 누르기");
            S(keypad, "focusOffset", new Vector2(0f, 0.08f));
            S(keypad, "reach", 1.0f);

            GameObject contents = Go("Safe Contents", safe.transform, safe.transform.position);
            ItemPickup card = KeyItem(c, "pi_card", "출입 카드 (한서경)", "pi_card", "item_card", 50.4f, 42.84f, 1.01f,
                new Vector2(0.16f, 0.11f), 180f, "출입 카드 꺼내기");
            card.transform.SetParent(contents.transform, true);
            OnUse(card, "onTaken", c.Director.OnCardTaken);
            RecordPickup letter = Paper(c, c.Records.LastLetter, 50.62f, 42.84f, 1.015f, "paper_memo", new Vector2(0.14f, 0.12f), 170f);
            letter.transform.SetParent(contents.transform, true);
            contents.SetActive(false);

            var onSolved = (UnityEngine.Events.UnityEvent)typeof(Keypad)
                .GetField("onSolved", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(keypad);
            UnityEventTools.AddBoolPersistentListener(onSolved, contents.SetActive, true);
            UnityEventTools.AddBoolPersistentListener(onSolved, safe.transform.Find("Box_Door").gameObject.SetActive, false);
            EditorUtility.SetDirty(keypad);
        }

        #endregion
    }
}
