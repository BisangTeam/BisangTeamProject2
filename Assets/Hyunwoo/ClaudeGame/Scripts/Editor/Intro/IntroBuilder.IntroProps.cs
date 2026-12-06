using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 2026-12-05 도입부 손질에서 더한 소품과 그 그림: 물품 창고의 택배 상자 더미, 직원 휴게실 냉장고와 메모,
    // 글자 없는 코르크 게시판(직원 전용 복도), 직원 휴가 일정표를 꽂은 게시판(관리실), 벽에 붙여 읽는 기록물.
    // 그림 방침대로 상자·냉장고는 RaycastBox2D 입체이고, 겉면은 모두 사진 결(PhotoSurface) 위에 그렸다.
    public static partial class IntroBuilder
    {
        private static readonly Color32 Kraft = new(170, 128, 82, 255);

        #region 그림

        private static void IntroPropArt()
        {
            ParcelArt();
            FridgeArt();
            CorkBoardArt();
        }

        // 택배 상자: 골판지 사진 결, 가운데 테이프, 위 날개 접힌 홈. 앞면에만 흰 송장(바코드 줄, 글자 없음).
        private static void ParcelArt()
        {
            for (int v = 0; v < 2; v++)
            {
                bool front = v == 0;
                PixelCanvas p = PhotoSurface(64, 48, Mat.Card, Kraft, 7801 + v, 0.7f, 0.3f);
                ShadeRect(p, 0, 41, 64, 1, 0.8f);
                ShadeRect(p, 0, 40, 64, 1, 1.06f);
                Tape(p, 28, 0, 8, 48, true);
                if (front)
                {
                    PhotoRect(p, 40, 22, 20, 15, Mat.Card, new Color32(228, 226, 216, 255), 7805, 0.25f);
                    var bars = new System.Random(7806);
                    for (int x = 42; x < 58; x++)
                        if (bars.NextDouble() < 0.55)
                            for (int y = 24; y < 30; y++) p.Blend(x, y, new Color32(60, 60, 58, 255), 0.8f);
                    for (int row = 0; row < 2; row++)
                    for (int x = 42; x < 42 + 10 + row * 4; x++) p.Blend(x, 32 + row * 2, new Color32(96, 94, 90, 255), 0.45f);
                    Relief(p, 40, 22, 20, 15, false, 0.1f);
                }
                for (int i = 0; i < 2; i++) p.Stain(p.Rand(6, 58), p.Rand(4, 30), p.Rand(3, 7), new Color32(120, 90, 60, 255), 0.18f);
                GrimeUp(p, 0.18f, 0.3f);
                Soften(p, 0.25f);
                SaveRaw(p, front ? "parcel_front" : "parcel_side");
            }

            // 윗면: 날개 두 장이 맞닿은 줄과 그 위를 가로지르는 테이프
            PixelCanvas top = PhotoSurface(64, 48, Mat.Card, new Color32(178, 136, 90, 255), 7803, 0.65f, 0.3f);
            ShadeRect(top, 0, 24, 64, 1, 0.62f);
            Tape(top, 0, 20, 64, 9, false);
            top.Stain(top.Rand(8, 56), top.Rand(6, 16), 6f, new Color32(130, 100, 66, 255), 0.15f);
            Soften(top, 0.25f);
            SaveRaw(top, "parcel_top");
        }

        // 갈색 포장 테이프: 반쯤 비치고, 길이 방향으로 빛 받는 줄이 하나 있다.
        private static void Tape(PixelCanvas p, int x, int y, int w, int h, bool vertical)
        {
            var tape = new Color32(196, 164, 112, 255);
            for (int j = y; j < y + h; j++)
            for (int i = x; i < x + w; i++)
            {
                if (!p.Inside(i, j)) continue;
                p.Blend(i, j, tape, 0.6f);
                int across = vertical ? i - x : j - y;
                if (across == 2) p.Scale(i, j, 1.12f);
                if (across == 0 || across == (vertical ? w : h) - 1) p.Scale(i, j, 0.9f);
            }
        }

        // 냉장고: 흰 법랑 앞면(위 냉동칸·아래 냉장칸, 사이 틈, 문 둘레 패킹 턱, 아래 통풍 그릴), 옆면, 윗면, 손잡이, 메모 종이.
        private static void FridgeArt()
        {
            const int w = 48, h = 128, seam = 92; // 1.78m 가운데 위 0.5m가 냉동칸
            PixelCanvas front = PhotoSurface(w, h, Mat.Paint, new Color32(210, 208, 200, 255), 7811, 0.35f, 0.15f);
            ShadeRect(front, 0, seam, w, 1, 0.55f);
            ShadeRect(front, 0, seam - 1, w, 1, 1.05f);
            Relief(front, 1, seam + 1, w - 2, h - seam - 2, false, 0.08f);
            Relief(front, 1, 7, w - 2, seam - 8, false, 0.08f);
            PhotoRect(front, 0, 0, w, 6, Mat.Metal, new Color32(66, 68, 68, 255), 7812, 0.5f);
            for (int x = 3; x < w - 3; x += 3) ShadeRect(front, x, 1, 1, 4, 0.62f);
            front.Stain(40f, seam - 22f, 5f, new Color32(150, 146, 136, 255), 0.18f);
            front.Stain(40f, seam + 14f, 4f, new Color32(150, 146, 136, 255), 0.15f);
            GrimeUp(front, 0.2f, 0.22f);
            Soften(front, 0.2f);
            SaveRaw(front, "fridge_front");

            PixelCanvas side = PhotoSurface(w, h, Mat.Paint, new Color32(196, 194, 186, 255), 7813, 0.35f, 0.15f);
            ShadeRect(side, 0, 0, 3, h, 0.85f);
            GrimeUp(side, 0.24f, 0.25f);
            Soften(side, 0.2f);
            SaveRaw(side, "fridge_side");

            PixelCanvas top = PhotoSurface(w, w, Mat.Paint, new Color32(186, 182, 172, 255), 7814, 0.5f, 0.2f);
            for (int i = 0; i < 3; i++) top.Stain(top.Rand(8, 40), top.Rand(8, 40), top.Rand(5, 10), new Color32(150, 140, 120, 255), 0.2f);
            SaveRaw(top, "fridge_top");

            PixelCanvas handle = PhotoSurface(8, 32, Mat.Plastic, new Color32(180, 182, 180, 255), 7815, 0.4f, 0.1f);
            CylinderShade(handle, 0, 8, 0, 32, 0.7f);
            SaveRaw(handle, "fridge_handle");

            // 냉장고 메모: 누런 메모지에 볼펜으로 휘갈긴 세 줄(읽히는 글자는 아니다, 읽으면 기록물이 열린다)과 빨간 자석
            PixelCanvas memo = PhotoSurface(24, 28, Mat.Card, new Color32(232, 222, 162, 255), 7816, 0.25f, 0.1f);
            var pen = new Color32(58, 66, 118, 255);
            var rng = new System.Random(7817);
            for (int row = 0; row < 3; row++)
            {
                int y0 = 18 - row * 5, x1 = row == 2 ? 13 : 20;
                for (int x = 3; x < x1; x++)
                {
                    if (rng.NextDouble() < 0.18) continue;
                    memo.Blend(x, y0 + (rng.NextDouble() < 0.35 ? 1 : 0), pen, 0.7f);
                }
            }
            PhotoRect(memo, 9, 23, 6, 4, Mat.Plastic, new Color32(170, 52, 44, 255), 7818, 0.3f);
            Relief(memo, 9, 23, 6, 4, false, 0.15f);
            Relief(memo, 0, 0, 24, 28, false, 0.08f);
            SaveRaw(memo, "memo_fridge");
        }

        // 코르크 게시판 둘. 종이에는 글자 없이 옅은 인쇄 줄만 있다 (2026-12-05: 작은 글자가 깨져 '세선', '혈액팩'처럼 읽혀 뺐다).
        private static void CorkBoardArt()
        {
            var white = new Color32(222, 220, 210, 255);
            var yellow = new Color32(226, 210, 120, 255);
            Color32 red = new(176, 52, 44, 255), blue = new(52, 82, 150, 255), green = new(60, 120, 70, 255);

            // 직원 전용 복도: 공지·근무표·면회 안내 따위가 꽂혀 있던 판
            PixelCanvas p = CorkBoard(120, 88, 7821);
            PinnedSheet(p, 8, 42, 34, 36, white, 7822, red);
            PinnedSheet(p, 48, 48, 28, 30, yellow, 7823, blue);
            PinnedSheet(p, 82, 38, 28, 42, white, 7824, red);
            PinnedSheet(p, 14, 8, 40, 30, white, 7825, green);
            PinnedSheet(p, 64, 7, 34, 26, white, 7826, red);
            SaveRaw(p, "board_cork_plain");

            // 관리실: 가운데 큰 종이가 직원 휴가 일정표 (F로 읽는다). 줄 친 표 모양만 보인다.
            p = CorkBoard(108, 78, 7831);
            PinnedSheet(p, 12, 10, 46, 58, white, 7832, red, table: true);
            PinnedSheet(p, 66, 44, 22, 22, yellow, 7833, blue);
            PinnedSheet(p, 68, 10, 30, 28, white, 7834, green);
            SaveRaw(p, "board_cork_leave");
        }

        private static PixelCanvas CorkBoard(int w, int h, int seed)
        {
            PixelCanvas p = PhotoSurface(w, h, Mat.Card, new Color32(158, 114, 70, 255), seed, 1.0f, 0.35f);
            var frame = new Color32(116, 84, 54, 255);
            PhotoRect(p, 0, 0, w, 4, Mat.Wood, frame, seed + 1, 0.8f);
            PhotoRect(p, 0, h - 4, w, 4, Mat.Wood, frame, seed + 2, 0.8f);
            PhotoRect(p, 0, 0, 4, h, Mat.Wood, frame, seed + 3, 0.8f);
            PhotoRect(p, w - 4, 0, 4, h, Mat.Wood, frame, seed + 4, 0.8f);
            Relief(p, 0, 0, w, h, false, 0.12f);
            Relief(p, 4, 4, w - 8, h - 8, true, 0.1f);
            return p;
        }

        // 핀으로 꽂은 종이 한 장: 아래 오른쪽으로 그늘, 옅은 인쇄 줄(table이면 칸 줄), 위 가운데 압정.
        private static void PinnedSheet(PixelCanvas p, int x, int y, int w, int h, Color32 paper, int seed, Color32 pin, bool table = false)
        {
            ShadeRect(p, x + 1, y - 1, w, h, 0.7f);
            PhotoRect(p, x, y, w, h, Mat.Card, paper, seed, 0.22f);
            Relief(p, x, y, w, h, false, 0.08f);
            var ink = new Color32(96, 94, 90, 255);
            var rng = new System.Random(seed);
            if (table)
            {
                for (int ly = y + h - 9; ly > y + 3; ly -= 6)
                for (int lx = x + 3; lx < x + w - 3; lx++) p.Blend(lx, ly, ink, 0.3f);
                for (int ly = y + 4; ly < y + h - 8; ly++) p.Blend(x + 15, ly, ink, 0.3f);
                for (int lx = x + 5; lx < x + w - 10; lx++) p.Blend(lx, y + h - 5, ink, 0.4f);
            }
            else
            {
                for (int ly = y + h - 6; ly > y + 3; ly -= 3)
                {
                    int len = rng.Next(w / 3, w - 6);
                    for (int lx = x + 3; lx < x + 3 + len; lx++) p.Blend(lx, ly, ink, 0.28f);
                }
            }
            int px = x + w / 2 - 1, py = y + h - 3;
            p.Rect(px, py, 2, 2, pin);
            p.Scale(px, py + 1, 1.25f);
        }

        #endregion

        #region 소품

        // 택배 상자 세 개를 엇갈려 쌓은 짐. 맨 위 높이(m)를 돌려준다 (기록물을 올린다).
        private static float ParcelStack(Ctx c, float x, float y, float face, string name)
        {
            Transform g = Group(c, name, x, y, face);
            Texture2D front = T("parcel_front"), side = T("parcel_side"), top = T("parcel_top");
            (float w, float l, float h, float dx, float dy, float turn)[] boxes =
            {
                (0.6f, 0.45f, 0.42f, 0f, 0f, 0f),
                (0.48f, 0.38f, 0.34f, -0.03f, 0.02f, -7f),
                (0.36f, 0.28f, 0.26f, 0.02f, -0.01f, 10f)
            };
            float bottom = 0f;
            for (int i = 0; i < boxes.Length; i++)
            {
                var b = boxes[i];
                RaycastBox2D box = Box(g, "Box_Parcel" + (i + 1), b.dx, b.dy, b.w, b.l, bottom, b.h, TileC, front, side, side, top);
                box.transform.localRotation = Quaternion.Euler(0f, 0f, b.turn);
                bottom += b.h;
            }
            Solid(g, 0.62f, 0.48f);
            return bottom;
        }

        // 2도어 냉장고 (0.68 × 0.66 × 1.78m). 오른쪽에 세로 손잡이 둘, 아래 냉장칸 문에 자석으로 붙인 메모(기록물).
        private static Transform Fridge(Ctx c, float x, float y, float face, RecordLinkSO memo)
        {
            Transform g = Group(c, "Fridge (냉장고)", x, y, face);
            Texture2D side = T("fridge_side"), handle = T("fridge_handle");
            Box(g, "Box_Body", 0f, 0f, 0.68f, 0.66f, 0f, 1.78f, PaperC, T("fridge_front"), side, side, T("fridge_top"));
            Box(g, "Box_Handle (냉동칸)", 0.27f, 0.35f, 0.03f, 0.04f, 1.36f, 0.3f, MetalC, handle, handle, handle, handle);
            Box(g, "Box_Handle (냉장칸)", 0.27f, 0.35f, 0.03f, 0.04f, 0.78f, 0.42f, MetalC, handle, handle, handle, handle);
            Texture2D note = T("memo_fridge");
            RaycastBox2D paper = Box(g, "Memo (직원 휴게실 메모)", -0.12f, 0.333f, 0.11f, 0.004f, 1.04f, 0.13f, PaperC, note, note, note, note);
            var pickup = paper.gameObject.AddComponent<RecordPickup>();
            S(pickup, "record", memo);
            S(pickup, "reader", c.Reader);
            S(pickup, "prompt", "읽기");
            S(pickup, "reach", 1.3f);
            Solid(g, 0.68f, 0.66f);
            return g;
        }

        // 벽에 붙여 읽는 기록물 (안내문, 게시판). 그림 비율대로 붙이고, 바라볼 점은 벽면에서 방 쪽으로 조금 띄운다.
        private static RecordPickup WallRecord(Ctx c, RecordLinkSO record, Texture2D tex, int wx, int wy, char face, float along,
            float elevation, float height, string name)
        {
            float width = tex != null && tex.height > 0 ? height * tex.width / tex.height : height;
            GameObject go = Decor(c, tex, wx, wy, face, along, elevation, width, height, c.Paper, name);
            if (go == null) return null;
            var pickup = go.AddComponent<RecordPickup>();
            S(pickup, "record", record);
            S(pickup, "reader", c.Reader);
            S(pickup, "prompt", "읽기");
            S(pickup, "reach", 1.4f);
            S(pickup, "focusOffset", new Vector2(0f, 0.06f));
            return pickup;
        }

        #endregion
    }
}
