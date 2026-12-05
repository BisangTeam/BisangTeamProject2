using UnityEngine;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 메인 홀 이후에 쓰는 그림: 문, 간판, 안내문, 장치 화면, 층 표시, 1층 안내도.
    // 도입부와 같은 픽셀 글꼴(Galmuri11)과 같은 판 모양(Plate)을 쓴다. 문에는 글자를 넣지 않는다.
    public static partial class IntroBuilder
    {
        private static readonly Color32 Cream = new(222, 220, 210, 255);
        private static readonly Color32 Night = new(36, 40, 42, 255);
        private static readonly Color32 ScreenBg = new(14, 20, 18, 255);
        private static readonly Color32 ScreenAmber = new(232, 176, 70, 255);
        private static readonly Color32 ScreenGreen = new(110, 230, 140, 255);
        private static readonly Color32 ScreenRed = new(240, 80, 64, 255);

        private static void BuildHospitalArt(Ctx c)
        {
            HospitalDoors3();
            HospitalSigns();
            HospitalNotices();
            Screens();
            Indicators();
            HospitalThings();
            DirectoryBoard(c.Grid);
            FurnishArt();
            HallDressArt(); // 메인 홀 접수대·간판·화장실·정문 (IntroBuilder.HallDressArt.cs)
            PosterPhotoArt(); // 실제 포스터 사진 (IntroBuilder.Posters.cs)
        }

        #region 문

        private static PixelCanvas Leaf(int seed, Color32 color, float mottle = 0.06f)
        {
            var p = new PixelCanvas(64, 64, seed);
            p.Fill(color);
            p.Mottle(mottle, 9);
            p.Frame(0, 0, 64, 64, SteelD);
            return p;
        }

        private static void WiredWindow(PixelCanvas p, int x, int y, int w, int h)
        {
            p.Rect(x, y, w, h, new Color32(34, 42, 46, 255));
            for (int g = 0; g < w; g += 4) p.Rect(x + g, y, 1, h, new Color32(78, 88, 90, 255));
            for (int g = 0; g < h; g += 4) p.Rect(x, y + g, w, 1, new Color32(78, 88, 90, 255));
            p.Line(x + 1, y + h - 3, x + w / 2, y + h - 1, new Color32(120, 140, 150, 255), 0.4f);
            p.Frame(x - 1, y - 1, w + 2, h + 2, SteelM);
        }

        private static void HospitalDoors3()
        {
            // 병실 문: 연한 나뭇결 한 짝, 왼쪽 위 좁은 창, 오른쪽 손잡이, 아래 발판
            PixelCanvas p = Leaf(5101, new Color32(186, 160, 122, 255), 0.08f);
            for (int y = 4; y < 62; y += 3) p.RectBlend(3, y, 58, 1, new Color32(150, 124, 90, 255), 0.25f);
            WiredWindow(p, 12, 34, 9, 20);
            p.Rect(50, 28, 8, 3, SteelL);
            p.Rect(50, 27, 3, 6, SteelM);
            p.Rect(3, 2, 58, 8, new Color32(150, 152, 150, 255));
            p.Rect(26, 54, 12, 4, new Color32(200, 198, 190, 255));
            p.Noise(0.03f);
            Save(p, "door_room");

            // 방화 양문: 회녹색 철판 두 짝, 가로 밀대, 둥근 철망 창
            p = Leaf(5102, new Color32(142, 152, 140, 255));
            p.Rect(31, 1, 2, 62, SteelD);
            for (int leaf = 0; leaf < 2; leaf++)
            {
                int x0 = leaf == 0 ? 8 : 40;
                WiredWindow(p, x0, 38, 14, 14);
                p.Rect(leaf == 0 ? 4 : 35, 27, 25, 3, SteelL);
                p.Rect(leaf == 0 ? 4 : 35, 26, 25, 1, SteelD);
            }
            p.Rect(26, 56, 3, 4, SignRed);
            p.Rect(0, 0, 64, 3, new Color32(90, 96, 90, 255));
            p.Scratches(8, 0.15f);
            p.Noise(0.03f);
            Save(p, "door_fire2");

            // 메인 홀 유리문: 알루미늄 틀, 어두운 유리, 세로 손잡이
            p = Leaf(5103, new Color32(52, 66, 74, 255), 0.04f);
            p.Frame(1, 1, 62, 62, new Color32(170, 172, 168, 255));
            p.Frame(2, 2, 60, 60, new Color32(150, 152, 148, 255));
            p.Rect(31, 2, 2, 60, new Color32(160, 162, 158, 255));
            for (int i = 0; i < 3; i++) p.Line(6 + i * 20, 10, 18 + i * 20, 56, new Color32(120, 150, 160, 255), 0.25f);
            p.Rect(27, 20, 2, 22, new Color32(200, 200, 196, 255));
            p.Rect(35, 20, 2, 22, new Color32(200, 200, 196, 255));
            p.Rect(2, 2, 60, 6, new Color32(150, 152, 148, 255));
            p.Noise(0.02f);
            Save(p, "door_glass");

            // 정문: 유리문에 사슬을 감고 안내문을 붙였다
            p.Rect(20, 28, 24, 3, new Color32(120, 120, 112, 255));
            for (int i = 0; i < 8; i++)
            {
                int x = 18 + i * 3, y = 30 - (i % 2) * 2;
                p.Rect(x, y, 3, 2, new Color32(140, 140, 132, 255));
                p.Set(x + 1, y, new Color32(70, 70, 66, 255));
            }
            p.Rect(29, 25, 6, 6, new Color32(176, 140, 60, 255));
            p.Rect(8, 40, 14, 16, PaperTone);
            for (int l = 0; l < 5; l++) p.Rect(10, 52 - l * 3, 10 - (l % 2) * 3, 1, new Color32(90, 86, 80, 255));
            Save(p, "door_front");

            // 진료실 문: 회청색, 위쪽 빈 명패 틀, 손잡이
            p = Leaf(5104, new Color32(150, 164, 176, 255));
            p.Bevel(5, 6, 54, 52, 1.08f, 0.82f);
            p.Rect(18, 50, 28, 7, new Color32(190, 192, 188, 255));
            p.Frame(18, 50, 28, 7, SteelM);
            p.Rect(50, 28, 8, 3, SteelL);
            p.Rect(50, 27, 3, 6, SteelM);
            p.Rect(3, 2, 58, 6, new Color32(120, 130, 140, 255));
            p.Noise(0.03f);
            Save(p, "door_clinic");

            // 진료동 지름길 문 (홀 쪽): 손잡이 없는 회색 철문, 밀판만 있다
            p = Leaf(5105, new Color32(128, 132, 130, 255));
            p.Bevel(4, 4, 56, 56, 1.1f, 0.8f);
            p.Rect(46, 24, 6, 14, SteelL);
            p.Frame(46, 24, 6, 14, SteelM);
            p.Scratches(10, 0.2f);
            p.Noise(0.04f);
            Save(p, "door_bolted");

            // 출입 제한 철문: 짙은 철판, 철망 창, 아래 노랑·검정 줄
            p = Leaf(5106, new Color32(70, 76, 80, 255));
            p.Bevel(4, 10, 56, 50, 1.12f, 0.74f);
            WiredWindow(p, 24, 40, 16, 12);
            p.Rect(48, 26, 4, 14, SteelL);
            p.Rect(0, 0, 64, 8, Ink);
            for (int x = -6; x < 64; x += 8)
                for (int k = 0; k < 4; k++) p.Line(x + k, 0, x + k + 7, 7, new Color32(210, 170, 50, 255));
            p.Noise(0.04f);
            Save(p, "door_security");

            // 엘리베이터 문: 헤어라인 스테인리스 두 짝
            p = Leaf(5107, new Color32(168, 172, 172, 255), 0.03f);
            for (int x = 2; x < 62; x++)
                if (p.Rand() < 0.4f) p.RectBlend(x, 2, 1, 60, new Color32(210, 212, 212, 255), 0.25f);
            p.Rect(31, 1, 2, 62, new Color32(80, 84, 86, 255));
            p.Frame(1, 1, 62, 62, new Color32(110, 114, 116, 255));
            p.Rect(1, 1, 62, 3, new Color32(90, 92, 94, 255));
            p.Noise(0.02f);
            Save(p, "door_elevator");

            // 연구동 문: 흰 패널, 세로로 긴 좁은 창, 녹회색 발판
            p = Leaf(5108, new Color32(214, 216, 212, 255));
            p.Bevel(4, 6, 56, 54, 1.05f, 0.86f);
            WiredWindow(p, 40, 30, 7, 24);
            p.Rect(14, 28, 6, 3, SteelM);
            p.Rect(3, 2, 58, 8, new Color32(110, 126, 118, 255));
            p.Noise(0.03f);
            Save(p, "door_lab");

            // 수용실 철문: 리벳 박힌 두꺼운 철판, 쇠창살 감시창, 배식구, 녹
            p = Leaf(5109, new Color32(84, 82, 78, 255), 0.12f);
            p.Bevel(3, 3, 58, 58, 1.14f, 0.7f);
            for (int x = 6; x < 60; x += 7)
            {
                p.Set(x, 58, SteelL);
                p.Set(x, 6, SteelL);
            }
            p.Rect(22, 42, 20, 12, new Color32(20, 22, 22, 255));
            for (int x = 24; x < 42; x += 4) p.Rect(x, 42, 2, 12, SteelM);
            p.Rect(20, 24, 24, 5, SteelD);
            p.Rect(21, 25, 22, 3, new Color32(60, 60, 58, 255));
            p.Rect(50, 30, 6, 4, SteelL);
            for (int i = 0; i < 9; i++) p.Drip(p.Rand(3, 61), p.Rand(30, 60), p.Rand(6, 20), RustC, 0.4f);
            p.Scratches(14, 0.25f);
            p.Noise(0.05f);
            Save(p, "door_cell");

            // 회수 통로 차단문: 두꺼운 철판, 양옆 경고 사선, 굵은 볼트
            p = Leaf(5110, new Color32(96, 98, 94, 255), 0.1f);
            for (int side = 0; side < 2; side++)
            {
                int x0 = side == 0 ? 1 : 53;
                p.Rect(x0, 1, 10, 62, Ink);
                for (int y = -10; y < 64; y += 8)
                    for (int k = 0; k < 4; k++) p.Line(x0, y + k, x0 + 9, y + k + 9, new Color32(220, 176, 46, 255));
            }
            for (int y = 8; y < 60; y += 12)
            {
                p.Disc(16f, y, 2f, SteelL);
                p.Disc(47f, y, 2f, SteelL);
            }
            p.Rect(14, 30, 36, 4, SteelD);
            p.Noise(0.05f);
            Save(p, "door_blast");
        }

        private static Texture2D HospitalDoorTexture(IntroDoor look) => look switch
        {
            IntroDoor.Ward => T("door_room"),
            IntroDoor.Fire => T("door_fire2"),
            IntroDoor.Glass => T("door_glass"),
            IntroDoor.Clinic => T("door_clinic"),
            IntroDoor.Security => T("door_security"),
            IntroDoor.Elevator => T("door_elevator"),
            IntroDoor.Bolted => T("door_bolted"),
            IntroDoor.Lab => T("door_lab"),
            IntroDoor.Cell => T("door_cell"),
            IntroDoor.Blast => T("door_blast"),
            IntroDoor.Theatre => T("door_or"),
            IntroDoor.Steel => T("door_steel"),
            _ => null
        };

        #endregion

        #region 간판

        private static void HospitalSigns()
        {
            // 메인 홀
            Plate("sign_reception2", "원무과 · 수납", SignBlue, White, 1);
            Plate("sign_pharmacy2", "외래 약국", Cream, SignGreen, 1);
            Plate("sign_guard", "경비실", Night, White, 1);
            Plate("sign_wc", "화장실", Cream, SignBlue, 1);
            Plate("sign_to_ward", "← 내과 병동", Cream, SignBlue, 1);
            Plate("sign_ward_up", "내과 병동 ↑", Cream, SignBlue, 1);
            Plate("sign_dayroom2", "환자 휴게실", Cream, SignBlue, 1);
            Plate("sign_to_clinic", "외래 진료 →", Cream, SignBlue, 1);
            Plate("sign_front", "정문", Night, White, 1);
            Plate("sign_hall_clinic", "외래 진료", SignBlue, White, 1);

            // 병동
            for (int i = 1; i <= 7; i++) Plate("sign_10" + i, "10" + i + "호", Cream, SignBlue, 1);
            Plate("sign_ward_name", "내과 병동", SignBlue, White, 1);
            Plate("sign_nurse2", "간호사실", Cream, Ink, 1);
            Plate("sign_treat", "처치실", Cream, Ink, 1);
            Plate("sign_linen2", "린넨·물품실", Cream, Ink, 1);
            Plate("sign_med", "투약 준비실", Cream, Ink, 1);
            Plate("sign_shower2", "샤워실 · 화장실", Cream, SignBlue, 1);
            Plate("sign_family", "보호자 휴게실", Cream, SignBlue, 1);
            Plate("sign_duty", "당직실", Cream, Ink, 1);
            Plate("sign_transfer_wait", "이송 대기실", Night, Amber, 1);
            Plate("sign_staff_only", "관계자 외 출입 금지", SignRed, White, 1);

            // 이송 통로·진료동
            Plate("sign_transfer", "환자 이송 통로", Night, Amber, 1);
            Plate("sign_blood", "채혈실", Cream, Ink, 1);
            Plate("sign_specimen2", "검체 검사실", Cream, Ink, 1);
            Plate("sign_inject", "주사실", Cream, Ink, 1);
            Plate("sign_room1", "진료실 1", Cream, Ink, 1);
            Plate("sign_room2", "진료실 2", Cream, Ink, 1);
            Plate("sign_room3", "진료실 3", Cream, Ink, 1);
            Plate("sign_records", "의무기록실", Cream, Ink, 1);
            Plate("sign_staffrest", "직원 휴게실", Cream, Ink, 1);
            Plate("sign_xray", "방사선 촬영실", Cream, SignRed, 1);
            Plate("sign_xray_ctrl", "촬영 조정실", Cream, Ink, 1);
            Plate("sign_dress", "탈의실", Cream, Ink, 1);
            Plate("sign_clinic_ctrl", "진료동 관리실", Night, White, 1);
            Plate("sign_prep2", "의료기기 준비실", Night, White, 1);
            Plate("sign_staff_corr", "직원 통로", SignGreen, White, 1);
            Plate("sign_elev", "전용 엘리베이터", Night, Amber, 1);
            Plate("sign_xray_warn", "촬영 중 출입 금지", SignRed, White, 1);
            Plate("sign_main_hall", "메인 홀", Cream, SignBlue, 1);

            // 1구역 (내과 병동과 중정)
            Plate("sign_court", "중정", Cream, SignGreen, 1);
            Plate("sign_counsel", "상담실", Cream, Ink, 1);
            Plate("sign_rehab", "물리치료실", Cream, SignBlue, 1);
            Plate("sign_dirty", "오물처리실", Cream, Ink, 1);
            Plate("sign_pantry", "배선실", Cream, Ink, 1);
            Plate("sign_store_w", "병동 창고", Cream, Ink, 1);
            Plate("sign_equip_w", "장비 보관실", Cream, Ink, 1);
            Plate("sign_nurse_rest", "간호사 휴게실", Cream, Ink, 1);
            Plate("sign_nurse_dress", "간호사 탈의실", Cream, Ink, 1);
            Plate("sign_bath", "샤워·목욕실", Cream, SignBlue, 1);
            Plate("sign_wc_m", "남자 화장실", Cream, SignBlue, 1);
            Plate("sign_wc_w", "여자 화장실", Cream, SignRed, 1);
            Plate("sign_ward_rooms", "101 ~ 106호", Cream, SignBlue, 1);

            // 지하
            Plate("sign_b2", "B2", Night, Amber, 2);
            Plate("sign_lab_office", "연구원 사무실", Night, White, 1);
            Plate("sign_meeting", "회의실", Night, White, 1);
            Plate("sign_archive2", "기록 보관실", Night, White, 1);
            Plate("sign_prep_lab", "실험 준비실", Night, White, 1);
            Plate("sign_lab2", "연구실", Night, White, 1);
            Plate("sign_lab_wall", "연구실", Night, White, 2); // 연구동 전실 안쪽 벽. 덕트 철창 너머로도 읽히게 크게 쓴다
            Plate("sign_equip", "장비 보관실", Night, White, 1);
            Plate("sign_observe", "관찰실", Night, White, 1);
            Plate("sign_cell_a", "수용실 A", SignRed, White, 1);
            Plate("sign_cell_b", "수용실 B", SignRed, White, 1);
            Plate("sign_cell_c", "수용실 C", SignRed, White, 1);
            Plate("sign_wash", "세척·탈의실", Night, White, 1);
            Plate("sign_process", "처리실", SignRed, White, 1);
            Plate("sign_hold", "수용 구역", SignRed, White, 1);
            Plate("sign_recovery", "회수 통로", Night, Amber, 1);
            Plate("sign_control_in", "내부 조종실", Night, Amber, 1);
            Plate("sign_service", "설비 통로", Night, White, 1);
            Plate("sign_central", "중앙 제어 설비실", Night, Amber, 1);
            Plate("sign_to_hold", "수용 구역 →", Night, White, 1);
        }

        #endregion

        #region 안내문

        private static void HospitalNotices()
        {
            Paper("notice_outpatient", "외래 접수 안내", new[]
            {
                "평일 08:30 ~ 17:00",
                "토요일 08:30 ~ 12:30",
                "",
                "처음 오신 분은",
                "원무과에서 접수",
                "",
                "야간에는 응급실",
                "(정문 옆) 이용"
            }, 128, 152, false);
            Paper("notice_visit", "면회 안내", new[]
            {
                "평일 18:00 ~ 20:00",
                "주말 10:00 ~ 12:00",
                "",
                "면회는 한 번에",
                "두 분까지",
                "",
                "보호자 외 병실",
                "출입을 삼가 주십시오"
            }, 128, 152, false);
            Paper("notice_court", "중정 이용 안내", new[]
            {
                "개방 10:00 ~ 17:00",
                "",
                "화단에 들어가지",
                "마십시오",
                "",
                "유리문은 꼭",
                "닫아 주십시오"
            }, 128, 152, false);
            Paper("notice_transfer", "이송 통로", new[]
            {
                "환자 이송 전용",
                "",
                "카트 통행 중",
                "멈춰 서지 말 것",
                "",
                "양쪽 문은",
                "지나간 뒤 닫을 것"
            }, 112, 136, true);
            Paper("notice_elev", "전용 엘리베이터", new[]
            {
                "이송팀 외 사용 금지",
                "",
                "호출은 진료동",
                "관리실에서",
                "",
                "문이 열릴 때까지",
                "문 앞에서 기다릴 것"
            }, 120, 136, true);
            Paper("notice_breach", "수용 위반 시", new[]
            {
                "사이렌이 울리면",
                "내부 조종실로",
                "",
                "회수 통로는",
                "자동으로 열린다",
                "",
                "수용실 앞에",
                "머물지 말 것"
            }, 112, 152, true);
            Paper("notice_recover", "회수 장치", new[]
            {
                "1. 차단문 안쪽 확인",
                "2. 회수 시작",
                "3. 완료 표시 확인",
                "",
                "회수 중에는",
                "차단문이 닫힌다"
            }, 112, 120, false);
            Paper("notice_wash", "손 위생", new[]
            {
                "환자 접촉 전후",
                "30초 이상 씻기",
                "",
                "장갑은 한 번만"
            }, 96, 96, false);
        }

        #endregion

        #region 장치 화면

        private static void ScreenText(string name, Color32 color, params string[] lines)
        {
            var p = new PixelCanvas(96, 56, name.GetHashCode());
            p.Fill(ScreenBg);
            p.Noise(0.04f);
            for (int y = 0; y < 56; y += 2) p.RectBlend(0, y, 96, 1, new Color32(0, 0, 0, 255), 0.25f);
            int top = 56 - 16;
            for (int i = 0; i < lines.Length; i++)
                HangulText.Centered(p, 48, top - i * 14, lines[i], color, 0.95f);
            p.Frame(0, 0, 96, 56, new Color32(40, 44, 44, 255));
            Save(p, name);
        }

        private static void Screens()
        {
            ScreenText("call_0", ScreenAmber, "전용 엘리베이터", "현재 위치 B2", "[ 호출 ]");
            ScreenText("call_1", ScreenGreen, "호출됨", "▲ 올라오는 중", "출입문 해제");
            ScreenText("recover_0", ScreenRed, "수용 위반", "수용실 C 개방", "회수 대기");
            ScreenText("recover_1", ScreenGreen, "실험체 회수 완료", "", "차단문 닫힘");
            ScreenText("final_0", ScreenAmber, "제어 신호 정지", "주 전원 정상", "재가동 대기");
            ScreenText("final_1", ScreenAmber, "주 전원 차단", "예비 전원", "정지 레버 해제");
            ScreenText("final_2", ScreenGreen, "제어 신호 송출", "전 개체 수신", "");
            var off = new PixelCanvas(96, 56, 5199);
            off.Fill(new Color32(6, 8, 8, 255));
            off.Noise(0.02f);
            Save(off, "final_3");
        }

        private static void Indicators()
        {
            foreach (string floor in new[] { "B2", "B1", "1" })
            {
                var p = new PixelCanvas(40, 22, floor.GetHashCode());
                p.Fill(new Color32(18, 18, 16, 255));
                p.Frame(0, 0, 40, 22, new Color32(120, 122, 120, 255));
                HangulText.Centered(p, 20, 6, floor, ScreenAmber, 1f);
                HangulText.Draw(p, 4, 6, "▲", floor == "1" ? new Color32(60, 50, 30, 255) : ScreenAmber, 0.9f);
                Save(p, "ind_" + floor.ToLowerInvariant());
            }
        }

        #endregion

        #region 물건

        private static void HospitalThings()
        {
            // 사이렌 등: 붉은 반구
            var p = new PixelCanvas(16, 16, 5201);
            p.Fill(Clear);
            p.Disc(8f, 6f, 6f, new Color32(200, 30, 24, 255));
            p.Disc(6f, 8f, 2.2f, new Color32(255, 140, 120, 255));
            p.Rect(2, 0, 12, 2, SteelD);
            Save(p, "siren_red");

            // 분전반: 회색 상자, 차단기 셋 (번호만)
            p = new PixelCanvas(48, 64, 5202);
            p.Fill(new Color32(150, 152, 146, 255));
            p.Mottle(0.06f, 8);
            p.Bevel(0, 0, 48, 64, 1.1f, 0.75f);
            p.Rect(4, 8, 40, 46, new Color32(60, 62, 60, 255));
            for (int i = 0; i < 3; i++)
            {
                int x = 7 + i * 13;
                p.Rect(x, 22, 9, 20, new Color32(30, 30, 30, 255));
                p.Rect(x + 2, 32, 5, 8, new Color32(230, 226, 214, 255));
                HangulText.Draw(p, x + 2, 44, (i + 1).ToString(), White, 1f);
            }
            p.Rect(4, 58, 40, 2, SignRed);
            p.Noise(0.03f);
            Save(p, "breaker_panel");

            // 비상 정지 레버 판: 붉은 손잡이
            p = new PixelCanvas(24, 48, 5203);
            p.Fill(new Color32(70, 72, 70, 255));
            p.Bevel(0, 0, 24, 48, 1.1f, 0.75f);
            p.Rect(10, 8, 4, 30, new Color32(40, 40, 40, 255));
            p.Rect(6, 34, 12, 8, new Color32(190, 34, 28, 255));
            p.Rect(2, 2, 20, 3, new Color32(210, 170, 50, 255));
            Save(p, "lever_stop");

            // 지름길 문 빗장 (진료동 쪽)
            p = new PixelCanvas(48, 20, 5204);
            p.Fill(Clear);
            p.Rect(2, 7, 44, 6, new Color32(110, 112, 108, 255));
            p.Rect(2, 7, 44, 1, new Color32(170, 172, 168, 255));
            p.Rect(4, 3, 6, 14, SteelD);
            p.Rect(38, 3, 6, 14, SteelD);
            p.Rect(20, 13, 4, 6, SteelM);
            Save(p, "bolt_bar");

            // 엘리베이터 안 조작반: 스테인리스 판에 층 단추 셋. B2만 불이 들어와 있다.
            p = new PixelCanvas(24, 46, 5205);
            p.Fill(new Color32(150, 154, 152, 255));
            p.Mottle(0.05f, 6);
            p.Bevel(0, 0, 24, 46, 1.1f, 0.8f);
            string[] floors = { "1", "B1", "B2" };
            for (int i = 0; i < floors.Length; i++)
            {
                int y = 31 - i * 13;
                HangulText.Draw(p, 2, y, floors[i], Ink, 1f);
                p.Disc(18.5f, y + 4.5f, 3.2f, new Color32(70, 72, 70, 255));
                p.Disc(18.5f, y + 4.5f, 2.1f, i == 2 ? new Color32(240, 186, 84, 255) : new Color32(204, 204, 198, 255));
            }
            p.Noise(0.02f);
            Save(p, "elev_panel");

            // 최종 설비실 차단기 셋: 위 = 켜짐(초록 불), 아래 = 내림
            for (int n = 1; n <= 3; n++)
            for (int s = 0; s < 2; s++)
            {
                bool up = s == 0;
                p = new PixelCanvas(24, 32, 5210 + n * 2 + s);
                p.Fill(new Color32(140, 142, 136, 255));
                p.Mottle(0.05f, 6);
                p.Bevel(0, 0, 24, 32, 1.1f, 0.75f);
                HangulText.Draw(p, 3, 18, n.ToString(), Ink, 1f);
                p.Rect(13, 4, 7, 23, new Color32(38, 38, 38, 255));
                p.Rect(14, up ? 18 : 6, 5, 8, new Color32(226, 222, 210, 255));
                p.Rect(3, 5, 6, 4, up ? new Color32(96, 210, 116, 255) : new Color32(58, 60, 58, 255));
                p.Noise(0.03f);
                Save(p, (up ? "breaker_up_" : "breaker_down_") + n);
            }

            // 원무과 창구 번호판: 붉은 숫자, 3번 창구는 비어 있다.
            p = new PixelCanvas(96, 58, 5220);
            p.Fill(new Color32(20, 22, 22, 255));
            p.Bevel(0, 0, 96, 58, 1.2f, 0.7f);
            string[] numbers = { "214", "213", "" };
            for (int i = 0; i < numbers.Length; i++)
            {
                int y = 40 - i * 16;
                HangulText.Draw(p, 6, y, (i + 1) + "번 창구", new Color32(200, 196, 180, 255), 1f);
                HangulText.Draw(p, 66, y, numbers[i], new Color32(240, 72, 52, 255), 1f);
            }
            p.Noise(0.02f);
            Save(p, "queue_board");

            // 간호사실 병동 현황판: 병실 번호와 자석. 103호는 비었고 107호에는 붉은 자석과 줄.
            p = new PixelCanvas(104, 78, 5230);
            p.Fill(new Color32(228, 228, 222, 255));
            p.Mottle(0.025f, 10);
            p.Stain(70f, 30f, 10f, new Color32(150, 160, 176, 255), 0.12f);
            HangulText.Draw(p, 8, 61, "병동 현황", Ink, 1f);
            p.Rect(8, 58, 88, 1, Ink);
            for (int i = 0; i < 7; i++)
            {
                int x = 8 + i / 4 * 50, y = 44 - i % 4 * 13;
                HangulText.Draw(p, x, y, "10" + (i + 1), Ink, 1f);
                if (i == 2) continue;
                Color32 magnet = i == 6 ? new Color32(200, 50, 40, 255) : new Color32(60, 96, 170, 255);
                p.Disc(x + 30f, y + 5f, 3.2f, magnet);
                if (i == 6) p.Line(x - 1, y + 5, x + 22, y + 5, new Color32(200, 50, 40, 255), 0.9f);
            }
            p.Frame(0, 0, 104, 78, new Color32(150, 152, 150, 255));
            p.Noise(0.02f);
            Save(p, "board_ward");
        }

        #endregion

        #region 1층 안내도

        // 메인 홀에 걸린 1층 안내도. 실제 격자를 줄여 그린다. 직원 전용 통로(이송 통로, 엘리베이터 홀)는 그리지 않는다.
        private static void DirectoryBoard(int[,] grid)
        {
            const int cell = 3, pad = 8, header = 18, legendW = 76;
            const int x0 = 0, x1 = 43;
            int y0 = 0, y1 = Mathf.Min(_gridH, Top + 23); // 유니티 y: 설계 y 20 ~ -22
            int mapW = (x1 - x0) * cell, mapH = (y1 - y0) * cell;
            int w = mapW + pad * 3 + legendW, h = mapH + pad * 2 + header;
            var p = new PixelCanvas(w, h, 5301);
            p.Fill(new Color32(34, 48, 66, 255));
            p.Bevel(0, 0, w, h, 1.1f, 0.75f);
            HangulText.Draw(p, pad, h - 15, "1층 안내", White);
            p.Rect(pad, h - 18, w - pad * 2, 1, new Color32(150, 160, 170, 255));

            (IntroZone[] zones, Color32 color, string label)[] legend =
            {
                (new[] { IntroZone.Hall }, new Color32(222, 214, 180, 255), "메인 홀"),
                (new[] { IntroZone.Ward, IntroZone.Exam }, new Color32(150, 190, 220, 255), "내과 병동"),
                (new[] { IntroZone.Garden }, new Color32(110, 160, 96, 255), "중정"),
                (new[] { IntroZone.Restroom }, new Color32(140, 200, 210, 255), "화장실"),
                (new[] { IntroZone.Staff, IntroZone.Control, IntroZone.Passage, IntroZone.Bay, IntroZone.Logistics, IntroZone.Care, IntroZone.Transfer },
                    new Color32(130, 140, 130, 255), "직원 구역")
            };
            for (int x = x0; x < x1 && x < _gridW; x++)
            for (int y = y0; y < y1; y++)
            {
                int v = grid[x, y];
                if (v == Void) continue;
                bool wall = v >= WallBase;
                var zone = (IntroZone)(wall ? v - WallBase : v);
                Color32 col = new(64, 70, 76, 255);
                if (!wall)
                    foreach (var entry in legend)
                        if (System.Array.IndexOf(entry.zones, zone) >= 0) col = entry.color;
                if (wall) col = new Color32(18, 22, 28, 255);
                p.Rect(pad + (x - x0) * cell, pad + (y - y0) * cell, cell, cell, col);
            }
            // 현 위치: 메인 홀 서쪽 벽 안내판 앞
            Vector2Int here = Cell(17, 12);
            p.Disc(pad + here.x * cell + 1.5f, pad + here.y * cell + 1.5f, 2.5f, SignRed);

            int lx = pad * 2 + mapW, ly = h - header - 16;
            foreach (var entry in legend)
            {
                p.Rect(lx, ly, 8, 8, entry.color);
                HangulText.Draw(p, lx + 12, ly - 1, entry.label, White);
                ly -= 16;
            }
            p.Disc(lx + 4f, ly + 4f, 2.5f, SignRed);
            HangulText.Draw(p, lx + 12, ly - 1, "현 위치", White);
            p.Noise(0.02f);
            Save(p, "board_directory");
        }

        #endregion
    }
}
