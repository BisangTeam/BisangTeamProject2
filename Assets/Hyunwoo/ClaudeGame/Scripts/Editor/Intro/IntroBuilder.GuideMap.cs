using System.IO;
using System.Linq;
using Hyunwoo._Scripts.RenderObjects;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 2026-12-07 사용자가 준 "비상종합병원 원내 안내도" 그림(Docs/ZonePlan/원내_안내도.png)으로 병원 안의 지도를 모두 바꾼다.
    // 원본 그림은 ZonePlan 격자를 거의 그대로 줄인 것이다 (한 칸 ≈ 35 px, 설계 (0,-17)이 원본 (105, 200)).
    //
    // 만드는 그림 (그림 방침: 실사 로우폴리, AGENTS.md):
    //   board_guide_hall   메인 홀 서쪽 벽 안내판. 알루미늄 틀(사진 결) 안에 인쇄한 판, 바랜 색, 아래쪽 때, 현위치 빨간 점.
    //   board_guide_ward   1구역 병동 입구 안내판. 위와 같고 현위치만 다르다.
    //   board_guide_copy   관리실 벽의 흑백 복사본 (종이 사진 결, 테이프, 접힌 자국). JUN이 이 자리에 걸어 둔 1층 안내도를 바꾼다.
    //   ops_map            임무 문서 OPS-08-001의 첨부 지도. 흑백 복사본에 붉은 펜으로 전용 승강기 쪽 제한구역을 둘렀다.
    //
    // 메뉴: Tools/Claude Game/원내 안내도 바꾸기 (JUN Main). 여러 번 눌러도 결과가 같다.
    // JUN의 floor_map_hall.png, floor_map_ops.png 파일은 그대로 두고, 씬과 기록물이 새 그림을 가리키게만 한다.
    public static partial class IntroBuilder
    {
        private const string GuideSource = "Docs/ZonePlan/원내_안내도.png";
        private const string OpsMapPath = "Assets/JUN/Records/Paper/ops_map.png";
        private const string OpsOrderRecord = "Assets/JUN/Records/OPS-08-001_Order.asset";
        private const string HorrorScenePath = "Assets/Hyunwoo/Scene2/RealHyunzun_Main_Horror.unity";
        private const string GuideRootName = "Guide Maps (2026-12-07 원내 안내도)";

        // 안내판: 가로 1.4 m, 가운데 높이 1.2 m (메인 홀 다듬기의 게시판 규칙과 같다)
        private const float GuideBoardW = 1.4f, GuideCenterZ = 1.2f;

        // 원본에서 쓰는 부분 (위가 0인 픽셀 좌표): 제목과 지도, 바깥 여백은 뺀다.
        private static readonly RectInt GuideCrop = new(56, 28, 1888, 1470);

        // 현위치 (설계 칸)
        private static readonly Vector2 HereHall = new(17.3f, 10.5f); // 메인 홀 서쪽 벽 (16,10) 앞
        private static readonly Vector2 HereWard = new(21.4f, 4.4f);  // 병동 입구 동쪽 벽 (22,4) 앞

        // 붉은 펜 동그라미: 전용 승강기 (48,-15) 둘레
        private static readonly Vector2 OpsCircleAt = new(46.6f, -14.2f);

        [MenuItem("Tools/Claude Game/원내 안내도 바꾸기 (JUN Main)")]
        public static void GuideMapsFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Debug.Log(GuideMaps());
        }

        public static void GuideMapsBatch() => Debug.Log(GuideMaps());

        public static string GuideMaps()
        {
            Report.Clear();
            if (!GuideArt()) return Report.ToString();
            GuideOpsRecord();
            GuideScene(HorrorScenePath, false);
            GuideScene(Z2ScenePath, true); // JUN Main을 마지막에 열어 둔다
            AssetDatabase.SaveAssets();
            Report.Insert(0, "원내 안내도 바꾸기 완료\n");
            return Report.ToString();
        }

        #region 그림

        private static bool GuideArt()
        {
            string full = Path.Combine(Directory.GetParent(Application.dataPath)!.FullName, GuideSource);
            if (!File.Exists(full))
            {
                Report.AppendLine("안내도 원본이 없다: " + GuideSource);
                return false;
            }
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.LoadImage(File.ReadAllBytes(full));
            Color32[] src = tex.GetPixels32();
            int sw = tex.width, sh = tex.height;
            Object.DestroyImmediate(tex);

            PendingTextures.Clear();
            SaveRaw(GuideBoard(src, sw, sh, HereHall, 9301), "board_guide_hall");
            SaveRaw(GuideBoard(src, sw, sh, HereWard, 9311), "board_guide_ward");
            SaveRaw(GuideCopy(src, sw, sh, 248, 194, 6, 9321), "board_guide_copy");
            ImportPending();

            PixelCanvas ops = GuideCopy(src, sw, sh, 860, 672, 22, 9331);
            Vector2 at = GuideAt(OpsCircleAt, 860 - 44, 672 - 44) + new Vector2(22, 22);
            PenCircle(ops, at, 54f, 44f, Rgb(160, 26, 24), -0.6f);
            PhotoFinish.Raw.Add("ops_map");
            ops.Save(OpsMapPath, false);
            PendingTextures.RemoveAll(t => t.path == OpsMapPath);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            ImportOpsPaper(OpsMapPath);
            Report.AppendLine("그림: board_guide_hall, board_guide_ward, board_guide_copy, ops_map을 원내 안내도로 새로 그렸다.");
            return true;
        }

        // 원본의 GuideCrop 부분을 w×h로 영역 평균해 줄인다 (점 샘플로 줄이면 글자와 선이 반짝거린다).
        private static PixelCanvas GuideSample(Color32[] src, int sw, int sh, int w, int h, int seed)
        {
            var p = new PixelCanvas(w, h, seed);
            RectInt r = GuideCrop;
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int top = h - 1 - y;
                int x0 = r.x + x * r.width / w, x1 = Mathf.Max(x0 + 1, r.x + (x + 1) * r.width / w);
                int y0 = r.y + top * r.height / h, y1 = Mathf.Max(y0 + 1, r.y + (top + 1) * r.height / h);
                float cr = 0f, cg = 0f, cb = 0f;
                int n = 0;
                for (int j = y0; j < y1; j++)
                for (int i = x0; i < x1; i++)
                {
                    Color32 q = src[(sh - 1 - j) * sw + i];
                    cr += q.r;
                    cg += q.g;
                    cb += q.b;
                    n++;
                }
                p.Set(x, y, new Color32(Byte8(cr / n), Byte8(cg / n), Byte8(cb / n), 255));
            }
            return p;
        }

        // 설계 칸 → 줄인 그림(w×h, 아래가 0)의 픽셀
        private static Vector2 GuideAt(Vector2 cell, int w, int h)
        {
            float sx = 105f + cell.x * 35.1f, sy = 200f + (cell.y + 17f) * 34.9f;
            return new Vector2((sx - GuideCrop.x) * w / GuideCrop.width, h - 1 - (sy - GuideCrop.y) * h / GuideCrop.height);
        }

        // 벽에 단 안내판: 알루미늄 틀 + 인쇄한 판. 색은 햇빛에 조금 바랬고, 판 결이 비치고, 아래쪽에 때가 앉았다.
        private static PixelCanvas GuideBoard(Color32[] src, int sw, int sh, Vector2 here, int seed)
        {
            const int W = 256, H = 200, F = 4;
            PixelCanvas p = PhotoSurface(W, H, Mat.Metal, Rgb(150, 152, 150), seed, 0.6f, 0.15f);
            Relief(p, 0, 0, W, H, false, 0.14f);
            Relief(p, F - 1, F - 1, W - 2 * F + 2, H - 2 * F + 2, true, 0.12f);

            int iw = W - 2 * F, ih = H - 2 * F;
            PixelCanvas print = GuideSample(src, sw, sh, iw, ih, seed);
            PixelCanvas grain = PhotoSurface(iw, ih, Mat.Plastic, Rgb(128, 128, 128), seed + 1, 0.4f, 0f);
            for (int i = 0; i < print.C.Length; i++)
            {
                Color32 c = print.C[i];
                float l = Luma(c), k = Luma(grain.C[i]) / 128f;
                // 인쇄 잉크가 바래 채도가 조금 빠졌다
                print.C[i] = new Color32(Byte8(Mathf.Lerp(c.r, l, 0.22f) * k), Byte8(Mathf.Lerp(c.g, l, 0.22f) * k),
                    Byte8(Mathf.Lerp(c.b, l, 0.22f) * k), 255);
            }
            PrintFade(print, 0.1f, new Color(1f, 0.97f, 0.9f), 0.22f, 0.035f);
            YouAreHere(print, GuideAt(here, iw, ih), 3.1f);
            Paste(p, print, F, F);

            // 덮개 판에 비친 흐린 빛 띠 (왼쪽 위에서 오른쪽 아래로)
            for (int y = F; y < H - F; y++)
            for (int x = F; x < W - F; x++)
            {
                float d = (x - F) * 0.55f + (H - F - y) - 70f;
                if (Mathf.Abs(d) < 9f) p.Scale(x, y, 1f + 0.06f * (1f - Mathf.Abs(d) / 9f));
            }
            p.Stain(W * 0.78f, H * 0.2f, 14f, Rgb(118, 106, 84), 0.07f);
            p.Stain(W * 0.18f, H * 0.12f, 10f, Rgb(96, 92, 80), 0.06f);
            p.Scratches(7, 0.07f);
            GrimeUp(p, 0.16f, 0.3f);
            Soften(p, 0.12f);
            return p;
        }

        // 현위치: 흰 테두리를 두른 빨간 점 (안내판에 흔한 표시). 가장자리는 부드럽게.
        private static void YouAreHere(PixelCanvas p, Vector2 at, float r)
        {
            int reach = Mathf.CeilToInt(r + 2.5f);
            for (int y = Mathf.FloorToInt(at.y) - reach; y <= Mathf.CeilToInt(at.y) + reach; y++)
            for (int x = Mathf.FloorToInt(at.x) - reach; x <= Mathf.CeilToInt(at.x) + reach; x++)
            {
                if (!p.Inside(x, y)) continue;
                float halo = SoftEllipse(x, y, at.x, at.y, r + 1.3f, r + 1.3f);
                if (halo > 0f) p.Blend(x, y, Rgb(232, 228, 216), 0.9f * halo);
                float dot = SoftEllipse(x, y, at.x, at.y, r, r);
                if (dot > 0f) p.Blend(x, y, Rgb(196, 38, 32), dot);
            }
        }

        // 흑백 복사본: 종이 사진 결 위에 회색 토너. 가장자리가 바랬고, 네 귀퉁이에 테이프, 가운데 접힌 자국.
        private static PixelCanvas GuideCopy(Color32[] src, int sw, int sh, int w, int h, int margin, int seed)
        {
            PixelCanvas p = PhotoSurface(w, h, Mat.Card, Rgb(210, 206, 194), seed, 0.3f, 0.12f);
            AgeEdges(p);
            int iw = w - 2 * margin, ih = h - 2 * margin;
            PixelCanvas print = GuideSample(src, sw, sh, iw, ih, seed);
            for (int y = 0; y < ih; y++)
            for (int x = 0; x < iw; x++)
            {
                float l = Luma(print.Get(x, y)) / 255f;
                // 복사기는 옅은 바탕을 날리고 진한 곳을 더 진하게 찍는다
                float toner = Mathf.Clamp01((0.93f - l) * 1.35f);
                if (p.Rand() < 0.0015f) toner = Mathf.Max(toner, 0.35f + 0.3f * p.Rand());
                float k = 1f - toner * (0.86f + 0.1f * p.Rand());
                p.Scale(x + margin, y + margin, k);
            }
            int tape = Mathf.Max(5, w / 22);
            foreach (Vector2Int c in new[] { new Vector2Int(0, 0), new Vector2Int(w - tape * 2, 0), new Vector2Int(0, h - tape), new Vector2Int(w - tape * 2, h - tape) })
                p.RectBlend(c.x, c.y, tape * 2, tape, Rgb(214, 200, 150), 0.38f);
            OpsCrease(p, h / 2);
            p.Stain(w * 0.66f, h * 0.3f, w * 0.06f, Rgb(140, 120, 90), 0.06f);
            GrimeUp(p, 0.08f, 0.2f);
            Soften(p, 0.15f);
            return p;
        }

        // 붉은 볼펜으로 두 번 감아 그린 동그라미. 굵기와 힘이 고르지 않고 끝이 조금 겹친다.
        private static void PenCircle(PixelCanvas p, Vector2 at, float rx, float ry, Color32 ink, float tilt)
        {
            float cos = Mathf.Cos(tilt * 0.3f), sin = Mathf.Sin(tilt * 0.3f);
            const float turns = 1.18f;
            int steps = Mathf.CeilToInt((rx + ry) * Mathf.PI * turns * 2f);
            for (int s = 0; s <= steps; s++)
            {
                float t = s / (float)steps;
                float a = 2.3f + t * turns * Mathf.PI * 2f;
                float wobble = 1f + 0.035f * Mathf.Sin(a * 3f + 1.1f) + 0.02f * Mathf.Sin(a * 7f) + 0.05f * t;
                float ex = Mathf.Cos(a) * rx * wobble, ey = Mathf.Sin(a) * ry * wobble;
                var q = new Vector2(at.x + ex * cos - ey * sin, at.y + ex * sin + ey * cos);
                float press = Mathf.Lerp(0.55f, 0.92f, 0.5f + 0.5f * Mathf.Sin(a * 1.7f)) * (t > 0.92f ? (1f - t) / 0.08f * 0.7f + 0.3f : 1f);
                float width = 1.6f + 0.7f * press;
                for (int y = Mathf.FloorToInt(q.y - 2f); y <= Mathf.CeilToInt(q.y + 2f); y++)
                for (int x = Mathf.FloorToInt(q.x - 2f); x <= Mathf.CeilToInt(q.x + 2f); x++)
                {
                    if (!p.Inside(x, y)) continue;
                    float d = Vector2.Distance(new Vector2(x, y), q);
                    if (d > width) continue;
                    p.Blend(x, y, ink, 0.5f * press * (1f - d / (width + 0.5f)));
                }
            }
        }

        #endregion

        #region 씬과 기록물

        private static void GuideOpsRecord()
        {
            var record = AssetDatabase.LoadAssetAtPath<ScriptableObject>(OpsOrderRecord);
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(OpsMapPath);
            if (record == null || sprite == null)
            {
                Report.AppendLine("임무 문서: 기록물이나 새 지도 그림을 찾지 못했다.");
                return;
            }
            var so = new SerializedObject(record);
            SerializedProperty images = so.FindProperty("<Image>k__BackingField");
            if (images == null)
            {
                Report.AppendLine("임무 문서: 첨부 그림 칸을 찾지 못했다.");
                return;
            }
            if (images.arraySize == 0) images.arraySize = 1;
            images.GetArrayElementAtIndex(0).objectReferenceValue = sprite;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(record);
            AssetDatabase.SaveAssetIfDirty(record);
            Report.AppendLine("임무 문서 OPS-08-001: 첨부 지도를 ops_map(원내 안내도 복사본 + 붉은 펜 동그라미)으로 바꿨다.");
        }

        private static void GuideScene(string path, bool wardBoard)
        {
            if (!File.Exists(Path.Combine(Directory.GetParent(Application.dataPath)!.FullName, path)))
            {
                Report.AppendLine("씬 없음: " + path);
                return;
            }
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != path) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

            Texture2D hall = T("board_guide_hall"), copy = T("board_guide_copy"), ward = T("board_guide_ward");
            int boards = 0, copies = 0;
            foreach (RaycastWallDecoration2D d in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<RaycastWallDecoration2D>(true)).ToList())
            {
                string img = d.Image != null ? d.Image.name : "";
                if (img is "board_directory" or "board_guide_hall")
                {
                    GuideFit(d, hall, GuideBoardW / Mpu, GuideCenterZ / Mpu);
                    boards++;
                }
                else if (img is "floor_map_hall" or "board_guide_copy")
                {
                    GuideFit(d, copy, d.Width, d.Elevation + d.Height * 0.5f);
                    copies++;
                }
            }

            string ward2 = "";
            if (wardBoard)
            {
                var c = new Ctx { Scene = scene, Tiles = LoadIntroTiles() };
                c.Grid = ReadGrid(scene, c.Tiles);
                Transform level = Find(scene, "Left/" + LevelName).transform;
                Transform old = level.Find(GuideRootName);
                if (old != null) Object.DestroyImmediate(old.gameObject);
                Transform root = Go(GuideRootName, level, Vector2.zero).transform;
                c.Level = c.Decor = root;
                float h = GuideBoardW / Mpu * ward.height / ward.width;
                DecorFit(c, ward, 22, 4, 'W', 0f, GuideCenterZ / Mpu - h * 0.5f, h, "Guide Map Board (병동 입구 안내도)");
                ward2 = ", 1구역 병동 입구 동쪽 벽 (22,4)에 안내판을 새로 달았다";
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Report.AppendLine($"{Path.GetFileNameWithoutExtension(path)}: 메인 홀 안내판 {boards}개, 관리실 복사본 {copies}개를 바꿨다{ward2}.");
            if (wardBoard) Report.AppendLine(ArtPolicyCheck.Report(scene));
        }

        // 그림을 바꾸고 너비는 그대로(또는 정한 값), 높이는 그림 비율, 가운데 높이는 center(유닛)로 맞춘다.
        private static void GuideFit(RaycastWallDecoration2D d, Texture2D tex, float width, float center)
        {
            float height = width * tex.height / tex.width;
            S(d, "image", tex);
            S(d, "width", width);
            S(d, "height", height);
            S(d, "elevation", center - height * 0.5f);
        }

        #endregion
    }
}
