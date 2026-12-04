using System.Collections.Generic;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEditor;
using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 2구역 08 멸균·물류와 09 증축 구역, 전용 엘리베이터. 평면은 IntroBuilder.Zone2Map.cs.
    //  · 물류 이송 통로는 보관소 북쪽 문(61,-26)으로만 들어온다. 세척실·멸균실이 통로 서쪽에 붙어 고리가 된다.
    //    세척실 서쪽 문(54,-33)은 세척실 쪽 빗장이라, 여기서 풀면 수술부 의료진 복도로 돌아가는 지름길이 된다.
    //  · 멸균실과 기계실에는 증기가 찬다 (SteamVeil). 가까운 것만 보이고, 멸균기가 가끔 증기를 뿜는다. 소리는 그대로 들린다.
    //  · 증축 구역은 노출 콘크리트 벽에 철문이다. 복도는 두 칸 폭에서 한 칸 폭으로 좁아지고, 끝은 잠긴 제한 구역 철문(68,-27)이다.
    //    용접해 막은 문이 줄지어 있다. 증축 관제실 문(69,-29)은 안쪽 빗장이라 기계실을 돌아 들어간다.
    //  · 증축 관제실의 원격 개방 장치를 켜면 제한 구역 철문과 보관소 비상문이 풀리고, 전용 엘리베이터가 B2에서 올라온다 (약 30초).
    //    올라오는 동안이 첫 추격이다 (UndergroundFlow, 연결은 IntroBuilder.Zone3.cs). 칸에 타면 문이 닫혀 추격이 끝나고, B2 버튼으로 내려간다.
    public static partial class IntroBuilder
    {
        #region 08 멸균·물류

        private static void Zone2Service(Ctx c)
        {
            HospitalRecordSet h = c.Records.Hospital;
            Texture2D metal = PropTex("metal_top"), dark = PropTex("metal_dark");
            var steamVents = new List<Object>();

            // ── 세척실 (x 55~58, y -35~-33): 북쪽 벽 환기구(57,-36) 앞은 비운다 ──
            DoorBolt(c, DoorWashBolt, -1f, "zone2_wash_bolt");
            Block(c, "Washer Disinfector (세척 소독기)", 55.3f, -34.81f, FaceS, 0.9f, 0.7f, 1.9f, T("washer_front"),
                PropTex("machine_side"), metal);
            Block(c, "Washer Disinfector (세척 소독기)", 55.82f, -34.81f, FaceS, 0.9f, 0.7f, 1.9f, T("washer_front"),
                PropTex("machine_side"), metal);
            Block(c, "Drying Cabinet (건조기)", 56.34f, -34.81f, FaceS, 0.9f, 0.7f, 1.9f, PropTex("machine_cabinet"), PropTex("machine_side"), metal);
            Block(c, "Utility Sink (세척 싱크)", 58.4f, -34.82f, FaceS, 1.1f, 0.6f, 0.9f, PropTex("sink_front"), PropTex("desk_side"),
                PropTex("sink_top"));
            Transform table = Block(c, "Sorting Table (분류대)", 56.5f, -33.35f, FaceN, 1.6f, 0.7f, 0.88f, metal, metal, metal);
            Box(table, "Box_Tray1", -0.35f, 0.05f, 0.48f, 0.32f, 0.88f, 0.05f, MetalC, metal, metal, metal, metal);
            Box(table, "Box_Tray2", 0.3f, -0.08f, 0.48f, 0.32f, 0.88f, 0.05f, MetalC, metal, metal, metal, metal);
            Trolley(c, 57.6f, -33.9f, FaceW, true, "Instrument Trolley (세척 대기 카트)");
            Hamper(c, 55.35f, -34.0f, FaceE);
            Cart(c, 58.55f, -32.4f, FaceN, "Linen Cart (세탁물 카트)", true);
            DoorSign(c, "sign_wash3", 59, -35, 'E', 0.3f);
            Ambient(c, "Washer Hum (세척 소독기)", 55.6f, -34.6f, ProcLoopClip.PowerHum, 0.16f, 4f);
            Ambient(c, "Drip (세척 싱크)", 58.4f, -34.7f, ProcLoopClip.WaterDrip, 0.4f, 4f);
            Lamp(c.Lights, 56.8f, -33.6f, 0.3f, 1.9f, true, speed: 2.5f, name: "Wash Room Lamp");

            // ── 멸균실 (x 55~58, y -31~-28): 북쪽 벽에 멸균기 둘, 남쪽 벽에 멸균품 선반. 서쪽 벽 환기구(54,-29) 앞은 비운다 ──
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? 55.4f : 56.3f;
                Transform ac = Block(c, "Autoclave (고압 증기 멸균기 " + (i + 1) + ")", x, -30.69f, FaceS, 1.0f, 1.2f, 1.95f, T("autoclave_front"),
                    PropTex("machine_side"), metal);
                // 위쪽 배기관 (천장으로)
                Box(ac, "Box_Exhaust", 0.3f, -0.3f, 0.12f, 0.12f, 1.95f, CeilingM - 1.95f, MetalC, metal, metal, metal, metal);
                if (i == 1) Box(ac, "Box_Screen", 0.3f, 0.61f, 0.26f, 0.02f, 1.45f, 0.17f, DarkC, T("monitor_steril"), dark, dark, dark);
                steamVents.Add(Point(c.Points, "Steam Vent · 멸균기 " + (i + 1), x, -30.0f));
            }
            Lamp(c.Lights, 56.6f, -30.0f, 0.1f, 0.7f, false, false, name: "Autoclave Screen Glow");
            Transform pack = Block(c, "Packing Table (포장대)", 56.9f, -28.4f, FaceN, 1.8f, 0.8f, 0.9f, PropTex("desk_side"), PropTex("desk_side"),
                metal);
            Box(pack, "Box_Wrap", -0.4f, 0.0f, 0.5f, 0.4f, 0.9f, 0.08f, CurtainC, PropTex("curtain"), PropTex("curtain"), PropTex("curtain"),
                PropTex("curtain"));
            Box(pack, "Box_Tray", 0.35f, 0.05f, 0.5f, 0.34f, 0.9f, 0.06f, MetalC, metal, metal, metal, metal);
            Block(c, "Sterile Rack (멸균품 선반)", 55.9f, -27.13f, FaceN, 1.2f, 0.45f, 1.8f, PropTex("shelf_front"), PropTex("shelf_side"), metal);
            Block(c, "Sterile Rack (멸균품 선반)", 57.4f, -27.13f, FaceN, 1.2f, 0.45f, 1.8f, PropTex("shelf_front"), PropTex("shelf_side"), metal);
            Cart(c, 58.4f, -27.6f, FaceW, "Tray Cart (멸균 트레이 카트)", true);
            DecorFit(c, T("notice_steril"), 54, -28, 'E', 0f, 0.4f, 0.34f);
            DoorSign(c, "sign_steam_warn", 58, -32, 'S', 0f);
            DoorSign(c, "sign_steril", 59, -30, 'E', 0.3f);
            Ambient(c, "Autoclave Hum (멸균기)", 55.9f, -30.5f, ProcLoopClip.PowerHum, 0.26f, 6f);
            Lamp(c.Lights, 56.5f, -29.2f, 0.34f, 2.0f, false, name: "Sterilization Lamp");

            // ── 물류 이송 통로 (x 60~62, y -35~-27): 천장 배관, 이송 상자, 수레. 동쪽 벽 환기구(63,-30) 앞은 비운다 ──
            Pipe(c, "물류 통로 (위)", 62.9f, -35.0f, 62.9f, -26.0f, 1.9f, 0.14f);
            Pipe(c, "물류 통로 (아래)", 62.9f, -35.0f, 62.9f, -26.0f, 1.68f, 0.1f);
            Pipe(c, "물류 통로 (서쪽)", 60.08f, -35.0f, 60.08f, -26.0f, 1.95f, 0.08f);
            Block(c, "Transport Crate (B2 이송 상자)", 62.78f, -32.4f, FaceW, 0.9f, 0.7f, 0.75f, PropTex("crate_transport"),
                PropTex("crate_side"), PropTex("crate_top"));
            Paper(c, h.Specimen, 62.75f, -32.35f, 0.76f, "paper_clipboard", Sheet, 98f);
            Block(c, "Transport Crate (B2 이송 상자)", 62.78f, -31.4f, FaceW, 0.9f, 0.7f, 0.75f, PropTex("crate_transport"), PropTex("crate_side"),
                PropTex("crate_top"));
            Block(c, "Transport Crate (B2 이송 상자)", 62.78f, -31.4f, FaceW + 6f, 0.9f, 0.7f, 0.6f, PropTex("crate_transport"),
                PropTex("crate_side"), PropTex("crate_top"), bottom: 0.75f);
            CrateBox(c, 60.35f, -32.2f, 10f, "Supply Boxes (물품 상자)", false);
            CrateBox(c, 60.4f, -30.6f, -6f, "Supply Boxes (물품 상자)", true);
            Cart(c, 62.45f, -27.9f, FaceN, "Roll Cart (물류 수레)", true);
            FloorDecal(c, PropTex("decal_drag"), 61.4f, -30.0f, 4f, 0.5f, 2.6f);
            BloodPack(c, 60.5f, -35.5f, 0f, 30f);
            DoorSign(c, "sign_annex", 63, -34, 'W', -0.25f);
            Lamp(c.Lights, 61.5f, -27.8f, 0.24f, 1.8f, false, name: "Logistics Lamp");
            Lamp(c.Lights, 61.5f, -31.2f, 0.2f, 1.7f, true, speed: 5f, name: "Logistics Lamp");
            Lamp(c.Lights, 61.5f, -34.3f, 0.22f, 1.8f, false, name: "Logistics Lamp");
            Ambient(c, "Pipe Knock (물류 통로 배관)", 62.6f, -30.5f, ProcLoopClip.WaterDrip, 0.22f, 5f);

            // ── 기계실 (x 70~73, y -36~-32): 보일러 둘, 급수 펌프, 제어반, 배관. 동쪽 벽 환기구(74,-33) 앞은 비운다 ──
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? 71.0f : 72.3f;
                Transform boiler = Group(c, "Boiler (증기 보일러 " + (i + 1) + ")", x, -35.6f, FaceS);
                GameObject body = Child(boiler, "Boiler Body", 0f, 0f);
                MeshProp(body, "mesh_boiler", LowPolyProp.Kind.Cylinder, new Vector3(1.1f, 0f, 1.95f), 0f, sides: 10, shoulder: new Vector2(0.92f, 0.18f));
                Box(boiler, "Box_Riser", 0.18f, -0.1f, 0.14f, 0.14f, 1.9f, CeilingM - 1.9f, MetalC, PropTex("pipe"), PropTex("pipe"), PropTex("pipe"),
                    metal);
                Box(boiler, "Box_Gauge", 0f, 0.56f, 0.14f, 0.04f, 1.25f, 0.14f, MetalC, PropTex("valve_0"), dark, dark, dark);
                Solid(boiler, 1.1f, 1.1f);
                Carve(boiler.gameObject, 1.1f, 1.1f);
            }
            Block(c, "Feed Pump (급수 펌프)", 73.55f, -35.4f, FaceW, 0.9f, 0.8f, 1.1f, PropTex("gen_engine"), PropTex("gen_engine_end"),
                PropTex("gen_top"));
            Block(c, "Control Cabinet (보일러 제어반)", 70.14f, -32.6f, FaceE, 1.0f, 0.5f, 1.9f, PropTex("machine_cabinet"), PropTex("machine_side"));
            Transform tank = Group(c, "Expansion Tank (팽창 탱크)", 73.55f, -31.55f, FaceW);
            MeshProp(Child(tank, "Tank", 0f, 0f), "mesh_gas_tank", LowPolyProp.Kind.Cylinder, new Vector3(0.7f, 0f, 1.6f), 0f, sides: 10,
                shoulder: new Vector2(0.85f, 0.2f));
            Solid(tank, 0.7f, 0.7f);
            Pipe(c, "기계실 북쪽 벽", 70.0f, -35.92f, 74.0f, -35.92f, 1.75f, 0.16f);
            Pipe(c, "기계실 북쪽 벽 (위)", 70.0f, -35.9f, 74.0f, -35.9f, 1.98f, 0.1f);
            Pipe(c, "기계실 동쪽 벽", 73.92f, -36.0f, 73.92f, -31.0f, 1.9f, 0.14f);
            Pipe(c, "기계실 천장 (관제실 쪽)", 71.6f, -35.4f, 71.6f, -31.0f, 2.0f, 0.12f);
            Transform valve = Group(c, "Steam Valve (증기 밸브)", 73.9f, -34.2f, FaceW);
            Box(valve, "Box_Wheel", 0f, 0.04f, 0.34f, 0.04f, 1.12f, 0.34f, DarkC, PropTex("valve_0"), dark, dark, dark);
            Box(valve, "Box_Stem", 0f, 0f, 0.06f, 0.08f, 0.6f, 1.3f, MetalC, PropTex("pipe"), PropTex("pipe"), PropTex("pipe"), metal);
            steamVents.Add(Point(c.Points, "Steam Vent · 보일러 사이", 71.65f, -35.2f));
            steamVents.Add(Point(c.Points, "Steam Vent · 밸브", 73.5f, -34.2f));
            Ambient(c, "Boiler (기계실 보일러)", 71.6f, -35.2f, ProcLoopClip.GeneratorRun, 0.34f, 9f);
            Ambient(c, "Steam Pipes (기계실 배관)", 73.4f, -33.0f, ProcLoopClip.AirVent, 0.22f, 6f);
            Lamp(c.Lights, 72.0f, -33.5f, 0.22f, 2.0f, true, speed: 3f, name: "Machine Room Lamp");

            // ── 증기: 멸균실과 기계실 (기계실이 더 짙다). 가까운 것만 보인다 ──
            GameObject veilGo = Go("Steam Veil (멸균실·기계실 증기)", c.Level, Vector2.zero);
            var veil = veilGo.AddComponent<SteamVeil>();
            S(veil, "view", c.View);
            S(veil, "player", c.Player.transform);
            SArray(veil, "vents", steamVents);
            AudioSource hiss = Speaker(c, "Steam Hiss (증기 쉭쉭)", 64f, -31.5f, 7f, 0.15f);
            S(hiss.gameObject.AddComponent<ProcLoop>(), "clip", (int)ProcLoopClip.AirVent);
            S(veil, "hiss", hiss);
            var so = new SerializedObject(veil);
            Rects(so, "areas", URect(55, -31, 59, -27), URect(70, -36, 74, -31));
            SerializedProperty density = so.FindProperty("density");
            density.arraySize = 2;
            density.GetArrayElementAtIndex(0).floatValue = 0.45f;
            density.GetArrayElementAtIndex(1).floatValue = 0.72f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // 벽을 따라 가는 배관 한 줄. (x0,y0)→(x1,y1)은 가로나 세로, 굵기·높이는 m. 높이 달려 있어 충돌체는 없다.
        private static void Pipe(Ctx c, string name, float x0, float y0, float x1, float y1, float elevationM, float thickM)
        {
            bool row = Mathf.Approximately(y0, y1);
            float len = (row ? Mathf.Abs(x1 - x0) : Mathf.Abs(y1 - y0)) * Mpu;
            Transform g = Group(c, "Pipe " + name, (x0 + x1) * 0.5f, (y0 + y1) * 0.5f, row ? 0f : 90f);
            Texture2D pipe = PropTex("pipe");
            Box(g, "Box_Pipe", 0f, 0f, len, thickM, elevationM, thickM, MetalC, pipe, pipe, pipe, pipe);
            // 이음매 띠 (1.5 m마다)
            int joints = Mathf.FloorToInt(len / 1.5f);
            for (int i = 1; i <= joints; i++)
                Box(g, "Box_Joint " + i, -len * 0.5f + i * 1.5f, 0f, 0.05f, thickM + 0.03f, elevationM - 0.015f, thickM + 0.03f, DarkC,
                    PropTex("metal_dark"), PropTex("metal_dark"), PropTex("metal_dark"), PropTex("metal_dark"));
        }

        #endregion

        #region 09 증축 구역

        private static void Zone2Annex(Ctx c)
        {
            HospitalRecordSet h = c.Records.Hospital;
            Texture2D metal = PropTex("metal_top"), dark = PropTex("metal_dark");

            // ── 증축 복도: (64~68, -36~-35) 두 칸 → (67~68, -34~-32) 두 칸 → (68, -31~-28) 한 칸, 끝에 제한 구역 철문 ──
            SealedDoor(c, "증축 복도 북쪽", 65.6f, -35.97f, FaceS);
            SealedDoor(c, "증축 복도 서쪽", 67.03f, -33.0f, FaceE);
            SealedDoor(c, "좁은 복도", 68.03f, -30.1f, FaceE);
            Block(c, "Cement Bags (시멘트 포대)", 64.45f, -35.8f, FaceS, 0.9f, 0.6f, 0.42f, PropTex("bag_side"), PropTex("bag_side"), PropTex("bag_top"));
            Block(c, "Cement Bags (시멘트 포대)", 64.45f, -35.8f, FaceS + 8f, 0.8f, 0.55f, 0.2f, PropTex("bag_side"), PropTex("bag_side"),
                PropTex("bag_top"), bottom: 0.42f);
            CrateBox(c, 67.25f, -35.75f, 12f, "Construction Boxes (자재 상자)", false);
            // 삼각대 작업등: 다리 셋, 기둥, 등
            Transform work = Group(c, "Work Light (삼각대 작업등)", 66.3f, -35.75f, FaceS + 20f);
            for (int i = 0; i < 3; i++)
            {
                float a = i * 120f * Mathf.Deg2Rad;
                Box(work, "Box_Leg " + i, Mathf.Cos(a) * 0.16f, Mathf.Sin(a) * 0.16f, 0.03f, 0.03f, 0f, 0.5f, DarkC, dark, dark, dark, dark);
            }
            Box(work, "Box_Pole", 0f, 0f, 0.035f, 0.035f, 0.45f, 1.15f, MetalC, metal, metal, metal, metal);
            Box(work, "Box_Head", 0f, 0.06f, 0.32f, 0.12f, 1.55f, 0.24f, MetalC, PropTex("console_on"), dark, dark, dark);
            Lamp(c.Lights, 66.3f, -35.4f, 0.34f, 2.4f, false, false, name: "Work Light (작업등)");
            Pipe(c, "증축 복도 전선관", 64.0f, -35.95f, 69.0f, -35.95f, 2.0f, 0.06f);
            Pipe(c, "증축 복도 전선관 (꺾임)", 68.93f, -36.0f, 68.93f, -27.0f, 2.0f, 0.06f);
            FloorDecal(c, PropTex("decal_drag"), 68.5f, -30.0f, 0f, 0.5f, 2.2f);
            FloorDecal(c, PropTex("decal_drag"), 67.9f, -33.3f, -10f, 0.5f, 1.6f);

            DoorSign(c, "sign_annex_warn", 64, -37, 'S', 0.2f);
            DecorFit(c, T("notice_annex"), 66, -37, 'S', 0f, 0.4f, 0.34f);
            DoorSign(c, "sign_machine", 69, -36, 'W', 0.25f);
            DoorSign(c, "sign_steam_warn", 69, -34, 'W', -0.25f);
            DoorSign(c, "sign_annex_ctrl", 69, -30, 'W', 0.25f);
            DoorSign(c, "sign_restricted", 69, -28, 'W', 0.2f);
            Lamp(c.Lights, 65.0f, -35.0f, 0.16f, 1.6f, false, name: "Annex Corridor Lamp");
            Lamp(c.Lights, 67.9f, -33.0f, 0.14f, 1.6f, true, speed: 6f, name: "Annex Corridor Lamp");
            Lamp(c.Lights, 68.5f, -29.3f, 0.12f, 1.4f, false, name: "Annex Corridor Lamp");
            Ambient(c, "Annex Hum (증축 복도 전선)", 68.5f, -31.0f, ProcLoopClip.PowerHum, 0.12f, 5f);

            // ── 증축 관제실 (x 70~72, y -30~-28): 남쪽 관찰창(70,-27) 너머가 엘리베이터 홀이다 ──
            DoorBolt(c, DoorAnnexBooth, -1f, "zone2_booth_bolt");
            ClearWindow(c, "증축 관제실", 70, -27, 70, -27, "wall_control", "wall_machine");
            F(c, RaycastPropKind.Desk, 70.62f, -27.17f, FaceN, "Control Desk (증축 관제실 책상)");
            DeskThings(c, 70.62f, -27.17f, FaceN, DeskTop, (Thing.Phone, -0.38f), (Thing.Papers, 0.3f));
            Paper(c, h.AnnexRule, 70.52f, -27.25f, DeskTop, "paper_memo", Sheet, 200f);
            Chair(c, 70.62f, -27.62f, FaceS + 8f);
            // 동쪽 벽: 원격 개방 장치와 그 위 화면, 옆에 엘리베이터 CCTV
            Transform unit = Block(c, "Remote Opener (원격 개방 장치)", 72.88f, -28.5f, FaceW, 0.9f, 0.24f, 0.7f, T("remote_unit"), dark, metal,
                bottom: 0.85f);
            ConsoleScreen screen = Screen(c, unit, 0f, 0f, 1.62f, new[] { "monitor_remote_0", "monitor_remote_1" }, 72.6f, -28.5f);
            Box(unit, "Box_Conduit", 0.3f, -0.05f, 0.05f, 0.05f, 1.55f, CeilingM - 1.55f, DarkC, dark, dark, dark, dark);
            Transform cctv = Block(c, "CCTV Console (엘리베이터 감시)", 72.76f, -27.48f, FaceW, 0.9f, 0.5f, 0.8f, PropTex("console_side"),
                PropTex("console_side"), PropTex("console_top"));
            Monitor(cctv, 0f, 0f, 0.8f, T("monitor_cam_lift"), "CCTV Monitor");
            Lamp(c.Lights, 72.5f, -27.5f, 0.12f, 0.8f, false, false, name: "CCTV Glow");
            F(c, RaycastPropKind.FileCabinet, 72.72f, -29.72f, FaceW, "File Cabinet (증축 관제실)");
            Lamp(c.Lights, 71.5f, -28.6f, 0.3f, 1.8f, false, name: "Annex Booth Lamp");

            UseSpot remote = Use(c, "원격 개방 장치", 72.52f, -28.5f, "원격 개방 장치 켜기", null, 1.0f, doneFlag: "zone2_remote_used", noise: 3f);
            OnUseInt(remote, "onUsed", screen.Show, 1);
            if (c.Gates.TryGetValue(DoorRestricted, out StoryGate restricted)) OnUseBool(remote, "onUsed", restricted.Unlock, true);
            else Report.AppendLine("증축 관제실: 제한 구역 문(" + DoorRestricted + ")을 못 찾았다.");
            if (c.Gates.TryGetValue(DoorArchiveEmergency, out StoryGate emergency)) OnUseBool(remote, "onUsed", emergency.Unlock, false);
            else Report.AppendLine("증축 관제실: 보관소 비상문(" + DoorArchiveEmergency + ")을 못 찾았다.");
            if (c.H.ArchiveExitLamp != null) OnUseInt(remote, "onUsed", c.H.ArchiveExitLamp.Show, 1);
            c.H.Remote = remote;
        }

        #endregion

        #region 전용 엘리베이터

        private static void Zone2Elevator(Ctx c)
        {
            Texture2D metal = PropTex("metal_top"), dark = PropTex("metal_dark");

            // ── 엘리베이터 홀: 가운데 기계 기둥(x 66~67, y -24~-22)을 두고 한 바퀴 돈다 ──
            DoorSign(c, "sign_b2_direct", 67, -23, 'E', 0f);
            DecorFit(c, T("notice_lift_b2"), 66, -22, 'S', 0f, 0.4f, 0.34f);
            DoorSign(c, "sign_restricted", 67, -27, 'S', 0.3f);
            Pipe(c, "엘리베이터 홀 기둥 배관", 66.0f, -24.06f, 68.0f, -24.06f, 1.85f, 0.14f);
            Pipe(c, "엘리베이터 홀 천장", 63.0f, -25.0f, 71.0f, -25.0f, 2.0f, 0.1f);
            F(c, RaycastPropKind.Stretcher, 65.0f, -19.6f, FaceE, "Stretcher (엘리베이터 홀, 보호대)");
            Block(c, "Transport Crate (B2 이송 상자)", 65.6f, -23.2f, FaceE, 0.9f, 0.7f, 0.75f, PropTex("crate_transport"), PropTex("crate_side"),
                PropTex("crate_top"));
            CrateBox(c, 64.0f, -23.5f, 14f, "Transport Boxes (이송 상자)", true);
            Wheelchair2(c, 64.1f, -25.55f, FaceE, "엘리베이터 홀");
            FloorDecal(c, PropTex("decal_drag"), 69.6f, -22.6f, 90f, 0.5f, 1.6f);
            FloorDecal(c, T("blood_drops"), 70.4f, -22.4f, 30f, 0.5f, 0.5f);
            Lamp(c.Lights, 64.5f, -25.2f, 0.2f, 1.8f, false, name: "Elevator Hall Lamp");
            Lamp(c.Lights, 69.5f, -25.2f, 0.18f, 1.8f, true, speed: 5f, name: "Elevator Hall Lamp");
            Lamp(c.Lights, 64.5f, -20.2f, 0.2f, 1.8f, false, name: "Elevator Hall Lamp");
            Lamp(c.Lights, 69.5f, -20.6f, 0.22f, 1.8f, false, name: "Elevator Hall Lamp");
            Ambient(c, "Elevator Hall Air (엘리베이터 홀)", 67.0f, -21.0f, ProcLoopClip.AirVent, 0.14f, 6f);

            // 문 옆 벽: 남쪽에 층 표시, 북쪽에 호출 화면, 그 위 경광등
            ConsoleScreen indicator = PanelScreen(c, "Floor Indicator (층 표시)", 70.97f, -21.8f, FaceW, 1.65f, 0.3f, 0.17f,
                new[] { "ind_b2", "ind_b1", "ind_1" });
            Transform callBox = Group(c, "Elevator Call Panel (호출 화면)", 70.96f, -23.55f, FaceW);
            ConsoleScreen call = Screen(c, callBox, 0f, 0f, 1.0f, new[] { "call_0", "call_1" }, 70.6f, -23.55f);
            Decor(c, T("siren_red"), 71, -24, 'W', -0.3f, 0.86f, 0.12f, 0.08f, null, "Siren (엘리베이터 경광등)");
            var alarms = new List<GameObject>
            {
                Lamp(c.Lights, 70.3f, -23.6f, 0.55f, 2.6f, true, false, 11f, "Elevator Alarm Light"),
                Lamp(c.Lights, 64.8f, -21.5f, 0.4f, 2.4f, true, false, 9f, "Elevator Alarm Light")
            };

            // ── 엘리베이터 칸 (x 72~73, y -24~-22): 침대째 싣는 큰 칸 ──
            DecorFit(c, T("elev_panel"), 71, -22, 'E', -0.25f, 0.42f, 0.2f, "Elevator Panel (B2)");
            Transform rail = Group(c, "Elevator Handrail (손잡이)", 73.95f, -22.5f, FaceW);
            Box(rail, "Box_Rail", 0f, 0.06f, 5.4f, 0.04f, 0.88f, 0.04f, MetalC, metal, metal, metal, metal);
            F(c, RaycastPropKind.Stretcher, 73.3f, -22.6f, FaceS, "Stretcher (엘리베이터 안, 보호대)");
            Lamp(c.Lights, 72.9f, -22.5f, 0.36f, 1.8f, false, name: "Elevator Car Lamp");
            c.H.LiftButton = Use(c, "엘리베이터 B2 버튼", 72.25f, -21.8f, "B2 누르기", null, 1.0f, flags: new[] { "zone3_ready" }, noise: 1f);

            AudioSource motor = Speaker(c, "Elevator Shaft (승강로 모터)", 73.0f, -22.5f, 14f, 0f);
            GameObject liftGo = Go("Elevator Arrival (전용 엘리베이터)", c.Level, P(72.9f, -22.5f));
            var arrival = liftGo.AddComponent<ElevatorArrival>();
            c.H.Lift = arrival;
            S(arrival, "indicator", indicator);
            S(arrival, "callScreen", call);
            S(arrival, "secondsPerFloor", 15f);
            S(arrival, "motor", motor);
            SArray(arrival, "alarmLights", alarms.ConvertAll(a => (Object)a));
            if (c.Gates.TryGetValue(DoorElevator, out StoryGate liftDoor)) S(arrival, "door", liftDoor);
            else Report.AppendLine("엘리베이터: 문(" + DoorElevator + ")을 못 찾았다.");
            if (c.H.Remote != null) OnUse(c.H.Remote, "onUsed", arrival.Call);
            else Report.AppendLine("엘리베이터: 원격 개방 장치가 없어 호출을 잇지 못했다.");
        }

        // 벽에 붙인 작은 상태 화면 (층 표시 따위). (x, y)는 벽면 바로 앞, face는 방 쪽. 크기는 m.
        private static ConsoleScreen PanelScreen(Ctx c, string name, float x, float y, float face, float bottomM, float widthM, float heightM,
            string[] states)
        {
            Transform g = Group(c, name, x, y, face);
            Texture2D dark = PropTex("metal_dark");
            Box(g, "Box_Frame", 0f, 0f, widthM + 0.04f, 0.03f, bottomM - 0.02f, heightM + 0.04f, DarkC, dark, dark, dark, dark);
            RaycastBox2D face2 = Box(g, "Screen", 0f, 0.02f, widthM, 0.02f, bottomM, heightM, DarkC, T(states[0]), dark, dark, dark);
            var screen = g.gameObject.AddComponent<ConsoleScreen>();
            S(screen, "screen", face2);
            SArray(screen, "states", new List<Object>(System.Array.ConvertAll(states, s => (Object)T(s))));
            return screen;
        }

        #endregion
    }
}
