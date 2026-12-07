using System.Collections.Generic;
using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // JUN 씬 2구역(ZonePlan)의 문표와 새 소품 겉면.
    // 문표: PhotoSurface(사진 결을 다시 칠한 판) 위에 글자를 쓰고 Relief로 턱을 준다. 외곽선·넓은 단색 면 없이 (AGENTS.md "실사 로우폴리").
    // 기록물은 이 빌더에서 만들지 않는다 (2026-12-07 사용자 요청). 예전 Z2N_01~08 기록 에셋은 지우지 않고 남겨 두었다.
    public static partial class IntroBuilder
    {
        // 방 이름 → (문표 그림 이름, 문표 글자). 엘리베이터 전실은 "제한구역"으로 붙인다.
        private static readonly Dictionary<string, (string tex, string text)> Z2SignText = new()
        {
            ["제어실"] = ("z2n_sign_control", "제어실"), ["격리실"] = ("z2n_sign_iso", "격리실"),
            ["기밀문서실"] = ("z2n_sign_secret", "기밀문서실"), ["연구책임자실"] = ("z2n_sign_chief", "연구책임자실"),
            ["전용 승강기"] = ("z2n_sign_lift", "전용 승강기"), ["엘리베이터 전실"] = ("z2n_sign_restricted", "제한구역"),
            ["제한구역 통로"] = ("z2n_sign_restricted_way", "제한구역 통로"),
            ["안치실"] = ("z2n_sign_morgue", "안치실"), ["화장로실"] = ("z2n_sign_cremation", "화장로실"),
            ["약품 보관실"] = ("z2n_sign_pharm", "약품 보관실"), ["특수 처치실"] = ("z2n_sign_special_proc", "특수 처치실"),
            ["특수검사실"] = ("z2n_sign_special_exam", "특수검사실"), ["중환자실"] = ("z2n_sign_icu", "중환자실"),
            ["환자 인계실"] = ("z2n_sign_handover", "환자 인계실"), ["화장실"] = ("z2n_sign_wc", "화장실"),
            ["주사실"] = ("z2n_sign_injection", "주사실"),
            ["제1수술실"] = ("z2n_sign_or1", "제1수술실"), ["제2수술실"] = ("z2n_sign_or2", "제2수술실"), ["제3수술실"] = ("z2n_sign_or3", "제3수술실"),
            ["X선 촬영실"] = ("z2n_sign_xray", "X선 촬영실"), ["응급실"] = ("z2n_sign_er", "응급실"),
            ["CT 검사실"] = ("z2n_sign_ct", "CT 검사실"), ["채혈실"] = ("z2n_sign_blood", "채혈실")
        };

        // 구역별 문표 색 띠 (검사 파랑, 수술 초록, 직원 회색, 제한 빨강 따위)
        private static Color32 Z2Stripe(IntroZone zone) => zone switch
        {
            IntroZone.Exam or IntroZone.Clinic or IntroZone.Restroom => Rgb(52, 92, 132),
            IntroZone.Surgery => Rgb(54, 112, 92),
            IntroZone.Care or IntroZone.Transfer => Rgb(96, 128, 112),
            IntroZone.Control or IntroZone.Restricted or IntroZone.Holding or IntroZone.Annex => Rgb(140, 46, 40),
            IntroZone.Office or IntroZone.Staff => Rgb(104, 100, 92),
            _ => Rgb(120, 106, 70)
        };

        private static void Z2Art()
        {
            int seed = 9100;
            foreach (var (room, (tex, text)) in Z2SignText)
            {
                IntroZone zone = Z2Zones.TryGetValue(room, out IntroZone z) ? z : IntroZone.Clinic;
                Z2Plate(tex, text, Rgb(206, 204, 194), Rgb(46, 50, 54), Z2Stripe(zone), seed++);
            }
            // 경고 표지와 스위치 이름표
            Z2Plate("z2n_sign_staff_only", "관계자 외 출입 금지", Rgb(196, 190, 176), Rgb(120, 40, 34), Rgb(140, 46, 40), seed++);
            Z2Plate("z2n_sign_iso_warn", "격리 중 · 문 열지 말 것", Rgb(196, 186, 150), Rgb(110, 36, 30), Rgb(150, 120, 40), seed++);
            Z2Plate("z2n_sign_switch", "제한구역 해제 · 승강기 호출", Rgb(58, 60, 58), Rgb(206, 200, 176), Rgb(150, 120, 40), seed++);
            Z2Plate("z2n_sign_to_restricted", "제한구역 →", Rgb(200, 198, 186), Rgb(44, 48, 52), Rgb(140, 46, 40), seed++);
            Z2FurnaceArt();
        }

        // 사진 결 판 위에 쓴 문표 한 장 (높이 21px, 폭은 글자에 맞춘다. 40px보다 좁게 만들지 않는다).
        private static void Z2Plate(string name, string text, Color32 plate, Color32 ink, Color32 stripe, int seed)
        {
            int tw = HangulText.Width(text);
            int w = Mathf.Max(44, tw + 17), h = 21;
            PixelCanvas p = PhotoSurface(w, h, Mat.Plastic, plate, seed, 0.5f, 0.25f);
            PhotoRect(p, 0, 0, 4, h, Mat.Paint, stripe, seed + 7, 0.7f);
            ShadeRect(p, 4, 0, 1, h, 0.82f);
            HangulText.Draw(p, 10, 5, text, ink, 1f, 1);
            Relief(p, 0, 0, w, h, false, 0.12f);
            GrimeUp(p, 0.2f, 0.4f);
            // 나사 두 개
            p.Blend(2, h - 3, Rgb(150, 150, 146), 0.8f);
            p.Blend(w - 3, h - 3, Rgb(150, 150, 146), 0.8f);
            Soften(p, 0.15f);
            SaveRaw(p, name);
        }

        // 화장로 앞면 (1.6 m × 2.0 m를 64 × 80px): 금속 사진 결 판에 위로 여는 내화 문, 문 둘레 그을음, 아래 조작함.
        // 옆면·윗면은 같은 금속 결의 민판. 외곽선 없이 Relief로 턱만 준다.
        private static void Z2FurnaceArt()
        {
            const int w = 64, h = 80;
            PixelCanvas p = PhotoSurface(w, h, Mat.Metal, Rgb(120, 118, 110), 9301, 0.6f, 0.2f);
            // 내화 문 (가운데 위쪽): 짙은 철판, 그을린 둘레
            PhotoRect(p, 12, 30, 40, 34, Mat.Metal, Rgb(70, 66, 60), 9302, 0.7f);
            Relief(p, 12, 30, 40, 34, false, 0.2f);
            for (int y = 26; y < 70; y++)
            for (int x = 8; x < 56; x++)
            {
                bool rim = x < 12 || x >= 52 || y < 30 || y >= 64;
                if (!rim) continue;
                float d = Mathf.Min(Mathf.Min(x - 8, 55 - x), Mathf.Min(y - 26, 69 - y)) / 4f;
                p.Blend(x, y, Rgb(34, 30, 28), Mathf.Clamp01(0.55f - d * 0.3f));
            }
            // 문 위 가로 손잡이와 들보
            PhotoRect(p, 18, 58, 28, 3, Mat.Metal, Rgb(150, 150, 146), 9303, 0.5f);
            Relief(p, 18, 58, 28, 3, false, 0.25f);
            // 들여다보는 작은 창 (흐린 유리, 안쪽은 어둡다)
            PhotoRect(p, 28, 46, 8, 5, Mat.Plastic, Rgb(46, 40, 36), 9304, 0.4f);
            Relief(p, 28, 46, 8, 5, true, 0.2f);
            // 아래 조작함: 회색 판에 바랜 단추 둘과 다이얼
            PhotoRect(p, 10, 4, 44, 16, Mat.Plastic, Rgb(150, 148, 138), 9305, 0.5f);
            Relief(p, 10, 4, 44, 16, false, 0.15f);
            PhotoRect(p, 16, 9, 5, 5, Mat.Plastic, Rgb(120, 52, 44), 9306, 0.4f);
            PhotoRect(p, 24, 9, 5, 5, Mat.Plastic, Rgb(70, 96, 70), 9307, 0.4f);
            PhotoRect(p, 38, 8, 8, 8, Mat.Metal, Rgb(96, 96, 92), 9308, 0.5f);
            Relief(p, 38, 8, 8, 8, false, 0.2f);
            GrimeUp(p, 0.35f, 0.5f);
            Soften(p, 0.12f);
            SaveRaw(p, "z2n_furnace_front");

            PixelCanvas side = PhotoSurface(48, 80, Mat.Metal, Rgb(112, 110, 104), 9310, 0.55f, 0.2f);
            Relief(side, 0, 0, 48, 80, false, 0.1f);
            GrimeUp(side, 0.3f, 0.45f);
            SaveRaw(side, "z2n_furnace_side");
        }
    }
}
