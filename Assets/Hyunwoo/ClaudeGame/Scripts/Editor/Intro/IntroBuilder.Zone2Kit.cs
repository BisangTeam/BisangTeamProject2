using System.Collections.Generic;
using System.Linq;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;
using UnityEngine.AI;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 2구역에서 여러 번 쓰는 소품 도구. 좌표는 설계 좌표, 크기는 m. 그림 방침(실사 로우폴리, AGENTS.md)대로 모두 상자와 저폴리 메시다.
    public static partial class IntroBuilder
    {
        private static readonly Color32 CurtainC = new(169, 194, 180, 255);

        #region 관찰창

        // 관찰창 허리벽·인방 그림: 벽 그림의 아래쪽 43%와 위쪽 7%를 잘라 둔다 (상자에 붙여도 타일이 눌리지 않게).
        private static void WindowWallArt()
        {
            foreach (string wall in new[] { "wall_tile", "wall_or", "wall_control", "wall_safe", "wall_annex", "wall_machine" })
            {
                string path = AssetPathOfWall(wall);
                if (path == null)
                {
                    Report.AppendLine("관찰창: 벽 그림 " + wall + "을 못 찾았다.");
                    continue;
                }
                PixelCanvas sill = Photo(path, 64, 28, Rgb(160, 160, 152), new Rect(0f, 0f, 1f, 0.43f), 1);
                PixelCanvas head = Photo(path, 64, 6, Rgb(160, 160, 152), new Rect(0f, 0.93f, 1f, 0.07f), 1);
                for (int i = 0; i < sill.C.Length; i++) sill.C[i].a = 255;
                for (int i = 0; i < head.C.Length; i++) head.C[i].a = 255;
                PhotoFinish.Raw.Add("sill_" + wall);
                PhotoFinish.Raw.Add("lintel_" + wall);
                Save(sill, "sill_" + wall);
                Save(head, "lintel_" + wall);
            }
        }

        private static string AssetPathOfWall(string wall)
        {
            if (Surface(wall) != null) return SurfaceDir + wall + ".png";
            return T(wall) != null ? Tex + wall + ".png" : null;
        }

        // 관찰창: 설계 칸 x0..x1 (한 줄) 또는 y0..y1 (한 열, vertical)의 바닥 칸(벽 두께 자리)을 맑은 유리로 막는다.
        // 유리는 칸 가운데에 서고 양쪽에서 비쳐 보인다 (RaycastMirror2D.clear). 아래는 0.9 m 허리벽, 1.95 m 위는 인방.
        // a = 북쪽(줄) 또는 서쪽(열) 면의 벽 그림 이름, b = 반대쪽 면. 07은 유리 너머를 보지 못한다 (유리는 벽 층).
        private static void ClearWindow(Ctx c, string name, int x0, int y0, int x1, int y1, string a, string b, bool vertical = false)
        {
            bool row = !vertical;
            int count = row ? x1 - x0 + 1 : y1 - y0 + 1;
            float cx = row ? (x0 + x1 + 1) * 0.5f : x0 + 0.5f;
            float cy = row ? y0 + 0.5f : (y0 + y1 + 1) * 0.5f;
            float angle = row ? 0f : 90f; // 로컬 +y = 북쪽(줄) / 서쪽(열)
            float len = count * Mpu;
            Transform g = Group(c, "Window " + name + " (관찰창)", cx, cy, angle);
            Texture2D frame = T("window_frame");
            Box(g, "Box_Sill", 0f, 0f, len, Mpu, 0f, 0.9f, WhiteC, T("sill_" + a), T("sill_" + b), frame, frame);
            Box(g, "Box_Head", 0f, 0f, len, Mpu, 1.95f, Mpu - 1.95f, WhiteC, T("lintel_" + a), T("lintel_" + b), frame, frame);
            // 유리를 끼운 틀: 아래·위 띠와 양 끝 기둥 (유리 양쪽으로 조금씩 나온다)
            Box(g, "Box_FrameLow", 0f, 0f, len, 0.08f, 0.9f, 0.05f, WhiteC, frame, frame, frame, frame);
            Box(g, "Box_FrameHigh", 0f, 0f, len, 0.08f, 1.9f, 0.05f, WhiteC, frame, frame, frame, frame);
            for (int i = 1; i < count; i++)
                Box(g, "Box_Mullion " + i, (i - count * 0.5f) * Mpu, 0f, 0.06f, 0.08f, 0.9f, 1.05f, WhiteC, frame, frame, frame, frame);
            Solid(g, len, Mpu);
            Carve(g.gameObject, len, Mpu);

            GameObject glass = Go("Glass " + name + " (관찰창 유리)", c.Doors, P(cx, cy), angle);
            glass.layer = WallLayer;
            glass.tag = "Wall";
            var box = glass.AddComponent<BoxCollider2D>();
            box.size = new Vector2(count, 0.04f);
            S(glass.AddComponent<RaycastWallSurface2D>(), "image", T("glass"));
            S(glass.AddComponent<RaycastMirror2D>(), "clear", true);

            // 맑은 유리라 반사 자국으로만 유리인 줄 안다. 칸마다 양쪽에 한 장씩, 자리를 조금씩 어긋나게.
            Vector2 up = glass.transform.up, right = glass.transform.right;
            for (int i = 0; i < count; i++)
            {
                float along = i + 0.5f - count * 0.5f;
                for (int side = 0; side < 2; side++)
                {
                    Vector2 n = side == 0 ? up : -up;
                    var go = Go(name + " Glare", c.Decor, (Vector2)glass.transform.position + right * (along + (side == 0 ? -0.12f : 0.14f)) + n * 0.025f,
                        angle + (side == 0 ? 0f : 180f));
                    var decor = go.AddComponent<RaycastWallDecoration2D>();
                    S(decor, "image", T("glass_glare"));
                    S(decor, "width", 0.42f);
                    S(decor, "height", 0.36f);
                    S(decor, "elevation", 0.5f);
                    S(decor, "twoSided", false);
                }
            }
        }

        #endregion

        #region 커튼

        // 회복실 천장 레일 커튼 한 줄. (x0,y0)→(x1,y1)은 가로나 세로. 레일은 늘 있고 천은 몇 폭으로 나뉜다.
        //  state 0 = 쳐 있음, 1 = 반쯤 (한쪽 끝에 모여 있고 나머지 폭만 쳐 있다. 걷고 칠 수 없다), 2 = 걷혀 있음.
        //  0·2는 CurtainPull로 걷고 칠 수 있다. 쳐 있는 동안 지나갈 수 없고(07도 돌아간다) 너머가 보이지 않는다.
        private static Transform CurtainRun(Ctx c, string name, float x0, float y0, float x1, float y1, int state, bool gatherPositive = true)
        {
            bool row = Mathf.Approximately(y0, y1);
            float length = row ? Mathf.Abs(x1 - x0) : Mathf.Abs(y1 - y0);
            float lengthM = length * Mpu;
            float angle = row ? 0f : 90f;
            GameObject root = Go("Curtain " + name, c.Props, P((x0 + x1) * 0.5f, (y0 + y1) * 0.5f), angle);
            Texture2D cloth = PropTex("curtain"), metal = PropTex("metal_top"), clear = PropTex("clear");
            Box(root.transform, "Box_Rail", 0f, 0f, lengthM + 0.04f, 0.03f, 2.06f, 0.025f, MetalC, metal, metal, metal, metal);

            int n = Mathf.Max(2, Mathf.RoundToInt(lengthM / 0.42f));
            float step = lengthM / n;
            var panels = new List<Transform>();
            for (int i = 0; i < n; i++)
            {
                RaycastBox2D panel = Box(root.transform, "Box_Panel " + (i + 1), -lengthM * 0.5f + (i + 0.5f) * step, i % 2 == 0 ? 0.012f : -0.012f,
                    step + 0.03f, 0.025f, 0.14f, 1.9f, CurtainC, cloth, cloth, cloth, clear);
                panels.Add(panel.transform);
            }

            if (state == 1)
            {
                // 반쯤: 앞쪽 절반만 쳐 있다. 쳐 있는 쪽만 막고 가린다. 모인 천은 레일 끝에서 주름진다.
                int keep = n / 2;
                float end = (gatherPositive ? 1f : -1f) * (length * 0.5f - 0.12f);
                for (int i = 0; i < n; i++)
                {
                    bool gathered = gatherPositive ? i >= keep : i < n - keep;
                    if (!gathered) continue;
                    int rank = gatherPositive ? n - 1 - i : i;
                    panels[i].localPosition = new Vector3(end - Mathf.Sign(end) * rank * 0.035f, (i % 2 == 0 ? 1f : -1f) * 0.03f, 0f);
                    panels[i].localRotation = Quaternion.Euler(0f, 0f, (i % 2 == 0 ? 1f : -1f) * 62f);
                }
                float covered = keep * step / Mpu;
                float centre = (gatherPositive ? -1f : 1f) * (length * 0.5f - covered * 0.5f);
                var block = root.AddComponent<BoxCollider2D>();
                block.size = new Vector2(covered, 0.06f);
                block.offset = new Vector2(centre, 0f);
                GameObject sight = Go("Sight Block (반쯤 친 커튼)", root.transform, root.transform.TransformPoint(new Vector2(centre, 0f)), angle);
                sight.layer = SightLayer;
                var sightBox = sight.AddComponent<BoxCollider2D>();
                sightBox.isTrigger = true;
                sightBox.size = new Vector2(covered, 0.08f);
                return root.transform;
            }

            var pull = root.AddComponent<CurtainPull>();
            var collider = root.GetComponent<BoxCollider2D>();
            collider.size = new Vector2(length, 0.06f);
            GameObject block2 = Go("Sight Block (커튼)", root.transform, root.transform.position, angle);
            block2.layer = SightLayer;
            var sb = block2.AddComponent<BoxCollider2D>();
            sb.isTrigger = true;
            sb.size = new Vector2(length, 0.08f);
            SArray(pull, "panels", panels.Cast<Object>().ToList());
            S(pull, "length", length);
            S(pull, "gatherPositive", gatherPositive);
            S(pull, "startOpen", state == 2);
            S(pull, "sightBlock", block2);
            S(pull, "prompt", "커튼");
            return root.transform;
        }

        #endregion

        #region 이동 서가

        // 바퀴 달린 이동 서가 한 칸. 길게 늘어선 서가 줄의 한 토막이다. 손잡이 쪽에서 F를 누르고 있으면 손의 피로 주차 지점까지 민다.
        // 다 밀면 서가 줄에 틈이 생겨 지름길이 열린다. 주차 지점은 다음 줄에 붙여 둔다: 통로 가운데에 서면 양옆이 플레이어(반지름 0.2)보다 좁아진다.
        private static Transform MobileShelf(Ctx c, string name, float x, float y, float face, float lengthM, float depthM, float heightM, Vector2 park)
        {
            Transform g = Group(c, name, x, y, face);
            Texture2D rack = T("rack_archive"), end = T("shelf_mobile_end"), top = PropTex("metal_top");
            // 서가는 길이가 로컬 x다. 로컬 ±y 면이 책이 꽂힌 면, ±x 끝이 손잡이 판.
            Box(g, "Box_Shelf", 0f, 0f, lengthM, depthM, 0.06f, heightM, MetalC, rack, rack, end, top);
            Box(g, "Box_Rail", 0f, 0f, lengthM - 0.1f, depthM - 0.04f, 0f, 0.06f, DarkC, PropTex("metal_dark"), PropTex("metal_dark"), PropTex("metal_dark"), top);
            Solid(g, lengthM, depthM);
            Carve(g.gameObject, lengthM, depthM); // 움직이는 동안은 비우고 멈추면 다시 판다 (carveOnlyStationary)
            var push = g.gameObject.AddComponent<HandPushable>();
            S(push, "style", 0);
            S(push, "hand", Hand(c));
            S(push, "parkPoint", Point(c.Points, "Park · " + name, park.x, park.y, face));
            S(push, "speed", 0.35f);
            S(push, "bloodPerUnit", 16f);
            S(push, "wheelPitch", 0.6f);
            S(push, "prompt", "서가 밀기");
            return g;
        }

        // 고정 서가 한 줄: (x0..x1, y)에 lengthM 토막으로 늘어선다. 키가 커서 너머가 보이지 않는다.
        private static void ShelfRow(Ctx c, string name, float x0, float x1, float y, float depthM = 0.84f, float heightM = 2.25f)
        {
            Texture2D rack = T("rack_archive"), end = T("shelf_mobile_end"), top = PropTex("metal_top");
            float span = x1 - x0;
            int pieces = Mathf.Max(1, Mathf.RoundToInt(span * Mpu / 1.2f));
            float piece = span / pieces;
            Transform g = Group(c, name, (x0 + x1) * 0.5f, y, FaceN);
            for (int i = 0; i < pieces; i++)
                Box(g, "Box_Shelf " + (i + 1), (-span * 0.5f + (i + 0.5f) * piece) * Mpu, 0f, piece * Mpu - 0.02f, depthM, 0f, heightM, MetalC, rack, rack, end, top);
            Solid(g, span * Mpu, depthM);
            Carve(g.gameObject, span * Mpu, depthM);
        }

        #endregion

        #region 수술실·영상 장비

        // 무영등: 천장에서 내려온 기둥과 팔, 넓은 갓 (저폴리 메시). lit이면 렌즈가 빛나고 아래를 비춘다.
        private static void OrLamp(Ctx c, string name, float x, float y, bool lit, float tilt = 0f)
        {
            Transform g = Group(c, name, x, y, 0f);
            Texture2D metal = PropTex("metal_top");
            Box(g, "Box_Column", 0f, 0f, 0.08f, 0.08f, 1.82f, CeilingM - 1.82f, MetalC, metal, metal, metal, metal);
            Box(g, "Box_Arm", 0.18f, 0f, 0.42f, 0.06f, 1.78f, 0.06f, MetalC, metal, metal, metal, metal);
            GameObject head = Child(g, "Lamp Head", 0.38f, 0f);
            MeshProp(head, lit ? "mesh_or_lamp" : "mesh_or_lamp_off", LowPolyProp.Kind.Shade, new Vector3(0.68f, 0.3f, 0.16f), 1.6f,
                lit ? 1.8f : 1f, 10, tilt: tilt);
            if (lit) Lamp(c.Lights, x + 0.18f, y, 0.62f, 2.0f, false, false, name: name + " Light");
        }

        // MRI: 덮개 상자(앞면에 통), 앞으로 뻗은 촬영대. face 쪽이 통 입구다.
        private static void MriScanner(Ctx c, float x, float y, float face)
        {
            Transform g = Group(c, "MRI Scanner (MRI 장비)", x, y, face);
            Texture2D side = T("mri_side"), table = T("scan_table_side");
            Box(g, "Box_Gantry", 0f, 0f, 2.0f, 1.7f, 0f, 2.0f, WhiteC, T("mri_front"), side, side, side);
            Box(g, "Box_Table", 0f, 1.85f, 0.62f, 2.1f, 0f, 0.72f, WhiteC, table, table, table, PropTex("sheet_top"));
            Box(g, "Box_Cushion", 0f, 1.6f, 0.5f, 1.4f, 0.72f, 0.06f, WhiteC, PropTex("sheet_side"), PropTex("sheet_side"), PropTex("sheet_side"), PropTex("sheet_top"));
            Solid(g, 2.0f, 1.7f);
            Carve(g.gameObject, 2.0f, 1.7f);
            Transform tableBlock = Go("Table Block", g, (Vector2)g.position + (Vector2)g.up * (1.85f / Mpu), face).transform;
            Solid(tableBlock, 0.62f, 2.1f);
            Carve(tableBlock.gameObject, 0.62f, 2.1f);
        }

        // CT: 얇은 고리 상자와 촬영대
        private static void CtScanner(Ctx c, float x, float y, float face)
        {
            Transform g = Group(c, "CT Scanner (CT 장비)", x, y, face);
            Texture2D side = T("mri_side"), table = T("scan_table_side");
            Box(g, "Box_Gantry", 0f, 0f, 2.0f, 0.9f, 0f, 1.9f, WhiteC, T("ct_front"), T("ct_front"), side, side);
            Box(g, "Box_Table", 0f, 1.45f, 0.6f, 2.0f, 0f, 0.7f, WhiteC, table, table, table, PropTex("sheet_top"));
            Solid(g, 2.0f, 0.9f);
            Carve(g.gameObject, 2.0f, 0.9f);
            Transform tableBlock = Go("Table Block", g, (Vector2)g.position + (Vector2)g.up * (1.45f / Mpu), face).transform;
            Solid(tableBlock, 0.6f, 2.0f);
            Carve(tableBlock.gameObject, 0.6f, 2.0f);
        }

        #endregion

        #region 빗장

        // 한쪽에서만 푸는 문 빗장: 문짝에 붙은 가로 빗장 상자(문과 같이 움직인다)와 그 앞의 조작 지점.
        // side +1 = 문 로컬 +y 쪽(가로 벽이면 북쪽, 세로 벽이면 서쪽)에 빗장이 있다.
        private static void DoorBolt(Ctx c, string doorName, float side, string flag)
        {
            if (!c.Gates.TryGetValue(doorName, out StoryGate gate))
            {
                Report.AppendLine("빗장: 문 " + doorName + "을 못 찾았다.");
                return;
            }
            Transform door = gate.transform;
            Texture2D steel = PropTex("metal_top"), dark = PropTex("metal_dark");
            var bolt = new GameObject("Bolt (빗장)");
            bolt.transform.SetParent(door, false);
            bolt.transform.localPosition = new Vector3(0f, side * 0.07f, 0f);
            bolt.transform.localRotation = side > 0 ? Quaternion.identity : Quaternion.Euler(0f, 0f, 180f);
            Box(bolt.transform, "Box_Bar", 0f, 0f, 1.5f, 0.05f, 0.98f, 0.07f, MetalC, steel, steel, steel, steel);
            Box(bolt.transform, "Box_KeeperL", -0.62f, -0.01f, 0.1f, 0.06f, 0.94f, 0.15f, DarkC, dark, dark, dark, dark);
            Box(bolt.transform, "Box_KeeperR", 0.62f, -0.01f, 0.1f, 0.06f, 0.94f, 0.15f, DarkC, dark, dark, dark, dark);
            Vector2 at = (Vector2)door.position + (Vector2)door.up * (side * 0.38f);
            Vector2 design = new(at.x, Top + 1 - at.y);
            UseSpot spot = Use(c, doorName + " 빗장", design.x, design.y, "빗장 풀기", null, 1.0f, doneFlag: flag, noise: 4f);
            S(spot, "opensDoor", true);
            OnUseBool(spot, "onUsed", gate.Unlock, true);
            OnUseBool(spot, "onUsed", bolt.SetActive, false);
        }

        #endregion

        #region 잔 소품

        // 휠체어: 앞에서 F를 한 번 누르면 미는 쪽으로 한 칸 굴러간다 (1구역 PushableWheelchairs와 같은 값).
        // 1구역 것은 BuildGimmicks가 이름으로 찾아 붙이는데, 2구역은 그 뒤에 지으므로 여기서 바로 붙인다.
        private static GameObject Wheelchair2(Ctx c, float x, float y, float face, string where)
        {
            GameObject chair = F(c, RaycastPropKind.Wheelchair, x, y, face, "Wheelchair (" + where + ")");
            var push = chair.AddComponent<HandPushable>();
            S(push, "style", 1);
            S(push, "hand", Hand(c));
            S(push, "shoveDistance", 1f);
            S(push, "speed", 0.9f);
            S(push, "bloodPerUnit", 8f);
            return chair;
        }

        // 바퀴 받침에 기둥을 세우고 화면을 단 환자 감시 장치. 충돌체 없음. on이면 심전도가 뛰고 주변이 살짝 밝다.
        private static void BedMonitor(Ctx c, float x, float y, float face, bool on)
        {
            Transform g = Group(c, on ? "Patient Monitor (켜짐)" : "Patient Monitor (꺼짐)", x, y, face);
            Texture2D dark = PropTex("metal_dark"), metal = PropTex("metal_top");
            Box(g, "Box_Base", 0f, 0f, 0.42f, 0.42f, 0f, 0.06f, DarkC, dark, dark, dark, dark);
            Box(g, "Box_Pole", 0f, 0f, 0.04f, 0.04f, 0.06f, 1.14f, MetalC, metal, metal, metal, metal);
            Box(g, "Box_Screen", 0f, 0.03f, 0.36f, 0.12f, 1.2f, 0.28f, DarkC, on ? T("monitor_ecg") : PropTex("console_off"), dark, dark, dark);
            if (on) Lamp(c.Lights, x, y, 0.12f, 0.8f, false, false, name: "Patient Monitor Glow");
        }

        // 스테인리스 기구 카트 (위판에 천을 덮고 쟁반 하나). bloody면 천과 바닥에 피가 묻어 있다.
        private static Transform Trolley(Ctx c, float x, float y, float face, bool bloody, string name = "Instrument Trolley (기구 카트)")
        {
            Transform g = Group(c, name, x, y, face);
            Texture2D metal = PropTex("metal_top");
            Box(g, "Box_Top", 0f, 0f, 0.8f, 0.5f, 0.84f, 0.03f, MetalC, metal, metal, metal, metal);
            Box(g, "Box_Shelf", 0f, 0f, 0.76f, 0.46f, 0.26f, 0.025f, MetalC, metal, metal, metal, metal);
            for (int i = 0; i < 4; i++)
                Box(g, "Box_Leg" + i, i % 2 == 0 ? -0.37f : 0.37f, i < 2 ? -0.22f : 0.22f, 0.025f, 0.025f, 0.06f, 0.78f, MetalC, metal, metal, metal, metal);
            Box(g, "Box_Drape", 0f, 0f, 0.74f, 0.44f, 0.87f, 0.015f, CurtainC, PropTex("curtain"), PropTex("curtain"), PropTex("curtain"),
                bloody ? PropTex("decal_blood") ?? PropTex("curtain") : PropTex("curtain"));
            Box(g, "Box_Tray", 0.12f, -0.04f, 0.38f, 0.26f, 0.885f, 0.025f, MetalC, metal, metal, metal, metal);
            Solid(g, 0.8f, 0.5f);
            if (bloody) FloorDecal(c, T("blood_drops"), x + 0.15f, y + 0.12f, face + 40f, 0.5f, 0.5f);
            return g;
        }

        // 용접해 막아 버린 철문: 벽에 붙은 문짝과 그 위를 가로지른 철판 둘. (x, y)는 벽면 바로 앞, face는 바깥(방) 쪽.
        private static void SealedDoor(Ctx c, string name, float x, float y, float face)
        {
            Transform g = Group(c, "Sealed Door (" + name + ")", x, y, face);
            Texture2D steel = T("door_steel"), dark = PropTex("metal_dark");
            Box(g, "Box_Leaf", 0f, 0f, 1.0f, 0.05f, 0f, 2.0f, MetalC, steel, dark, dark, dark);
            Box(g, "Box_Plate1", 0f, 0.04f, 1.3f, 0.025f, 0.52f, 0.16f, DarkC, dark, dark, dark, dark);
            Box(g, "Box_Plate2", 0f, 0.04f, 1.3f, 0.025f, 1.42f, 0.16f, DarkC, dark, dark, dark, dark);
        }

        // 철판에 붙인 얇은 이름판 (서가 끝 "가 열" 따위). 글자가 눌리지 않게 그림 비율대로 너비를 잡는다.
        private static void PlateSign(Ctx c, string tex, float x, float y, float face, float elevationM, float heightM)
        {
            Texture2D t = T(tex);
            float w = t != null && t.height > 0 ? heightM * t.width / t.height : heightM * 3f;
            Transform g = Group(c, "Plate " + tex, x, y, face);
            Texture2D dark = PropTex("metal_dark");
            Box(g, "Box_Plate", 0f, 0f, w, 0.015f, elevationM, heightM, WhiteC, t, dark, dark, dark);
        }

        // 문 옆 벽의 잠금 표시등 (0 = 빨강 잠김, 1 = 초록 열림). (x, y)는 벽면 바로 앞, face는 방 쪽.
        private static ConsoleScreen DoorLamp(Ctx c, string name, float x, float y, float face)
        {
            Transform g = Group(c, name, x, y, face);
            Texture2D dark = PropTex("metal_dark");
            RaycastBox2D lamp = Box(g, "Lamp Face", 0f, 0f, 0.14f, 0.04f, 1.22f, 0.2f, DarkC, T("lock_red"), dark, dark, dark);
            var screen = g.gameObject.AddComponent<ConsoleScreen>();
            S(screen, "screen", lamp);
            SArray(screen, "states", new List<Object> { T("lock_red"), T("lock_green") });
            return screen;
        }

        // 07이 2구역에서 깨어나는 트리거 (설계 영역 x0..x1 × y0..y1). 여럿이어도 WakeZone2는 한 번만 일한다.
        private static void WakeCue(Ctx c, string name, float x0, float y0, float x1, float y1) =>
            Cue(c, "Cue · 07 깨어남 (" + name + ")", (x0 + x1) * 0.5f, (y0 + y1) * 0.5f, x1 - x0, y1 - y0, c.H.Flow.WakeZone2);

        #endregion
    }
}
