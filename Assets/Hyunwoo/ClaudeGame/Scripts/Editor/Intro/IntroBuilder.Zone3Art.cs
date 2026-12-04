using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 3구역(지하 연구 시설) 그림. 평면은 IntroBuilder.Zone3Map.cs, 소품과 진행은 IntroBuilder.Zone3.cs.
    // 그림 방침(실사 로우폴리, AGENTS.md): 벽·바닥은 원선호의 사진 타일(wall_lab, wall_basement, wall_machine, wall_service)을 그대로 쓴다.
    // 여기서 만드는 것은 큰 판(이름판·안내문·안내도)과 빛나는 장치 화면뿐이다. 판은 PhotoFinish가 사진 결을 입히고,
    // 화면은 이름을 monitor_로 시작해 마감을 건너뛴다 (글자가 번지지 않게). 둥근 송출 장치는 TankArt 아틀라스(사진 마감)다.
    public static partial class IntroBuilder
    {
        // BuildArt에서 부른다
        private static void Zone3Art(int[,] grid)
        {
            Zone3Signs();
            Zone3Notices();
            Zone3Screens();
            TankArt("mesh_b2_core", Rgb(78, 84, 86), Rgb(120, 42, 36), null, 9301);
            B2Board(grid);
        }

        private static void Zone3Signs()
        {
            Plate("sign_b2_research", "B2 연구동", Night, White, 1);
            Plate("sign_b2_office", "연구원 사무실", Cream, Ink, 1);
            Plate("sign_b2_archive", "연구 자료 보관실", Cream, Ink, 1);
            Plate("sign_b2_control", "중앙 제어실", Night, White, 1);
            Plate("sign_b2_lab", "기관 제어 연구실", Cream, Ink, 1);
            Plate("sign_b2_obs", "실험 관찰실", Cream, Ink, 1);
            Plate("sign_b2_iso", "격리실", SignRed, White, 1);
            Plate("sign_b2_holding", "수용 구역 · 관계자 외 출입 금지", SignRed, White, 1);
            foreach (string cell in new[] { "A", "B", "C", "D" }) Plate("sign_b2_cell" + cell, "수용실 " + cell, Cream, Ink, 1);
            Plate("sign_b2_passage", "회수 통로", Night, Amber, 1);
            Plate("sign_b2_inner", "내부 조종실", Night, White, 1);
            Plate("sign_b2_plantway", "설비 통로", Night, Amber, 1);
            Plate("sign_b2_plant", "중앙 제어 설비실", Night, White, 1);
            Plate("sign_b2_power", "분전반 · 고압 주의", SignRed, White, 1);
        }

        private static void Zone3Notices()
        {
            Paper("notice_b2_holding", "수용 구역 출입", new[]
            {
                "출입 잠금은",
                "실험 관찰실",
                "조작대에서 푼다",
                "",
                "전실 안쪽 문은",
                "손으로 빗장을",
                "젖혀 연다"
            }, 128, 152, true);
            Paper("notice_b2_landing", "B2 승강장", new[]
            {
                "엘리베이터는",
                "1층 증축 관제실",
                "에서만 부른다",
                "",
                "피험체 이송 중",
                "승강장을 비울 것"
            }, 128, 140, false);
            Paper("notice_b2_breach", "수용 위반 시", new[]
            {
                "사이렌이 울리면",
                "회수 통로로",
                "",
                "회수 장치는",
                "내부 조종실",
                "안쪽 조작대"
            }, 128, 140, true);
        }

        private static void Zone3Screens()
        {
            // 중앙 제어실 둘레 장치
            ScreenText("monitor_b2_signal", ScreenRed, "제어 신호 끊김", "수신 개체 없음", "재가동 대기");
            ScreenText("monitor_b2_holding", ScreenAmber, "수용 구역", "잠금 해제됨", "원인 미상");
            ScreenText("monitor_b2_subjects", ScreenGreen, "A-07  수용실 C", "A-12  1층 대기", "");
            ScreenText("monitor_b2_power", ScreenAmber, "주 전원 정상", "예비 전원 대기", "");
            // 실험 관찰실: 격리실 화면과 수용 구역 출입 장치
            ScreenText("monitor_b2_iso", ScreenGreen, "격리실", "비어 있음", "");
            ScreenText("monitor_b2_gate_0", ScreenRed, "수용 구역 출입", "잠김", "[ 해제 ]");
            ScreenText("monitor_b2_gate_1", ScreenGreen, "수용 구역 출입", "해제됨", "전실 빗장 확인");
            // 내부 조종실 회수 장치
            ScreenText("monitor_b2_recall_0", ScreenAmber, "회수 장치", "대기", "");
            ScreenText("monitor_b2_recall_1", ScreenRed, "수용 위반", "수용실 C 개방", "회수 대기");
            ScreenText("monitor_b2_recall_2", ScreenGreen, "실험체 회수", "차단문 닫힘", "");
            // 중앙 제어 설비실 조작대
            ScreenText("monitor_b2_final_0", ScreenAmber, "제어 신호 정지", "주 전원 정상", "[ 재가동 ]");
            ScreenText("monitor_b2_final_1", ScreenAmber, "주 전원 차단", "예비 전원", "정지 레버 해제");
            ScreenText("monitor_b2_final_2", ScreenGreen, "제어 신호 송출", "전 개체 수신", "");
            var off = new PixelCanvas(96, 56, 9399);
            off.Fill(new Color32(6, 8, 8, 255));
            off.Noise(0.02f);
            Save(off, "monitor_b2_final_3");
            // 설비실 벽 화면 (꺼짐 / 송출)
            ScreenText("monitor_b2_sig_0", new Color32(70, 90, 80, 255), "신호 없음", "", "");
            ScreenText("monitor_b2_sig_1", ScreenGreen, "신호 송출", "▲▲▲", "");
        }

        // 중앙 제어실 서쪽 벽의 B2 안내도. 실제 격자를 줄여 그린다 (맵과 어긋나지 않는다).
        private static void B2Board(int[,] grid)
        {
            const int cell = 4, pad = 8, header = 18, legendW = 92;
            const int x0 = 96;
            int x1 = Mathf.Min(_gridW, 135);
            int y0 = Top + 12, y1 = Mathf.Min(_gridH, Top + 49); // 유니티 y: 설계 y -12 ~ -48
            if (x1 <= 120 || y0 >= y1)
            {
                Report.AppendLine("B2 안내도: 격자가 3구역까지 닿지 않아 그리지 못했다.");
                return;
            }
            int mapW = (x1 - x0) * cell, mapH = (y1 - y0) * cell;
            int w = mapW + pad * 3 + legendW, h = mapH + pad * 2 + header;
            var p = new PixelCanvas(w, h, 9311);
            p.Fill(new Color32(40, 44, 46, 255));
            p.Bevel(0, 0, w, h, 1.1f, 0.75f);
            HangulText.Draw(p, pad, h - 15, "B2 연구 시설", White);
            p.Rect(pad, h - 18, w - pad * 2, 1, new Color32(150, 156, 160, 255));

            (IntroZone[] zones, Color32 color, string label)[] legend =
            {
                (new[] { IntroZone.Restricted }, new Color32(196, 180, 90, 255), "승강장"),
                (new[] { IntroZone.Lab }, new Color32(170, 200, 186, 255), "연구동"),
                (new[] { IntroZone.Office }, new Color32(176, 168, 200, 255), "사무·자료"),
                (new[] { IntroZone.Control }, new Color32(110, 140, 190, 255), "중앙 제어실"),
                (new[] { IntroZone.Holding }, new Color32(150, 70, 64, 255), "수용 구역"),
                (new[] { IntroZone.Service, IntroZone.Core }, new Color32(130, 130, 120, 255), "설비")
            };
            for (int x = x0; x < x1; x++)
            for (int y = y0; y < y1; y++)
            {
                int v = grid[x, y];
                if (v == Void) continue;
                bool wall = v >= WallBase;
                var zone = (IntroZone)(wall ? v - WallBase : v);
                Color32 col = new(70, 74, 76, 255);
                if (!wall)
                    foreach (var entry in legend)
                        if (System.Array.IndexOf(entry.zones, zone) >= 0) col = entry.color;
                if (wall) col = new Color32(20, 22, 24, 255);
                p.Rect(pad + (x - x0) * cell, pad + (y - y0) * cell, cell, cell, col);
            }
            // 현 위치: 중앙 제어실 서쪽 벽 안내도 앞
            Vector2Int here = Cell(106, -35);
            p.Disc(pad + (here.x - x0) * cell + 2f, pad + (here.y - y0) * cell + 2f, 2.5f, SignRed);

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
            Save(p, "board_b2");
        }
    }
}
