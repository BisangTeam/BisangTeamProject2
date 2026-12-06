using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Hyunwoo._Scripts.Gameplay;
using Hyunwoo._Scripts.Lighting;
using Hyunwoo._Scripts.RenderCore;
using Hyunwoo._Scripts.RenderObjects;
using Hyunwoo.HumanBodySystem;
using Hyunwoo.Mission;
using Hyunwoo.Raycasting2D.Scripts;
using NavMeshPlus.Components;
using Seonho._01.Scripts.StereophonicSound;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;
using UnityEngine.Tilemaps;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    public static partial class ClaudeGameBuilder
    {
        private static readonly Vector2Int Up = Vector2Int.up, Down = Vector2Int.down, Left = Vector2Int.left, Right = Vector2Int.right;
        private const float DeskTop = 0.755f;

        #region 로비

        private static void BuildLobby(Ctx c)
        {
            Prop(c, RaycastPropKind.Counter, 15.5f, 4.35f, 180f, "Reception Counter");
            Paper(c, c.Records.News, 15.25f, 4.33f, 1.125f, "paper_news", new Vector2(0.42f, 0.28f), 172f);
            Prop(c, RaycastPropKind.WaitingChairs, 13.0f, 2.0f, -90f);
            Prop(c, RaycastPropKind.WaitingChairs, 13.0f, 4.4f, -90f);
            Prop(c, RaycastPropKind.WaitingChairs, 18.0f, 2.0f, 90f);
            Prop(c, RaycastPropKind.IVStand, 17.6f, 5.4f, 20f);
            Prop(c, RaycastPropKind.Crate, 12.4f, 5.5f, 8f);
            FloorDecal(c, "decal_papers", 14.4f, 2.6f, 25f, 1.6f, 1.6f);
            FloorDecal(c, "decal_drag", 12.9f, 4.95f, 96f, 0.8f, 2.4f);

            WallDecor(c, SurfaceDir + "sealed_entrance.png", 15, 0, Up, 0f, 0.02f, 1.4f, 0.88f);
            WallDecor(c, PropsTex + "18_exit_sign.png", 16, 0, Up, 0.25f, 0.78f, 0.36f, 0.2f);
            WallDecor(c, SurfaceDir + "window_gray.png", 13, 0, Up, 0f, 0.25f, 0.7f, 0.55f);
            WallDecor(c, SurfaceDir + "window_gray.png", 17, 0, Up, 0.3f, 0.25f, 0.7f, 0.55f);
            WallDecor(c, PropsTex + "14_wall_clock.png", 13, 6, Down, 0f, 0.62f, 0.22f, 0.22f);
            WallDecor(c, PropsTex + "09_poster_medical_guide.png", 11, 1, Right, 0.2f, 0.32f, 0.3f, 0.38f);
            WallDecor(c, PropsTex + "10_poster_handwashing.png", 19, 1, Left, 0.2f, 0.32f, 0.29f, 0.37f);
            WallDecor(c, PropsTex + "16_emergency_light.png", 14, 6, Down, 0.25f, 0.84f, 0.22f, 0.12f);
            WallDecor(c, PropsTex + "22_warning_no_entry.png", 16, 6, Down, -0.1f, 0.42f, 0.24f, 0.23f);
            WallDecor(c, PropsTex + "24_decal_dried_stain.png", 12, 6, Down, 0f, 0.02f, 0.5f, 0.38f);
        }

        #endregion

        #region 서관 병동

        private static void BuildWard(Ctx c)
        {
            // 가로 복도
            Prop(c, RaycastPropKind.Gurney, 6.2f, 3.27f, 90f, "Gurney (덮인 시신)");
            WallDecor(c, PropsTex + "20_nurse_call_button.png", 5, 4, Down, 0f, 0.4f, 0.18f, 0.14f);
            WallDecor(c, PropsTex + "19_oxygen_outlet.png", 7, 4, Down, 0.1f, 0.42f, 0.26f, 0.16f);
            WallDecor(c, PropsTex + "07_sign_isolation_room.png", 10, 4, Down, 0f, 0.7f, 0.42f, 0.21f);
            WallDecor(c, PropsTex + "23_warning_subject_isolation.png", 8, 4, Down, 0f, 0.45f, 0.3f, 0.24f);
            WallDecor(c, PropsTex + "25_decal_handprint.png", 10, 2, Up, 0.1f, 0.22f, 0.2f, 0.28f);
            WallDecor(c, PropsTex + "24_decal_dried_stain.png", 7, 2, Up, 0f, 0.04f, 0.5f, 0.38f);
            FloorDecal(c, "decal_drag", 9.45f, 3.5f, 4f, 0.7f, 2.0f);

            // 세로 복도
            WallDecor(c, PropsTex + "11_poster_anatomy.png", 2, 8, Right, 0f, 0.32f, 0.28f, 0.37f);
            WallDecor(c, PropsTex + "12_poster_circulation.png", 2, 11, Right, 0.1f, 0.32f, 0.3f, 0.35f);
            WallDecor(c, PropsTex + "20_nurse_call_button.png", 4, 12, Left, 0f, 0.4f, 0.18f, 0.14f);
            WallDecor(c, PropsTex + "27_decal_mold_water_damage.png", 2, 14, Right, 0f, 0.55f, 0.6f, 0.38f);
            WallDecor(c, PropsTex + "14_wall_clock.png", 2, 5, Right, 0f, 0.63f, 0.22f, 0.22f);
            FloorDecal(c, "decal_blood", 3.5f, 13.9f, 40f, 0.9f, 0.9f);

            // 201호
            Bed(c, 5.6f, 7.6f, 180f, "Bed 201-1");
            Bed(c, 7.3f, 7.6f, 186f, "Bed 201-2");
            Prop(c, RaycastPropKind.Curtain, 6.45f, 7.5f, 90f, "Curtain", new Vector2(1.8f, 0f));
            Prop(c, RaycastPropKind.IVStand, 5.2f, 6.7f, 0f);
            FloorDecal(c, "decal_papers", 6.5f, 5.6f, 70f, 1.2f, 1.2f);

            // 202호. 북쪽 침대가 12번
            Bed(c, 7.6f, 9.45f, 90f, "Bed 202-11");
            Bed(c, 7.6f, 11.45f, 90f, "Bed 202-12");
            Prop(c, RaycastPropKind.Curtain, 7.45f, 10.45f, 0f, "Curtain", new Vector2(1.8f, 0f));
            Prop(c, RaycastPropKind.IVStand, 6.7f, 11.8f, 0f);
            Paper(c, c.Records.BedChart, 7.3f, 11.45f, 0.7f, "paper_clipboard", new Vector2(0.24f, 0.34f), 96f);

            // 203호 격리실 (07의 방)
            Bed(c, 9.95f, 7.6f, 180f, "Bed 203");
            WallDecor(c, PropsTex + "26_decal_scratches.png", 11, 5, Left, 0f, 0.28f, 0.35f, 0.35f);
            WallDecor(c, PropsTex + "26_decal_scratches.png", 11, 6, Left, 0.1f, 0.08f, 0.35f, 0.35f);
            WallDecor(c, PropsTex + "26_decal_scratches.png", 11, 7, Left, -0.1f, 0.47f, 0.35f, 0.35f);
            WallDecor(c, PropsTex + "26_decal_scratches.png", 10, 4, Up, 0f, 0.3f, 0.35f, 0.35f);
            WallDecor(c, PropsTex + "25_decal_handprint.png", 9, 8, Down, 0.2f, 0.5f, 0.2f, 0.28f);
            FloorDecal(c, "decal_blood", 9.6f, 5.6f, 120f, 0.8f, 0.8f);

            // 간호사실
            GameObject desk = Prop(c, RaycastPropKind.Desk, 6.0f, 15.885f, 180f, "Nurse Desk");
            AddHidingSpot(c, desk.transform, HidingSpotType.UnderDesk, 0f, 0.34f, 0.3f, 55f);
            Paper(c, c.Records.Handover, 5.88f, 15.88f, DeskTop, "paper_sheet", Sheet, 186f);
            Prop(c, RaycastPropKind.FileCabinet, 7.75f, 15.885f, 180f);
            WallDecor(c, PropsTex + "17_electrical_panel.png", 7, 12, Up, 0f, 0.36f, 0.3f, 0.29f);
            WallDecor(c, PropsTex + "14_wall_clock.png", 4, 15, Right, 0f, 0.62f, 0.22f, 0.22f);
            FloorDecal(c, "decal_papers", 6.3f, 14.0f, 10f, 1.4f, 1.4f);

            // 직원 탈의실: 숨을 수 있는 사물함
            float[] east = { 11.6f, 11.76f, 11.92f, 12.08f, 12.24f };
            foreach (float y in east) Locker(c, 10.91f, y, 90f, Mathf.Approximately(y, 11.92f));
            float[] west = { 9.6f, 9.76f, 9.92f };
            foreach (float y in west) Locker(c, 9.09f, y, -90f, Mathf.Approximately(y, 9.76f));
            Prop(c, RaycastPropKind.Crate, 10.6f, 15.6f, -12f);

            // 약제실: 선반과 냉장 혈액팩
            foreach (float y in new[] { 8.7f, 9.8f, 12.8f, 14.0f }) Prop(c, RaycastPropKind.Shelf, 12.07f, y, -90f);
            foreach (float y in new[] { 8.7f, 14.4f }) Prop(c, RaycastPropKind.Shelf, 13.93f, y, 90f);
            GameObject fridge = Prop(c, RaycastPropKind.FileCabinet, 12.12f, 15.6f, -90f, "Blood Fridge");
            Supply(c, fridge);
            FloorDecal(c, "decal_papers", 13.0f, 11.0f, 140f, 1.0f, 1.0f);

            // 북측 통로
            Prop(c, RaycastPropKind.Crate, 15.18f, 13.4f, 0f);
            Prop(c, RaycastPropKind.Pipe, 15.92f, 8.3f, 0f);
            WallDecor(c, PropsTex + "21_warning_biohazard.png", 14, 9, Right, 0f, 0.45f, 0.24f, 0.23f);
        }

        private static void Supply(Ctx c, GameObject owner)
        {
            var supply = owner.AddComponent<SupplyPickup>();
            S(supply, "inventory", c.Inventory);
            S(supply, "prompt", "혈액팩 챙기기");
        }

        #endregion

        #region 동관 기계실

        private static void BuildMachineRoom(Ctx c)
        {
            GameObject machine = Prop(c, RaycastPropKind.Machine, 30.82f, 3.5f, 90f, "Output Limiter (출력 제한 장치)");
            c.FacilityA = Screen(c, machine, "Box_Main", new[] { "machine_locked", "machine_released" }, new Vector2(30.2f, 3.5f));
            var hum = machine.AddComponent<AudioSource>();
            hum.spatialBlend = 1f;
            hum.rolloffMode = AudioRolloffMode.Linear;
            hum.minDistance = 1f;
            hum.maxDistance = 9f;
            hum.volume = 0.45f;
            hum.playOnAwake = false;
            S(machine.AddComponent<ProcLoop>(), "playOnStart", false);
            S(machine.GetComponent<ProcLoop>(), "clip", (int)ProcLoopClip.PowerHum);
            c.MachineHum = hum;

            Prop(c, RaycastPropKind.FileCabinet, 30.885f, 1.7f, 90f, "Cabinet");
            Paper(c, c.Records.LimiterManual, 30.88f, 1.7f, 1.335f, "paper_form", Sheet, 84f);
            Prop(c, RaycastPropKind.Desk, 26.4f, 4.6f, 0f, "Investigation Desk");
            Paper(c, c.Records.Investigation, 26.3f, 4.62f, DeskTop, "paper_folder", new Vector2(0.28f, 0.36f), 8f);
            Prop(c, RaycastPropKind.Pipe, 24.15f, 5.82f, 0f);
            Prop(c, RaycastPropKind.Pipe, 29.8f, 5.82f, 0f);
            Prop(c, RaycastPropKind.Crate, 24.5f, 1.45f, 0f);
            Prop(c, RaycastPropKind.Crate, 25.15f, 1.4f, 17f);
            WallDecor(c, PropsTex + "17_electrical_panel.png", 26, 0, Up, 0f, 0.36f, 0.3f, 0.29f);
            WallDecor(c, PropsTex + "16_emergency_light.png", 25, 6, Down, 0f, 0.85f, 0.22f, 0.12f);
            WallDecor(c, SurfaceDir + "nameplate.png", 29, 6, Down, 0f, 0.7f, 0.5f, 0.17f);
            WallDecor(c, PropsTex + "22_warning_no_entry.png", 21, 4, Down, 0f, 0.4f, 0.24f, 0.23f);
            Prop(c, RaycastPropKind.Pipe, 22.0f, 3.88f, 0f);
        }

        private static ConsoleScreen Screen(Ctx c, GameObject owner, string part, string[] states, Vector2 glowAt)
        {
            var screen = owner.AddComponent<ConsoleScreen>();
            S(screen, "screen", owner.transform.Find(part).GetComponent<RaycastBox2D>());
            SArray(screen, "states", states.Select(s => (Object)PropTex(s)).ToList());
            GameObject glow = Lamp(c, owner.transform, glowAt.x, glowAt.y, 0.6f, 1.5f, true, false, 9f);
            glow.name = "Screen Glow";
            glow.SetActive(false);
            S(screen, "glow", glow.GetComponent<RaycastLight2D>());
            return screen;
        }

        #endregion

        #region 실험동

        private static void BuildLabs(Ctx c)
        {
            // 실험실 A
            foreach (float x in new[] { 18.0f, 18.45f, 18.9f }) Prop(c, RaycastPropKind.Desk, x, 9.0f, 0f, "Lab Bench");
            foreach (float x in new[] { 17.95f, 18.4f }) Prop(c, RaycastPropKind.Desk, x, 12.6f, 180f, "Lab Bench");
            Paper(c, c.Records.ResearchLog, 18.4f, 12.62f, DeskTop, "paper_sheet", Sheet, 172f);
            Prop(c, RaycastPropKind.Gurney, 20.9f, 12.0f, 0f, "Gurney (덮인 시신)");
            Prop(c, RaycastPropKind.IVStand, 20.4f, 9.0f, 0f);
            Prop(c, RaycastPropKind.IVStand, 21.6f, 14.6f, 30f);
            Prop(c, RaycastPropKind.Shelf, 17.7f, 15.87f, 180f);
            Prop(c, RaycastPropKind.Shelf, 21.0f, 15.87f, 180f);
            Prop(c, RaycastPropKind.Shelf, 21.93f, 9.0f, 90f);
            Prop(c, RaycastPropKind.FileCabinet, 17.115f, 14.9f, -90f);
            FloorDecal(c, "decal_blood", 19.6f, 10.8f, 0f, 1.0f, 1.0f);
            FloorDecal(c, "decal_drag", 19.5f, 14.7f, 0f, 0.7f, 2.2f);
            WallDecor(c, PropsTex + "12_poster_circulation.png", 16, 13, Right, 0f, 0.32f, 0.3f, 0.35f);
            WallDecor(c, PropsTex + "08_sign_laboratory.png", 16, 11, Left, 0f, 0.7f, 0.42f, 0.21f);
            WallDecor(c, PropsTex + "26_decal_scratches.png", 22, 14, Left, 0f, 0.2f, 0.35f, 0.35f);

            // 관찰 병실
            Bed(c, 23.4f, 9.2f, -90f, "Bed Observation 1");
            Bed(c, 23.4f, 14.7f, -84f, "Bed Observation 2");
            Bed(c, 26.6f, 14.7f, 90f, "Bed Observation 3");
            Prop(c, RaycastPropKind.Curtain, 23.55f, 10.1f, 0f, "Curtain", new Vector2(1.6f, 0f));
            foreach (float x in new[] { 25.3f, 25.46f, 25.62f }) Locker(c, x, 8.09f, 0f, Mathf.Approximately(x, 25.46f));
            GameObject cold = Prop(c, RaycastPropKind.FileCabinet, 26.885f, 12.6f, 90f, "Cold Storage");
            Supply(c, cold);
            WallDecor(c, SurfaceDir + "window_barred.png", 24, 16, Down, 0.3f, 0.28f, 0.7f, 0.55f);
            WallDecor(c, PropsTex + "23_warning_subject_isolation.png", 22, 9, Right, 0f, 0.45f, 0.3f, 0.24f);
            FloorDecal(c, "decal_drag", 25.0f, 12.2f, 90f, 0.6f, 2.0f);

            // 동측 복도
            Prop(c, RaycastPropKind.Pipe, 28.9f, 8.5f, 0f);
            Prop(c, RaycastPropKind.Pipe, 28.9f, 12.8f, 0f);
            WallDecor(c, PropsTex + "22_warning_no_entry.png", 29, 9, Left, 0f, 0.4f, 0.24f, 0.23f);
        }

        #endregion

        #region 북측

        private static void BuildNorth(Ctx c)
        {
            // 중앙 복도
            WallDecor(c, PropsTex + "09_poster_medical_guide.png", 7, 16, Up, 0f, 0.32f, 0.3f, 0.38f);
            WallDecor(c, PropsTex + "12_poster_circulation.png", 13, 16, Up, 0f, 0.32f, 0.3f, 0.35f);
            WallDecor(c, SurfaceDir + "window_barred.png", 24, 16, Up, 0.3f, 0.28f, 0.7f, 0.55f);
            WallDecor(c, PropsTex + "14_wall_clock.png", 8, 18, Down, 0f, 0.62f, 0.22f, 0.22f);
            WallDecor(c, PropsTex + "18_exit_sign.png", 3, 18, Down, 0f, 0.78f, 0.36f, 0.2f);
            WallDecor(c, SurfaceDir + "nameplate.png", 12, 18, Down, 0f, 0.72f, 0.5f, 0.17f);
            WallDecor(c, PropsTex + "22_warning_no_entry.png", 10, 18, Down, 0f, 0.45f, 0.24f, 0.23f);
            WallDecor(c, PropsTex + "25_decal_handprint.png", 12, 16, Up, 0.2f, 0.3f, 0.2f, 0.28f);
            WallDecor(c, PropsTex + "24_decal_dried_stain.png", 18, 16, Up, 0f, 0.04f, 0.5f, 0.38f);
            FloorDecal(c, "decal_drag", 11.5f, 17.5f, 90f, 0.7f, 2.2f);
            FloorDecal(c, "decal_blood", 20.5f, 17.5f, 0f, 0.9f, 0.9f);
            Prop(c, RaycastPropKind.Gurney, 25.8f, 17.27f, 90f, "Gurney (덮인 시신)");

            // 기록보관실
            foreach (float y in new[] { 19.5f, 20.6f, 21.7f }) Prop(c, RaycastPropKind.Shelf, 3.07f, y, -90f);
            Prop(c, RaycastPropKind.Shelf, 4.6f, 20.8f, 0f);
            Prop(c, RaycastPropKind.Shelf, 4.97f, 20.8f, 0f);
            Prop(c, RaycastPropKind.Shelf, 4.6f, 20.94f, 180f);
            Prop(c, RaycastPropKind.Shelf, 4.97f, 20.94f, 180f);
            Prop(c, RaycastPropKind.FileCabinet, 6.885f, 19.5f, 90f);
            Prop(c, RaycastPropKind.FileCabinet, 6.885f, 19.7f, 90f);
            GameObject archiveDesk = Prop(c, RaycastPropKind.Desk, 5.6f, 22.885f, 180f, "Archive Desk");
            AddHidingSpot(c, archiveDesk.transform, HidingSpotType.UnderDesk, 0f, 0.34f, 0.3f, 55f);
            Paper(c, c.Records.Visit, 5.5f, 22.88f, DeskTop, "paper_form", Sheet, 176f);
            Prop(c, RaycastPropKind.Crate, 3.35f, 22.6f, 5f);
            FloorDecal(c, "decal_papers", 5.2f, 19.6f, 200f, 1.4f, 1.4f);

            // 중앙 관제실
            GameObject console = Prop(c, RaycastPropKind.Console, 11.5f, 23.85f, 180f, "Remote Control Console (원격 제어 설비)");
            c.FacilityB = Screen(c, console, "Box_Screen", new[] { "console_off", "console_on", "console_nocarrier" }, new Vector2(11.5f, 23.3f));
            Prop(c, RaycastPropKind.Desk, 14.885f, 21.2f, 90f, "Operator Desk");
            Paper(c, c.Records.ControlSpec, 14.85f, 21.2f, DeskTop, "paper_folder", new Vector2(0.28f, 0.36f), 94f);
            GameObject sideDesk = Prop(c, RaycastPropKind.Desk, 9.115f, 21.5f, -90f, "Operator Desk");
            AddHidingSpot(c, sideDesk.transform, HidingSpotType.UnderDesk, 0f, 0.34f, 0.3f, 55f);
            Locker(c, 14.91f, 19.4f, 90f, false);
            Locker(c, 14.91f, 19.56f, 90f, true);
            Prop(c, RaycastPropKind.Gurney, 9.6f, 19.7f, 90f, "Gurney (덮인 시신)");
            Prop(c, RaycastPropKind.Shelf, 13.6f, 23.87f, 180f);
            Prop(c, RaycastPropKind.FileCabinet, 9.2f, 23.885f, 180f);
            FloorDecal(c, "decal_blood", 12.6f, 20.2f, 30f, 1.2f, 1.2f);
            WallDecor(c, PropsTex + "25_decal_handprint.png", 15, 22, Left, 0f, 0.4f, 0.2f, 0.28f);
            WallDecor(c, PropsTex + "26_decal_scratches.png", 8, 20, Right, 0f, 0.3f, 0.35f, 0.35f);
            WallDecor(c, PropsTex + "14_wall_clock.png", 8, 22, Right, 0f, 0.62f, 0.22f, 0.22f);

            // 배전실: 차단기 넷
            for (int n = 1; n <= 4; n++)
            {
                float x = 16.7f + (n - 1) * 0.5f;
                GameObject unit = Prop(c, RaycastPropKind.Breaker, x, 21.978f, 180f, "Breaker " + n, custom: PropTex("breaker_" + n), collider: false);
                var breaker = unit.AddComponent<BreakerSwitch>();
                S(breaker, "number", n);
                S(breaker, "lever", unit.transform.Find("Box_Lever").GetComponent<RaycastBox2D>());
                S(breaker, "leverDrop", 0.065f);
                S(breaker, "focusOffset", new Vector2(0f, 0.06f));
                S(breaker, "reach", 1.1f);
                c.Breakers.Add(breaker);
            }
            WallDecor(c, PropsTex + "17_electrical_panel.png", 19, 20, Left, 0f, 0.36f, 0.3f, 0.29f);
            WallDecor(c, PropsTex + "22_warning_no_entry.png", 15, 20, Right, 0f, 0.45f, 0.24f, 0.23f);
            FloorDecal(c, "decal_papers", 17.75f, 21.4f, 0f, 0.35f, 0.35f);
            Prop(c, RaycastPropKind.Pipe, 16.1f, 19.2f, 0f);
            Prop(c, RaycastPropKind.Pipe, 18.9f, 19.15f, 0f);

            // 책임연구원실
            Prop(c, RaycastPropKind.Desk, 22.0f, 22.885f, 180f, "PI Desk");
            Paper(c, c.Records.Memo, 21.9f, 22.88f, DeskTop, "paper_memo", new Vector2(0.2f, 0.24f), 200f);
            Prop(c, RaycastPropKind.Shelf, 23.93f, 20.4f, 90f);
            Prop(c, RaycastPropKind.FileCabinet, 23.885f, 19.4f, 90f);
            Locker(c, 20.09f, 21.6f, -90f, true);
            FloorDecal(c, "decal_papers", 21.6f, 20.3f, 300f, 1.4f, 1.4f);
            WallDecor(c, SurfaceDir + "window_gray.png", 23, 23, Down, 0f, 0.28f, 0.7f, 0.55f);
            WallDecor(c, PropsTex + "14_wall_clock.png", 19, 20, Right, 0f, 0.62f, 0.22f, 0.22f);
        }

        #endregion

        #region 07과 이동 지점

        private static void BuildWaypoints(Ctx c)
        {
            (string name, float x, float y)[] points =
            {
                ("Lobby", 15.5f, 3.0f), ("Lobby West", 12.6f, 3.3f), ("Ward Hall", 7.0f, 3.5f), ("Ward South", 3.5f, 5.5f),
                ("Ward North", 3.5f, 12.0f), ("201", 6.4f, 6.2f), ("202", 6.0f, 10.4f), ("203", 9.9f, 6.0f),
                ("Nurse", 6.4f, 14.2f), ("Lockers", 9.9f, 12.8f), ("Pharmacy", 13.0f, 11.5f), ("Passage", 15.5f, 11.0f),
                ("Lab", 19.5f, 11.0f), ("Lab North", 19.0f, 14.5f), ("Observation", 24.8f, 11.5f), ("Observation North", 25.5f, 13.5f),
                ("East Hall", 28.5f, 11.5f), ("Machine", 26.5f, 3.0f), ("Service", 21.5f, 3.5f), ("North West", 4.5f, 17.5f),
                ("North Mid", 10.0f, 17.5f), ("North Mid 2", 16.5f, 17.5f), ("North East", 24.0f, 17.5f), ("North Far", 28.5f, 17.5f),
                ("Archive", 4.5f, 21.5f), ("Control", 12.0f, 21.0f), ("Relay", 17.5f, 20.0f), ("Office", 21.5f, 20.5f)
            };
            var byName = new Dictionary<string, Transform>();
            foreach (var (name, x, y) in points) byName[name] = Point(c.Waypoints, name, x, y);
            foreach (string name in new[] { "Archive", "Office", "Machine", "Lockers", "Observation North", "Lobby" }) c.Retreats.Add(byName[name]);
            foreach (string name in new[] { "Control", "Archive", "Observation", "Pharmacy", "Office", "Machine", "Lab North", "203" }) c.Distant.Add(byName[name]);
        }

        private static void SetupMonster(Ctx c)
        {
            GameObject watcher = Find(c.Scene, "Left/Watcher");
            watcher.SetActive(true);
            watcher.transform.position = new Vector3(3.5f, 13.1f, 0f);
            var oldSprite = watcher.GetComponent<RaycastSprite2D>();
            if (oldSprite != null) Object.DestroyImmediate(oldSprite);
            for (int i = watcher.transform.childCount - 1; i >= 0; i--)
                if (watcher.transform.GetChild(i).name.StartsWith("Frame")) Object.DestroyImmediate(watcher.transform.GetChild(i).gameObject);

            var frames = new List<Object>();
            for (int i = 0; i < 3; i++)
            {
                GameObject frame = Go("Frame " + i, watcher.transform, watcher.transform.position);
                var sprite = frame.AddComponent<RaycastSprite2D>();
                S(sprite, "image", AssetDatabase.LoadAssetAtPath<Texture2D>(MonsterDir + "watcher_" + i + ".png"));
                S(sprite, "height", 0.94f);
                S(sprite, "elevation", 0f);
                frame.SetActive(i == 0);
                frames.Add(frame);
            }
            SArray(Add<MonsterFrames>(watcher), "frames", frames);

            var hiding = c.Player.GetComponent<HidingController2D>();
            var chase = watcher.GetComponent<MonsterChase2D>();
            S(chase, "hidingController", hiding);
            S(chase, "wallMask", 1 << WallLayer);
            S(chase, "gameOverOnCatch", false);
            S(hiding, "monster", chase);

            var agent = watcher.GetComponent<NavMeshAgent>();
            agent.radius = 0.16f;
            agent.speed = 1.1f;
            agent.acceleration = 6f;
            agent.angularSpeed = 360f;
            agent.stoppingDistance = 0f;

            var stalker = Add<StalkerAI>(watcher);
            S(stalker, "player", c.Player.transform);
            S(stalker, "hiding", hiding);
            S(stalker, "legacyChase", chase);
            S(stalker, "wallMask", 1 << WallLayer);
            S(stalker, "waypointRoot", c.Waypoints);

            GameObject loud = Find(c.Scene, "Left/Watcher/LoudPlace");
            var source = loud.GetComponent<AudioSource>();
            source.resource = null;
            source.clip = null;
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 1f;
            source.maxDistance = 30f;
            S(Add<ProcLoop>(loud), "clip", (int)ProcLoopClip.MonsterBreath);
            var loudPos = loud.GetComponent<LoudPos>();
            S(loudPos, "_audioMinDistance", 1.5f);
            S(loudPos, "_audioMaxDistance", 12f);
            S(loudPos, "_cornerVolume", 0.02f);
        }

        #endregion

        #region 임무·연출 감독

        private static void SetupMissionsAndDirector(Ctx c)
        {
            GameObject watcher = Find(c.Scene, "Left/Watcher");
            var chase = watcher.GetComponent<MonsterChase2D>();

            var missionGo = new GameObject("Claude Missions");
            c.MissionManager = missionGo.AddComponent<MissionManager>();
            S(c.MissionManager, "startMission", c.Missions.Ward);
            Transform glimpse = Go("Glimpse Points", c.Points, Vector2.zero).transform;
            Point(glimpse, "Glimpse A", 3.5f, 13.1f);
            Point(glimpse, "Glimpse B", 3.5f, 14.5f);
            Point(glimpse, "Glimpse C", 5.9f, 14.5f);
            var monsterDirector = missionGo.AddComponent<MonsterDirector2D>();
            S(monsterDirector, "monster", chase);
            S(monsterDirector, "points", glimpse);

            var directorGo = new GameObject("Claude Director");
            c.Director = directorGo.AddComponent<HospitalDirector>();
            var audio = directorGo.AddComponent<AudioHub>();
            var brainLinks = directorGo.AddComponent<BrainAnnotations>();
            var unlock = directorGo.AddComponent<OutputUnlock>();
            var heartbeatAudio = directorGo.AddComponent<HeartbeatAudio>();

            GameObject heart = Find(c.Scene, "Right/PlayerUI/Player Panel/Player/Heart");
            string organs = "Right/PlayerUI/Player Panel/Player/";
            var sockets = new List<Object>();
            foreach (string organ in new[] { "Eye", "Ear", "Leg", "Brain", "Hand" })
            {
                GameObject go = Find(c.Scene, organs + organ);
                sockets.Add(go.GetComponent<institution>());
                // 밸런스: 장기 소모 5/초 → 4/초. 제한 상태에서 셋, 해제 후 넷을 유지할 수 있다.
                S(go.GetComponent<AbstractViscera>(), "reduceGauge", 0.4f);
            }

            var renderer = Find(c.Scene, "Left/Raycast Renderer").GetComponent<RaycastRenderer2D>();
            var move = c.Player.GetComponent<PlayerMove>();

            S(audio, "listener", c.Player.transform);
            S(audio, "pageTurn", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Seonho/06.Sound/49053354-page-turn-305789.mp3"));
            SArray(audio, "distantPoints", c.Distant.Cast<Object>().ToList());

            S(brainLinks, "brain", Find(c.Scene, organs + "Brain").GetComponent<BrainModule>());
            S(brainLinks, "font", Font());
            SArray(brainLinks, "records", c.Records.All.Cast<Object>().ToList());

            S(unlock, "move", move);
            S(unlock, "view", renderer);
            S(unlock, "heart", heart.GetComponent<HeartModule>());

            S(heartbeatAudio, "heartbeat", heart.GetComponent<Heartbeat>());
            S(heartbeatAudio, "stalker", watcher.GetComponent<StalkerAI>());

            HospitalDirector d = c.Director;
            S(d, "playerBody", c.PlayerBody);
            S(d, "playerMove", move);
            S(d, "interactor", c.Player.GetComponent<PlayerInteractor>());
            S(d, "hiding", c.Player.GetComponent<HidingController2D>());
            S(d, "walkFeedback", Find(c.Scene, "Left/WalkFeedback").GetComponent<WalkFeedback>());
            S(d, "heartControl", heart.GetComponent<Heart>());
            SArray(d, "sockets", sockets);
            S(d, "minimapFog", Find(c.Scene, "Left/Map Player/Map Marker/MineMap").GetComponent<MiniMapFog>());
            S(d, "reader", c.Reader);
            S(d, "hud", c.Hud);
            S(d, "unlock", unlock);
            S(d, "heartbeatAudio", heartbeatAudio);
            S(d, "view", renderer);
            S(d, "startPoint", Point(c.Points, "Start", 15.5f, 1.7f));
            S(d, "missions", c.MissionManager);
            S(d, "monsterDirector", monsterDirector);
            S(d, "glimpseMission", c.Missions.Glimpse);
            S(d, "stalker", watcher.GetComponent<StalkerAI>());
            S(d, "legacyChase", chase);
            S(d, "monsterWake", Point(c.Points, "07 Wake", 19.6f, 14.2f));
            SArray(d, "monsterRetreats", c.Retreats.Cast<Object>().ToList());
            S(d, "hiddenEndingEntry", Point(c.Points, "Hidden Ending Entry", 11.5f, 17.5f));
            S(d, "hiddenEndingStand", Point(c.Points, "Hidden Ending Stand", 11.5f, 19.75f));
            S(d, "serviceDoor", c.Gates["Gate Service"]);
            S(d, "lobbyShutter", c.Gates["Gate Lobby Shutter"]);
            S(d, "wardFireDoor", c.Gates["Gate Ward Fire Door"]);
            S(d, "machineGate", c.Gates["Gate Machine Shutter"]);
            SArray(d, "poweredLights", new List<Object> { c.GroupEast, c.GroupNorth, c.GroupLabs });
            SArray(d, "wardLights", c.WardLights.Cast<Object>().ToList());
            S(d, "facilityA", c.FacilityA);
            S(d, "facilityB", c.FacilityB);
            S(d, "facilityAPoint", Point(c.Points, "Checkpoint Machine", 29.8f, 3.5f, 90f));
            S(d, "normalEndingExit", Point(c.Points, "Normal Ending Exit", 11.5f, 18.4f));
            S(d, "machineHum", c.MachineHum);
            SArray(d, "breakers", c.Breakers.Cast<Object>().ToList());
            S(d, "syncBreaker", 3);
            S(d, "relayRoom", Point(c.Points, "Relay Room", 17.5f, 20.3f));
            SArray(d, "cutByBreaker1", new List<Object> { c.GroupNorth });
            SArray(d, "cutByBreaker2", c.WardLights.Cast<Object>().ToList());
            S(d, "openingOrder", c.Records.Order);
            S(d, "reportComplete", c.Records.ReportComplete);
            S(d, "reportFailed", c.Records.ReportFailed);
            S(d, "followUpOrder", c.Records.FollowUp);

            // PSW의 임무 트리거로 진행을 기록하고, 받아들여지면 감독에게 알린다.
            MissionTrigger(c, "Mission · 서관 진입", c.Missions.Ward, 3.5f, 9.1f, 0.9f, 0.5f, null, null);
            MissionTrigger(c, "Mission · 간호사실 배전 스위치", c.Missions.NurseSwitch, 7.5f, 13.3f, 0.8f, 0.55f, "배전 스위치 올리기", d.OnNurseSwitch);
            MissionTrigger(c, "Mission · 출력 제한 장치", c.Missions.FacilityA, 30.2f, 3.5f, 0.55f, 1.0f, "출력 제한 해제", d.OnFacilityA);
            MissionTrigger(c, "Mission · 원격 제어 설비", c.Missions.FacilityB, 11.5f, 23.35f, 0.8f, 0.5f, "원격 제어 설비 가동", d.OnFacilityB);
        }

        private static void MissionTrigger(Ctx c, string name, MissionDataSO mission, float x, float y, float w, float h,
            string prompt, UnityAction onAccepted)
        {
            var trigger = Trigger<MissionTrigger2D>(c, name, x, y, w, h);
            S(trigger, "missions", c.MissionManager);
            S(trigger, "mission", mission);
            S(trigger, "objectiveIndex", 0);
            S(trigger, "player", c.PlayerBody);
            if (onAccepted != null)
            {
                FieldInfo field = typeof(MissionTrigger2D).GetField("onAccepted", BindingFlags.NonPublic | BindingFlags.Instance);
                var unityEvent = (UnityEvent)field!.GetValue(trigger);
                UnityEventTools.AddPersistentListener(unityEvent, onAccepted);
                EditorUtility.SetDirty(trigger);
            }
            if (string.IsNullOrEmpty(prompt)) return;
            var zonePrompt = trigger.gameObject.AddComponent<MissionZonePrompt>();
            S(zonePrompt, "mission", mission);
            S(zonePrompt, "player", c.PlayerBody);
            S(zonePrompt, "hud", c.Hud);
            S(zonePrompt, "prompt", prompt);
        }

        private static void BuildCues(Ctx c)
        {
            StoryCue Cue(string name, float x, float y, float w, float h, CueSound sound, Vector2 at, float volume)
            {
                var cue = Trigger<StoryCue>(c, name, x, y, w, h);
                S(cue, "sound", (int)sound);
                S(cue, "soundAt", Point(cue.transform, "Sound", at.x, at.y));
                S(cue, "volume", volume);
                return cue;
            }

            StoryCue knock = Cue("Cue · 북쪽에서 두드리는 소리", 10.5f, 3.5f, 0.4f, 0.9f, CueSound.Knock, new Vector2(11.5f, 21f), 0.75f);
            S(knock, "onlyBeforePower", true);

            StoryCue breath = Cue("Cue · 탈의실 쪽 숨소리", 4.6f, 14.5f, 0.3f, 0.8f, CueSound.Breath, new Vector2(9.6f, 14.6f), 0.5f);
            S(breath, "onlyBeforePower", true);
            S(breath, "requireMission", c.Missions.NurseSwitch);

            StoryCue pop = Cue("Cue · 형광등 터짐", 8.2f, 3.5f, 0.4f, 0.9f, CueSound.LightPop, new Vector2(7.5f, 3.5f), 0.9f);
            S(pop, "requireMission", c.Missions.FacilityA);
            SArray(pop, "turnOff", new List<Object> { c.WardLights[0] });

            StoryCue creak = Cue("Cue · 실험동 삐걱임", 20.5f, 3.5f, 0.4f, 0.9f, CueSound.Creak, new Vector2(24.8f, 11.5f), 0.8f);
            S(creak, "requireMission", c.Missions.FacilityA);

            StoryCue passage = Cue("Checkpoint · 북측 통로", 15.5f, 15.6f, 0.9f, 0.4f, CueSound.None, Vector2.zero, 0f);
            S(passage, "checkpoint", true);
            S(passage, "onlyAfterPower", true);
            S(passage, "checkpointPoint", Point(c.Points, "Checkpoint Passage", 15.5f, 15.6f));

            StoryCue fire = Cue("Checkpoint · 서관 방화문", 3.5f, 15.3f, 0.9f, 0.4f, CueSound.None, Vector2.zero, 0f);
            S(fire, "checkpoint", true);
            S(fire, "onlyAfterPower", true);
            S(fire, "checkpointPoint", Point(c.Points, "Checkpoint Fire Door", 3.5f, 15.3f));

            StoryCue follow = Cue("Cue · 관제실 뒤 발소리", 11.5f, 19.35f, 0.9f, 0.4f, CueSound.MonsterStep, new Vector2(16.5f, 17.5f), 0.9f);
            S(follow, "onlyAfterPower", true);

            StoryCue bang = Cue("Cue · 멀리서 문 부딪히는 소리", 28.5f, 15.4f, 0.9f, 0.4f, CueSound.DoorBang, new Vector2(5.5f, 18.5f), 0.7f);
            S(bang, "onlyAfterPower", true);
        }

        #endregion

        #region 길찾기

        private static void BakeNavMesh(UnityEngine.SceneManagement.Scene scene)
        {
            GameObject go = Find(scene, "Left/NavMesh");
            var surface = go != null ? go.GetComponent<NavMeshSurface>() : null;
            if (surface == null)
            {
                Report.AppendLine("NavMeshSurface 없음");
                return;
            }
            surface.BuildNavMesh();
            NavMeshData data = surface.navMeshData;
            if (data == null)
            {
                Report.AppendLine("NavMesh 굽기 실패");
                return;
            }
            const string path = Root + "NavMesh/NavMesh-Claude.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(data, path);
            S(surface, "m_NavMeshData", data);
            NavMeshTriangulation triangulation = NavMesh.CalculateTriangulation();
            Report.AppendLine($"NavMesh 정점 {triangulation.vertices.Length}, 삼각형 {triangulation.indices.Length / 3}");
        }

        #endregion
    }
}
