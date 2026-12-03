using System.Collections.Generic;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 병동 고리 복도 안쪽의 중앙 정원 (설계 6~16 × -16~-11, 바깥).
    // 복도·간호사실·투약 준비실 쪽 경계는 모두 유리창이라 정원이 들여다보이지만 들어갈 문은 없다.
    // 가운데 돌 화단에 키 큰 나무 한 그루, 둘레에 디딤돌, 그 바깥은 오래 깎지 않은 풀. 천장 대신 밤하늘이 보인다.
    public static partial class IntroBuilder
    {
        private static readonly Vector2 GardenTree = new(11.5f, -13.0f);

        private static void BuildGarden(Ctx c)
        {
            // ── 유리창: 정원 쪽으로 살짝 들여 세운다 ──
            GlassRun(c, "Garden Glass (북쪽 복도)", new Vector2(6f, -16f), new Vector2(17f, -16f), Vector2.up);
            GlassRun(c, "Garden Glass (서쪽 복도)", new Vector2(6f, -16f), new Vector2(6f, -10f), Vector2.right);
            GlassRun(c, "Garden Glass (동쪽 복도)", new Vector2(17f, -16f), new Vector2(17f, -10f), Vector2.left);
            GlassRun(c, "Garden Glass (간호사실)", new Vector2(7f, -10f), new Vector2(13f, -10f), Vector2.down);
            GlassRun(c, "Garden Glass (투약 준비실)", new Vector2(14f, -10f), new Vector2(16f, -10f), Vector2.down);

            // ── 가운데 돌 화단과 나무 ──
            Transform bed = Group(c, "Garden Tree Bed (화단)", GardenTree.x, GardenTree.y, 0f);
            Texture2D stone = T("planter_stone");
            Box(bed, "Box_Bed", 0f, 0f, 2.6f, 2.6f, 0f, 0.45f, new Color32(112, 110, 102, 255), stone, stone, stone, T("planter_soil"));
            Solid(bed, 2.6f, 2.6f);
            Standee(bed, "Big Tree (큰 나무)", T("tree_big"), 0f, 0f, 5.0f, 0.42f);
            foreach (Vector2 k in new[] { new Vector2(-0.95f, -0.9f), new Vector2(0.9f, -0.95f), new Vector2(-0.9f, 0.95f), new Vector2(0.95f, 0.9f) })
                Standee(bed, "Bed Grass", T("grass_low"), k.x, k.y, 0.38f, 0.42f);
            // 천장이 없으니 정원 한가운데는 달빛으로 옅게 밝다. 유리 너머에서도 나무 윤곽이 읽히도록.
            Lamp(c.Lights, GardenTree.x, GardenTree.y, 0.5f, 4.2f, false, false, name: "Garden Moonlight (달빛)");

            // ── 나무 둘레 디딤돌 ──
            for (int i = 0; i < 12; i++)
            {
                if (i is 4 or 9) continue; // 몇 개는 풀에 묻혀 안 보인다
                float a = i * Mathf.PI * 2f / 12f + 0.13f;
                Vector2 at = GardenTree + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 1.2f;
                FloorDecal(c, T("path_stone"), at.x, at.y, i * 37f, 0.5f, 0.5f);
            }

            // ── 벤치 둘, 정원등 둘 ──
            Prop(c, RaycastPropKind.Bench, 7.05f, -13.0f, FaceE, "Garden Bench (정원 벤치)");
            Prop(c, RaycastPropKind.Bench, 15.95f, -12.6f, FaceW, "Garden Bench (정원 벤치)");
            foreach (Vector2 at in new[] { new Vector2(8.7f, -10.9f), new Vector2(14.3f, -15.1f) })
            {
                Standing(c, "Garden Lamp (정원등)", "garden_lamp", at.x, at.y, 1.15f);
                Lamp(c.Lights, at.x, at.y, 0.3f, 2.1f, false, false, name: "Garden Lamp Light");
            }

            // ── 덤불: 모퉁이마다 ──
            Vector2[] bushes =
            {
                new(6.55f, -15.45f), new(16.45f, -15.4f), new(6.6f, -10.55f), new(16.4f, -10.6f), new(9.4f, -15.55f), new(13.6f, -10.45f)
            };
            for (int i = 0; i < bushes.Length; i++)
                Standing(c, "Bush (덤불)", "bush", bushes[i].x, bushes[i].y, 0.72f + (i % 3) * 0.08f);

            // ── 웃자란 풀: 길·화단·벤치·등을 비우고 흩어 심는다 ──
            var avoid = new List<(Vector2 at, float radius)>
            {
                (new Vector2(7.05f, -13.0f), 0.55f), (new Vector2(15.95f, -12.6f), 0.55f), (new Vector2(8.7f, -10.9f), 0.35f),
                (new Vector2(14.3f, -15.1f), 0.35f)
            };
            foreach (Vector2 b in bushes) avoid.Add((b, 0.45f));
            var rng = new System.Random(4021);
            string[] kinds = { "grass_tall_1", "grass_tall_2", "grass_tall_3", "grass_tall_1", "grass_low" };
            float[] heights = { 0.95f, 0.9f, 0.75f, 0.95f, 0.42f };
            int planted = 0;
            for (float gy = -15.6f; gy <= -10.3f; gy += 0.95f)
            for (float gx = 6.4f; gx <= 16.6f; gx += 1.05f)
            {
                var at = new Vector2(gx + (float)(rng.NextDouble() - 0.5) * 0.6f, gy + (float)(rng.NextDouble() - 0.5) * 0.5f);
                at.x = Mathf.Clamp(at.x, 6.2f, 16.8f);
                at.y = Mathf.Clamp(at.y, -15.8f, -10.2f);
                float fromTree = Vector2.Distance(at, GardenTree);
                if (fromTree < 1.55f) continue; // 화단과 디딤돌 둘레
                bool blocked = false;
                foreach (var (p, r) in avoid)
                    if (Vector2.Distance(at, p) < r) blocked = true;
                if (blocked) continue;
                int k = rng.Next(0, kinds.Length);
                float scale = 0.85f + (float)rng.NextDouble() * 0.3f;
                Standing(c, "Tall Grass (풀)", kinds[k], at.x, at.y, heights[k] * scale);
                planted++;
            }
            Report.AppendLine($"중앙 정원: 풀 {planted}포기, 덤불 {bushes.Length}, 유리창 31칸");

            // ── 떨어진 잎 ──
            foreach (Vector3 l in new[]
                     {
                         new Vector3(10.2f, -14.4f, 20f), new Vector3(12.9f, -11.9f, 140f), new Vector3(8.1f, -12.1f, 75f),
                         new Vector3(14.9f, -13.7f, 210f), new Vector3(11.9f, -14.6f, 300f), new Vector3(9.6f, -11.3f, 260f)
                     })
                FloorDecal(c, T("decal_leaves"), l.x, l.y, l.z, 0.9f, 0.9f);
        }
    }
}
