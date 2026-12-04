using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 2구역(검사·처치부) 그림. 평면은 IntroBuilder.Zone2Map.cs, 소품은 IntroBuilder.Zone2*.cs.
    // 그림 방침(실사 로우폴리, 저장소 맨 위 AGENTS.md):
    //  · 벽은 사진 결을 깐다. 수술부는 연녹색 타일(wall_or), 증축 구역은 거푸집 자국이 남은 노출 콘크리트(wall_annex).
    //  · 큰 장비(MRI·CT·멸균기·세척기)는 상자에 붙일 앞면 그림이다. 스테인리스는 금속 사진(Metal.png)을 줄여 쓴다.
    //  · 칠한 그림은 저장할 때 사진 마감(PhotoFinish)이 재질 결을 입힌다. 사진에서 바로 만든 그림은 Raw에 넣어 건너뛴다.
    //  · 빛나는 화면은 이름을 monitor_로 시작해 마감을 건너뛴다 (글자가 번지지 않게).
    public static partial class IntroBuilder
    {
        #region 벽 (BuildTiles에서 타일보다 먼저)

        private static void Zone2Surfaces()
        {
            OrTileWall();
            AnnexConcrete();
            ImportPending();
        }

        // 수술부 벽: 연녹색 유약 타일 (한 장 약 26 cm). 처치실 흰 타일(wall_tile)보다 깨끗하지만 아래쪽에 카트 자국과 물때가 있다.
        private static void OrTileWall()
        {
            PixelCanvas grain = Photo(ConcretePhoto, 64, 64, Rgb(170, 170, 160), new Rect(0.6f, 0.55f, 0.25f, 0.25f), 7901);
            float mean = 0f;
            foreach (Color32 g in grain.C) mean += g.r + g.g + g.b;
            mean = Mathf.Max(1f, mean / grain.C.Length);

            var p = new PixelCanvas(64, 64, 7901);
            var shade = new float[8, 8];
            for (int ty = 0; ty < 8; ty++)
            for (int tx = 0; tx < 8; tx++)
                shade[tx, ty] = 0.95f + p.Rand() * 0.08f;
            int chipX = p.Rand(0, 8), chipY = p.Rand(1, 4);
            for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                int tx = x / 8, ty = y / 8, lx = x % 8, ly = y % 8;
                Color32 g = grain.Get(x, y);
                float d = 1f + ((g.r + g.g + g.b) / mean - 1f) * 0.3f;
                float k = shade[tx, ty] * d;
                Color32 baseColor = ty == 0 ? Rgb(138, 158, 148) : Rgb(170, 190, 178); // 맨 아래 줄은 짙은 걸레받이 타일
                if (tx == chipX && ty == chipY && lx > 2 && ly > 3) baseColor = Rgb(150, 148, 136); // 모서리가 깨져 시멘트가 보인다
                else if (lx == 0 || ly == 0) baseColor = Rgb(146, 160, 150); // 줄눈
                else if (lx == 1 || ly == 7) k *= 1.04f;
                else if (lx == 7 || ly == 1) k *= 0.95f;
                float r = baseColor.r * k, gg = baseColor.g * k, b = baseColor.b * k;
                if (y < 14 && y > 7)
                {
                    // 걸레받이 위로 번진 물때
                    float t = (1f - (y - 8) / 6f) * 0.25f;
                    r = Mathf.Lerp(r, 132f, t);
                    gg = Mathf.Lerp(gg, 128f, t);
                    b = Mathf.Lerp(b, 104f, t);
                }
                p.Set(x, y, new Color32((byte)Mathf.Clamp(r, 0, 255), (byte)Mathf.Clamp(gg, 0, 255), (byte)Mathf.Clamp(b, 0, 255), 255));
            }
            // 카트가 긁고 지나간 가로 자국 (허리 높이 아래)
            for (int i = 0; i < 3; i++)
            {
                int y = p.Rand(14, 26), x = p.Rand(0, 40);
                for (int j = 0; j < p.Rand(10, 24); j++) BlendWrap(p, x + j, y + (j % 7 == 0 ? 1 : 0), Rgb(96, 102, 96), 0.35f);
            }
            for (int i = 0; i < 3; i++) StainWrap(p, p.Rand(0, 64), p.Rand(16, 60), p.Rand(3, 6), Rgb(150, 140, 106), 0.12f);
            PhotoFinish.Raw.Add("wall_or");
            Save(p, "wall_or", true);
        }

        // 증축 구역 벽: 마감하지 않은 콘크리트. 거푸집 판 이음(가로 한 줄, 칸 경계 세로 한 줄), 폼타이 구멍 넷, 구멍에서 흘러내린 녹,
        // 바닥에서 올라온 습기와 백화. 칸 경계가 판 이음이라 이어 붙인 자리가 드러나도 자연스럽다.
        private static void AnnexConcrete()
        {
            PixelCanvas p = Photo(ConcretePhoto, 64, 64, Rgb(128, 128, 122), new Rect(0.5f, 0.45f, 0.4f, 0.4f), 7911);
            Grade(p, 0.82f, 0.4f, new Color(0.95f, 0.98f, 1f));
            for (int i = 0; i < p.C.Length; i++) p.C[i].a = 255;
            Color32 joint = Rgb(70, 72, 70);
            // 위 판과 아래 판은 타설 때가 달라 밝기가 조금 다르다
            for (int y = 0; y < 31; y++)
            for (int x = 0; x < 64; x++) p.Scale(x, y, 0.95f);
            p.RectBlend(0, 31, 64, 1, joint, 0.55f);
            p.RectBlend(0, 32, 64, 1, Rgb(170, 170, 164), 0.25f);
            p.RectBlend(0, 0, 1, 64, joint, 0.45f);
            p.RectBlend(1, 0, 1, 64, Rgb(170, 170, 164), 0.2f);
            foreach (int hx in new[] { 15, 47 })
            foreach (int hy in new[] { 15, 47 })
            {
                p.Rect(hx, hy, 2, 2, Rgb(48, 48, 46));
                p.Blend(hx - 1, hy + 1, Rgb(160, 160, 152), 0.4f);
                if (p.Rand() < 0.7f) p.Drip(hx + p.Rand(0, 2), hy - 1, p.Rand(8, 18), RustC, 0.42f);
            }
            // 판 이음에서 흘러내린 백화 (흰 줄)
            for (int i = 0; i < 4; i++) p.Drip(p.Rand(3, 61), 30, p.Rand(6, 14), Rgb(190, 190, 182), 0.3f);
            // 바닥 쪽 습기
            for (int y = 0; y < 12; y++)
            for (int x = 0; x < 64; x++)
            {
                Color32 c = p.Get(x, y);
                float t = (1f - y / 12f) * 0.4f;
                p.Set(x, y, new Color32((byte)Mathf.Lerp(c.r, 58f, t), (byte)Mathf.Lerp(c.g, 62f, t), (byte)Mathf.Lerp(c.b, 54f, t), 255));
            }
            for (int i = 0; i < 4; i++) StainWrap(p, p.Rand(0, 64), p.Rand(20, 62), p.Rand(4, 8), Rgb(84, 82, 72), 0.16f);
            PhotoFinish.Raw.Add("wall_annex");
            Save(p, "wall_annex", true);
        }

        #endregion

        // BuildArt에서 부른다 (문·간판·장비 그림)
        private static void Zone2Art()
        {
            WindowWallArt();
            Zone2Doors3();
            Zone2Signs();
            Zone2Notices();
            Zone2Screens();
            Zone2Equipment();
        }

        #region 문

        private static void Zone2Doors3()
        {
            // 수술실 문: 연녹회색 철판 두 짝, 짝마다 네모난 투시창, 아래 스테인리스 발판, 손잡이 대신 미는 판
            PixelCanvas p = Leaf(5401, Rgb(178, 194, 184), 0.05f);
            p.Rect(31, 1, 2, 62, Rgb(120, 132, 126));
            PixelCanvas kick = Photo(MetalPhoto, 29, 13, Rgb(170, 172, 170), new Rect(0.1f, 0.2f, 0.5f, 0.2f), 5402);
            Grade(kick, 1.15f, 0.2f, new Color(0.98f, 1f, 1f));
            for (int leaf = 0; leaf < 2; leaf++)
            {
                int x0 = leaf == 0 ? 2 : 33;
                Paste(p, kick, x0, 2);
                p.Rect(x0, 15, 29, 1, Rgb(120, 126, 124));
                p.Rect(x0 + 8, 36, 13, 15, Rgb(38, 50, 54));
                p.Frame(x0 + 7, 35, 15, 17, Rgb(204, 208, 204));
                p.Line(x0 + 9, 38, x0 + 14, 49, Rgb(110, 138, 146), 0.35f);
                p.Rect(leaf == 0 ? 24 : 35, 24, 5, 9, Rgb(196, 198, 196));
                p.Frame(leaf == 0 ? 24 : 35, 24, 5, 9, Rgb(130, 134, 132));
            }
            p.Rect(1, 59, 62, 4, Rgb(124, 136, 130)); // 위 기밀 띠
            p.Noise(0.025f);
            Save(p, "door_or");

            // 증축 구역 철문: 금속 사진에 회녹색 녹막이 칠, 가장자리 리벳, 큰 레버 손잡이, 흘러내린 녹
            p = Photo(MetalPhoto, 64, 64, Rgb(96, 100, 96), null, 5403);
            Grade(p, 0.78f, 0.35f, new Color(0.95f, 1f, 0.97f));
            for (int i = 0; i < p.C.Length; i++) p.C[i].a = 255;
            p.RectBlend(2, 2, 60, 60, Rgb(84, 96, 88), 0.55f);
            for (int i = 0; i < 6; i++) p.Stain(p.Rand(6, 58), p.Rand(4, 60), p.Rand(2, 5), Rgb(120, 112, 98), 0.45f); // 칠이 벗겨진 자리
            p.Frame(0, 0, 64, 64, SteelD);
            p.Frame(1, 1, 62, 62, Rgb(64, 70, 66));
            for (int y = 6; y < 60; y += 9)
            {
                p.Set(4, y, SteelL);
                p.Set(59, y, SteelL);
                p.Set(4, y - 1, SteelD);
                p.Set(59, y - 1, SteelD);
            }
            p.Bevel(8, 8, 48, 48, 1.06f, 0.86f);
            p.Rect(44, 30, 14, 3, Rgb(150, 152, 146)); // 레버
            p.Rect(44, 29, 14, 1, SteelD);
            p.Rect(43, 26, 5, 10, Rgb(70, 74, 70)); // 받침판
            p.Rect(45, 20, 2, 3, Rgb(30, 30, 30)); // 열쇠 구멍
            for (int i = 0; i < 7; i++) p.Drip(p.Rand(4, 60), p.Rand(36, 62), p.Rand(10, 26), RustC, 0.38f);
            p.Scratches(12, 0.22f);
            p.Noise(0.03f);
            PhotoFinish.Raw.Add("door_steel");
            Save(p, "door_steel");
        }

        #endregion

        #region 간판

        private static void Zone2Signs()
        {
            // 01 검사 대기·접수
            Plate("sign_exam_wing", "검사·처치부", SignBlue, White, 1);
            Plate("sign_exam_wing_big", "검사·처치부", SignBlue, White, 2);
            Plate("sign_exam_desk", "검사 접수", Cream, SignBlue, 1);
            Plate("sign_exam_wait", "검사 대기실", Cream, SignBlue, 1);
            Plate("sign_to_imaging", "영상의학과 ↑", Cream, SignBlue, 1);
            Plate("sign_to_recovery", "회복실 →", Cream, SignGreen, 1);
            Plate("sign_desk_staff", "접수 직원실", Cream, Ink, 1);

            // 02 영상의학
            Plate("sign_imaging", "영상의학과", SignBlue, White, 1);
            Plate("sign_mri", "MRI 검사실", Cream, Ink, 1);
            Plate("sign_ct", "CT 검사실", Cream, Ink, 1);
            Plate("sign_img_prep", "영상 검사 준비실", Cream, Ink, 1);
            Plate("sign_img_ctrl", "영상 조종실", Cream, Ink, 1);
            Plate("sign_mri_warn", "강한 자기장 · 금속 반입 금지", SignRed, White, 1);

            // 03 회복실 · 05 관제실
            Plate("sign_recovery2", "중앙 회복실", Cream, SignGreen, 1);
            Plate("sign_hub", "중앙 수술 관제실", Night, White, 1);
            Plate("sign_hub_staff", "관제 요원 외 출입 금지", SignRed, White, 1);

            // 04 수술부
            Plate("sign_surgery", "수술부", SignGreen, White, 1);
            Plate("sign_surgery_big", "수술부", SignGreen, White, 2);
            for (int i = 1; i <= 3; i++) Plate("sign_or" + i, "수술실 " + i, Cream, SignGreen, 1);
            Plate("sign_or_inuse", "수술 중", SignRed, White, 1);
            Plate("sign_preop", "수술 전 대기실", Cream, SignGreen, 1);
            Plate("sign_scrub", "손 세척실", Cream, SignGreen, 1);
            Plate("sign_anesth", "마취 준비실", Cream, SignGreen, 1);
            Plate("sign_gallery", "참관실", Cream, SignGreen, 1);
            Plate("sign_or_store", "수술 장비 보관실", Cream, Ink, 1);
            Plate("sign_staff_corr2", "의료진 전용 복도", SignGreen, White, 1);
            Plate("sign_patient_corr", "환자 이송 복도", Night, Amber, 1);

            // 06 의료진 사무
            Plate("sign_doctors", "의료진 구역", Night, White, 1);
            Plate("sign_chief", "외과 과장실", Cream, Ink, 1);
            Plate("sign_office2", "공동 사무실", Cream, Ink, 1);
            Plate("sign_meeting2", "회의실", Cream, Ink, 1);
            Plate("sign_lounge", "의료진 휴게실", Cream, Ink, 1);

            // 07 기록 보관소
            Plate("sign_archive3", "의료 기록 보관소", Night, White, 1);
            string[] rows = { "가", "나", "다", "라", "마" };
            for (int i = 0; i < rows.Length; i++) Plate("sign_row_" + i, rows[i] + " 열", Cream, Ink, 1);

            // 08 멸균·물류
            Plate("sign_wash3", "세척실", Cream, Ink, 1);
            Plate("sign_steril", "중앙 멸균실", Cream, Ink, 1);
            Plate("sign_logistics", "물류 이송 통로", Night, Amber, 1);
            Plate("sign_machine", "기계실", Night, White, 1);
            Plate("sign_steam_warn", "증기 · 화상 주의", SignRed, White, 1);

            // 09 증축 구역
            Plate("sign_annex", "증축 구역", Night, Amber, 1);
            Plate("sign_annex_warn", "허가자 외 출입 금지 · 출입 기록", SignRed, White, 1);
            Plate("sign_restricted", "제한 구역", SignRed, White, 2);
            Plate("sign_annex_ctrl", "관제실", Night, Amber, 1);
            Plate("sign_b2_direct", "B2 직통", Night, Amber, 2);
        }

        #endregion

        #region 안내문

        private static void Zone2Notices()
        {
            Paper("notice_exam_order", "검사 순서", new[]
            {
                "1. 접수창구에서",
                "   이름 확인",
                "2. 탈의실에서 검사복",
                "3. 번호를 부르면 입장",
                "",
                "금속 물건은",
                "보관함에 맡길 것"
            }, 128, 152, false);
            Paper("notice_mri", "MRI 검사 전 확인", new[]
            {
                "시계·열쇠·카드 금지",
                "",
                "심박조율기·금속 보형물",
                "있으면 미리 알릴 것",
                "",
                "검사 중 소리가 크다",
                "움직이지 말 것"
            }, 136, 152, true);
            Paper("notice_or_rule", "수술부 출입 수칙", new[]
            {
                "모자·마스크 착용",
                "",
                "의료진은 전용 복도로",
                "환자 복도는 이송 전용",
                "",
                "수술실 문은",
                "열어 두지 말 것"
            }, 128, 152, false);
            Paper("notice_recovery", "회복실 안내", new[]
            {
                "커튼은 처치 중에만",
                "",
                "보호자 출입 금지",
                "",
                "마취에서 깨는 환자가",
                "있으니 조용히",
                "걸어 주십시오"
            }, 128, 152, false);
            Paper("notice_steril", "멸균 순서", new[]
            {
                "세척 → 건조 → 포장",
                "→ 멸균 → 보관",
                "",
                "멸균기 문은 압력이",
                "다 빠진 뒤 열 것",
                "",
                "증기 화상 주의"
            }, 128, 152, false);
            Paper("notice_archive", "보관소 이용", new[]
            {
                "열람은 의무기록실에서",
                "",
                "이동 서가는",
                "한 사람씩 밀 것",
                "",
                "서가 사이에 사람이",
                "있는지 먼저 볼 것"
            }, 136, 152, false);
            Paper("notice_annex", "증축 구역 출입", new[]
            {
                "허가자 외 출입 금지",
                "출입은 관제실 기록",
                "",
                "엘리베이터 호출은",
                "관제실 원격 장치로",
                "",
                "B2 직통 · 일반 사용 금지"
            }, 136, 152, true);
            Paper("notice_lift_b2", "전용 엘리베이터", new[]
            {
                "이송 전용 (B2 직통)",
                "",
                "호출 후 홀에서 대기",
                "",
                "올라오는 동안",
                "승강장 문 앞에",
                "서 있지 말 것"
            }, 128, 152, true);
        }

        #endregion

        #region 화면 (monitor_로 시작해 사진 마감을 건너뛴다)

        private static void Zone2Screens()
        {
            // 증축 관제실 원격 개방 장치 (0 = 잠김, 1 = 개방·엘리베이터 호출)
            ScreenText("monitor_remote_0", ScreenAmber, "제한 구역", "원격 개방 장치", "[ 잠김 ]");
            ScreenText("monitor_remote_1", ScreenGreen, "제한 구역 개방", "엘리베이터 호출", "B2 → 1층");
            // 중앙 수술 관제실 벽 화면
            ScreenText("monitor_or_status", ScreenGreen, "수술실 현황", "1 · 2  비어 있음", "3  사용 중");
            ScreenText("monitor_b2_transfer", ScreenAmber, "B2 이송 일정", "대기 3 · 인계 0", "증축 관제실 확인");
            ScreenText("monitor_cam_or", ScreenRed, "CAM 3 수술실", "신호 없음", "");
            ScreenText("monitor_cam_lift", ScreenAmber, "CAM 9 엘리베이터", "B2 대기", "녹화 중");
            // 영상 조종실
            ScreenText("monitor_mri", ScreenGreen, "MRI 1.5T", "검사 중단", "환자 정보 없음");
            ScreenText("monitor_ct", ScreenAmber, "CT 촬영", "대기", "선량 확인");
            // 멸균실
            ScreenText("monitor_steril", ScreenAmber, "멸균기 2", "134도 · 18분", "문 열지 말 것");
        }

        #endregion

        #region 장비 앞면

        private static void Zone2Equipment()
        {
            ScannerArt();
            SterilizerArt();
            TheatreArt();
            ArchiveArt();
            RemoteUnitArt();
            // 기계실 증기 보일러: 보온재를 감은 회백색 원통, 어깨는 녹슨 철판 (원기둥 메시 아틀라스)
            TankArt("mesh_boiler", Rgb(168, 164, 150), Rgb(104, 90, 76), null, 9417);
        }

        // MRI·CT 몸체와 촬영대. 흰 플라스틱 덮개, 가운데 통(보어).
        private static void ScannerArt()
        {
            // MRI: 깊은 통. 안쪽 위에 조명 줄, 아래로 촬영대 혀가 들어가 있다.
            var p = new PixelCanvas(64, 64, 9401);
            p.Fill(Rgb(212, 212, 204));
            p.Mottle(0.03f, 8);
            p.VGradient(0.9f, 1.03f);
            p.Rect(0, 55, 64, 9, Rgb(198, 200, 194));
            p.Rect(0, 54, 64, 1, Rgb(150, 152, 148));
            p.RectBlend(0, 50, 64, 2, Rgb(92, 112, 126), 0.65f);
            p.Rect(0, 0, 64, 4, Rgb(112, 116, 114));
            p.Disc(32f, 28f, 21f, Rgb(178, 180, 174));
            p.Disc(32f, 28f, 19.5f, Rgb(226, 226, 220));
            p.Disc(32f, 28f, 15.5f, Rgb(96, 102, 104));
            p.Disc(32f, 29f, 12f, Rgb(70, 76, 78));
            p.Disc(32f, 30f, 7f, Rgb(42, 46, 48));
            p.Rect(26, 39, 12, 1, Rgb(198, 208, 200));
            p.Rect(20, 13, 24, 5, Rgb(204, 204, 196));
            p.Rect(20, 13, 24, 1, Rgb(150, 150, 144));
            for (int side = 0; side < 2; side++)
            {
                int x = side == 0 ? 3 : 53;
                p.Rect(x, 26, 8, 12, Rgb(62, 68, 72));
                p.Set(x + 2, 34, LedGreen);
                p.Set(x + 5, 34, Rgb(220, 160, 60));
                p.Rect(x + 1, 28, 6, 2, Rgb(110, 116, 118));
            }
            p.Noise(0.02f);
            Save(p, "mri_front");

            // 덮개 옆면: 판 이음과 통풍구
            p = new PixelCanvas(64, 64, 9402);
            p.Fill(Rgb(208, 208, 200));
            p.Mottle(0.03f, 8);
            p.VGradient(0.86f, 1.02f);
            p.Rect(0, 54, 64, 1, Rgb(150, 152, 148));
            p.RectBlend(0, 50, 64, 2, Rgb(92, 112, 126), 0.65f);
            p.Rect(31, 4, 1, 50, Rgb(170, 170, 164));
            for (int y = 10; y < 22; y += 2) p.Rect(40, y, 16, 1, Rgb(120, 122, 118));
            p.Rect(0, 0, 64, 4, Rgb(112, 116, 114));
            p.Noise(0.02f);
            Save(p, "mri_side");

            // CT: 얇은 고리. 통이 짧아 안쪽 너머가 비친다. 위에 작은 표시창과 레이저 표시.
            p = new PixelCanvas(64, 64, 9403);
            p.Fill(Rgb(210, 210, 202));
            p.Mottle(0.03f, 8);
            p.VGradient(0.9f, 1.03f);
            p.Rect(0, 0, 64, 4, Rgb(112, 116, 114));
            p.Disc(32f, 30f, 24f, Rgb(186, 188, 182));
            p.Disc(32f, 30f, 22.5f, Rgb(222, 222, 216));
            p.Disc(32f, 30f, 18f, Rgb(120, 126, 128));
            p.Disc(32f, 30f, 16.5f, Rgb(78, 84, 86));
            p.Rect(26, 56, 12, 5, Rgb(30, 36, 34));
            p.Rect(28, 58, 8, 1, ScreenGreen);
            p.Set(32, 52, Rgb(220, 60, 50));
            p.Rect(20, 14, 24, 4, Rgb(204, 204, 196));
            p.Noise(0.02f);
            Save(p, "ct_front");

            // 촬영대 옆면: 흰 쿠션 띠, 회색 받침
            p = new PixelCanvas(64, 16, 9404);
            p.Fill(Rgb(120, 124, 122));
            p.Rect(0, 10, 64, 6, Rgb(206, 206, 198));
            p.Rect(0, 9, 64, 1, Rgb(150, 150, 144));
            p.Rect(18, 0, 28, 9, Rgb(98, 102, 100));
            p.Noise(0.03f);
            Save(p, "scan_table_side");

            // X선 촬영대 벽 기둥 (검출기 판, 십자 표시)
            p = new PixelCanvas(32, 96, 9405);
            p.Fill(Rgb(150, 154, 152));
            p.Mottle(0.04f, 6);
            p.Rect(4, 40, 24, 30, Rgb(214, 214, 206));
            p.Frame(4, 40, 24, 30, Rgb(110, 114, 112));
            p.Rect(15, 44, 2, 22, Rgb(70, 74, 72));
            p.Rect(8, 54, 16, 2, Rgb(70, 74, 72));
            p.Rect(6, 74, 20, 3, Rgb(96, 100, 98));
            p.Noise(0.03f);
            Save(p, "xray_bucky");

            // X선 관구 (천장에 매단 머리): 회백색 상자, 아래 조사창, 손잡이
            p = new PixelCanvas(32, 32, 9406);
            p.Fill(Rgb(196, 198, 192));
            p.Bevel(0, 0, 32, 32, 1.08f, 0.8f);
            p.Rect(8, 2, 16, 8, Rgb(60, 66, 64));
            p.Rect(10, 4, 12, 4, Rgb(214, 206, 160));
            p.Rect(2, 18, 4, 8, Rgb(80, 84, 82));
            p.Rect(26, 18, 4, 8, Rgb(80, 84, 82));
            p.Set(16, 22, Rgb(230, 170, 60));
            p.Noise(0.03f);
            Save(p, "xray_tube");
        }

        // 멸균기·세척기 (스테인리스 사진), 손 세척대
        private static void SterilizerArt()
        {
            // 고압 멸균기: 큰 네모 문에 둥근 잠금 바퀴, 압력계, 오른쪽 조작판
            PixelCanvas p = Steel(64, 64, 9411);
            p.Rect(5, 5, 42, 50, Rgb(150, 154, 152));
            p.Bevel(5, 5, 42, 50, 1.12f, 0.78f);
            p.Frame(4, 4, 44, 52, Rgb(90, 94, 92));
            p.Ring(26f, 30f, 8f, Rgb(60, 62, 60), 1f);
            p.Ring(26f, 30f, 7f, Rgb(60, 62, 60), 0.8f);
            for (int i = 0; i < 3; i++)
            {
                float a = i * Mathf.PI * 2f / 3f;
                p.Line(26, 30, 26 + Mathf.RoundToInt(Mathf.Cos(a) * 7f), 30 + Mathf.RoundToInt(Mathf.Sin(a) * 7f), Rgb(70, 72, 70));
            }
            p.Disc(26f, 30f, 2f, Rgb(170, 172, 168));
            p.Rect(51, 8, 11, 40, Rgb(52, 58, 58));
            p.Rect(52, 40, 9, 5, Rgb(26, 30, 28));
            p.Rect(53, 42, 6, 1, ScreenAmber);
            for (int i = 0; i < 3; i++) p.Set(54 + i * 2, 34, i == 0 ? LedGreen : Rgb(80, 60, 40));
            p.Disc(56.5f, 54.5f, 4.5f, Rgb(214, 212, 204));
            p.Ring(56.5f, 54.5f, 4.5f, Rgb(60, 60, 58), 0.9f);
            p.Line(56, 54, 59, 57, Rgb(170, 40, 34));
            for (int i = 0; i < 3; i++) p.Drip(p.Rand(6, 46), 4, p.Rand(2, 4), RustC, 0.3f);
            PhotoFinish.Raw.Add("autoclave_front");
            Save(p, "autoclave_front");

            // 세척·소독기: 유리문 안에 바구니 선반, 위 조작 띠
            p = Steel(64, 64, 9412);
            p.Rect(0, 52, 64, 12, Rgb(70, 76, 76));
            p.Rect(6, 56, 14, 4, Rgb(26, 30, 28));
            p.Rect(8, 57, 9, 1, ScreenGreen);
            for (int i = 0; i < 4; i++) p.Disc(30f + i * 7f, 58f, 1.6f, Rgb(180, 182, 176));
            p.Rect(6, 8, 52, 40, Rgb(34, 44, 48));
            p.Frame(5, 7, 54, 42, Rgb(110, 114, 112));
            for (int y = 16; y < 46; y += 10)
            {
                p.Rect(8, y, 48, 1, Rgb(120, 130, 132));
                for (int x = 10; x < 56; x += 4) p.Rect(x, y + 1, 1, 6, Rgb(96, 104, 106));
            }
            p.Line(10, 44, 26, 12, Rgb(110, 140, 150), 0.3f);
            p.Rect(26, 4, 12, 2, Rgb(180, 182, 178));
            PhotoFinish.Raw.Add("washer_front");
            Save(p, "washer_front");

            // 손 세척대: 긴 스테인리스 통 앞판, 무릎으로 누르는 물 판
            p = Steel(64, 32, 9413);
            p.Rect(0, 26, 64, 6, Rgb(196, 198, 194));
            p.Rect(0, 25, 64, 1, Rgb(100, 104, 102));
            for (int i = 0; i < 3; i++)
            {
                int x = 7 + i * 20;
                p.Rect(x, 8, 10, 8, Rgb(170, 172, 168));
                p.Frame(x, 8, 10, 8, Rgb(90, 94, 92));
            }
            p.Rect(0, 0, 64, 3, Rgb(60, 64, 62));
            PhotoFinish.Raw.Add("scrub_trough");
            Save(p, "scrub_trough");
        }

        // 금속 사진을 줄여 밝은 스테인리스로
        private static PixelCanvas Steel(int w, int h, int seed)
        {
            PixelCanvas p = Photo(MetalPhoto, w, h, Rgb(170, 172, 170), new Rect(0.05f, 0.05f, 0.6f, 0.6f), seed);
            Grade(p, 1.18f, 0.15f, new Color(0.97f, 1f, 1f));
            for (int i = 0; i < p.C.Length; i++) p.C[i].a = 255;
            // 헤어라인: 가는 세로 결
            for (int x = 0; x < w; x++)
                if (p.Rand() < 0.3f) p.RectBlend(x, 0, 1, h, Rgb(214, 216, 214), 0.12f);
            p.VGradient(0.86f, 1.02f);
            return p;
        }

        // 수술부: 마취기 앞면, 무영등(저폴리 갓) 아틀라스
        private static void TheatreArt()
        {
            // 마취기: 크림색 몸통, 아래 서랍 셋, 가운데 작업판, 위 압력계 셋과 기화기 둘
            var p = new PixelCanvas(32, 64, 9421);
            p.Fill(Rgb(196, 194, 184));
            p.Mottle(0.04f, 6);
            for (int i = 0; i < 3; i++)
            {
                int y = 3 + i * 8;
                p.Rect(3, y, 26, 7, Rgb(186, 184, 174));
                p.Bevel(3, y, 26, 7, 1.08f, 0.82f);
                p.Rect(13, y + 4, 6, 1, Rgb(90, 92, 90));
            }
            p.Rect(1, 28, 30, 3, Rgb(70, 74, 72));
            for (int i = 0; i < 3; i++)
            {
                p.Disc(7f + i * 9f, 44f, 3.2f, Rgb(220, 220, 214));
                p.Ring(7f + i * 9f, 44f, 3.2f, Rgb(50, 52, 50), 0.9f);
                p.Line(7 + i * 9, 44, 8 + i * 9, 46, Ink);
            }
            p.Rect(5, 33, 7, 6, Rgb(168, 150, 74));
            p.Rect(18, 33, 7, 6, Rgb(116, 98, 128));
            p.Rect(3, 52, 26, 10, Rgb(30, 36, 34));
            p.Line(5, 56, 9, 56, ScreenGreen);
            p.Line(9, 56, 11, 60, ScreenGreen);
            p.Line(11, 60, 13, 54, ScreenGreen);
            p.Line(13, 54, 26, 56, ScreenGreen);
            p.Noise(0.02f);
            Save(p, "anesth_front");

            // 무영등: 바깥 흰 법랑, 안쪽 렌즈 칸 (켜짐·꺼짐)
            PixelCanvas body = Cell(32, 32, Rgb(214, 214, 206), PhotoFinish.Finish.Plastic, "mesh_or_lamp_body");
            PixelCanvas lid = Cell(32, 32, Rgb(150, 152, 150), PhotoFinish.Finish.Paint, "mesh_or_lamp_lid");
            PixelCanvas trim = Cell(32, 32, Rgb(176, 180, 178), PhotoFinish.Finish.Paint, "mesh_or_lamp_trim");
            for (int lit = 0; lit < 2; lit++)
            {
                var face = new PixelCanvas(32, 32, 9422 + lit);
                face.Fill(lit == 1 ? Rgb(236, 232, 212) : Rgb(112, 114, 110));
                for (int y = 3; y < 32; y += 6)
                for (int x = 3 + (y / 6 % 2) * 3; x < 32; x += 6)
                    face.Disc(x, y, 2.2f, lit == 1 ? Rgb(255, 250, 232) : Rgb(86, 88, 86));
                if (lit == 0) face.Noise(0.03f);
                SaveAtlas(lit == 1 ? "mesh_or_lamp" : "mesh_or_lamp_off", body, lid, face, trim);
            }
        }

        // 기록 보관소: 이동 서가 끝판 (돌리는 손잡이, 이름표 꽂이)
        private static void ArchiveArt()
        {
            var p = new PixelCanvas(32, 64, 9431);
            p.Fill(Rgb(184, 178, 162));
            p.Mottle(0.05f, 6);
            p.Bevel(0, 0, 32, 64, 1.1f, 0.78f);
            p.Rect(8, 48, 16, 8, Rgb(222, 218, 204));
            p.Frame(8, 48, 16, 8, Rgb(120, 118, 110));
            p.Rect(10, 51, 12, 1, Rgb(90, 88, 84));
            p.Ring(16f, 30f, 7f, Rgb(56, 58, 56), 1f);
            p.Ring(16f, 30f, 6.4f, Rgb(56, 58, 56), 0.7f);
            for (int i = 0; i < 3; i++)
            {
                float a = 0.4f + i * Mathf.PI * 2f / 3f;
                p.Line(16, 30, 16 + Mathf.RoundToInt(Mathf.Cos(a) * 6f), 30 + Mathf.RoundToInt(Mathf.Sin(a) * 6f), Rgb(64, 66, 64));
            }
            p.Disc(16f, 30f, 1.6f, Rgb(150, 150, 146));
            p.Rect(0, 0, 32, 3, Rgb(70, 72, 70));
            p.Noise(0.03f);
            Save(p, "shelf_mobile_end");
        }

        // 원격 개방 장치 몸통: 회색 철함, 노랑·검정 띠 안의 덮개 달린 붉은 스위치, 열쇠 스위치, 표시등 둘
        private static void RemoteUnitArt()
        {
            var p = new PixelCanvas(48, 32, 9441);
            p.Fill(Rgb(118, 122, 120));
            p.Mottle(0.05f, 6);
            p.Bevel(0, 0, 48, 32, 1.12f, 0.76f);
            p.Rect(26, 4, 18, 22, Ink);
            for (int x = 20; x < 48; x += 5)
                for (int k = 0; k < 2; k++) p.Line(x + k, 4, x + k + 6, 25, Rgb(210, 170, 50));
            p.Rect(29, 7, 12, 16, Rgb(66, 70, 70));
            p.Rect(32, 10, 6, 10, Rgb(176, 40, 32));
            p.Rect(32, 18, 6, 2, Rgb(210, 80, 70));
            p.Frame(29, 7, 12, 16, Rgb(170, 180, 182));
            p.Disc(12f, 12f, 4f, Rgb(70, 72, 70));
            p.Rect(11, 9, 2, 6, Rgb(190, 180, 120));
            p.Disc(7f, 25f, 2f, Rgb(120, 40, 30));
            p.Disc(16f, 25f, 2f, Rgb(40, 90, 50));
            p.Noise(0.03f);
            Save(p, "remote_unit");
        }

        #endregion
    }
}
