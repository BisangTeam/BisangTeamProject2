using System.IO;
using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 병원 게시물: 실제 포스터 사진 (2026-12-05 사용자 요청: "포스터는 빼고 실제로 찾아서 넣기").
    // 코드로 그린 포스터 대신, 공공기관이 배포한 포스터를 받아 Intro/Source~/posters/에 두고 빌드할 때 줄여 쓴다.
    // 안내 벽보(손 씻기, 기침 예절, 병문안, 감염병 행동요령, 독감 예방)는 한국어, 일반 포스터는 영어도 된다.
    // 팀이 다른 포스터를 쓰고 싶으면 같은 이름의 파일로 바꿔 넣고 빌더를 다시 돌리면 된다 (jpg·png, 세로 720px 안팎).
    // 출처는 README "병원 게시물"에 적었다.
    public static partial class IntroBuilder
    {
        private const string PosterDir = Root + "Source~/posters/";

        // (텍스처 이름, 사진 파일, 그림 높이 px). 폭은 사진 비율대로. 세로 0.8 m 포스터가 1 m에 128px 남짓.
        private static readonly (string tex, string file, int height)[] RealPosters =
        {
            ("poster_hands", "kr_handwash.jpg", 104), // 보건복지부·질병관리본부 '올바른 손씻기'
            ("poster_flu", "kr_flu.jpg", 104), // 서울특별시 인플루엔자 예방 5가지 수칙
            ("poster_cough", "kr_cough.jpg", 64), // 기침예절을 지켜주세요
            ("poster_visit", "kr_visit.jpg", 80), // 보건복지부 병문안 문화 개선 캠페인
            ("poster_mpox", "kr_mpox.jpg", 104), // 질병관리청 엠폭스 예방 및 행동요령
            ("poster_flu_wash", "en_flu_wash.jpg", 104), // CDC "Flu season is here — WASH"
            ("poster_handrub", "en_handrub.jpg", 104), // WHO "How to handrub? / How to handwash?"
            ("poster_touched", "en_touched.jpg", 104), // "What have you touched today?"
            ("poster_ppe", "en_ppe.jpg", 104), // CDC "Sequence for putting on PPE"
            ("poster_fall", "en_slip.jpg", 104), // "A spill, a slip, a hospital trip"
        };

        // FurnishArt(PosterArt, PhotoEquipmentArt) 뒤에 부른다.
        private static void PosterPhotoArt()
        {
            for (int i = 0; i < RealPosters.Length; i++)
            {
                (string tex, string file, int height) = RealPosters[i];
                PixelCanvas p = PosterPhoto(file, height, 9101 + i * 7);
                if (p != null) SaveRaw(p, tex);
            }
        }

        // 포스터 사진을 영역 평균으로 줄이고, 몇 해 붙어 있던 종이처럼 바래게 한다.
        private static PixelCanvas PosterPhoto(string file, int height, int seed)
        {
            string full = Path.Combine(Directory.GetParent(Application.dataPath)!.FullName, PosterDir + file);
            if (!File.Exists(full))
            {
                Report.AppendLine($"포스터 사진 없음: {PosterDir}{file}");
                return null;
            }
            var src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            src.LoadImage(File.ReadAllBytes(full));
            int width = Mathf.Max(8, Mathf.RoundToInt(height * src.width / (float)src.height));
            PixelCanvas shrunk = PixelCanvas.From(src, width, height);
            Object.DestroyImmediate(src);

            var p = new PixelCanvas(width, height, seed);
            System.Array.Copy(shrunk.C, p.C, p.C.Length);
            for (int i = 0; i < p.C.Length; i++) p.C[i].a = 255;

            // 형광등 아래 몇 해: 잉크가 조금 바래고 종이가 누렇다. 가장자리가 어둡고 결이 거칠다.
            PrintFade(p, 0.12f, new Color(1f, 0.96f, 0.86f), 0.22f, 0.035f);
            // 물 얼룩 하나와 손때 (손 닿는 아래쪽 귀퉁이)
            p.Stain(p.Rand(6, width - 6), p.Rand(height / 3, height - 8), p.Rand(5, 10), Rgb(150, 128, 92), 0.16f);
            p.Stain(p.Rand(2, 10), p.Rand(2, 12), 6f, Rgb(120, 110, 96), 0.12f);
            GrimeUp(p, 0.1f, 0.22f);
            // 네 귀퉁이 테이프: 누렇게 뜬 셀로판
            foreach ((int tx, int ty) in new[] { (0, 0), (width - 5, 0), (0, height - 4), (width - 5, height - 4) })
            for (int y = ty; y < ty + 4; y++)
            for (int x = tx; x < tx + 5; x++)
                p.Blend(x, y, Rgb(206, 190, 140), 0.32f);
            return p;
        }

        // 벽 포스터: 크기·높이를 미터로 받는다 (A2 0.42 × 0.594 m, 아래 끝 1.15 m).
        private static void PosterAt(Ctx c, string tex, int wx, int wy, char face, float along, float heightM = 0.594f, float bottomM = 1.15f) =>
            DecorFit(c, T(tex), wx, wy, face, along, bottomM / Mpu, heightM / Mpu, "Poster " + tex);

        // 메인 홀 게시물. 대기석에서 보이는 벽에 안내 벽보를 붙이고, 정문 옆과 화장실 쪽에 영어 포스터를 둔다.
        private static void HallPosters(Ctx c)
        {
            // 북쪽 벽, 1구역 병동 입구 왼쪽: 손 씻기와 독감 예방 (나란히)
            PosterAt(c, "poster_hands", 18, 5, 'S', -0.2f);
            PosterAt(c, "poster_flu", 18, 5, 'S', 0.2f);
            // 북쪽 벽, 접수대와 중앙진료부 문 사이: 기침 예절, 엠폭스 행동요령
            PosterAt(c, "poster_cough", 28, 5, 'S', -0.24f, 0.42f, 1.3f);
            PosterAt(c, "poster_mpox", 28, 5, 'S', 0.2f);
            // 동쪽 벽: 병문안 자제 캠페인, 그 아래 화장실 쪽으로 미끄럼 주의
            PosterAt(c, "poster_visit", 34, 7, 'W', 0f, 0.5f, 1.2f);
            PosterAt(c, "poster_fall", 34, 8, 'W', 0.1f);
            // 서쪽 벽, 1층 안내도 (16,10) 북쪽: 독감철 손 씻기 (영어). 014번 문은 (16,11), 그 아래 (16,12)는 도입부 덕트의 철창 자리다.
            PosterAt(c, "poster_flu_wash", 16, 9, 'E', 0f);
            // 대기석 동쪽 벽 (남자 화장실 바깥벽, 휠체어 옆): WHO 손 소독 방법
            PosterAt(c, "poster_handrub", 28, 12, 'W', 0f);

            // 화장실: 남자는 가운데 소변기 위, 여자는 기저귀 교환대 옆 (A3)
            PosterAt(c, "poster_hands", 31, 13, 'W', -0.33f, 0.42f, 1.5f);
            PosterAt(c, "poster_hands", 31, 13, 'E', 0.05f, 0.42f, 1.2f);
        }
    }
}
