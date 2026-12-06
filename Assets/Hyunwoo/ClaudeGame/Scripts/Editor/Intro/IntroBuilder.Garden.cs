using System.Collections.Generic;
using Hyunwoo._Scripts.Gameplay;
using Hyunwoo._Scripts.RenderObjects;
using Hyunwoo._Scripts.Surfaces;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;
using UnityEngine.AI;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 1구역 가운데 중정 (설계 x 10~16, y -3~2). 천장 대신 밤하늘이 보인다.
    // 양옆(x 9, 17)은 막힌 벽이고 중정 쪽 면에는 바랜 바깥벽 그림을 붙였다.
    // 위(y -3)와 아래(y 3)는 유리 벽이다. 복도 쪽은 고정된 유리 표면을 보고, 중정 안에서는 복도가 비쳐 보인다.
    // 유리 벽마다 미닫이 유리문이 하나씩 있다 (위 x 12, 아래 x 14). 유리는 벽 레이어라 07과 플레이어 모두 건너편을 보지 못한다.
    // 오래 손을 안 댄 정원이다. 돌 화단에 큰 나무, 저절로 자란 어린 나무 넷, 유리와 벽을 따라 사람 키를 넘는 덤불, 그 사이 웃자란 풀.
    // 그림 방침(실사 로우폴리, AGENTS.md)에 따라 나무·덤불·풀은 저폴리 입체(LowPolyPlant)이고 그림은 사진에서 왔다 (IntroBuilder.GardenArt.cs).
    // 식물마다 몸이 들어가는 상자를 정해 두고, 그 상자가 벽·유리에서 6 cm 넘게 떨어지도록 줄인다 (CourtRoom). 그래서 벽 너머로 삐져나오지 않는다.
    public static partial class IntroBuilder
    {
        private static readonly Vector2 CourtTree = new(13.25f, -0.15f);

        // 정원 안쪽 (설계 좌표). 벽·유리 선에서 0.06칸 들어온 자리.
        private const float CourtX0 = 10.06f, CourtX1 = 16.94f, CourtY0 = -2.94f, CourtY1 = 2.94f;

        // 식물 상자(설계 x·y 반지름)가 정원 안에 들도록 줄인다.
        private static Vector2 CourtRoom(float x, float y, float rx, float ry) =>
            new(Mathf.Min(rx, x - CourtX0, CourtX1 - x), Mathf.Min(ry, y - CourtY0, CourtY1 - y));

        // 저폴리 식물 하나. radius는 맵 단위(로컬 x·y), 키와 띄운 높이는 미터. alongY면 긴 쪽(로컬 x)이 설계 y를 따라 눕는다.
        private static Transform Plant(Ctx c, string name, LowPolyPlant.Kind kind, string atlas, float x, float y, Vector2 radius, float heightM,
            int seed, float elevationM = 0f, bool alongY = false, Transform parent = null)
        {
            Transform g = Group(c, name, x, y, alongY ? 90f : 0f, parent);
            var mesh = g.gameObject.AddComponent<RaycastMesh2D>();
            S(mesh, "texture", T(atlas));
            var plant = g.gameObject.AddComponent<LowPolyPlant>();
            S(plant, "kind", (int)kind);
            S(plant, "radius", radius);
            S(plant, "height", heightM / Mpu);
            S(plant, "elevation", elevationM / Mpu);
            S(plant, "seed", seed);
            S(plant, "tile", kind == LowPolyPlant.Kind.BigTree ? 0.5f : 0.4f);
            return g;
        }

        // 정원등: 철 기둥 위에 젖빛 유리 등갓. 상자 넷.
        private static Transform GardenLamp(Ctx c, string name, float x, float y, bool lit)
        {
            Transform g = Group(c, name, x, y, 0f);
            Texture2D metal = T("garden_metal"), glass = T(lit ? "garden_lamp_glass" : "garden_lamp_glass_off");
            var dark = new Color32(40, 42, 40, 255);
            Box(g, "Box_Foot", 0f, 0f, 0.16f, 0.16f, 0f, 0.08f, dark, metal, metal, metal, metal);
            Box(g, "Box_Post", 0f, 0f, 0.07f, 0.07f, 0.08f, 0.9f, dark, metal, metal, metal, metal);
            Box(g, "Box_Glass", 0f, 0f, 0.2f, 0.2f, 0.98f, 0.2f, new Color32(220, 200, 160, 255), glass, glass, glass, metal);
            Box(g, "Box_Cap", 0f, 0f, 0.27f, 0.27f, 1.18f, 0.04f, dark, metal, metal, metal, metal);
            Solid(g, 0.16f, 0.16f);
            return g;
        }

        private static void BuildCourtyard(Ctx c)
        {
            // ── 유리 벽 둘 ──
            MirrorGlassLine(c, "Court Glass (위)", 10, 17, -3, -1, 12, true);
            MirrorGlassLine(c, "Court Glass (아래)", 10, 17, 3, 1, 14, true);

            // ── 양옆 막힌 벽: 중정 쪽 면은 바깥벽 ──
            for (int y = -3; y <= 2; y++)
            {
                Decor(c, T("wall_court"), 9, y, 'E', 0f, 0f, 1.0f, 1.0f, null, "Courtyard Wall (서쪽)");
                Decor(c, T("wall_court"), 17, y, 'W', 0f, 0f, 1.0f, 1.0f, null, "Courtyard Wall (동쪽)");
            }

            // ── 돌 화단과 큰 나무 ──
            Transform bed = Group(c, "Courtyard Tree Bed (화단)", CourtTree.x, CourtTree.y, 0f);
            Texture2D stone = T("planter_stone");
            Box(bed, "Box_Bed", 0f, 0f, 2.6f, 2.6f, 0f, 0.45f, new Color32(112, 110, 102, 255), stone, stone, stone, T("planter_soil"));
            Solid(bed, 2.6f, 2.6f);
            Carve(bed.gameObject, 2.6f, 2.6f);
            Plant(c, "Big Tree (큰 나무)", LowPolyPlant.Kind.BigTree, "plant_atlas_green", CourtTree.x, CourtTree.y, new Vector2(1.4f, 1.4f), 5.6f, 4101,
                0.45f, parent: bed);
            int bedSeed = 4110;
            foreach (Vector2 k in new[] { new Vector2(-0.95f, -0.9f), new Vector2(0.9f, -0.95f), new Vector2(-0.9f, 0.95f), new Vector2(0.95f, 0.9f) })
                Plant(c, "Bed Grass", LowPolyPlant.Kind.Grass, "grass_card_2", CourtTree.x + k.x / Mpu, CourtTree.y - k.y / Mpu, new Vector2(0.09f, 0.09f),
                    0.4f, bedSeed++, 0.45f, parent: bed);
            Lamp(c.Lights, CourtTree.x, CourtTree.y, 0.45f, 4.0f, false, false, name: "Courtyard Moonlight (달빛)");

            // ── 위 문에서 나무 서쪽을 돌아 아래 문으로 가는 디딤돌 (몇 개는 풀에 묻혔다) ──
            Vector2[] path =
            {
                new(12.5f, -2.65f), new(12.35f, -2.05f), new(12.15f, -1.45f), new(12.05f, -0.85f), new(12.1f, -0.25f), new(12.3f, 0.45f),
                new(12.75f, 1.05f), new(13.35f, 1.5f), new(13.95f, 1.95f), new(14.45f, 2.6f)
            };
            for (int i = 0; i < path.Length; i++)
            {
                if (i is 3 or 7) continue;
                FloorDecal(c, T("path_stone"), path[i].x, path[i].y, i * 37f, 0.5f, 0.5f);
            }

            // ── 반쯤 묻힌 벤치, 버려진 휠체어, 정원등 ──
            F(c, RaycastPropKind.Bench, 10.13f, -0.2f, FaceE, "Courtyard Bench (정원 벤치)");
            F(c, RaycastPropKind.Wheelchair, 10.75f, 1.05f, FaceS + 40f, "Wheelchair (중정, 버려짐)");
            GardenLamp(c, "Garden Lamp (정원등)", 15.6f, 0.3f, true);
            Lamp(c.Lights, 15.6f, 0.3f, 0.26f, 2.0f, true, false, 1.5f, "Garden Lamp Light");
            GardenLamp(c, "Garden Lamp (정원등, 꺼짐)", 11.4f, -2.35f, false);

            // ── 덤불: 유리와 벽을 따라 둘러 자랐다. 두 유리문 앞(위 x 12~13, 아래 x 14~15)은 비어 있다 ──
            // rx·ry는 설계 x·y 방향 반지름(칸). 생울타리(hedge)는 긴 쪽이 rx다. 벽 쪽 생울타리는 alongY로 세로로 눕힌다.
            (bool hedge, bool dry, float x, float y, float h, float rx, float ry)[] bushes =
            {
                (false, false, 10.45f, -2.55f, 2.2f, 0.45f, 0.45f), (true, false, 11.35f, -2.6f, 1.5f, 0.5f, 0.34f),
                (false, true, 13.75f, -2.55f, 1.9f, 0.42f, 0.42f), (true, false, 14.9f, -2.6f, 1.4f, 0.6f, 0.34f),
                (false, false, 16.4f, -2.5f, 2.3f, 0.5f, 0.5f),
                (false, true, 10.4f, -1.0f, 1.9f, 0.45f, 0.45f), (true, false, 10.45f, 0.75f, 1.5f, 0.39f, 0.6f),
                (true, true, 16.55f, -1.1f, 1.6f, 0.39f, 0.6f), (false, false, 16.5f, 0.9f, 2.1f, 0.45f, 0.45f),
                (true, false, 10.5f, 2.55f, 1.5f, 0.5f, 0.39f), (false, true, 11.75f, 2.5f, 1.8f, 0.42f, 0.42f),
                (true, false, 15.7f, 2.6f, 1.4f, 0.5f, 0.34f), (false, true, 16.45f, 2.45f, 1.9f, 0.48f, 0.48f),
                (false, false, 14.6f, -1.2f, 0.9f, 0.4f, 0.35f), (false, true, 15.2f, 1.3f, 1.4f, 0.4f, 0.4f),
                (false, false, 11.5f, 0.2f, 0.85f, 0.38f, 0.34f)
            };
            int seed = 4200;
            foreach (var b in bushes)
            {
                Vector2 room = CourtRoom(b.x, b.y, b.rx, b.ry);
                bool alongY = b.hedge && room.y > room.x;
                Vector2 radius = alongY ? new Vector2(room.y, room.x) : room;
                Plant(c, "Bush (덤불)", b.hedge ? LowPolyPlant.Kind.Hedge : LowPolyPlant.Kind.Bush, b.dry ? "plant_atlas_dry" : "plant_atlas_green",
                    b.x, b.y, radius, b.h, seed++, 0f, alongY);
            }

            (bool dry, float x, float y, float h)[] trees =
            {
                (false, 11.05f, -1.75f, 3.6f), (true, 15.85f, -1.85f, 3.9f),
                (true, 11.2f, 1.55f, 3.2f), (false, 15.95f, 1.7f, 3.4f)
            };
            foreach (var t in trees)
                Plant(c, "Young Tree (어린 나무)", LowPolyPlant.Kind.YoungTree, t.dry ? "plant_atlas_dry" : "plant_atlas_green", t.x, t.y,
                    CourtRoom(t.x, t.y, 0.8f, 0.8f), t.h, seed++);

            // ── 시야 가림: 큰 나무 밑동과 덤불이 가장 빽빽한 두 곳 ──
            // Ignore Raycast 층 트리거라 렌더러·상호작용 레이캐스트는 지나가고, 07과 HospitalFlow의 시야 검사(SightMask)에만 걸린다.
            // 덤불 속에 들어가 서 있으면 밖에서 보이지 않는다.
            SightBlock(c, "Court Sight Block (나무 밑동)", CourtTree, new Vector2(1.2f, 1.2f));
            SightBlock(c, "Court Sight Block (북동 덤불)", new Vector2(16.25f, -2.1f), new Vector2(0.8f, 1.0f));
            SightBlock(c, "Court Sight Block (남서 덤불)", new Vector2(10.95f, 2.2f), new Vector2(1.0f, 0.8f));

            // ── 웃자란 풀: 디딤돌·화단·벤치·덤불·나무 밑동·문 앞을 비우고 흩어 심는다 ──
            var avoid = new List<(Vector2 at, float radius)>
            {
                (new Vector2(10.13f, -0.2f), 0.5f), (new Vector2(10.75f, 1.05f), 0.35f), (new Vector2(15.6f, 0.3f), 0.3f),
                (new Vector2(11.4f, -2.35f), 0.3f), (new Vector2(12.5f, -2.75f), 0.45f), (new Vector2(14.5f, 2.75f), 0.45f)
            };
            foreach (Vector2 p in path) avoid.Add((p, 0.28f));
            foreach (var b in bushes) avoid.Add((new Vector2(b.x, b.y), Mathf.Max(b.rx, b.ry) * 0.85f));
            foreach (var t in trees) avoid.Add((new Vector2(t.x, t.y), 0.3f));
            var rng = new System.Random(4021);
            // 풀 판 그림(초록, 반쯤 마름, 거의 마름)과 키(m). 낮은 풀은 마지막 하나.
            string[] kinds = { "grass_card_1", "grass_card_2", "grass_card_3", "grass_card_1", "grass_card_2" };
            float[] heights = { 0.95f, 0.9f, 0.75f, 0.95f, 0.42f };
            int planted = 0;
            for (float gy = -2.75f; gy <= 2.75f; gy += 0.62f)
            for (float gx = 10.25f; gx <= 16.75f; gx += 0.7f)
            {
                var at = new Vector2(gx + (float)(rng.NextDouble() - 0.5) * 0.45f, gy + (float)(rng.NextDouble() - 0.5) * 0.4f);
                at.x = Mathf.Clamp(at.x, 10.15f, 16.85f);
                at.y = Mathf.Clamp(at.y, -2.85f, 2.85f);
                if (Mathf.Abs(at.x - CourtTree.x) < 0.75f && Mathf.Abs(at.y - CourtTree.y) < 0.75f) continue;
                bool blocked = false;
                foreach (var (p, r) in avoid)
                    if (Vector2.Distance(at, p) < r) blocked = true;
                if (blocked) continue;
                int k = rng.Next(0, kinds.Length);
                float scale = 0.85f + (float)rng.NextDouble() * 0.3f;
                float spread = k == kinds.Length - 1 ? 0.1f : 0.15f;
                Plant(c, "Tall Grass (풀)", LowPolyPlant.Kind.Grass, kinds[k], at.x, at.y, CourtRoom(at.x, at.y, spread, spread), heights[k] * scale,
                    seed++);
                planted++;
            }
            // 디딤돌 틈으로도 풀이 올라왔다
            foreach (int i in new[] { 1, 4, 8 })
                Plant(c, "Low Grass (디딤돌 틈)", LowPolyPlant.Kind.Grass, "grass_card_2", path[i].x + 0.18f, path[i].y - 0.1f, new Vector2(0.08f, 0.08f),
                    0.3f, seed++);
            Report.AppendLine($"중정: 풀 {planted}포기, 덤불 {bushes.Length}, 어린 나무 {trees.Length}, 거울 유리 벽 둘(문 하나씩)");

            // ── 떨어진 잎 ──
            foreach (Vector3 l in new[]
                     {
                         new Vector3(11.8f, -1.9f, 20f), new Vector3(14.2f, -1.9f, 140f), new Vector3(12.6f, 1.3f, 75f),
                         new Vector3(15.1f, 0.4f, 210f), new Vector3(12.4f, -0.6f, 300f), new Vector3(14.1f, 2.3f, 260f)
                     })
                FloorDecal(c, T("decal_leaves"), l.x, l.y, l.z, 0.9f, 0.9f);
        }

        // 설계 y = lineY 경계를 따라 x0~x1에 세우는 거울 유리 벽. corridor는 복도가 있는 쪽 (-1 위, +1 아래).
        // 문 칸(doorX ~ doorX+1)에는 미닫이 유리문을 달고, slideEast면 동쪽 유리 앞으로 밀려 열린다.
        // 유리는 벽 레이어의 얇은 충돌체다. 복도 쪽에는 고정된 앞면 텍스처를 그린다. 중정 쪽에서는 유리 너머가 보인다.
        // 창틀(기둥, 아래·위 띠)은 복도 쪽에 상자로 세운다. 중정에서는 유리 너머로 창틀이 보인다.
        private static void MirrorGlassLine(Ctx c, string name, int x0, int x1, int lineY, int corridor, int doorX, bool slideEast)
        {
            float angle = corridor < 0 ? 0f : 180f;
            float lineU = Top + 1 - lineY;
            Vector2 toCorridor = corridor < 0 ? Vector2.up : Vector2.down;
            Texture2D glass = SeonhoArt("window"), frame = T("window_frame");
            Color32 frameC = new(186, 184, 172, 255);

            GlassPane(c, name + " 서쪽", x0, doorX, lineU, angle);
            GlassPane(c, name + " 동쪽", doorX + 1, x1, lineU, angle);

            // 창틀: 한 칸(2.1m)마다 기둥, 바닥과 천장 쪽에 긴 띠
            float mid = (x0 + x1) * 0.5f;
            Transform run = Go(name + " Frame (창틀)", c.Props, new Vector2(mid, lineU) + toCorridor * 0.045f, angle).transform;
            float flip = corridor < 0 ? 1f : -1f;
            Box(run, "Box_Head", 0f, 0f, (x1 - x0) * Mpu, 0.06f, Mpu - 0.1f, 0.1f, frameC, frame, frame, frame, frame);
            // 아래 띠는 문 칸을 비운다 (문턱이 걸리지 않게)
            foreach ((int a, int b) in new[] { (x0, doorX), (doorX + 1, x1) })
                if (b > a)
                    Box(run, "Box_Base", ((a + b) * 0.5f - mid) * Mpu * flip, 0f, (b - a) * Mpu, 0.06f, 0f, 0.12f, frameC, frame, frame, frame, frame);
            for (int x = x0; x <= x1; x++)
                Box(run, "Box_Post " + x, (x - mid) * Mpu * flip, 0f, 0.07f, 0.07f, 0f, Mpu, frameC, frame, frame, frame, frame);

            // 중정 쪽에서 유리임을 알 수 있게, 몇 칸에만 비스듬한 반사를 중정 쪽으로 붙인다 (복도 쪽에서는 보이지 않는다)
            for (int x = x0; x < x1; x++)
            {
                if (x == doorX || (x - x0) % 2 == 1) continue;
                var go = Go(name + " Glare " + x, c.Decor, new Vector2(x + 0.5f, lineU) - toCorridor * 0.02f, angle + 180f);
                var decor = go.AddComponent<RaycastWallDecoration2D>();
                S(decor, "image", T("glass_glare"));
                S(decor, "width", 0.5f);
                S(decor, "height", 0.8f);
                S(decor, "elevation", 0.1f);
                S(decor, "twoSided", false);
            }

            // 미닫이 유리문: 고정 유리보다 조금 복도 쪽에 서서, 열리면 옆 유리 앞으로 밀려난다.
            string doorName = "Door " + name + " (유리문)";
            GameObject door = Go(doorName, c.Doors, new Vector2(doorX + 0.5f, lineU) + toCorridor * 0.075f, angle);
            door.layer = WallLayer;
            door.tag = "Wall";
            var box = door.AddComponent<BoxCollider2D>();
            box.size = new Vector2(1f, 0.04f);
            S(door.AddComponent<RaycastWallSurface2D>(), "image", glass);
            door.AddComponent<RaycastMirror2D>();
            var slide = door.AddComponent<RaycastDoor2D>();
            // 로컬 x는 위 유리에서 동쪽, 아래 유리(180° 돌림)에서 서쪽이다.
            float sign = (slideEast ? 1f : -1f) * (corridor < 0 ? 1f : -1f);
            S(slide, "slideOffset", new Vector2(sign * 1.02f, 0f));
            S(slide, "openSpeed", 1.2f);
            S(slide, "startOpen", false);
            S(slide, "canPeek", false);
            S(slide, "canToggle", true);
            c.DoorByName[doorName] = slide;
            // 문틀과 손잡이 (문과 같이 움직인다)
            Texture2D metal = PropTex("metal_top");
            foreach (float side in new[] { -1f, 1f })
                Box(door.transform, "Box_Stile", side * (Mpu * 0.5f - 0.035f), 0.02f, 0.07f, 0.05f, 0f, Mpu, frameC, frame, frame, frame, frame);
            Box(door.transform, "Box_Kick", 0f, 0.02f, Mpu, 0.05f, 0f, 0.14f, frameC, frame, frame, frame, frame);
            Box(door.transform, "Box_Handle", -sign * (Mpu * 0.5f - 0.2f), 0.05f, 0.03f, 0.04f, 0.85f, 0.35f, MetalC, metal, metal, metal, metal);
            Box(door.transform, "Box_Handle (안)", -sign * (Mpu * 0.5f - 0.2f), -0.05f, 0.03f, 0.04f, 0.85f, 0.35f, MetalC, metal, metal, metal, metal);
        }

        // 고정 유리 한 판: x0~x1 (설계), 유니티 y = lineU
        private static void GlassPane(Ctx c, string name, int x0, int x1, float lineU, float angle)
        {
            if (x1 <= x0) return;
            GameObject go = Go(name, c.Doors, new Vector2((x0 + x1) * 0.5f, lineU), angle);
            go.layer = WallLayer;
            go.tag = "Wall";
            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(x1 - x0, 0.04f);
            S(go.AddComponent<RaycastWallSurface2D>(), "image", SeonhoArt("window"));
            go.AddComponent<RaycastMirror2D>();
            var block = go.AddComponent<NavMeshObstacle>();
            block.shape = NavMeshObstacleShape.Box;
            block.size = new Vector3(x1 - x0, 0.3f, 1f);
            block.carving = true;
            block.carveOnlyStationary = true;
        }

        private static void SightBlock(Ctx c, string name, Vector2 at, Vector2 size)
        {
            GameObject go = Go(name, c.Triggers, P(at.x, at.y));
            go.layer = SightLayer;
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = size;
        }
    }
}
