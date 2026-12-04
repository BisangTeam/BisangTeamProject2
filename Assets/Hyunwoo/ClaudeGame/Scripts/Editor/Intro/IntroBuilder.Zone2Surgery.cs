using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 2구역 05 중앙 수술 관제실(허브)과 04 이중 복도 수술부. 평면은 IntroBuilder.Zone2Map.cs.
    //  · 관제실은 팔각 방이다. 가운데 기둥에 등을 댄 CCTV 책상 넷, 벽마다 화면. 남쪽 관찰창으로 회복실, 동쪽 관찰창으로 보관소가 보인다.
    //    의료 시설답지 않은 흔적: B2 이송 일정 화면, 엘리베이터 카메라, 끈이 풀린 들것, 이송 상자.
    //  · 수술부는 두 복도 사이에 끼어 있다. 남쪽 환자 이송 복도와 북쪽 의료진 전용 복도가 수술실 셋의 양쪽 문으로 이어져
    //    작은 고리가 여럿 생긴다 (수술실 1·2·3, 손 세척실, 참관실). 참관실 양옆 관찰창으로 수술실 1·2가 보인다.
    //  · 수술실 3만 무영등이 켜져 있고 심전도가 울린다. 밤에 쓰던 방이다 (H_24).
    public static partial class IntroBuilder
    {
        #region 05 중앙 수술 관제실

        private static void Zone2Hub(Ctx c)
        {
            Texture2D dark = PropTex("metal_dark");

            ClearWindow(c, "관제실 남쪽 서 (회복실)", 47, -11, 47, -11, "wall_control", "wall_safe");
            ClearWindow(c, "관제실 남쪽 동 (회복실)", 51, -11, 51, -11, "wall_control", "wall_safe");
            ClearWindow(c, "관제실 동쪽 (보관소)", 53, -18, 53, -18, "wall_control", "wall_safe", true);

            // ── 가운데 섬: 장비 기둥과 등을 댄 CCTV 책상 넷. 책상 위 화면 둘씩 ──
            Pillar(c, 49.5f, -15.5f, Surface("wall_control"));
            (float x, float y, float face, string a, string b)[] desks =
            {
                (49.5f, -16.35f, FaceN, "monitor_cam_or", "monitor_cam_lift"),
                (49.5f, -14.65f, FaceS, "monitor_or_status", "console_on"),
                (48.65f, -15.5f, FaceW, "monitor_b2_transfer", "feed_cam05"),
                (50.35f, -15.5f, FaceE, "feed_cam02", "feed_cam03")
            };
            foreach (var (x, y, face, a, b) in desks)
            {
                F(c, RaycastPropKind.CctvDesk, x, y, face, "CCTV Desk (중앙 수술 관제실)");
                Transform screens = Group(c, "Hub Desk Screens", x, y, face);
                Monitor(screens, -0.27f, -0.12f, 0.76f, T(a) ?? PropTex(a), "Monitor " + a);
                Monitor(screens, 0.27f, -0.12f, 0.76f, T(b) ?? PropTex(b), "Monitor " + b);
                Vector2 front = Quaternion.Euler(0f, 0f, face) * Vector2.up;
                // 설계 좌표는 y가 아래로 자라므로 앞 방향의 y를 뒤집는다.
                Chair(c, x + front.x * 0.24f, y - front.y * 0.24f, face + 180f + (x > 49.6f ? 14f : -10f));
                Lamp(c.Lights, x + front.x * 0.1f, y - front.y * 0.1f, 0.12f, 0.9f, false, false, name: "Hub Desk Glow");
            }

            // ── 벽 화면 ──
            (int x, string tex)[] north = { (47, "feed_cam01"), (48, "monitor_or_status"), (50, "monitor_b2_transfer"), (51, "feed_h1_0") };
            foreach (var (x, tex) in north)
                Decor(c, T(tex), x, -20, 'S', 0f, 0.5f, 0.36f, 0.22f, null, "Wall Screen " + tex);
            (int y, string top, string low)[] west = { (-17, "feed_cam01", "feed_h1_1"), (-16, "feed_cam02", "feed_h1_2"), (-15, "feed_cam03", "feed_h1_3") };
            foreach (var (y, top, low) in west)
            {
                Decor(c, T(top), 45, y, 'E', -0.2f, 0.62f, 0.3f, 0.19f, null, "CCTV Feed " + top);
                Decor(c, T(low), 45, y, 'E', 0.2f, 0.4f, 0.3f, 0.19f, null, "CCTV Feed " + low);
            }
            DecorFit(c, T("board_zones"), 53, -16, 'W', 0f, 0.4f, 0.34f, "Zone Board (구역 현황판)");
            DoorSign(c, "sign_recovery2", 48, -11, 'N', 0.3f);
            DoorSign(c, "sign_hub_staff", 50, -11, 'S', -0.3f);
            DoorSign(c, "sign_doctors", 53, -14, 'W', 0.3f);

            // 의료 시설답지 않은 것들: 끈이 풀린 들것, B2 이송 상자
            F(c, RaycastPropKind.Stretcher, 51.3f, -18.4f, FaceE, "Stretcher (관제실, 끈이 풀림)");
            Block(c, "Transport Box (B2 이송 상자)", 52.6f, -16.9f, FaceW, 0.6f, 0.45f, 0.45f, PropTex("crate_transport"), PropTex("crate_side"),
                PropTex("crate_top"));
            Transform second = Group(c, "Transport Box (B2 이송 상자, 위)", 52.6f, -16.85f, FaceW + 8f);
            Box(second, "Box_Box", 0f, 0f, 0.5f, 0.4f, 0.45f, 0.36f, TileC, PropTex("crate_transport"), PropTex("crate_side"), PropTex("crate_side"),
                PropTex("crate_top"));
            FloorDecal(c, T("blood_steps"), 49.5f, -21.2f, FaceN, 0.4f, 1.6f);

            Lamp(c.Lights, 49.5f, -15.5f, 0.2f, 3.0f, false, name: "Hub Lamp");
            Lamp(c.Lights, 49.5f, -18.6f, 0.16f, 1.6f, false, false, name: "Hub Wall Screen Glow");
            Lamp(c.Lights, 46.3f, -16.0f, 0.14f, 1.2f, false, false, name: "Hub CCTV Glow");
            Lamp(c.Lights, 47.2f, -12.8f, 0.18f, 1.6f, true, speed: 4.5f, name: "Hub Lamp (깜박임)");
            Lamp(c.Lights, 49.5f, -21.8f, 0.22f, 1.8f, true, speed: 2f, name: "Hub North Link Lamp");
            Ambient(c, "Hub Racks (관제실 장비)", 49.5f, -15.5f, ProcLoopClip.PowerHum, 0.22f, 7f);
            Ambient(c, "Hub Air (관제실 환기구)", 51.5f, -17.5f, ProcLoopClip.AirVent, 0.12f, 5f);
            DoorSign(c, "sign_patient_corr", 48, -22, 'E');
        }

        #endregion

        #region 04 수술부

        private static void Zone2Surgery(Ctx c)
        {
            HospitalRecordSet h = c.Records.Hospital;
            Texture2D dark = PropTex("metal_dark"), metal = PropTex("metal_top");

            // ── 수술 전 대기실 (x 31~34, y -26~-24): 환자 이송 복도 서쪽 끝 ──
            F(c, RaycastPropKind.Gurney, 31.5f, -25.45f, FaceS, "Gurney (수술 전 대기)");
            F(c, RaycastPropKind.Gurney, 32.4f, -25.45f, FaceS, "Gurney (수술 전 대기)");
            CurtainRun(c, "수술 전 대기 칸", 31.95f, -26f, 31.95f, -24.85f, 1);
            Prop(c, RaycastPropKind.IVStand, 31.1f, -24.7f, 0f, "IV Stand (수술 전 대기)");
            Prop(c, RaycastPropKind.IVStand, 32.85f, -24.75f, 0f, "IV Stand (수술 전 대기)");
            F(c, RaycastPropKind.Desk, 34.7f, -25.6f, FaceW, "Pre-op Desk (수술 전 대기실 책상)");
            DeskThings(c, 34.7f, -25.6f, FaceW, DeskTop, (Thing.PcOff, -0.15f), (Thing.Papers, 0.3f));
            Chair(c, 34.25f, -25.55f, FaceE);
            DecorFit(c, T("sign_preop"), 32, -27, 'S', 0f, 0.74f, 0.11f);
            DoorSign(c, "sign_scrub", 34, -27, 'S', -0.3f);
            Lamp(c.Lights, 33.0f, -24.8f, 0.26f, 2.0f, false, name: "Pre-op Lamp");

            // ── 환자 이송 복도 (x 35~45, y -24 / x 45~52, y -25): 관제실 북쪽 통로가 가운데로 들어온다 ──
            Hamper(c, 35.8f, -23.22f, FaceN);
            F(c, RaycastPropKind.Stretcher, 40.6f, -23.3f, FaceE, "Stretcher (환자 이송 복도)");
            Wheelchair2(c, 43.6f, -23.35f, FaceW + 15f, "환자 이송 복도");
            Handrails(c, 'N', new Vector2Int(39, -23), new Vector2Int(40, -23), new Vector2Int(41, -23));
            DecorFit(c, T("sign_surgery_big"), 49, -26, 'S', 0f, 0.6f, 0.22f, "Sign 수술부 (관제실 통로 정면)");
            DoorSign(c, "sign_or1", 37, -25, 'S', 0.3f);
            DoorSign(c, "sign_anesth", 44, -25, 'S', -0.3f);
            DoorSign(c, "sign_or2", 46, -26, 'S', 0.3f);
            DoorSign(c, "sign_or3", 50, -26, 'S', 0.3f);
            DecorFit(c, T("sign_or_inuse"), 52, -26, 'S', -0.3f, 0.86f, 0.09f, "Sign 수술 중 (켜짐)");
            Lamp(c.Lights, 52.2f, -24.3f, 0.12f, 0.8f, false, false, name: "OR3 In-use Glow");
            Lamp(c.Lights, 37.2f, -23.5f, 0.28f, 2.0f, false, name: "Patient Corridor Lamp");
            Lamp(c.Lights, 42.0f, -23.5f, 0.24f, 2.0f, true, speed: 3f, name: "Patient Corridor Lamp");
            Lamp(c.Lights, 47.0f, -24.5f, 0.26f, 2.0f, false, name: "Patient Corridor Lamp");
            Lamp(c.Lights, 51.5f, -24.5f, 0.22f, 1.8f, true, speed: 5f, name: "Patient Corridor Lamp");

            // ── 수술실 1 (x 36~40, y -30~-26): 비어 있고 정돈되어 있다. 동쪽 관찰창 너머가 참관실 ──
            ClearWindow(c, "참관실 서쪽 (수술실 1)", 41, -29, 41, -29, "wall_or", "wall_or", true);
            F(c, RaycastPropKind.OperatingTable, 38.5f, -27.7f, FaceE, "Operating Table (수술실 1)");
            OrLamp(c, "OR1 Light (무영등, 꺼짐)", 38.32f, -27.7f, false);
            Block(c, "Anesthesia Machine (마취기, 수술실 1)", 37.55f, -27.3f, FaceE, 0.6f, 0.55f, 1.35f, T("anesth_front"), dark, metal);
            Trolley(c, 39.6f, -28.7f, FaceN, false);
            Trolley(c, 40.3f, -26.0f, FaceW, false, "Back Table (기구대)");
            BedMonitor(c, 37.4f, -28.5f, FaceE, false);
            Bin(c, 36.3f, -25.4f, 0f, true);
            DoorSign(c, "sign_or1", 37, -31, 'N', 0.3f);
            Lamp(c.Lights, 38.5f, -27.8f, 0.24f, 2.4f, false, name: "OR1 Lamp");

            // ── 수술실 2 (x 46~48, y -31~-27): 급히 버리고 나간 방. 쓰러진 카트, 흩어진 서류 ──
            ClearWindow(c, "참관실 동쪽 (수술실 2)", 45, -29, 45, -29, "wall_or", "wall_or", true);
            F(c, RaycastPropKind.OperatingTable, 47.5f, -28.3f, FaceS, "Operating Table (수술실 2)");
            OrLamp(c, "OR2 Light (무영등, 꺼짐, 돌아감)", 47.32f, -28.4f, false, 25f);
            Block(c, "Anesthesia Machine (마취기, 수술실 2)", 47.5f, -29.45f, FaceS, 0.6f, 0.55f, 1.35f, T("anesth_front"), dark, metal);
            Trolley(c, 48.5f, -27.3f, FaceN + 70f, true, "Instrument Trolley (수술실 2, 밀려남)");
            BedMonitor(c, 46.45f, -29.9f, FaceE, false);
            FloorDecal(c, PropTex("decal_papers"), 46.8f, -27.2f, 25f, 0.8f, 0.6f);
            Lamp(c.Lights, 47.5f, -28.4f, 0.22f, 2.2f, true, speed: 7f, name: "OR2 Lamp (깜박임)");
            DoorSign(c, "sign_or2", 46, -32, 'N', 0.3f);

            // ── 수술실 3 (x 50~52, y -31~-27): 무영등이 켜져 있다. 수술대 밑 피, 북쪽 문으로 끌려간 자국 ──
            F(c, RaycastPropKind.OperatingTable, 51.5f, -28.4f, FaceS, "Operating Table (수술실 3, 끈)");
            OrLamp(c, "OR3 Light (무영등, 켜짐)", 51.32f, -28.4f, true, 15f);
            Block(c, "Anesthesia Machine (마취기, 수술실 3)", 51.5f, -29.6f, FaceS, 0.6f, 0.55f, 1.35f, T("anesth_front"), dark, metal);
            Trolley(c, 52.5f, -27.4f, FaceW, true, "Instrument Trolley (수술실 3, 피 묻음)");
            Paper(c, h.OrSchedule, 52.5f, -27.45f, 0.91f, "paper_clipboard", Sheet, 15f);
            Cart(c, 52.55f, -29.9f, FaceN, "Transport Cart (B2 이송 카트)", false);
            Transform box = Group(c, "Transport Box (B2 이송 상자, 카트 위)", 52.55f, -29.95f, FaceN);
            Box(box, "Box_Box", 0f, 0f, 0.5f, 0.6f, 0.25f, 0.42f, TileC, PropTex("crate_transport"), PropTex("crate_side"), PropTex("crate_side"),
                PropTex("crate_top"));
            BedMonitor(c, 50.5f, -29.7f, FaceE, true);
            FloorDecal(c, T("blood_pool"), 51.6f, -28.0f, 0f, 0.7f, 0.6f);
            FloorDecal(c, T("blood_drag"), 51.5f, -30.55f, FaceN, 0.36f, 1.2f);
            Ambient(c, "ECG Beep (수술실 3)", 50.5f, -29.7f, ProcLoopClip.MonitorBeep, 0.28f, 6f);
            Lamp(c.Lights, 51.5f, -27.0f, 0.2f, 1.8f, false, name: "OR3 Lamp");
            DoorSign(c, "sign_or3", 50, -32, 'N', 0.3f);

            // ── 참관실 (x 42~44, y -30~-29): 양옆 관찰창을 보는 긴 의자 둘 ──
            F(c, RaycastPropKind.Bench, 42.35f, -29.0f, FaceW, "Bench (참관실, 수술실 1 쪽)");
            F(c, RaycastPropKind.Bench, 44.65f, -29.0f, FaceE, "Bench (참관실, 수술실 2 쪽)");
            DoorSign(c, "sign_gallery", 42, -31, 'N', 0.3f);
            Lamp(c.Lights, 43.5f, -29.3f, 0.14f, 1.6f, false, name: "Gallery Lamp");

            // ── 마취 준비실 (x 42~44, y -27~-26) ──
            Bookcase(c, Case.Reagents, 42.6f, -26.9f, FaceS);
            Block(c, "Anesthesia Machine (예비 마취기)", 44.65f, -26.4f, FaceW, 0.6f, 0.55f, 1.35f, T("anesth_front"), dark, metal);
            Block(c, "Drug Prep Table (약품 준비대)", 43.6f, -26.86f, FaceS, 1.0f, 0.5f, 0.9f, PropTex("desk_drawers"), PropTex("desk_side"), metal);
            DeskThings(c, 43.6f, -26.86f, FaceS, 0.9f, (Thing.Sharps, -0.3f), (Thing.Tubes, 0.2f));
            BloodPack(c, 43.75f, -26.8f, 0.9f, 30f);
            Cylinders(c, 42.25f, -25.35f, FaceE, true, 2);
            Lamp(c.Lights, 43.5f, -26.0f, 0.24f, 1.7f, false, name: "Anesthesia Prep Lamp");

            // ── 손 세척실 (x 31~34, y -30~-28): 수술 전 대기실과 의료진 전용 복도를 잇는다. 서쪽 벽 환기구 앞은 비운다 ──
            Transform trough = Group(c, "Scrub Sink (손 세척대)", 34.86f, -28.5f, FaceW);
            Box(trough, "Box_Trough", 0f, 0f, 1.6f, 0.55f, 0f, 0.9f, MetalC, T("scrub_trough"), metal, metal, metal);
            Box(trough, "Box_Splash", 0f, -0.25f, 1.6f, 0.05f, 0.9f, 0.5f, MetalC, metal, metal, metal, metal);
            for (int i = 0; i < 3; i++)
                Box(trough, "Box_Tap" + i, -0.5f + i * 0.5f, -0.12f, 0.04f, 0.2f, 1.18f, 0.04f, MetalC, metal, metal, metal, metal);
            Solid(trough, 1.6f, 0.55f);
            Carve(trough.gameObject, 1.6f, 0.55f);
            Bookcase(c, Case.Medical, 31.2f, -29.6f, FaceE);
            Hamper(c, 31.2f, -27.4f, FaceE);
            DecorFit(c, T("notice_or_rule"), 32, -31, 'S', 0f, 0.36f, 0.34f);
            DoorSign(c, "sign_scrub", 32, -31, 'N', 0.3f);
            Ambient(c, "Drip (손 세척대)", 34.8f, -28.5f, ProcLoopClip.WaterDrip, 0.32f, 4f);
            Lamp(c.Lights, 32.8f, -28.5f, 0.26f, 1.9f, false, name: "Scrub Lamp");

            // ── 의료진 전용 복도 (x 31~44, y -32 / x 44~53, y -33) ──
            // 서쪽 끝 막다른 곳은 의료진 사물함 칸이다. 긴 복도는 선반과 들것으로 굽힌다.
            for (int i = 0; i < 5; i++)
            {
                float x = 31.2f + i * 0.22f;
                if (i == 2) HideLocker(c, x, -31.88f, FaceS, "Locker (의료진 전용 복도)");
                else Locker(c, x, -31.88f, FaceS, false, "Locker (의료진 전용 복도)");
            }
            F(c, RaycastPropKind.Shelf, 35.6f, -31.82f, FaceS, "Supply Shelf (의료진 전용 복도)", T("shelf_medical"));
            F(c, RaycastPropKind.Stretcher, 39.9f, -31.82f, FaceE, "Stretcher (의료진 전용 복도)");
            F(c, RaycastPropKind.Gurney, 49.6f, -32.2f, FaceE + 6f, "Gurney (의료진 전용 복도, 덮개)");
            DecorFit(c, T("sign_staff_corr2"), 44, -34, 'S', 0f, 0.74f, 0.11f);
            DoorSign(c, "sign_wash3", 53, -34, 'S', 0.3f);
            Lamp(c.Lights, 34.0f, -31.5f, 0.26f, 1.9f, false, name: "OR Staff Corridor Lamp");
            Lamp(c.Lights, 39.0f, -31.5f, 0.22f, 1.9f, true, speed: 3.5f, name: "OR Staff Corridor Lamp");
            Lamp(c.Lights, 44.5f, -32.4f, 0.2f, 1.8f, false, name: "OR Staff Corridor Lamp");
            Lamp(c.Lights, 49.5f, -32.5f, 0.24f, 1.9f, false, name: "OR Staff Corridor Lamp");
            Lamp(c.Lights, 53.0f, -32.5f, 0.18f, 1.6f, true, speed: 6f, name: "OR Staff Corridor Lamp");

            // ── 수술 장비 보관실 (x 46~50, y -36~-35) ──
            foreach (float x in new[] { 46.6f, 47.7f, 48.8f })
                Bookcase(c, Case.Medical, x, -35.9f, FaceS);
            HideLocker(c, 46.15f, -34.6f, FaceE, "Locker (수술 장비 보관실)");
            CrateBox(c, 50.5f, -35.7f, 10f, "Crate (수술 장비 보관실)", false);
            BloodPack(c, 49.45f, -34.45f, 0f, 75f);
            DoorSign(c, "sign_or_store", 47, -34, 'S', 0.3f);
            Lamp(c.Lights, 48.5f, -35.0f, 0.2f, 1.8f, true, speed: 4f, name: "OR Store Lamp");
        }

        #endregion
    }
}
