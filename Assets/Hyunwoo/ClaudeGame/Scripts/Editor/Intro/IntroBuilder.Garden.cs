using System.Collections.Generic;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;
using UnityEngine.AI;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 1구역 가운데 중정 (설계 x 10~16, y -3~2). 천장 대신 밤하늘이 보인다.
    // 양옆(x 9, 17)은 막힌 벽이고 중정 쪽 면에는 바랜 바깥벽 그림을 붙였다.
    // 위(y -3)와 아래(y 3)는 유리 벽이다. 복도 쪽에서는 거울로 보이고(RaycastMirror2D), 중정 안에서는 복도가 비쳐 보인다.
    // 유리 벽마다 미닫이 유리문이 하나씩 있다 (위 x 12, 아래 x 14). 유리는 벽 레이어라 07과 플레이어 모두 건너편을 보지 못한다.
    // 오래 손을 안 댄 정원이다. 돌 화단에 큰 나무, 저절로 자란 어린 나무 넷, 유리와 벽을 따라 사람 키를 넘는 덤불, 그 사이 웃자란 풀.
    public static partial class IntroBuilder
    {
        private static readonly Vector2 CourtTree = new(13.25f, -0.15f);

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
            Standee(bed, "Big Tree (큰 나무)", T("tree_big"), 0f, 0f, 5.6f, 0.42f);
            foreach (Vector2 k in new[] { new Vector2(-0.95f, -0.9f), new Vector2(0.9f, -0.95f), new Vector2(-0.9f, 0.95f), new Vector2(0.95f, 0.9f) })
                Standee(bed, "Bed Grass", T("grass_low"), k.x, k.y, 0.38f, 0.42f);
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
            Standing(c, "Garden Lamp (정원등)", "garden_lamp", 15.6f, 0.3f, 1.15f);
            Lamp(c.Lights, 15.6f, 0.3f, 0.26f, 2.0f, true, false, 1.5f, "Garden Lamp Light");
            Standing(c, "Garden Lamp (정원등, 꺼짐)", "garden_lamp", 11.4f, -2.35f, 1.15f);

            // ── 덤불: 유리와 벽을 따라 둘러 자랐다. 두 유리문 앞은 비어 있다 ──
            (string tex, float x, float y, float h)[] bushes =
            {
                ("bush_tall_1", 10.45f, -2.55f, 2.2f), ("hedge_wild", 11.35f, -2.6f, 1.5f), ("bush_tall_2", 13.75f, -2.55f, 1.9f),
                ("hedge_wild", 14.9f, -2.6f, 1.4f), ("bush_tall_1", 16.4f, -2.5f, 2.3f),
                ("bush_tall_2", 10.4f, -1.0f, 1.9f), ("hedge_wild", 10.45f, 0.75f, 1.5f),
                ("hedge_wild", 16.55f, -1.1f, 1.6f), ("bush_tall_1", 16.5f, 0.9f, 2.1f),
                ("hedge_wild", 10.5f, 2.55f, 1.5f), ("bush_tall_2", 11.75f, 2.5f, 1.8f), ("hedge_wild", 15.7f, 2.6f, 1.4f),
                ("bush_tall_2", 16.45f, 2.45f, 1.9f),
                ("bush", 14.6f, -1.2f, 0.9f), ("bush_tall_2", 15.2f, 1.3f, 1.4f), ("bush", 11.5f, 0.2f, 0.85f)
            };
            foreach (var b in bushes) Standing(c, "Bush (덤불)", b.tex, b.x, b.y, b.h);

            (string tex, float x, float y, float h)[] trees =
            {
                ("tree_young_1", 11.05f, -1.75f, 3.6f), ("tree_young_2", 15.85f, -1.85f, 3.9f),
                ("tree_young_2", 11.2f, 1.55f, 3.2f), ("tree_young_1", 15.95f, 1.7f, 3.4f)
            };
            foreach (var t in trees) Standing(c, "Young Tree (어린 나무)", t.tex, t.x, t.y, t.h);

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
            foreach (var b in bushes) avoid.Add((new Vector2(b.x, b.y), b.tex == "bush" ? 0.3f : 0.42f));
            foreach (var t in trees) avoid.Add((new Vector2(t.x, t.y), 0.3f));
            var rng = new System.Random(4021);
            string[] kinds = { "grass_tall_1", "grass_tall_2", "grass_tall_3", "grass_tall_1", "grass_low" };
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
                Standing(c, "Tall Grass (풀)", kinds[k], at.x, at.y, heights[k] * scale);
                planted++;
            }
            // 디딤돌 틈으로도 풀이 올라왔다
            foreach (int i in new[] { 1, 4, 8 })
                Standing(c, "Low Grass (디딤돌 틈)", "grass_low", path[i].x + 0.18f, path[i].y - 0.1f, 0.3f);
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
        // 유리는 벽 레이어의 얇은 충돌체다. 복도 쪽 면이 앞면이라 거울로 그려지고, 뒷면(중정 쪽)에서는 그리지 않아 비쳐 보인다.
        // 창틀(기둥, 아래·위 띠)은 복도 쪽에 상자로 세운다. 거울에도 비치고, 중정에서는 유리 너머로 보인다.
        private static void MirrorGlassLine(Ctx c, string name, int x0, int x1, int lineY, int corridor, int doorX, bool slideEast)
        {
            float angle = corridor < 0 ? 0f : 180f;
            float lineU = Top + 1 - lineY;
            Vector2 toCorridor = corridor < 0 ? Vector2.up : Vector2.down;
            Texture2D glass = T("glass"), frame = T("window_frame");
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
            S(go.AddComponent<RaycastWallSurface2D>(), "image", T("glass"));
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
