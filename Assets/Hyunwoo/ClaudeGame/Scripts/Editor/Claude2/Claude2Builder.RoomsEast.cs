using System.Collections.Generic;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEditor;
using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 동관(작업실 · 기계실 · 보일러실)과 지하 1층.
    public static partial class Claude2Builder
    {
        private const float MetersPerUnit = 2.7f;

        #region 동관

        private static void BuildEast(Ctx2 c)
        {
            foreach (float x in new[] { 38f, 44f, 50f }) Lamp(c.Powered, x, 17.5f, 0.75f, 2.2f, x > 45f, true, 5f);
            foreach (float x in new[] { 38.2f, 45.6f, 50.6f }) Prop(c, RaycastPropKind.Pipe, x, 17.9f, 0f);
            Sign(c, "sign_workshop", 40, 18, Down, 0f, 0.75f, 0.26f, 0.12f);
            Sign(c, "sign_machine", 48, 18, Down, 0f, 0.75f, 0.55f, 0.12f);
            Sign(c, "sign_boiler", 52, 16, Up, 0f, 0.75f, 0.32f, 0.12f);

            // 작업실: 경유 두 통, 시설과 사진
            foreach (float x in new[] { 37.0f, 37.45f, 40.7f }) Prop(c, RaycastPropKind.Desk, x, 23.885f, 180f, "Workbench");
            Paper(c, c.Records.WorkLog, 37.2f, 23.88f, DeskTop, "paper_clipboard", new Vector2(0.24f, 0.34f), 176f);
            Prop(c, RaycastPropKind.Shelf, 36.07f, 20.5f, -90f);
            Prop(c, RaycastPropKind.Shelf, 36.07f, 21.9f, -90f);
            Fuel(c, 41.3f, 19.4f, 10f);
            Fuel(c, 41.62f, 19.5f, -20f);
            Prop(c, RaycastPropKind.Drum, 40.5f, 20.1f, 0f);
            Prop(c, RaycastPropKind.Crate, 38.4f, 19.4f, 8f);
            Locker(c, 41.907f, 22.0f, 90f, true);
            WallRecord(c, c.Records.CrewPhoto, DocDir + "img_crew_photo.png", 39, 24, Down, 0f, 0.42f, 0.32f, 0.26f);
            Lamp(c.Powered, 39.0f, 21.5f, 0.8f, 2.4f, false);

            // 기계실: 출력 제한 장치
            GameObject machine = Prop(c, RaycastPropKind.Machine, 47.5f, 25.82f, 180f, "Output Limiter (출력 제한 장치)");
            c.FacilityA = ScreenOn(c, machine, "Box_Main", new[] { "machine_locked", "machine_released" }, new Vector2(47.5f, 25.2f), 0.6f);
            var hum = machine.AddComponent<AudioSource>();
            hum.spatialBlend = 1f;
            hum.rolloffMode = AudioRolloffMode.Linear;
            hum.minDistance = 1f;
            hum.maxDistance = 9f;
            hum.volume = 0.45f;
            hum.playOnAwake = false;
            var humLoop = machine.AddComponent<ProcLoop>();
            S(humLoop, "playOnStart", false);
            S(humLoop, "clip", (int)ProcLoopClip.PowerHum);
            c.MachineHum = hum;
            UseSpot limiter = Use(c, "Facility A (출력 제한 장치)", 47.5f, 25.25f, "해제 키 꽂고 돌리기", 1.1f);
            S(limiter, "needsPower", true);
            S(limiter, "noPowerMessage", "장치에 전원이 없다. 발전기가 멈췄다.");
            S(limiter, "requiredItem", "limiter_key");
            S(limiter, "missingItemMessage", "열쇠 구멍이 비어 있다. 시설과 해제 키가 필요하다.");
            Strings(limiter, "requiredFlags", "valve");
            Ints(limiter, "requiredCounts", 3);
            S(limiter, "missingFlagMessage", "과열 경고등이 깜빡인다. 보일러실 냉각수 밸브 세 개를 먼저 열어야 한다.");
            S(limiter, "doneFlag", "limiter");
            S(limiter, "consumeItem", true);
            OnUse(limiter, "onUsed", c.Director.OnLimiter);
            GameObject cabinet = Prop(c, RaycastPropKind.FileCabinet, 51.882f, 24.8f, 90f, "Cabinet");
            Paper(c, c.Records.LimiterManual, 51.88f, 24.8f, 1.335f, "paper_form", Sheet, 84f);
            Prop(c, RaycastPropKind.Desk, 44.0f, 19.115f, 0f, "Investigation Desk");
            Paper(c, c.Records.Investigation, 44.1f, 19.12f, DeskTop, "paper_folder", new Vector2(0.28f, 0.36f), 8f);
            Prop(c, RaycastPropKind.Pipe, 43.1f, 25.9f, 0f);
            Prop(c, RaycastPropKind.Pipe, 45.2f, 25.9f, 0f);
            Prop(c, RaycastPropKind.Pipe, 51.9f, 19.1f, 0f);
            Prop(c, RaycastPropKind.Crate, 50.9f, 19.5f, 0f);
            Locker(c, 43.093f, 21.5f, -90f, true);
            TeamDecor(c, "17_electrical_panel", 46, 18, Up, 0f, 0.36f, 0.3f, 0.29f);
            WallDecor(c, Surf("nameplate"), 49, 26, Down, 0f, 0.7f, 0.5f, 0.17f);
            TeamDecor(c, "22_warning_no_entry", 52, 22, Left, 0f, 0.42f, 0.24f, 0.23f);
            Lamp(c.Powered, 45.0f, 22.0f, 0.85f, 2.4f, false);
            Lamp(c.Powered, 50.0f, 22.0f, 0.85f, 2.4f, true, true, 4f);
            Lamp(c.Emergency, 47.5f, 24.4f, 0.35f, 1.2f, false, false);

            // 보일러실: 냉각수 밸브 셋과 경유 드럼
            Prop(c, RaycastPropKind.BigCrate, 55.6f, 19.0f, 0f, "Boiler", custom: AssetDatabase.LoadAssetAtPath<Texture2D>(DecorDir + "boiler_front.png"));
            Prop(c, RaycastPropKind.BigCrate, 56.07f, 19.0f, 0f, "Boiler", custom: AssetDatabase.LoadAssetAtPath<Texture2D>(DecorDir + "boiler_front.png"));
            Valve(c, 58.93f, 17.5f, 90f, 1);
            Valve(c, 54.6f, 21.93f, 180f, 2);
            Valve(c, 57.5f, 15.07f, 0f, 3);
            GameObject drum = Prop(c, RaycastPropKind.Drum, 53.6f, 20.8f, 0f, "Fuel Drum (경유 드럼)");
            var pump = drum.AddComponent<FuelDrum>();
            S(pump, "keyRing", c.KeyRing);
            S(pump, "charges", 3);
            S(pump, "reach", 1.1f);
            foreach (var (x, y) in new[] { (53.1f, 15.1f), (58.9f, 21.9f), (53.1f, 17.6f) }) Prop(c, RaycastPropKind.Pipe, x, y, 0f);
            TeamDecor(c, "22_warning_no_entry", 59, 20, Left, 0f, 0.42f, 0.24f, 0.23f);
            FloorDecal(c, "decal_papers", 55.0f, 16.5f, 20f, 0.6f, 0.6f);
            Lamp(c.Powered, 55.5f, 18.0f, 0.75f, 2.4f, true, true, 3f);
            Lamp(c.Emergency, 54.0f, 16.0f, 0.3f, 1.2f, false, false);

            // 동측 복도
            Lamp(c.Powered, 56.5f, 26.0f, 0.6f, 1.8f, false);
            Lamp(c.Powered, 56.5f, 31.0f, 0.6f, 1.8f, true, true, 6f);
            TeamDecor(c, "13_vent", 57, 28, Left, 0f, 0.82f, 0.3f, 0.18f);
            TeamDecor(c, "24_decal_dried_stain", 55, 30, Right, 0f, 0.04f, 0.5f, 0.38f);
        }

        private static void Valve(Ctx2 c, float x, float y, float angle, int number)
        {
            GameObject wheel = Prop(c, RaycastPropKind.ValveWheel, x, y, angle, "Coolant Valve " + number);
            var valve = wheel.AddComponent<Valve>();
            S(valve, "wheel", wheel.transform.Find("Box_Wheel").GetComponent<RaycastBox2D>());
            var frames = new List<Object>();
            for (int i = 0; i < 4; i++) frames.Add(PropTex("valve_" + i));
            SArray(valve, "frames", frames);
            S(valve, "flag", "valve");
            S(valve, "prompt", $"냉각수 밸브 {number} 돌리기");
            S(valve, "focusOffset", new Vector2(0f, 0.04f));
            S(valve, "reach", 1.1f);
        }

        #endregion

        #region 지하

        private static void BuildBasement(Ctx2 c)
        {
            // 계단참
            var up = Go("Stairs Up (1층)", c.Triggers, new Vector2(64.6f, 3.4f)).AddComponent<Stairs>();
            S(up, "prompt", "계단 올라가기 — 1층");
            S(up, "arrival", Point(c.Points, "Ground Arrival", 23.5f, 11.3f, 0f));
            S(up, "goesDown", false);
            S(up, "floorName", "본관 1층");
            S(up, "reach", 1.1f);
            Sign(c, "stairs_up", 64, 2, Up, 0.5f, 0f, 1.9f, 0.9f);
            Sign(c, "sign_up", 63, 5, Right, 0f, 0.74f, 0.3f, 0.12f);
            c.BasementLights.Add(Lamp(c.Emergency, 64.9f, 5.0f, 0.7f, 2.2f, true, true, 2f));

            // 복도
            foreach (var (x, y) in new[] { (69f, 5.5f), (75.5f, 5.5f), (72.5f, 10f), (72.5f, 14.5f) })
                c.BasementLights.Add(Lamp(c.Emergency, x, y, 0.6f, 2.0f, x > 72f, true, 5f));
            foreach (float x in new[] { 67.4f, 74.1f, 78.6f }) Prop(c, RaycastPropKind.Pipe, x, 5.9f, 0f);
            Sign(c, "sign_morgue", 71, 10, Right, 0f, 0.7f, 0.36f, 0.16f);
            Sign(c, "sign_autopsy", 73, 9, Left, 0f, 0.74f, 0.26f, 0.12f);
            Sign(c, "sign_archive", 73, 15, Left, 0f, 0.74f, 0.4f, 0.12f);
            Sign(c, "sign_laundry", 71, 16, Right, 0f, 0.74f, 0.26f, 0.12f);
            Sign(c, "sign_pipes", 70, 4, Up, 0f, 0.74f, 0.26f, 0.12f);
            TeamDecor(c, "13_vent", 71, 6, Down, 0f, 0.84f, 0.3f, 0.18f);
            TeamDecor(c, "27_decal_mold_water_damage", 73, 12, Left, 0f, 0.5f, 0.6f, 0.38f);
            FloorDecal(c, "decal_drag", 72.5f, 8.0f, 0f, 0.6f, 2.4f);

            // 영안실: 냉장고 두 벽, 서랍 열두 칸
            Morgue(c);
            HideDesk(c, 70.885f, 7.6f, 90f, "Morgue Desk");
            Paper(c, c.Records.MorgueLedger, 70.88f, 7.6f, DeskTop, "paper_form", Sheet, 96f);
            Prop(c, RaycastPropKind.Stretcher, 68.8f, 9.0f, 0f);
            Prop(c, RaycastPropKind.BodyBag, 68.8f, 9.0f, 0f, "Body Bag", new Vector2(1f, 1f), 0.69f);
            FloorDecal(c, "decal_blood", 69.2f, 10.5f, 0f, 0.6f, 0.6f);
            c.BasementLights.Add(Lamp(c.Emergency, 68.5f, 10.0f, 0.55f, 2.4f, false, true));

            // 부검실
            Prop(c, RaycastPropKind.OperatingTable, 76.5f, 9.0f, 90f, "Autopsy Table");
            Prop(c, RaycastPropKind.BodyBag, 76.5f, 9.0f, 90f, "Body Bag", new Vector2(1f, 1f), 0.9f);
            Prop(c, RaycastPropKind.Sink, 78.92f, 8.0f, 90f);
            Prop(c, RaycastPropKind.Desk, 74.115f, 10.4f, -90f, "Autopsy Desk");
            Paper(c, c.Records.Autopsy, 74.12f, 10.4f, DeskTop, "paper_form", Sheet, -96f);
            FloorDecal(c, "decal_blood", 76.5f, 8.5f, 40f, 1.2f, 1.2f);
            c.BasementLights.Add(Lamp(c.Emergency, 76.5f, 9.0f, 0.6f, 1.8f, true, true, 7f));

            // 기록보관실
            foreach (float x in new[] { 75.5f, 76.9f, 78.3f }) Prop(c, RaycastPropKind.Shelf, x, 16.93f, 180f);
            foreach (float x in new[] { 76.0f, 78.0f })
            {
                Prop(c, RaycastPropKind.Shelf, x, 14.3f, 0f);
                Prop(c, RaycastPropKind.Shelf, x, 14.44f, 180f);
            }
            HideDesk(c, 79.885f, 12.6f, 90f, "Archive Desk");
            Paper(c, c.Records.Plan, 79.88f, 12.5f, DeskTop, "paper_folder", new Vector2(0.28f, 0.36f), 92f);
            Paper(c, c.Records.Consent, 79.86f, 12.75f, DeskTop, "paper_sheet", Sheet, 84f);
            Prop(c, RaycastPropKind.Crate, 74.4f, 12.4f, 6f);
            FloorDecal(c, "decal_papers", 77.0f, 13.2f, 0f, 1.6f, 1.6f);
            c.BasementLights.Add(Lamp(c.Emergency, 77.0f, 13.0f, 0.5f, 2.0f, false, true));

            // 세탁실
            Texture2D washer = AssetDatabase.LoadAssetAtPath<Texture2D>(DecorDir + "washer_front.png");
            foreach (float x in new[] { 66.8f, 67.6f, 68.4f }) Prop(c, RaycastPropKind.BigCrate, x, 17.83f, 180f, "Washer", custom: washer);
            Prop(c, RaycastPropKind.Crate, 69.8f, 14.4f, 0f, "Laundry Cart");
            Fuel(c, 70.5f, 16.6f, 30f);
            Locker(c, 66.093f, 14.6f, -90f, true);
            c.BasementLights.Add(Lamp(c.Emergency, 68.5f, 15.5f, 0.45f, 1.8f, true, true, 4f));

            // 배관실
            foreach (var (x, y) in new[] { (67.2f, 1.2f), (68.0f, 3.8f), (70.5f, 1.3f), (71.8f, 3.8f) }) Prop(c, RaycastPropKind.Pipe, x, y, 0f);
            Supply(c, Prop(c, RaycastPropKind.FileCabinet, 71.882f, 2.0f, 90f, "Supply Cabinet"), "구급함 안에 혈액팩이 하나 있었다.");
            Locker(c, 67.093f, 2.5f, -90f, true);
            Prop(c, RaycastPropKind.ValveWheel, 69.5f, 3.93f, 180f, "Old Valve");
            c.BasementLights.Add(Lamp(c.Emergency, 69.5f, 2.5f, 0.4f, 1.6f, true, false, 6f));
        }

        // 냉장고 두 대(서쪽 벽 1~6, 북쪽 벽 7~12). 서랍 문짝마다 번호가 있다.
        private static void Morgue(Ctx2 c)
        {
            var banks = new[]
            {
                (position: new Vector2(66.148f, 9.9f), angle: -90f, first: 1),
                (position: new Vector2(68.4f, 12.852f), angle: 180f, first: 7)
            };
            foreach (var bank in banks)
            {
                GameObject body = Prop(c, RaycastPropKind.MorgueBank, bank.position.x, bank.position.y, bank.angle, $"Morgue Bank {bank.first}-{bank.first + 5}");
                Vector2 forward = body.transform.up;
                Vector2 viewerRight = new(-forward.y, forward.x);
                float[] columns = { -0.775f, 0f, 0.775f };
                float[] rows = { 0.26f, 1.14f };
                for (int row = 0; row < 2; row++)
                for (int col = 0; col < 3; col++)
                {
                    int number = bank.first + row * 3 + col;
                    Vector2 front = bank.position + forward * (0.4f / MetersPerUnit) + viewerRight * (columns[col] / MetersPerUnit);
                    Drawer(c, number, front, bank.angle, rows[row]);
                }
            }
        }

        private static void Drawer(Ctx2 c, int number, Vector2 front, float angle, float elevation)
        {
            GameObject go = Go("Drawer " + number, c.Props, front, angle);
            bool empty = number is 10 or 11 or 12;
            GameObject tray = Prop(c, RaycastPropKind.Tray, front.x, front.y, angle, "Tray", empty ? Vector2.zero : Vector2.one,
                elevation, PropTex("morgue_door_" + number), false, go.transform);
            tray.transform.localPosition = new Vector3(0f, -0.955f / MetersPerUnit, 0f);
            var drawer = go.AddComponent<MorgueDrawer>();
            S(drawer, "number", number);
            S(drawer, "tray", tray.transform);
            S(drawer, "slideOut", new Vector2(0f, 1.55f / MetersPerUnit));
            S(drawer, "focusOffset", new Vector2(0f, 0.04f));
            S(drawer, "reach", 1.0f);

            var reveal = new List<Object>();
            if (number == 9)
            {
                // 박정호 주임: 해제 키와 수첩
                ItemPickup key = KeyItem(c, "limiter_key", "해제 키 (OL-2)", "limiter_key", "item_keytag", front.x, front.y, elevation + 0.27f,
                    new Vector2(0.16f, 0.16f), angle + 20f, "열쇠 꺼내기");
                key.transform.SetParent(tray.transform, true);
                key.transform.localPosition = new Vector3(0.05f, 0.05f, 0f);
                S(key, "attachedRecord", c.Records.EngineerNote);
                OnUse(key, "onTaken", c.Director.OnLimiterKeyTaken);
                key.gameObject.SetActive(false);
                reveal.Add(key.gameObject);
            }
            else if (number == 10)
            {
                RecordPickup tag = Paper(c, c.Records.Tag13, front.x, front.y, elevation + 0.05f, "paper_memo", new Vector2(0.1f, 0.16f), angle);
                tag.transform.SetParent(tray.transform, true);
                tag.transform.localPosition = new Vector3(0f, 0.12f, 0f);
                tag.gameObject.SetActive(false);
                reveal.Add(tag.gameObject);
            }
            else if (number is 11 or 12) S(drawer, "emptyMessage", "비어 있다.");
            SArray(drawer, "revealOnOpen", reveal);
        }

        #endregion
    }
}
