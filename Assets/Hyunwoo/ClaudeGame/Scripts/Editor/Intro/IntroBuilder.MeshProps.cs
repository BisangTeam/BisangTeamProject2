using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 빌보드 한 장으로 세웠던 부피 있는 소품을 입체로 바꾼다 (그림 방침: 실사 로우폴리, 저장소 맨 위 AGENTS.md).
    // 천장 형광등, 산소통·가스통, 미끄럼 주의 표지판, 정수기 물통, 탁상 스탠드 갓은 LowPolyProp 메시,
    // 가운 걸이와 정수기 몸통, 스탠드 받침은 상자, 화분 잎은 LowPolyPlant다. 그림에는 사진 마감(PhotoFinish)을 입힌다.
    public static partial class IntroBuilder
    {
        private const float CeilingM = 2.1f; // 벽 높이 = 맵 한 칸

        #region 그림

        private static void MeshPropArt()
        {
            CeilingLightArt("mesh_ceiling_light", false);
            CeilingLightArt("mesh_ceiling_light_broken", true);
            TankArt("mesh_o2_tank", Rgb(56, 100, 68), Rgb(214, 212, 202), "O2", 9301);
            TankArt("mesh_gas_tank", Rgb(92, 96, 96), Rgb(140, 142, 138), null, 9302);
            WetFloorArt();
            CoolerArt();
            DeskLampArt();
            GownArt();
            ScaleArt();
        }

        // 신장계: 흰 철판 발판, 눈금 기둥, 저울 머리 (숫자판)
        private static void ScaleArt()
        {
            var plate = new PixelCanvas(32, 32, 9360);
            plate.Fill(Rgb(196, 196, 188));
            plate.Rect(3, 3, 26, 26, Rgb(70, 74, 72)); // 미끄럼 방지 고무
            for (int y = 5; y < 28; y += 3) plate.Rect(4, y, 24, 1, Rgb(56, 58, 58));
            Save(plate, "scale_plate");
            var column = new PixelCanvas(8, 96, 9361);
            column.Fill(Rgb(200, 200, 192));
            for (int y = 2; y < 96; y += 3) column.Rect(1, y, y % 15 == 2 ? 5 : 3, 1, Rgb(40, 40, 40));
            Save(column, "scale_column");
            var head = new PixelCanvas(24, 16, 9362);
            head.Fill(Rgb(206, 206, 198));
            head.Rect(4, 5, 16, 7, Rgb(54, 62, 58)); // 바늘 창
            head.Rect(11, 6, 1, 5, Rgb(190, 60, 50));
            head.Rect(0, 0, 24, 2, Rgb(150, 150, 144));
            Save(head, "scale_head");
        }

        // 한 칸 그림: 색을 깔고 사진 마감
        private static PixelCanvas Cell(int w, int h, Color32 color, PhotoFinish.Finish finish, string seedName, bool upright = false)
        {
            int seed = 17;
            foreach (char ch in seedName) seed = (seed * 31 + ch) & 0xffff;
            var p = new PixelCanvas(w, h, seed);
            p.Fill(color);
            p.Mottle(0.04f, 4);
            PhotoFinish.Apply(p, finish, seedName, false, upright);
            return p;
        }

        // LowPolyProp 아틀라스: 왼쪽 아래 몸통, 오른쪽 아래 뚜껑, 왼쪽 위 앞 그림, 오른쪽 위 테두리
        private static void SaveAtlas(string name, PixelCanvas body, PixelCanvas lid, PixelCanvas face, PixelCanvas trim)
        {
            int w = body.W, h = body.H;
            var atlas = new PixelCanvas(w * 2, h * 2, 1);
            Paste(atlas, body, 0, 0);
            Paste(atlas, lid, w, 0);
            Paste(atlas, face, 0, h);
            Paste(atlas, trim, w, h);
            Save(atlas, name);
        }

        // 천장에 붙인 형광등 상자. 앞 그림 칸 = 젖빛 덮개(길이 방향이 u), 몸통 = 흰 칠 철판.
        private static void CeilingLightArt(string name, bool broken)
        {
            int seed = broken ? 9311 : 9310;
            PixelCanvas body = Cell(32, 16, Rgb(186, 184, 172), PhotoFinish.Finish.Paint, name + "_body");
            PixelCanvas trim = Cell(32, 16, Rgb(170, 168, 158), PhotoFinish.Finish.Paint, name + "_trim");
            PixelCanvas lid = Cell(32, 16, Rgb(150, 148, 140), PhotoFinish.Finish.Paint, name + "_lid");

            var face = new PixelCanvas(32, 16, seed);
            for (int y = 0; y < 16; y++)
            for (int x = 0; x < 32; x++)
            {
                // 덮개 뒤 형광관 두 줄이 조금 더 밝게 비친다. 가장자리는 누렇게 바랬다.
                float tube = Mathf.Max(Mathf.Exp(-Sq((y - 5f) / 1.6f)), Mathf.Exp(-Sq((y - 10.5f) / 1.6f)));
                float edge = Mathf.Min(Mathf.Min(x, 31 - x) / 4f, Mathf.Min(y, 15 - y) / 3f);
                float k = 0.86f + 0.14f * tube;
                Color32 c = Color32.Lerp(Rgb(206, 188, 140), Rgb(236, 232, 214), Mathf.Clamp01(edge));
                face.Set(x, y, Rgb((int)(c.r * k), (int)(c.g * k), (int)(c.b * k)));
            }
            // 덮개 안에 죽은 벌레와 먼지
            for (int i = 0; i < 9; i++)
            {
                int x = face.Rand(1, 31), y = face.Rand(0, 3) == 0 ? face.Rand(1, 15) : (face.Rand(0, 2) == 0 ? face.Rand(1, 4) : face.Rand(12, 15));
                face.Blend(x, y, Rgb(70, 60, 44), 0.6f);
            }
            if (broken)
            {
                // 깨진 덮개: 금, 떨어져 나간 귀퉁이로 보이는 어두운 속
                face.Line(6, 2, 13, 9, Rgb(90, 84, 70), 0.9f);
                face.Line(13, 9, 11, 14, Rgb(90, 84, 70), 0.8f);
                face.Line(13, 9, 21, 11, Rgb(90, 84, 70), 0.7f);
                face.Rect(24, 0, 8, 7, Rgb(40, 38, 34));
                face.Rect(26, 7, 6, 2, Rgb(52, 48, 42));
                face.Rect(25, 3, 7, 1, Rgb(170, 168, 160));
            }
            PhotoFinish.Apply(face, PhotoFinish.Finish.Plastic, name + "_face", false, false);
            SaveAtlas(name, body, lid, face, trim);
        }

        // 원기둥 통: 몸통(둘레를 따라 u)에 이름표, 어깨는 다른 색, 꼭지는 놋쇠 밸브
        private static void TankArt(string name, Color32 bodyColor, Color32 shoulderColor, string label, int seed)
        {
            var body = new PixelCanvas(32, 64, seed);
            body.Fill(bodyColor);
            body.Mottle(0.05f, 6);
            if (label != null)
            {
                body.Rect(3, 30, 12, 14, Rgb(206, 202, 186));
                body.Text(5, 38, label, Rgb(40, 40, 40));
                body.Rect(4, 33, 10, 1, Rgb(120, 116, 104));
                body.Rect(4, 35, 7, 1, Rgb(120, 116, 104));
            }
            for (int i = 0; i < 5; i++) body.Line(body.Rand(0, 32), body.Rand(4, 60), body.Rand(0, 32), body.Rand(4, 60), Rgb(200, 200, 190), 0.25f);
            body.RectBlend(0, 0, 32, 5, Rgb(60, 50, 40), 0.35f);
            PhotoFinish.Apply(body, PhotoFinish.Finish.Paint, name + "_body", false, true);
            PixelCanvas trim = Cell(32, 64, shoulderColor, PhotoFinish.Finish.Paint, name + "_shoulder");
            var lid = new PixelCanvas(32, 64, seed + 1);
            lid.Fill(Rgb(150, 132, 84));
            lid.Rect(0, 0, 32, 20, Rgb(120, 118, 112));
            lid.Rect(0, 40, 32, 24, Rgb(96, 92, 84));
            PhotoFinish.Apply(lid, PhotoFinish.Finish.Paint, name + "_lid", false, false);
            SaveAtlas(name, body, lid, Cell(32, 64, bodyColor, PhotoFinish.Finish.Paint, name + "_face"), trim);
        }

        // 접어 세우는 노란 표지판: 앞 그림 칸에 넘어지는 사람과 "주의"
        private static void WetFloorArt()
        {
            var face = new PixelCanvas(32, 64, 9320);
            Color32 yellow = Rgb(206, 170, 44);
            face.Fill(yellow);
            face.Rect(0, 0, 32, 3, Rgb(150, 120, 30));
            // 위쪽 경고 삼각형 안에 넘어지는 사람
            for (int y = 0; y < 22; y++)
            {
                int half = 13 - y * 13 / 22;
                face.Rect(16 - half, 30 + y, half * 2, 1, Rgb(40, 38, 32));
                if (half > 2) face.Rect(16 - half + 2, 31 + y, Mathf.Max(0, half * 2 - 4), 1, yellow);
            }
            face.Disc(14, 44, 1.8f, Ink);
            face.Line(14, 42, 18, 36, Ink);
            face.Line(18, 36, 22, 34, Ink);
            face.Line(18, 36, 14, 33, Ink);
            face.Line(15, 40, 11, 38, Ink);
            face.Rect(8, 32, 16, 1, Ink);
            HangulText.Draw(face, 5, 12, "주의", Ink);
            PhotoFinish.Apply(face, PhotoFinish.Finish.Plastic, "mesh_wet_floor_face", false, true);
            PixelCanvas inner = Cell(32, 64, Rgb(190, 156, 40), PhotoFinish.Finish.Plastic, "mesh_wet_floor_inner", true);
            PixelCanvas trim = Cell(32, 64, Rgb(170, 138, 34), PhotoFinish.Finish.Plastic, "mesh_wet_floor_trim");
            SaveAtlas("mesh_wet_floor", inner, trim, face, trim);
        }

        // 정수기: 흰 플라스틱 몸통 앞(꼭지 둘), 옆, 위. 물통은 연한 파란 플라스틱 원기둥.
        private static void CoolerArt()
        {
            var front = new PixelCanvas(24, 64, 9330);
            front.Fill(Rgb(204, 204, 196));
            front.Rect(4, 34, 16, 14, Rgb(70, 74, 76)); // 컵 받는 오목한 곳
            front.Rect(4, 34, 16, 2, Rgb(110, 112, 110)); // 물받이
            front.Rect(7, 44, 3, 3, Rgb(60, 104, 176)); // 찬물 꼭지
            front.Rect(14, 44, 3, 3, Rgb(176, 60, 50)); // 뜨거운 물 꼭지
            front.Rect(3, 58, 18, 2, Rgb(176, 176, 168));
            front.Rect(0, 0, 24, 4, Rgb(150, 150, 144));
            front.Rect(5, 20, 14, 8, Rgb(186, 186, 178));
            Save(front, "water_cooler_front");
            var side = new PixelCanvas(24, 64, 9331);
            side.Fill(Rgb(198, 198, 190));
            side.Rect(0, 0, 24, 4, Rgb(150, 150, 144));
            for (int y = 8; y < 24; y += 3) side.Rect(4, y, 16, 1, Rgb(120, 120, 116));
            Save(side, "water_cooler_side");
            var top = new PixelCanvas(24, 24, 9332);
            top.Fill(Rgb(190, 190, 184));
            top.Disc(12, 12, 7f, Rgb(120, 124, 128));
            Save(top, "water_cooler_top");

            var bottle = new PixelCanvas(32, 32, 9333);
            for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++)
                bottle.Set(x, y, y < 22 ? Rgb(96, 138, 168) : Rgb(150, 178, 196));
            for (int y = 4; y < 30; y += 7) bottle.Rect(0, y, 32, 1, Rgb(130, 166, 188));
            bottle.Rect(6, 3, 2, 24, Rgb(186, 210, 222));
            PhotoFinish.Apply(bottle, PhotoFinish.Finish.Plastic, "mesh_cooler_bottle_body", false, false);
            PixelCanvas shoulder = Cell(32, 32, Rgb(140, 172, 192), PhotoFinish.Finish.Plastic, "mesh_cooler_bottle_shoulder");
            PixelCanvas cap = Cell(32, 32, Rgb(50, 90, 150), PhotoFinish.Finish.Plastic, "mesh_cooler_bottle_cap");
            SaveAtlas("mesh_cooler_bottle", bottle, cap, shoulder, shoulder);
        }

        // 탁상 스탠드 갓: 바깥 짙은 초록 법랑, 안쪽 흰 빛
        private static void DeskLampArt()
        {
            PixelCanvas outside = Cell(32, 32, Rgb(44, 76, 58), PhotoFinish.Finish.Paint, "mesh_desk_lamp_shade");
            var inside = new PixelCanvas(32, 32, 9340);
            for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++)
                inside.Set(x, y, Color32.Lerp(Rgb(242, 228, 188), Rgb(206, 190, 150), y / 31f));
            PixelCanvas brass = Cell(32, 32, Rgb(150, 128, 76), PhotoFinish.Finish.Paint, "mesh_desk_lamp_brass");
            SaveAtlas("mesh_desk_lamp", outside, brass, inside, brass);
        }

        // 가운 걸이에 걸린 흰 가운 (상자 앞·옆)
        private static void GownArt()
        {
            var front = new PixelCanvas(32, 64, 9350);
            front.Fill(Rgb(212, 212, 204));
            front.Rect(15, 0, 1, 60, Rgb(170, 170, 162)); // 여밈
            front.Line(10, 63, 15, 46, Rgb(176, 176, 168)); // 깃
            front.Line(22, 63, 16, 46, Rgb(176, 176, 168));
            front.Rect(4, 18, 7, 6, Rgb(190, 190, 182)); // 주머니
            front.Rect(21, 18, 7, 6, Rgb(190, 190, 182));
            front.Rect(22, 40, 4, 5, Rgb(190, 190, 182));
            front.Rect(23, 44, 1, 4, Rgb(40, 60, 120)); // 펜
            front.RectBlend(0, 0, 32, 8, Rgb(150, 140, 120), 0.25f); // 밑단 때
            front.Stain(9, 10, 3f, Rgb(140, 100, 70), 0.25f);
            Save(front, "gown_front");
            var side = new PixelCanvas(16, 64, 9351);
            side.Fill(Rgb(200, 200, 192));
            side.Rect(7, 4, 2, 52, Rgb(180, 180, 172)); // 소매
            Save(side, "gown_side");
        }

        private static float Sq(float v) => v * v;

        #endregion

        #region 놓기

        // RaycastMesh2D + LowPolyProp를 go에 붙인다. 크기·높이는 m.
        private static LowPolyProp MeshProp(GameObject go, string texture, LowPolyProp.Kind kind, Vector3 sizeM, float elevationM,
            float glow = 1f, int sides = 8, Vector2? shoulder = null, float tilt = 0f)
        {
            var mesh = go.AddComponent<RaycastMesh2D>();
            S(mesh, "texture", T(texture));
            var prop = go.AddComponent<LowPolyProp>();
            S(prop, "kind", (int)kind);
            S(prop, "size", sizeM);
            S(prop, "elevation", elevationM);
            S(prop, "sides", sides);
            if (shoulder != null) S(prop, "shoulder", shoulder.Value);
            S(prop, "glow", glow);
            S(prop, "tilt", tilt);
            return prop;
        }

        private static GameObject Child(Transform parent, string name, float lx, float ly)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(lx / Mpu, ly / Mpu, 0f);
            return go;
        }

        // 천장에 붙인 형광등 (1.2 m × 0.3 m, 두께 7 cm). broken이면 한쪽이 떨어져 비스듬히 매달리고 덮개가 깨져 있다.
        private static void CeilingFixture(GameObject lamp, bool broken)
        {
            const float thick = 0.07f;
            if (broken)
                MeshProp(lamp, "mesh_ceiling_light_broken", LowPolyProp.Kind.CeilingLight, new Vector3(1.2f, 0.3f, thick), CeilingM - thick - 0.04f,
                    1.25f, tilt: 34f);
            else
                MeshProp(lamp, "mesh_ceiling_light", LowPolyProp.Kind.CeilingLight, new Vector3(1.2f, 0.3f, thick), CeilingM - thick, 1.9f);
        }

        // 화분 위 잎: 저폴리 식물 메시. 반지름·키·높이는 m.
        private static void PotLeaves(Transform pot, string name, LowPolyPlant.Kind kind, bool dry, float radiusM, float heightM,
            float elevationM, int seed, float lx = 0f, float ly = 0f)
        {
            GameObject go = Child(pot, name, lx, ly);
            var mesh = go.AddComponent<RaycastMesh2D>();
            S(mesh, "texture", T(dry ? "plant_atlas_dry" : "plant_atlas_green"));
            var plant = go.AddComponent<LowPolyPlant>();
            S(plant, "kind", (int)kind);
            S(plant, "radius", new Vector2(radiusM, radiusM) / Mpu);
            S(plant, "height", heightM / Mpu);
            S(plant, "elevation", elevationM / Mpu);
            S(plant, "seed", seed);
            S(plant, "tile", Mathf.Clamp(radiusM / Mpu, 0.08f, 0.4f));
        }

        #endregion
    }
}
