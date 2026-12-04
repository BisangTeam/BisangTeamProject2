using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 2구역 06 의료진 사무 구역과 07 의료 기록 보관소. 평면은 IntroBuilder.Zone2Map.cs.
    //  · 사무 구역은 관제실 동쪽 문(53,-13)에서 ㄱ자로 꺾인 의료진 복도를 따라 의무기록실·과장실·회의실·공동 사무실·휴게실·당직실이 붙어 있다.
    //    휴게실 서쪽 문(52,-3)은 회복실로 이어져 고리가 된다.
    //  · 과장실 책상의 지시서(H_25)가 지하 연구 시설(B2)을 처음으로 말한다. 과장실 벽의 출입 통제반이 보관소 문(55,-17)을 연다.
    //    의무기록실 쪽 보관소 문 옆에는 잠금 표시등이 있다 (빨강 → 초록).
    //  · 보관소는 키 큰 이중 서가 넷이 동서로 늘어선 뱀길이다. 서가 사이로는 너머가 보이지 않는다.
    //    가·나 열 가운데 토막은 바퀴 달린 이동 서가라 손으로 밀면 북쪽 통로로 밀려나 남쪽 통로에서 비상문 통로로 곧장 가는 지름길이 열린다
    //    (밀지 않아도 뱀길로 다 갈 수 있다). 비상문(62,-22)은 증축 관제실 장치를 켜야 열린다. 북쪽 끝 문(61,-26)이 물류 이송 통로다.
    public static partial class IntroBuilder
    {
        #region 06 의료진 사무 구역

        private static void Zone2Offices(Ctx c)
        {
            HospitalRecordSet h = c.Records.Hospital;
            Texture2D metal = PropTex("metal_top");

            // ── 의료진 복도 (x 54~59, y -13 / x 59, y -12~-6) ──
            WaterCooler(c, 59.78f, -10.6f);
            DecorFit(c, T("poster_staff"), 54, -14, 'S', 0f, 0.4f, 0.36f);
            DoorSign(c, "sign_records", 57, -14, 'S', -0.3f);
            DoorSign(c, "sign_chief", 60, -13, 'W', 0.3f);
            DoorSign(c, "sign_meeting2", 60, -9, 'W', 0.3f);
            DoorSign(c, "sign_office2", 58, -10, 'E', 0.3f);
            DoorSign(c, "sign_lounge", 60, -6, 'W', 0.3f);
            Lamp(c.Lights, 56.5f, -12.5f, 0.32f, 2.0f, false, name: "Doctors Corridor Lamp");
            Lamp(c.Lights, 59.5f, -9.6f, 0.3f, 2.0f, false, name: "Doctors Corridor Lamp");
            Lamp(c.Lights, 59.5f, -6.4f, 0.26f, 1.8f, true, speed: 3f, name: "Doctors Corridor Lamp");

            // ── 의무기록실 (x 54~57, y -16~-15): 북쪽 벽 문(55,-17)이 보관소. 과장실에서 열기 전까지 잠겨 있다 ──
            F(c, RaycastPropKind.FileCabinet, 54.25f, -15.6f, FaceE, "Chart Cabinet (의무기록실)");
            F(c, RaycastPropKind.FileCabinet, 54.25f, -14.95f, FaceE, "Chart Cabinet (의무기록실)");
            Bookcase(c, Case.Archive, 57.78f, -15.0f, FaceW);
            F(c, RaycastPropKind.Desk, 57.2f, -15.85f, FaceS, "Records Desk (의무기록실 책상)");
            DeskThings(c, 57.2f, -15.85f, FaceS, DeskTop, (Thing.PcOff, -0.15f), (Thing.Binders, 0.35f));
            Chair(c, 57.2f, -15.4f, FaceN + 10f);
            ConsoleScreen reader = DoorLamp(c, "Archive Door Lamp (보관소 문 잠금 표시등)", 56.25f, -15.98f, FaceS);
            DoorSign(c, "sign_archive3", 54, -17, 'S', 0.3f);
            DecorFit(c, T("notice_archive"), 57, -17, 'S', 0f, 0.36f, 0.34f);
            Lamp(c.Lights, 55.8f, -15.2f, 0.3f, 1.8f, false, name: "Records Room Lamp");

            // ── 과장실 (x 61~63, y -14~-11) ──
            // 동쪽에 과장 책상(문을 본다), 북쪽 벽에 책장과 보관소 출입 통제반.
            F(c, RaycastPropKind.Desk, 63.2f, -12.4f, FaceE, "Chief Desk (과장 책상)");
            DeskThings(c, 63.2f, -12.4f, FaceE, DeskTop, (Thing.Lamp, -0.38f), (Thing.Phone, 0.32f), (Thing.Papers, 0.02f));
            Paper(c, h.ChiefOrder, 63.12f, -12.25f, DeskTop, "paper_folder", Sheet, 96f);
            Chair(c, 63.66f, -12.4f, FaceW);
            Chair(c, 62.45f, -12.75f, FaceE + 12f);
            Chair(c, 62.45f, -12.05f, FaceE - 8f);
            Bookcase(c, Case.Dark, 61.65f, -13.82f, FaceS);
            Bookcase(c, Case.Glass, 62.55f, -13.8f, FaceS);
            CoatRack(c, 61.22f, -10.25f);
            PlantTall(c, 63.7f, -10.3f, false);
            Transform panel = Group(c, "Archive Access Panel (보관소 출입 통제반)", 63.55f, -13.97f, FaceS);
            ConsoleScreen access = Screen(c, panel, 0f, 0f, 0.95f, new[] { "access_locked", "access_open" }, 63.55f, -13.7f);
            UseSpot open = Use(c, "보관소 문 열기", 63.55f, -13.62f, "보관소 문 열기", null, 1.0f, doneFlag: "archive_unlocked", noise: 1.5f);
            OnUseInt(open, "onUsed", access.Show, 1);
            OnUseInt(open, "onUsed", reader.Show, 1);
            if (c.Gates.TryGetValue(DoorArchive, out StoryGate archive)) OnUseBool(open, "onUsed", archive.Unlock, false);
            else Report.AppendLine("과장실: 보관소 문(" + DoorArchive + ")을 못 찾아 출입 통제반을 잇지 못했다.");
            Lamp(c.Lights, 62.3f, -12.0f, 0.34f, 2.0f, false, name: "Chief Office Lamp");

            // ── 회의실 (x 61~63, y -9~-7) ──
            Block(c, "Meeting Table (회의 탁자)", 62.6f, -7.5f, FaceN, 1.0f, 2.2f, 0.74f, PropTex("desk_side"), PropTex("desk_side"), PropTex("desk_top"));
            Chair(c, 62.08f, -7.85f, FaceE);
            Chair(c, 62.08f, -7.15f, FaceE + 10f);
            Chair(c, 63.12f, -7.8f, FaceW - 6f);
            Chair(c, 63.12f, -7.1f, FaceW);
            DeskThings(c, 62.6f, -7.5f, FaceN, 0.74f, (Thing.Papers, 0.15f), (Thing.Mug, -0.3f));
            Paper(c, h.ClinicMemo, 62.55f, -7.7f, 0.74f, "paper_memo", Sheet, 124f);
            DecorFit(c, T("whiteboard_duty"), 64, -8, 'W', 0f, 0.38f, 0.34f, "Whiteboard (회의실)");
            Lamp(c.Lights, 62.5f, -7.6f, 0.3f, 1.9f, false, name: "Meeting Room Lamp");

            // ── 공동 사무실 (x 54~57, y -11~-7): 서쪽 벽 환기구(53,-9)와 남쪽 벽 환기구(55,-6) 앞은 비운다 ──
            F(c, RaycastPropKind.Desk, 54.15f, -10.3f, FaceE, "Office Desk (공동 사무실)");
            DeskThings(c, 54.15f, -10.3f, FaceE, DeskTop, (Thing.Pc, 0.1f), (Thing.Mug, -0.35f));
            Chair(c, 54.62f, -10.3f, FaceW + 15f);
            Prop(c, RaycastPropKind.Desk, 54.15f, -7.1f, FaceE, "Office Desk (공동 사무실)");
            DeskThings(c, 54.15f, -7.1f, FaceE, DeskTop, (Thing.PcOff, -0.1f), (Thing.Papers, 0.3f));
            Chair(c, 54.62f, -7.2f, FaceW);
            Transform partition = Group(c, "Cubicle Partition (칸막이)", 55.85f, -8.6f, FaceE);
            Box(partition, "Box_Partition", 0f, 0f, 2.6f, 0.05f, 0f, 1.3f, TileC, PropTex("chair_back"), PropTex("chair_back"), metal, metal);
            Solid(partition, 2.6f, 0.05f);
            F(c, RaycastPropKind.Desk, 57.85f, -10.35f, FaceW, "Office Desk (공동 사무실)");
            DeskThings(c, 57.85f, -10.35f, FaceW, DeskTop, (Thing.Pc, -0.1f), (Thing.Plant, 0.3f));
            Paper(c, h.OfficeCircular, 57.8f, -10.2f, DeskTop, "paper_form", Sheet, 260f);
            Chair(c, 57.38f, -10.3f, FaceE);
            F(c, RaycastPropKind.Desk, 57.85f, -6.95f, FaceW, "Office Desk (공동 사무실)");
            DeskThings(c, 57.85f, -6.95f, FaceW, DeskTop, (Thing.PcOff, 0.1f), (Thing.Binders, -0.3f));
            Block(c, "Printer (공동 사무실 프린터)", 56.1f, -10.78f, FaceS, 0.5f, 0.42f, 0.95f, T("printer_front"), T("printer_stand"),
                T("printer_top"));
            Bookcase(c, Case.Binders, 55.2f, -10.82f, FaceS);
            Lamp(c.Lights, 56.0f, -9.6f, 0.3f, 2.0f, false, name: "Shared Office Lamp");
            Lamp(c.Lights, 56.0f, -7.0f, 0.26f, 1.8f, true, speed: 2f, name: "Shared Office Lamp");

            // ── 의료진 휴게실 (x 53~59, y -4~-2): 남쪽 벽 환기구(55,-1) 앞은 비운다 ──
            F(c, RaycastPropKind.Bench, 54.0f, -1.12f, FaceN, "Lounge Sofa (의료진 휴게실)");
            LowTable(c, 54.0f, -1.85f, FaceN);
            DeskThings(c, 54.0f, -1.85f, FaceN, 0.42f, (Thing.Mug, -0.2f), (Thing.Books, 0.15f));
            Block(c, "Kitchenette (간이 싱크대)", 56.0f, -3.86f, FaceS, 1.6f, 0.6f, 0.9f, PropTex("desk_drawers"), PropTex("desk_side"), PropTex("sink_top"));
            DeskThings(c, 56.0f, -3.86f, FaceS, 0.9f, (Thing.Mug, 0.3f), (Thing.Glassware, -0.4f));
            Block(c, "Small Fridge (소형 냉장고)", 57.2f, -3.85f, FaceS, 0.55f, 0.55f, 0.85f, T("cooler_front"), T("cooler_side"), T("cooler_top"));
            Vending(c, 53.4f, -3.8f, FaceS);
            Tv(c, 55, -5, 'S');
            Block(c, "Lounge Table (휴게실 탁자)", 58.2f, -2.2f, 0f, 0.8f, 0.8f, 0.72f, PropTex("desk_side"), PropTex("desk_side"), PropTex("desk_top"));
            Chair(c, 58.2f, -2.75f, FaceS + 160f);
            Chair(c, 58.72f, -2.05f, FaceW);
            DoorSign(c, "sign_duty", 60, -4, 'W', 0.3f);
            Ambient(c, "Fridge Hum (의료진 휴게실 냉장고)", 57.2f, -3.8f, ProcLoopClip.PowerHum, 0.15f, 3f);
            Lamp(c.Lights, 55.5f, -2.5f, 0.34f, 2.0f, false, name: "Doctors Lounge Lamp");
            Lamp(c.Lights, 58.5f, -2.5f, 0.3f, 1.9f, false, name: "Doctors Lounge Lamp");

            // ── 당직실 (x 61~63, y -4~-2): 동쪽 벽 환기구(64,-3) 앞은 비운다 ──
            Bed(c, 63.45f, -1.6f, FaceW, "Bed (당직실)");
            HideLocker(c, 61.2f, -3.75f, FaceE, "Locker (당직실)");
            F(c, RaycastPropKind.Desk, 62.5f, -3.85f, FaceS, "Duty Desk (당직실 책상)");
            DeskThings(c, 62.5f, -3.85f, FaceS, DeskTop, (Thing.Lamp, 0.35f), (Thing.Mug, -0.3f));
            Paper(c, h.DutyLog, 62.45f, -3.78f, DeskTop, "paper_memo", Sheet, 188f);
            Chair(c, 62.5f, -3.4f, FaceN - 14f);
            Lamp(c.Lights, 62.5f, -2.5f, 0.26f, 1.7f, true, speed: 2.5f, name: "Duty Room Lamp");
        }

        #endregion

        #region 07 의료 기록 보관소

        // 서가 줄 (설계 y, 서쪽 끝 x, 동쪽 끝 x). 가·다 열은 동쪽 끝이, 나·라 열은 서쪽 끝이 트여 뱀길이 된다.
        // 가 열 x 57~58.3, 나 열 x 59~60.3 토막은 이동 서가다 (MobileShelf). 밀면 북쪽 다음 줄에 붙어 서고,
        // 그 자리 통로는 0.78칸(1.6 m)으로 좁아질 뿐 막히지 않는다. 라 열 x 57.2~57.8은 처음부터 비어 있는 틈이다.
        // 통로 폭: 남쪽 1.9칸, 줄 사이 1.2칸, 북쪽 0.9칸 (서가 깊이 0.4칸).
        private const float ShelfA = -19.1f, ShelfB = -20.7f, ShelfC = -22.3f, ShelfD = -23.9f;

        private static void Zone2Archive(Ctx c)
        {
            HospitalRecordSet h = c.Records.Hospital;

            ShelfRow(c, "Archive Shelves 가 열 (서)", 54.0f, 57.0f, ShelfA);
            MobileShelf(c, "Mobile Shelf 가 열 (이동 서가)", 57.65f, ShelfA, FaceN, 2.68f, 0.84f, 2.25f, new Vector2(57.65f, ShelfB + 0.43f));
            ShelfRow(c, "Archive Shelves 가 열 (동)", 58.3f, 60.6f, ShelfA);
            ShelfRow(c, "Archive Shelves 나 열 (서)", 55.4f, 59.0f, ShelfB);
            MobileShelf(c, "Mobile Shelf 나 열 (이동 서가)", 59.65f, ShelfB, FaceN, 2.68f, 0.84f, 2.25f, new Vector2(59.65f, ShelfC + 0.43f));
            ShelfRow(c, "Archive Shelves 나 열 (동)", 60.3f, 62.0f, ShelfB);
            ShelfRow(c, "Archive Shelves 다 열", 54.0f, 60.6f, ShelfC);
            ShelfRow(c, "Archive Shelves 라 열 (서)", 55.4f, 57.2f, ShelfD);
            ShelfRow(c, "Archive Shelves 라 열 (동)", 57.8f, 62.0f, ShelfD);

            // 줄 끝 이름판 (트인 쪽 끝)
            PlateSign(c, "sign_row_0", 60.62f, ShelfA, FaceE, 1.7f, 0.1f);
            PlateSign(c, "sign_row_1", 55.38f, ShelfB, FaceW, 1.7f, 0.1f);
            PlateSign(c, "sign_row_2", 60.62f, ShelfC, FaceE, 1.7f, 0.1f);
            PlateSign(c, "sign_row_3", 55.38f, ShelfD, FaceW, 1.7f, 0.1f);

            // ── 남쪽 통로 (의무기록실 문 앞): 정리대와 운반 카트. 동쪽 정리대 위에 증축 인수 기록 ──
            F(c, RaycastPropKind.Desk, 60.0f, -17.15f, FaceN, "Sorting Desk (기록 정리대)");
            DeskThings(c, 60.0f, -17.15f, FaceN, DeskTop, (Thing.Papers, -0.3f), (Thing.Binders, 0.32f), (Thing.Lamp, 0f));
            Paper(c, h.AnnexHandover, 59.95f, -17.3f, DeskTop, "paper_folder", Sheet, 12f);
            Chair(c, 60.0f, -17.62f, FaceS - 12f);
            Cart(c, 56.8f, -17.5f, FaceE, "Book Cart (기록 운반 카트)", true);
            F(c, RaycastPropKind.FileCabinet, 61.75f, -17.3f, FaceW, "Card Catalog (색인 서랍)");
            // 북쪽 통로 서쪽 끝: 숨을 사물함과 기록 상자 더미
            HideLocker(c, 54.25f, -24.55f, FaceE, "Locker (의료 기록 보관소)");
            CrateBox(c, 54.4f, -23.0f, 5f, "Record Boxes (기록 상자)", false);
            BloodPack(c, 61.4f, -24.6f, 0f, 200f);

            // 비상문(62,-22): 증축 관제실 장치를 켜면 열린다. 나·다 열 사이 통로 폭이 문 폭과 거의 같아서
            // 이름판과 잠금 표시등은 다 열이 끝난 북쪽 모퉁이 벽에 단다 (이름판이 위, 표시등이 아래).
            DoorSign(c, "sign_fire_door", 62, -23, 'W', 0.25f);
            ConsoleScreen exitLamp = DoorLamp(c, "Archive Exit Lamp (비상문 잠금 표시등)", 61.97f, -22.28f, FaceW);
            c.H.ArchiveExitLamp = exitLamp;
            DoorSign(c, "sign_logistics", 60, -26, 'S', 0.3f);

            Lamp(c.Lights, 55.2f, -18.0f, 0.26f, 1.9f, false, name: "Archive Lamp");
            Lamp(c.Lights, 60.0f, -18.0f, 0.24f, 1.8f, false, name: "Archive Lamp");
            Lamp(c.Lights, 58.0f, -19.9f, 0.16f, 1.6f, false, name: "Archive Aisle Lamp");
            Lamp(c.Lights, 60.5f, -21.5f, 0.2f, 1.8f, true, speed: 4f, name: "Archive Aisle Lamp");
            Lamp(c.Lights, 56.0f, -23.1f, 0.16f, 1.6f, false, name: "Archive Aisle Lamp");
            Lamp(c.Lights, 59.5f, -24.6f, 0.2f, 1.8f, false, name: "Archive Aisle Lamp");
            Ambient(c, "Archive Air (보관소 환기구)", 57.5f, -22.0f, ProcLoopClip.AirVent, 0.14f, 7f);
        }

        #endregion
    }
}
