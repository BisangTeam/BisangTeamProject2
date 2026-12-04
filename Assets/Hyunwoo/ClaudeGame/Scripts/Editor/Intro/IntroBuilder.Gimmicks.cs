using Hyunwoo.HumanBodySystem;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 움직이는 병원 소품: 그림을 바꿀 수 있는 액자(둘은 다가가면 떨어진다), 혼자 출력하는 접수대 프린터,
    // 갑자기 울리는 병실 복도 벽 전화, 102호 문을 막은 들것(손으로 밀어 치운다), 손으로 한 칸씩 미는 휠체어.
    // 계획과 완료 기준은 Docs/HospitalPropBacklog.md. 스크립트는 PictureFrame, SelfPrinter, RingingPhone, HandPushable.
    public static partial class IntroBuilder
    {
        private const string HandPath = "Right/PlayerUI/Player Panel/Player/Hand";

        private static void BuildGimmicks(Ctx c)
        {
            Frames(c);
            ReceptionPrinter(c);
            WardPhone(c);
            StretcherBarricade(c);
            PushableWheelchairs(c);
        }

        #region 액자

        private static void Frames(Ctx c)
        {
            // 병실 복도: 고정
            Frame(c, "pic_lake", 12, -12, 'S', PictureFrame.FrameStyle.DarkWood, false, 0.3f);
            Frame(c, "pic_flowers", 10, -10, 'N', PictureFrame.FrameStyle.Gold, false);
            // 서쪽 방화문을 지나 병실 복도로 올라가면 바로 옆에서 떨어진다.
            Frame(c, "pic_flowers", 0, -8, 'E', PictureFrame.FrameStyle.LightWood, true);
            // 환자 휴게실, 상담실, 정원 복도 아래: 고정
            Frame(c, "pic_lake", 0, -15, 'E', PictureFrame.FrameStyle.White, false, 0.3f);
            Frame(c, "pic_flowers", 4, -2, 'E', PictureFrame.FrameStyle.DarkWood, false);
            Frame(c, "pic_lake", 17, 5, 'N', PictureFrame.FrameStyle.LightWood, false, 0.3f);
            // 중정 서쪽 복도: 직원 단체 사진. 지나가면 떨어진다.
            Frame(c, "pic_staff", 9, -1, 'W', PictureFrame.FrameStyle.Black, true, 0.3f, age: 0.6f);
        }

        // 벽 칸 (wx, wy)의 face 쪽 면에 액자를 건다. 크기·높이는 유닛 (벽 높이 1 = 2.1m).
        private static PictureFrame Frame(Ctx c, string picture, int wx, int wy, char face, PictureFrame.FrameStyle style, bool drop,
            float height = 0.32f, float elevation = 0.48f, float age = 0.3f)
        {
            Texture2D tex = T(picture);
            const float border = 0.1f; // 테두리 + 속지, 양쪽
            float width = tex != null && tex.height > 0 ? (height - border) * tex.width / tex.height + border : height;
            GameObject go = Decor(c, tex, wx, wy, face, 0f, elevation, width, height, null,
                "Picture Frame " + picture + (drop ? " (다가가면 떨어짐)" : ""));
            if (go == null) return null;
            var frame = go.AddComponent<PictureFrame>();
            S(frame, "picture", tex);
            S(frame, "frameStyle", (int)style);
            S(frame, "age", age);
            S(frame, "height", height);
            S(frame, "elevation", elevation);
            S(frame, "dropOnApproach", drop);
            return frame;
        }

        #endregion

        #region 프린터

        // 원무과 접수대 서쪽 팔 옆, 바퀴 달린 프린터 받침 위의 도트 프린터. 플레이어가 1구역 문 앞에 가면 혼자 출력을 시작한다.
        // 나온 종이는 이송 요청서다. 출발지는 플레이어가 방금 빠져나온 후문 반입실이다.
        // 접수대 안쪽 선반(0.755m)은 앞판(1.08m)에 가려 홀에서 보이지 않아서, 받침(0.72m)에 올려 대기석 쪽을 보게 둔다.
        private static void ReceptionPrinter(Ctx c)
        {
            const float x = 22.45f, y = 7.3f, top = 0.72f;
            Transform g = Group(c, "Reception Printer (혼자 출력)", x, y, FaceS);
            Texture2D dark = PropTex("metal_dark"), side = PropTex("machine_side");
            Box(g, "Box_Stand", 0f, 0f, 0.55f, 0.45f, 0.1f, top - 0.1f, DarkC, T("printer_stand"), dark, dark, PropTex("metal_top"));
            for (int i = 0; i < 4; i++)
                Box(g, "Box_Wheel" + i, i % 2 == 0 ? -0.22f : 0.22f, i < 2 ? -0.17f : 0.17f, 0.05f, 0.08f, 0f, 0.1f, DarkC, dark, dark, dark, null);
            RaycastBox2D body = Box(g, "Box_Printer", 0f, -0.075f, 0.42f, 0.3f, top, 0.15f, MetalC, T("printer_front"), side, side,
                T("printer_top"));
            Solid(g, 0.55f, 0.45f);
            Carve(g.gameObject, 0.55f, 0.45f);

            // 종이는 다 나온 길이로 만들어 둔다. SelfPrinter가 처음에 숨기고, 출력하면서 배출구 쪽 끝을 붙인 채 늘린다.
            const float paperM = 0.22f, slot = 0.075f;
            Texture2D white = T("printout_edge");
            RaycastBox2D paper = Box(g, "Printout (이송 요청서)", 0f, slot + paperM * 0.5f, 0.21f, paperM, top + 0.004f, 0.004f, PaperC,
                white, white, white, T("printout_slip"));
            var record = paper.gameObject.AddComponent<RecordPickup>();
            S(record, "record", c.Records.Hospital.Slip);
            S(record, "reader", c.Reader);
            S(record, "prompt", "읽기");
            S(record, "reach", 1.4f);

            GameObject lamp = Lamp(c.Lights, x, y + 0.1f, 0.12f, 0.7f, false, false, name: "Reception Printer Lamp");
            var printer = g.gameObject.AddComponent<SelfPrinter>();
            S(printer, "body", body);
            S(printer, "idleFront", T("printer_front"));
            S(printer, "busyFront", T("printer_front_busy"));
            S(printer, "lamp", lamp);
            S(printer, "paper", paper);
            S(printer, "record", record);
            S(printer, "paperLength", paperM / Mpu);

            // 메인 홀에서 1구역 문(20,5) 앞으로 가면 출력이 시작된다.
            StoryCue cue = Cue(c, "Cue · 접수대 프린터", 20.5f, 6.5f, 3.0f, 1.0f, printer.Print);
            S(cue, "delay", 0.6f);
        }

        #endregion

        #region 전화

        // 꺾인 복도에서 아래로 도는 모퉁이 바로 안쪽 벽 전화. 모퉁이를 돌아 조금 내려가면 등 뒤에서 울린다.
        private static void WardPhone(Ctx c)
        {
            Texture2D idle = T("phone_wall_idle");
            GameObject go = Decor(c, idle, 22, -12, 'E', 0f, 0.45f, 0.15f, 0.24f, null, "Wall Phone (울리는 전화)");
            if (go == null) return;
            GameObject lamp = Lamp(c.Lights, 23.15f, -11.5f, 0.16f, 0.8f, false, false, name: "Wall Phone Lamp");
            var phone = go.AddComponent<RingingPhone>();
            S(phone, "lamp", lamp);
            S(phone, "wallLook", go.GetComponent<RaycastWallDecoration2D>());
            S(phone, "idleTexture", idle);
            S(phone, "ringingTexture", T("phone_wall_ring"));
            S(phone, "ringCount", 6);
            S(phone, "ringNoise", 5f);
            S(phone, "reach", 1.3f);
            Cue(c, "Cue · 병실 복도 전화벨", 23.5f, -9.7f, 1.0f, 0.4f, phone.Ring);
        }

        #endregion

        #region 들것과 휠체어

        private static HandModule Hand(Ctx c)
        {
            GameObject hand = Find(c.Scene, HandPath);
            return hand != null ? hand.GetComponent<HandModule>() : null;
        }

        // 102호 문을 가로로 막은 들것. 서쪽 끝 손잡이를 잡고 F를 누르고 있으면 손의 피로 동쪽 벽 옆까지 민다.
        // 102호 안에는 혈액팩이 하나 있다.
        private static void StretcherBarricade(Ctx c)
        {
            GameObject stretcher = F(c, RaycastPropKind.Stretcher, 10.5f, -10.83f, FaceE, "Stretcher (102호 막음, 밀 수 있음)");
            var push = stretcher.AddComponent<HandPushable>();
            S(push, "style", 0);
            S(push, "hand", Hand(c));
            S(push, "parkPoint", Point(c.Points, "Park · 102호 들것", 11.62f, -10.83f, FaceE));
            S(push, "speed", 0.4f);
            BloodPack(c, 10.62f, -12.62f, 0f, 20f);
        }

        // 모든 휠체어: 앞에서 F를 한 번 누르면 미는 쪽으로 한 칸 굴러간다.
        // 정원 복도 아래 휠체어 뒤 낮은 벽에는 낙서가 있다. 휠체어를 옆으로 밀어야 보인다.
        private static void PushableWheelchairs(Ctx c)
        {
            HandModule hand = Hand(c);
            int count = 0;
            foreach (Transform t in c.Props)
            {
                if (!t.name.StartsWith("Wheelchair")) continue;
                var push = t.gameObject.AddComponent<HandPushable>();
                S(push, "style", 1);
                S(push, "hand", hand);
                S(push, "shoveDistance", 1f);
                // 들것보다 가볍다: 빨리 구르고 같은 거리에 피를 덜 쓴다.
                S(push, "speed", 0.9f);
                S(push, "bloodPerUnit", 8f);
                count++;
            }
            if (count == 0) Report.AppendLine("밀 수 있는 휠체어가 없다 (Wheelchair 이름 확인)");
            Decor(c, T("scrawl_quiet"), 16, 5, 'N', 0.2f, 0.03f, 0.27f, 0.105f, null, "Scrawl (휠체어 뒤 낙서)");
        }

        #endregion

        #region 그림

        private static void GimmickArt()
        {
            // ── 액자 그림 셋 (테두리 없이 그림만. 테두리와 속지는 PictureFrame이 두른다) ──
            var p = new PixelCanvas(84, 60, 7801);
            for (int y = 0; y < 60; y++)
            {
                float k = y / 59f;
                p.Rect(0, y, 84, 1, y > 26 ? Color32.Lerp(Rgb(176, 196, 206), Rgb(112, 146, 176), (k - 0.45f) / 0.55f) : Rgb(60, 92, 112));
            }
            for (int x = 0; x < 84; x++)
            {
                int peak = 27 + (int)(Mathf.Abs(Mathf.Sin(x * 0.075f + 0.4f)) * 17 + Mathf.Sin(x * 0.31f) * 2.5f);
                p.Rect(x, 26, 1, peak - 26, Rgb(78, 94, 98));
                if (peak > 37) p.Rect(x, peak - 4, 1, 4, Rgb(224, 226, 228));
                // 호수에 비친 산
                int mirror = Mathf.Max(0, (peak - 26) / 2);
                p.RectBlend(x, 26 - mirror, 1, mirror, Rgb(70, 86, 92), 0.45f);
            }
            for (int i = 0; i < 18; i++) p.RectBlend(p.Rand(2, 70), p.Rand(10, 24), p.Rand(4, 12), 1, Rgb(150, 176, 190), 0.5f);
            p.Rect(0, 0, 84, 8, Rgb(66, 84, 52));
            for (int i = 0; i < 26; i++) p.Rect(p.Rand(0, 84), p.Rand(5, 11), 1, p.Rand(2, 5), Rgb(48, 66, 40));
            p.Noise(0.04f);
            Save(p, "pic_lake");

            p = new PixelCanvas(60, 72, 7802);
            p.Fill(Rgb(92, 84, 70));
            p.VGradient(0.75f, 1.05f);
            p.Rect(0, 0, 60, 16, Rgb(120, 86, 58));
            p.Rect(0, 15, 60, 1, Rgb(150, 112, 76));
            p.Rect(23, 14, 14, 20, Rgb(96, 124, 134));
            p.Rect(21, 32, 18, 3, Rgb(116, 144, 152));
            p.Rect(25, 16, 3, 15, Rgb(140, 170, 176));
            for (int i = 0; i < 9; i++)
            {
                int fx = 12 + p.Rand(0, 36), fy = 40 + p.Rand(0, 24);
                p.Line(30, 33, fx, fy, Rgb(64, 92, 50));
                Color32 petal = Pick(p, new[] { Rgb(196, 70, 70), Rgb(226, 196, 92), Rgb(206, 126, 150), Rgb(236, 234, 222) });
                p.Disc(fx, fy, 3.6f, petal);
                p.Disc(fx + 0.6f, fy + 0.6f, 1.3f, Tint(petal, 0.7f));
            }
            p.Disc(44, 14, 2.5f, Rgb(170, 60, 50));
            p.Noise(0.04f);
            Save(p, "pic_flowers");

            // 직원 단체 사진: 병원 현관 앞에 흰 가운 여섯. 맨 오른쪽 얼굴만 볼펜으로 지워져 있다.
            p = new PixelCanvas(84, 58, 7803);
            p.Fill(Rgb(170, 172, 168));
            p.Rect(0, 0, 84, 14, Rgb(120, 118, 112));
            p.Rect(6, 22, 72, 36, Rgb(196, 194, 184));
            for (int wx = 10; wx < 76; wx += 11) p.Rect(wx, 40, 7, 10, Rgb(96, 108, 116));
            p.Rect(36, 14, 12, 18, Rgb(70, 78, 84));
            p.Rect(4, 54, 76, 4, Rgb(150, 150, 142));
            for (int i = 0; i < 6; i++)
            {
                int cx = 9 + i * 13 + p.Rand(-1, 2);
                bool back = i % 2 == 1;
                int baseY = back ? 12 : 6;
                p.Rect(cx - 5, baseY, 10, 20, Rgb(226, 226, 218));
                p.Rect(cx - 1, baseY + 12, 2, 8, Rgb(120, 130, 140));
                p.Rect(cx - 5, baseY - 6, 4, 6, Rgb(60, 60, 64));
                p.Rect(cx + 1, baseY - 6, 4, 6, Rgb(60, 60, 64));
                p.Disc(cx, baseY + 25, 4.2f, Rgb(206, 180, 156));
                p.Rect(cx - 4, baseY + 27, 8, 3, Rgb(52, 44, 40));
                if (i < 5) continue;
                for (int s = 0; s < 14; s++)
                    p.Line(cx - 5 + p.Rand(0, 3), baseY + 21 + p.Rand(0, 3), cx + 3 + p.Rand(0, 3), baseY + 27 + p.Rand(0, 3), Rgb(30, 32, 70), 0.85f);
            }
            p.Noise(0.06f);
            p.Scratches(5, 0.25f);
            Save(p, "pic_staff");

            // ── 접수대 프린터: 앞면(배출구, 램프 꺼짐/켜짐), 윗면 ──
            for (int busy = 0; busy < 2; busy++)
            {
                p = new PixelCanvas(36, 14, 7804);
                p.Fill(Rgb(198, 194, 180));
                p.Mottle(0.04f, 4);
                p.Rect(0, 0, 36, 2, Rgb(150, 146, 134));
                p.Rect(4, 6, 24, 2, Rgb(40, 40, 42));
                p.Rect(4, 8, 24, 1, Rgb(120, 118, 110));
                p.Rect(30, 9, 3, 2, busy == 1 ? Rgb(110, 255, 130) : Rgb(46, 70, 50));
                p.Rect(30, 5, 3, 2, Rgb(150, 146, 134));
                p.Bevel(0, 0, 36, 14);
                Save(p, busy == 1 ? "printer_front_busy" : "printer_front");
            }
            p = new PixelCanvas(36, 30, 7805);
            p.Fill(Rgb(188, 184, 170));
            p.Mottle(0.04f, 4);
            p.Rect(3, 3, 30, 15, Rgb(120, 126, 128));
            p.RectBlend(3, 3, 30, 15, Rgb(220, 224, 226), 0.3f);
            p.Rect(4, 22, 28, 2, Rgb(46, 46, 48));
            p.Rect(4, 26, 28, 2, Rgb(150, 146, 134));
            Save(p, "printer_top");
            // 받침 앞면: 위는 서랍, 아래 트인 칸에 접힌 연속 용지 묶음
            p = new PixelCanvas(40, 44, 7809);
            p.Fill(Rgb(62, 66, 68));
            p.Mottle(0.05f, 4);
            p.Rect(3, 32, 34, 9, Rgb(84, 90, 92));
            p.Rect(16, 36, 8, 2, Rgb(150, 154, 152));
            p.Rect(3, 3, 34, 26, Rgb(24, 26, 28));
            for (int y = 4; y < 18; y += 2)
            {
                p.Rect(6, y, 28, 2, Rgb(214, 212, 202));
                p.Rect(6, y, 28, 1, Rgb(186, 184, 174));
            }
            p.Rect(8, 4, 1, 14, Rgb(160, 158, 150));
            p.Rect(31, 4, 1, 14, Rgb(160, 158, 150));
            p.Frame(0, 0, 40, 44, Rgb(40, 42, 44));
            Save(p, "printer_stand");

            // ── 연속 용지 출력물: 양옆에 급지 구멍, 점으로 찍힌 글줄 ──
            p = new PixelCanvas(22, 30, 7806);
            p.Fill(Rgb(226, 224, 214));
            for (int y = 2; y < 30; y += 4)
            {
                p.Disc(1.5f, y, 0.9f, Rgb(140, 138, 130));
                p.Disc(20.5f, y, 0.9f, Rgb(140, 138, 130));
            }
            p.Rect(3, 0, 1, 30, Rgb(204, 202, 192));
            p.Rect(18, 0, 1, 30, Rgb(204, 202, 192));
            p.Rect(5, 25, 12, 2, Rgb(70, 70, 76));
            for (int line = 0; line < 9; line++)
            {
                int y = 21 - line * 2 - (line > 5 ? 1 : 0);
                int length = line == 1 ? 2 : p.Rand(5, 12);
                for (int x = 5; x < 5 + length; x++)
                    if (p.Rand(0, 5) > 0) p.Set(x, y, Rgb(74, 74, 82));
            }
            Save(p, "printout_slip");
            p = new PixelCanvas(4, 4, 7807);
            p.Fill(Rgb(222, 220, 208));
            Save(p, "printout_edge");

            // ── 벽 전화: 원래 그림에 벨 램프를 단다 ──
            for (int ring = 0; ring < 2; ring++)
            {
                p = new PixelCanvas(20, 32, 7505);
                p.Fill(Clear);
                p.Rect(2, 0, 16, 30, Rgb(200, 196, 184));
                p.Rect(5, 22, 10, 6, Rgb(60, 62, 62));
                for (int i = 0; i < 9; i++) p.Rect(5 + i % 3 * 4, 6 + i / 3 * 4, 2, 2, Rgb(90, 92, 90));
                p.Line(1, 28, 0, 10, Rgb(40, 40, 40));
                p.Rect(14, 18, 3, 3, Rgb(70, 66, 62));
                p.Rect(15, 19, 1, 1, ring == 1 ? Rgb(255, 70, 50) : Rgb(96, 40, 36));
                if (ring == 1)
                {
                    p.Blend(14, 19, Rgb(255, 90, 70), 0.8f);
                    p.Blend(16, 19, Rgb(255, 90, 70), 0.8f);
                    p.Blend(15, 18, Rgb(255, 90, 70), 0.8f);
                    p.Blend(15, 20, Rgb(255, 90, 70), 0.8f);
                }
                Save(p, ring == 1 ? "phone_wall_ring" : "phone_wall_idle");
            }

            // ── 휠체어 뒤 낮은 벽 낙서: 앉은 키 높이에 연필로 꾹꾹 눌러 썼다 ──
            p = new PixelCanvas(84, 33, 7808);
            p.Fill(Clear);
            HangulText.Draw(p, 3, 18, "소리 내지 마", Rgb(58, 54, 60), 0.85f, 1, 1);
            HangulText.Draw(p, 14, 4, "듣고 온다", Rgb(58, 54, 60), 0.85f, 1, 1);
            p.Line(10, 2, 68, 1, Rgb(58, 54, 60), 0.5f);
            Save(p, "scrawl_quiet");
        }

        #endregion
    }
}
