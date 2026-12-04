using System.IO;
using UnityEditor;
using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 그림 방침(실사 로우폴리, 저장소 맨 위 AGENTS.md): 사진이 있는 가구는 앞면을 사진에서 바로 떼어 쓴다.
    // 낡은 철제 사무용 책상과 약품장 사진(HospitalFurniture)을 영역 평균으로 줄이고 밤빛에 맞춰 조금 어둡게 한다.
    // 사진에서 바로 만든 그림이므로 저장할 때 사진 마감(PhotoFinish)을 다시 입히지 않는다.
    public static partial class IntroBuilder
    {
        private const string FurniturePhotos = "Assets/Hyunwoo/Raycasting2D/Textures/HospitalFurniture/";
        private const string DeskPhoto = FurniturePhotos + "ReceptionDesk.png";
        private const string CabinetPhoto = FurniturePhotos + "MedicineCabinet.png";

        // Textures/Props 쪽 (ClaudeGameBuilder.BuildTextures 끝과 병원 다시 짓기 때 부른다)
        internal static void PropPhotoFronts()
        {
            // 서랍 세 칸 (책상 오른쪽 서랍 기둥), 책상 옆판 (가운데 무릎 들어가는 판)
            PhotoFront(PropDir + "desk_drawers.png", DeskPhoto, new Rect(0.736f, 0.035f, 0.217f, 0.625f), 32, 56);
            PhotoFront(PropDir + "desk_side.png", DeskPhoto, new Rect(0.30f, 0.12f, 0.40f, 0.42f), 32, 32);
            // 만화풍이던 공용 소품 면(자판기, 밸브, 계기판, 드럼통, 기름통, 바퀴)을 사진 재질로 다시 그린다 (IntroBuilder.PhotoKit.cs)
            PropPhotoArt();
        }

        // Intro/Textures 쪽 (FurnishArt 끝에서 부른다)
        private static void IntroPhotoFronts()
        {
            // 진열장: 약품장 앞면 전체 (위 유리문, 아래 철문). 발은 뺀다.
            PhotoFront(Tex + "cabinet_glass.png", CabinetPhoto, new Rect(0.02f, 0.065f, 0.96f, 0.92f), 48, 104);
            // 철제 비품함: 약품장 아래 왼쪽 문짝 하나
            PhotoFront(Tex + "cabinet_supply.png", CabinetPhoto, new Rect(0.04f, 0.10f, 0.43f, 0.37f), 40, 64);
            PropPhotoFronts();
        }

        // 처치실·화장실 벽 (타일보다 먼저 있어야 해서 BuildTiles에서 부른다).
        // 누렇게 바랜 흰 타일: 64×64가 벽 한 칸(2.1 m)이고 타일 한 장은 약 26 cm다.
        // 바탕에 콘크리트 사진의 결을 옅게 깔고, 줄눈은 검게 긋지 않고 조금 어둡게만 한다 (480×270 디더링에서 검은 격자로 뭉개지지 않게).
        // 아래쪽은 물때가 올라왔고, 깨진 타일과 떨어져 나간 타일이 몇 장 있다.
        private static void TileWall()
        {
            PixelCanvas grain = Photo(ConcretePhoto, 64, 64, new Color32(170, 170, 160, 255), new Rect(0.2f, 0.2f, 0.25f, 0.25f), 7801);
            float mean = 0f;
            foreach (Color32 g in grain.C) mean += g.r + g.g + g.b;
            mean = Mathf.Max(1f, mean / grain.C.Length);

            var p = new PixelCanvas(64, 64, 7801);
            var shade = new float[8, 8];
            for (int ty = 0; ty < 8; ty++)
            for (int tx = 0; tx < 8; tx++)
                shade[tx, ty] = 0.94f + p.Rand() * 0.1f;
            int missingX = p.Rand(1, 7), missingY = p.Rand(0, 3);
            for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                int tx = x / 8, ty = y / 8, lx = x % 8, ly = y % 8;
                Color32 g = grain.Get(x, y);
                float d = 1f + ((g.r + g.g + g.b) / mean - 1f) * 0.35f;
                float k = shade[tx, ty] * d;
                Color32 baseColor = new(198, 196, 182, 255);
                if (tx == missingX && ty == missingY)
                {
                    // 떨어져 나간 타일 자리: 시멘트 바탕이 드러난다
                    k = d * 0.62f;
                    baseColor = new Color32(150, 146, 134, 255);
                }
                else if (lx == 0 || ly == 0) baseColor = new Color32(164, 160, 144, 255); // 줄눈
                else if (lx == 1 || ly == 7) k *= 1.04f; // 유약 가장자리
                else if (lx == 7 || ly == 1) k *= 0.95f;
                float r = baseColor.r * k, gg = baseColor.g * k, b = baseColor.b * k;
                if (y < 18)
                {
                    // 바닥에서 올라온 물때
                    float t = (1f - y / 18f) * 0.4f;
                    r = Mathf.Lerp(r, 140f, t);
                    gg = Mathf.Lerp(gg, 126f, t);
                    b = Mathf.Lerp(b, 98f, t);
                }
                p.Set(x, y, new Color32((byte)Mathf.Clamp(r, 0, 255), (byte)Mathf.Clamp(gg, 0, 255), (byte)Mathf.Clamp(b, 0, 255), 255));
            }
            // 금 간 타일 몇 장
            for (int i = 0; i < 3; i++)
            {
                int cx = p.Rand(0, 8) * 8 + 1, cy = p.Rand(2, 8) * 8 + 1;
                p.Line(cx, cy + 6, cx + 3, cy + 3, new Color32(120, 116, 104, 255), 0.55f);
                p.Line(cx + 3, cy + 3, cx + 6, cy + 4, new Color32(120, 116, 104, 255), 0.45f);
            }
            // 위에서 흘러내린 얼룩 (이어 붙는 그림이라 감싸서 칠한다)
            for (int i = 0; i < 5; i++)
                StainWrap(p, p.Rand(0, 64), p.Rand(20, 60), p.Rand(3, 6), new Color32(150, 134, 100, 255), 0.18f);
            PhotoFinish.Raw.Add("wall_tile");
            Save(p, "wall_tile", true);
            ImportPending();
        }

        private static void PhotoFront(string path, string photo, Rect crop, int w, int h)
        {
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(photo) == null)
            {
                Report.AppendLine($"사진 없음: {photo} (칠한 그림 {Path.GetFileName(path)}을 그대로 둔다)");
                return;
            }
            PixelCanvas p = Photo(photo, w, h, new Color32(120, 128, 118, 255), crop, 1);
            Grade(p, 0.88f, 0.85f, new Color(1f, 0.98f, 0.94f));
            for (int i = 0; i < p.C.Length; i++) p.C[i].a = 255;
            PhotoFinish.Raw.Add(Path.GetFileNameWithoutExtension(path).ToLowerInvariant());
            p.Save(path, false);
        }
    }
}
