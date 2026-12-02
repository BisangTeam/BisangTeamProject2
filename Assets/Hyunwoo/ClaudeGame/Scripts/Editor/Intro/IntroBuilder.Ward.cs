using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 내과 병동 (메인 홀 북서쪽). 바깥 고리 복도(5~17 × -17~-6)를 따라 병실 일곱, 안쪽에 처치실·린넨실·간호사실·투약 준비실.
    // 처치실과 린넨실은 문이 둘이라 고리 안쪽을 가로지르는 지름길이 된다. 숨을 곳은 사물함뿐이다.
    // 고리 북동쪽 모퉁이에서 위로 난 짧은 복도 끝에 이송 대기실이 있고, 그 너머 환자 이송 통로가 진료동으로 이어진다.
    public static partial class IntroBuilder
    {
        private static void BuildWard(Ctx c)
        {
            Texture2D dark = PropTex("metal_dark");

            // ── 고리 복도 ──
            Vector2[] corridorLamps =
            {
                new(5.5f, -16.5f), new(10.8f, -16.5f), new(16.5f, -16.5f), new(5.5f, -11.6f), new(17.5f, -11.6f),
                new(5.5f, -6.5f), new(11.2f, -5.5f), new(17.5f, -6.5f), new(5.5f, -2.6f), new(17.5f, -19.4f)
            };
            for (int i = 0; i < corridorLamps.Length; i++)
                Lamp(c.Lights, corridorLamps[i].x, corridorLamps[i].y, 0.36f, 2.3f, i is 2 or 7, speed: 3.5f, name: "Ward Corridor Lamp");
            Cart(c, 11.0f, -16.84f, FaceE, "Linen Cart (복도)", false);
            F(c, RaycastPropKind.Wheelchair, 5.22f, -12.6f, FaceN, "Wheelchair (복도)");
            F(c, RaycastPropKind.Stretcher, 17.8f, -12.0f, FaceN, "Stretcher (복도)");
            Prop(c, RaycastPropKind.IVStand, 16.7f, -6.7f, 0f, "IV Stand (복도)");
            Decor(c, Decor2("hydrant"), 6, -14, 'W', 0f, 0.2f, 0.26f, 0.42f);
            Decor(c, TeamWall("26_decal_scratches"), 16, -19, 'E', 0f, 0.35f, 0.4f, 0.3f);
            Decor(c, TeamWall("18_exit_sign"), 16, -5, 'S', -0.2f, 0.86f, 0.22f, 0.1f);
            Decor(c, TeamWall("27_decal_mold_water_damage"), 11, -18, 'S', 0f, 0.55f, 0.5f, 0.4f);
            FloorDecal(c, PropTex("decal_drag"), 17.5f, -18.6f, 0f, 0.5f, 1.4f);

            // ── 101호: 2인실 ──
            DoorSign(c, "sign_101", 6, -18, 'S');
            Bed(c, 1.9f, -20.47f, FaceS, "Bed 101-1");
            Bed(c, 4.1f, -20.47f, FaceS, "Bed 101-2");
            Block(c, "Bedside Cabinet", 2.6f, -20.75f, FaceS, 0.42f, 0.42f, 0.72f, PropTex("desk_drawers"), PropTex("desk_side"), PropTex("desk_top"));
            Prop(c, RaycastPropKind.Curtain, 3.32f, -20.0f, FaceE, "Bed Curtain");
            Prop(c, RaycastPropKind.IVStand, 1.3f, -19.1f, 0f, "IV Stand");
            Decor(c, TeamWall("01_window_normal"), 3, -22, 'S', 0f, 0.36f, 0.5f, 0.42f);
            Decor(c, TeamWall("20_nurse_call_button"), 1, -22, 'S', 0.3f, 0.4f, 0.08f, 0.1f);
            Lamp(c.Lights, 3.0f, -19.6f, 0.26f, 1.9f, false, name: "101 Lamp");

            // ── 102호: 1인실, 의자가 넘어져 있다 ──
            DoorSign(c, "sign_102", 9, -18, 'S');
            Bed(c, 7.53f, -20.1f, FaceE, "Bed 102");
            F(c, RaycastPropKind.Wheelchair, 10.3f, -19.4f, FaceW, "Wheelchair 102");
            Chair(c, 9.4f, -20.6f, 100f);
            Decor(c, TeamWall("01_window_normal"), 9, -22, 'S', 0f, 0.36f, 0.5f, 0.42f);

            // ── 103호: 비워진 방 (매트리스를 벽에 세워 두었다) ──
            DoorSign(c, "sign_103", 14, -18, 'S');
            F(c, RaycastPropKind.Stretcher, 12.5f, -20.0f, FaceS, "Stretcher 103 (빈 침상)");
            Block(c, "Mattress (세워 둠)", 15.55f, -20.55f, FaceS + 12f, 0.9f, 0.16f, 1.7f, PropTex("sheet_side"), PropTex("sheet_side"),
                PropTex("sheet_top"));
            CrateBox(c, 14.7f, -19.3f, 25f, "Belongings Box", false);
            FloorDecal(c, PropTex("decal_papers"), 13.9f, -20.4f, 40f, 0.7f, 0.5f);
            Decor(c, TeamWall("01_window_normal"), 14, -22, 'S', 0f, 0.36f, 0.5f, 0.42f);

            // ── 104호 ──
            DoorSign(c, "sign_104", 4, -16, 'E');
            Bed(c, 1.53f, -16.0f, FaceE, "Bed 104");
            Block(c, "Bedside Cabinet", 1.3f, -14.62f, FaceE, 0.42f, 0.42f, 0.72f, PropTex("desk_drawers"), PropTex("desk_side"), PropTex("desk_top"));
            Chair(c, 2.9f, -13.7f, 200f);
            Decor(c, TeamWall("01_window_normal"), 0, -16, 'E', 0f, 0.36f, 0.5f, 0.42f);
            Decor(c, TeamWall("19_oxygen_outlet"), 0, -15, 'E', 0f, 0.42f, 0.12f, 0.14f);

            // ── 105호: 심전도 모니터가 아직 켜져 있다 ──
            DoorSign(c, "sign_105", 18, -16, 'W');
            Bed(c, 21.47f, -16.0f, FaceW, "Bed 105");
            Transform ecg = Block(c, "ECG Monitor Cart (심전도)", 21.5f, -14.4f, FaceW, 0.4f, 0.4f, 0.95f, PropTex("console_side"));
            Box(ecg, "Box_Screen", 0f, 0.05f, 0.36f, 0.06f, 0.95f, 0.28f, DarkC, PropTex("console_on"), dark, dark, dark);
            Chair(c, 19.6f, -13.8f, FaceN);
            Plant(c, 21.6f, -13.45f);
            Decor(c, TeamWall("01_window_normal"), 22, -15, 'W', 0f, 0.36f, 0.5f, 0.42f);
            Ambient(c, "ECG Beep (105호 심전도)", 21.5f, -14.4f, ProcLoopClip.MonitorBeep, 0.28f, 5f);
            Lamp(c.Lights, 20.6f, -15.0f, 0.22f, 1.5f, false, false, name: "105 Monitor Glow");

            // ── 106호: 길쭉한 2인실 (쪽지) ──
            DoorSign(c, "sign_106", 4, -10, 'E');
            Bed(c, 1.53f, -11.2f, FaceE, "Bed 106-1");
            Bed(c, 1.53f, -6.4f, FaceE, "Bed 106-2");
            Block(c, "Bedside Cabinet", 1.3f, -8.8f, FaceE, 0.42f, 0.42f, 0.72f, PropTex("desk_drawers"), PropTex("desk_side"), PropTex("desk_top"));
            HideLocker(c, 3.87f, -11.6f, FaceW, "Locker 106");
            Paper(c, c.Records.Hospital.PatientNote, 1.75f, -6.35f, 0.66f, "paper_memo", Sheet, 30f);
            Decor(c, TeamWall("01_window_normal"), 0, -9, 'E', 0f, 0.36f, 0.5f, 0.42f);
            Lamp(c.Lights, 2.6f, -8.6f, 0.24f, 1.8f, true, speed: 5f, name: "106 Lamp");

            // ── 107호: 억제대가 달린 침대 ──
            DoorSign(c, "sign_107", 18, -10, 'W');
            GameObject bed107 = Bed(c, 21.47f, -10.4f, FaceW, "Bed 107 (억제대)");
            Box(bed107.transform, "Box_Strap1", 0f, 0.25f, 1.06f, 0.06f, 0.6f, 0.03f, DarkC, PropTex("strap"), PropTex("strap"), PropTex("strap"), PropTex("strap"));
            Box(bed107.transform, "Box_Strap2", 0f, -0.35f, 1.06f, 0.06f, 0.6f, 0.03f, DarkC, PropTex("strap"), PropTex("strap"), PropTex("strap"), PropTex("strap"));
            FloorDecal(c, PropTex("decal_blood"), 20.4f, -8.4f, 30f, 0.6f, 0.5f);
            Chair(c, 19.6f, -6.3f, 75f);
            Decor(c, TeamWall("03_window_barred"), 22, -8, 'W', 0f, 0.36f, 0.5f, 0.42f);
            Decor(c, TeamWall("25_decal_handprint"), 22, -11, 'W', 0f, 0.3f, 0.26f, 0.3f);

            // ── 처치실: 복도와 간호사실 양쪽으로 문 ──
            DoorSign(c, "sign_treat", 9, -16, 'N');
            F(c, RaycastPropKind.Gurney, 10.8f, -13.0f, FaceS, "Treatment Bed");
            F(c, RaycastPropKind.Sink, 7.11f, -14.3f, FaceE, "Treatment Sink");
            Carve(SupplyCabinet(c, 7.12f, -12.4f, FaceE, true, "Treatment Cabinet").gameObject, 0.5f, 0.4f);
            Prop(c, RaycastPropKind.Tray, 9.3f, -13.1f, FaceN, "Instrument Tray");
            BloodPack(c, 9.3f, -13.1f, 0.9f, 20f);
            Prop(c, RaycastPropKind.IVStand, 10.3f, -14.4f, 0f, "IV Stand");
            Decor(c, T("notice_wash"), 6, -13, 'E', 0f, 0.42f, 0.26f, 0.26f);
            Lamp(c.Lights, 9.0f, -13.4f, 0.32f, 2.0f, false, name: "Treatment Lamp");

            // ── 린넨·물품실: 북쪽·동쪽 문, 사물함 둘 ──
            DoorSign(c, "sign_linen2", 15, -16, 'N');
            F(c, RaycastPropKind.Shelf, 12.12f, -14.3f, FaceE, "Linen Shelf");
            F(c, RaycastPropKind.Shelf, 12.12f, -12.6f, FaceE, "Linen Shelf");
            HideLocker(c, 13.0f, -11.13f, FaceN, "Linen Locker");
            HideLocker(c, 13.5f, -11.13f, FaceN, "Linen Locker");
            Cart(c, 14.7f, -14.2f, FaceS, "Linen Cart", true);
            Lamp(c.Lights, 14.0f, -13.4f, 0.26f, 1.8f, true, speed: 2.5f, name: "Linen Lamp");

            // ── 간호사실: 남쪽 복도로 열린 카운터 ──
            DoorSign(c, "sign_nurse2", 6, -10, 'W');
            F(c, RaycastPropKind.Counter, 8.65f, -6.3f, FaceS, "Nurse Station Counter");
            F(c, RaycastPropKind.Counter, 9.95f, -6.3f, FaceS, "Nurse Station Counter");
            F(c, RaycastPropKind.Desk, 9.8f, -9.84f, FaceS, "Nurse Desk");
            F(c, RaycastPropKind.Desk, 11.4f, -9.84f, FaceS, "Nurse Desk");
            Transform deskMon = Group(c, "Nurse Monitor", 11.4f, -9.84f, FaceS);
            Monitor(deskMon, -0.2f, -0.15f, 0.755f, PropTex("console_on"));
            Chair(c, 9.8f, -9.2f, FaceN);
            Chair(c, 11.4f, -9.25f, FaceN + 20f);
            F(c, RaycastPropKind.FileCabinet, 12.84f, -9.7f, FaceW, "Chart Rack");
            Paper(c, c.Records.Hospital.NurseLog, 9.8f, -9.8f, 0.755f, "paper_clipboard", Sheet, 10f);
            DecorFit(c, T("board_ward"), 10, -11, 'S', 0f, 0.42f, 0.34f, "Ward Board (병동 현황)");
            Decor(c, TeamWall("14_wall_clock"), 12, -11, 'S', 0f, 0.78f, 0.15f, 0.15f);
            Lamp(c.Lights, 10.0f, -8.6f, 0.34f, 2.0f, false, name: "Nurse Station Lamp");

            // ── 투약 준비실: 간호사실과 복도 사이 ──
            DoorSign(c, "sign_med", 16, -10, 'E');
            Block(c, "Medicine Fridge", 14.55f, -9.85f, FaceS, 0.6f, 0.6f, 1.4f, PropTex("cabinet_front"), PropTex("locker_side"), PropTex("metal_top"));
            Block(c, "Medicine Cabinet", 15.0f, -7.16f, FaceN, 0.9f, 0.32f, 1.8f,
                AssetDatabase_Tex("Assets/Hyunwoo/Raycasting2D/Textures/HospitalFurniture/MedicineCabinet.png"));
            Block(c, "Prep Table", 15.6f, -9.85f, FaceS, 0.4f, 0.4f, 0.85f, PropTex("desk_side"), PropTex("desk_side"), PropTex("desk_top"));
            BloodPack(c, 15.6f, -9.85f, 0.86f, -15f);

            // ── 샤워·화장실 ──
            DoorSign(c, "sign_shower2", 4, -3, 'E');
            Prop(c, RaycastPropKind.Curtain, 1.6f, -3.3f, FaceS, "Shower Curtain");
            F(c, RaycastPropKind.Sink, 2.6f, -0.12f, FaceN, "Shower Sink");
            Decor(c, PropTex("mirror"), 2, 0, 'N', 0.1f, 0.48f, 0.22f, 0.26f);
            FloorDecal(c, T("puddle"), 1.7f, -3.0f, 0f, 0.8f, 0.6f);
            Ambient(c, "Drip (병동 샤워실)", 1.6f, -3.4f, ProcLoopClip.WaterDrip, 0.4f, 4f);
            Lamp(c.Lights, 2.4f, -2.2f, 0.22f, 1.5f, true, speed: 7f, name: "Shower Lamp");

            // ── 보호자 휴게실 ──
            DoorSign(c, "sign_family", 6, -4, 'W');
            F(c, RaycastPropKind.Bench, 8.8f, -3.89f, FaceS, "Family Sofa");
            Block(c, "Low Table", 8.8f, -2.75f, 0f, 0.9f, 0.5f, 0.42f, PropTex("desk_side"), PropTex("desk_side"), PropTex("desk_top"));
            Carve(Vending(c, 10.81f, -1.5f, FaceW).gameObject, 0.92f, 0.8f);
            Plant(c, 7.3f, -0.4f);
            Lamp(c.Lights, 8.6f, -2.0f, 0.3f, 1.9f, false, name: "Family Room Lamp");

            // ── 병동 입구: 메인 홀에서 들어오는 방 ──
            DecorFit(c, T("sign_ward_name"), 13, -5, 'S', 0f, 0.76f, 0.13f);
            DecorFit(c, T("notice_visit"), 11, -3, 'E', 0f, 0.38f, 0.36f);
            Decor(c, Decor2("hydrant"), 16, -5, 'S', 0f, 0.2f, 0.26f, 0.42f);
            F(c, RaycastPropKind.Bench, 12.12f, -2.0f, FaceE, "Entrance Bench");
            Plant(c, 16.6f, -3.6f);
            Lamp(c.Lights, 14.5f, -2.5f, 0.38f, 2.2f, false, name: "Ward Entrance Lamp");

            // ── 병동 당직실 ──
            DoorSign(c, "sign_duty", 17, -3, 'W');
            Bed(c, 20.9f, -3.47f, FaceS, "Duty Bed");
            F(c, RaycastPropKind.Desk, 19.0f, -0.16f, FaceN, "Duty Desk");
            Chair(c, 19.0f, -0.8f, FaceS);
            HideLocker(c, 21.87f, -1.0f, FaceW, "Duty Locker");
            Paper(c, c.Records.Hospital.DutyNote, 18.9f, -0.18f, 0.755f, "paper_memo", Sheet, -10f);
            Lamp(c.Lights, 20.0f, -2.0f, 0.26f, 1.8f, false, name: "Duty Lamp");

            // ── 환자 휴게실 (메인 홀 서쪽) ──
            DoorSign(c, "sign_dayroom2", 6, -1, 'W', 0.3f);
            Block(c, "Dayroom Table", 3.0f, 2.5f, 0f, 0.9f, 0.9f, 0.72f, PropTex("desk_side"), PropTex("desk_side"), PropTex("desk_top"));
            Block(c, "Dayroom Table", 7.0f, 2.6f, 0f, 0.9f, 0.9f, 0.72f, PropTex("desk_side"), PropTex("desk_side"), PropTex("desk_top"));
            Chair(c, 2.4f, 2.5f, FaceE);
            Chair(c, 3.6f, 2.4f, FaceW);
            Chair(c, 7.0f, 3.2f, FaceN + 15f);
            F(c, RaycastPropKind.Shelf, 2.0f, 4.9f, FaceN, "Dayroom Bookshelf");
            F(c, RaycastPropKind.WaitingChairs, 7.6f, 1.13f, FaceS, "Dayroom Chairs");
            Plant(c, 9.5f, 4.5f);
            Plant(c, 1.4f, 1.4f);
            Decor(c, TeamWall("01_window_normal"), 0, 2, 'E', 0f, 0.36f, 0.5f, 0.42f);
            Decor(c, TeamWall("11_poster_anatomy"), 8, 0, 'S', 0f, 0.36f, 0.32f, 0.42f);
            Lamp(c.Lights, 5.0f, 2.5f, 0.34f, 2.6f, false, name: "Dayroom Lamp");

            // ── 이송 대기실과 환자 이송 통로 ──
            DoorSign(c, "sign_transfer_wait", 18, -19, 'W');
            DecorFit(c, T("sign_staff_only"), 18, -21, 'W', 0f, 0.72f, 0.12f);
            F(c, RaycastPropKind.Stretcher, 20.2f, -20.6f, FaceE, "Transfer Stretcher");
            F(c, RaycastPropKind.Stretcher, 20.2f, -18.65f, FaceE, "Transfer Stretcher");
            F(c, RaycastPropKind.Wheelchair, 21.45f, -18.45f, FaceW, "Transfer Wheelchair");
            Block(c, "Transfer Log Stand (이송 대장)", 21.72f, -19.75f, FaceW, 0.42f, 0.36f, 1.05f, PropTex("desk_side"), PropTex("desk_side"),
                PropTex("desk_top"));
            Paper(c, c.Records.Hospital.TransferBook, 21.72f, -19.75f, 1.06f, "paper_folder", Sheet, 95f);
            Lamp(c.Lights, 20.2f, -19.6f, 0.24f, 1.8f, true, speed: 3f, name: "Transfer Wait Lamp");
            DecorFit(c, T("notice_transfer"), 22, -21, 'E', 0f, 0.36f, 0.36f);
            DoorSign(c, "sign_transfer", 29, -21, 'W');
            foreach (float x in new[] { 23.3f, 25.9f, 28.6f }) Prop(c, RaycastPropKind.Pipe, x, -20.88f, 0f, "Pipe");
            FloorDecal(c, PropTex("decal_drag"), 25.5f, -20.0f, 90f, 0.5f, 2.6f);
            Lamp(c.Lights, 24.2f, -20.0f, 0.22f, 1.8f, true, speed: 2f, name: "Transfer Passage Lamp");
            Lamp(c.Lights, 27.6f, -20.0f, 0.2f, 1.6f, false, name: "Transfer Passage Lamp");
            Ambient(c, "Transfer Air (이송 통로 환기)", 26.0f, -20.6f, ProcLoopClip.AirVent, 0.25f, 4f);

            // ── 진행 ──
            c.H.WardWake = Point(c.Points, "Ward Wake (07이 깨어나는 곳)", 6.0f, -16.5f);
            Checkpoint(c, "병동 진입 (방화문)", 14.5f, -5.55f, 1.0f, 0.5f, new Vector2(14.5f, -3.2f), FaceN, c.H.Flow.EnterWard);
            Checkpoint(c, "병동 진입 (환자 휴게실)", 5.5f, -0.6f, 1.0f, 0.5f, new Vector2(5.5f, 1.8f), FaceN, c.H.Flow.EnterWard);

            Waypoints(c, "Ward",
                new Vector2(5.5f, -16.5f), new Vector2(11.0f, -16.5f), new Vector2(16.5f, -16.5f), new Vector2(17.5f, -19.6f),
                new Vector2(5.5f, -11.5f), new Vector2(17.4f, -11.5f), new Vector2(5.5f, -6.5f), new Vector2(11.0f, -5.5f),
                new Vector2(16.5f, -5.5f), new Vector2(5.5f, -2.5f),
                new Vector2(3.0f, -19.4f), new Vector2(9.2f, -19.5f), new Vector2(13.6f, -19.5f), new Vector2(2.5f, -14.0f),
                new Vector2(20.0f, -14.4f), new Vector2(2.6f, -8.8f), new Vector2(20.0f, -8.0f), new Vector2(8.8f, -13.6f),
                new Vector2(14.0f, -13.4f), new Vector2(10.0f, -8.6f), new Vector2(8.6f, -1.8f), new Vector2(14.5f, -2.6f),
                new Vector2(20.0f, -1.6f), new Vector2(20.4f, -19.6f), new Vector2(5.0f, 2.6f));
        }
    }
}
