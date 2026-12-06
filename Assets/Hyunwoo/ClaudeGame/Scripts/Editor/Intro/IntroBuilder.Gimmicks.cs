using Hyunwoo._Scripts.RenderObjects;
using Hyunwoo.HumanBodySystem;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 움직이는 병원 소품: 그림을 바꿀 수 있는 액자(둘은 다가가면 떨어진다), 혼자 출력하는 접수대 프린터,
    // 갑자기 울리는 병실 복도 벽 전화, 102호 문을 막은 들것(손으로 밀어 치운다). 휠체어는 2026-12-04부터 밀 수 없다.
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
            WheelchairScrawl(c);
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

        // 문 걸쇠·빗장은 손힘으로 푼다 (2026-12-04). 손에 피가 15 이상 있어야 풀리고, 풀면 10이 빠진다.
        // 모자라면 무거운 철문과 같은 말("손에 혈액량이 부족합니다")이 뜬다.
        private static void NeedsHand(Ctx c, UseSpot spot)
        {
            HandModule hand = Hand(c);
            if (hand == null)
            {
                Report.AppendLine("손(" + HandPath + ")을 못 찾아 " + spot.name + "은 손 없이 풀린다.");
                return;
            }
            S(spot, "hand", hand);
            S(spot, "needHandBlood", 15f);
            S(spot, "handBloodCost", 10f);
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

        // 휠체어는 2026-12-04부터 밀 수 없다 (세워 둔 소품). 정원 복도 아래 휠체어 뒤 낮은 벽의 낙서는
        // 예전에는 휠체어를 밀어야 보였는데, 이제 휠체어를 한쪽으로 비켜 세워 처음부터 조금 보인다.
        private static void WheelchairScrawl(Ctx c)
        {
            Decor(c, T("scrawl_quiet"), 16, 5, 'N', 0.2f, 0.03f, 0.27f, 0.105f, null, "Scrawl (휠체어 뒤 낙서)");
        }

        #endregion

        #region 그림

        private static void GimmickArt()
        {
            // ── 액자 그림 셋: 바랜 인화 사진 (IntroBuilder.PhotoKit.cs). 테두리와 속지는 PictureFrame이 두른다 ──
            PhotoPictures();
            PixelCanvas p;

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
