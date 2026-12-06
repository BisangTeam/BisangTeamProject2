using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Hyunwoo._Scripts.RenderCore;
using Hyunwoo._Scripts.RenderObjects;
using Hyunwoo.Raycasting2D.Scripts;
using Jun.Enemies;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // JUN 씬(Assets/JUN/Scene/RealHyunzun_Main.unity)의 메인 홀과 벽 포스터를 손본다 (2026-12-06 사용자 요청, 인수인계 Docs/Handoff/2026-12-06_hall-pass.md).
    // 메뉴: Tools/Claude Game/메인 홀·포스터 손보기 (JUN Main). 여러 번 눌러도 결과가 같다.
    //  1) 정문 옆 창: 칸을 꽉 채운 납작한 밤 유리 → 벽 사이를 남긴 유리 + 알루미늄 틀·살·돌 창턱 상자 (HallWindows, 빌더와 같은 코드).
    //  2) 메인 홀 환풍구를 없앤다: 덕트 A·A1·A2와 홀 위 A3 토막, 홀 천장 철망, 입구 '메인 홀 (19,14)'·'남자 화장실 (28,11)'.
    //     도입부 철창 (16,12)과 1구역 덕트는 그대로다.
    //  3) 모든 구역의 포스터·안내문·게시판·액자·문 이름판을 키우고 눈높이로 내린다 (JunPosters). 다른 장식·손잡이·앞 가구와 겹치지 않게 한다.
    //  4) 07이 앞에서 덮치면 손 없이 바로 얼굴 (MonsterCapture.faceFromFront를 이 씬의 Enemy에서 켠다).
    // 이 씬의 다른 것은 건드리지 않는다 (JUN 씬은 사용자가 허락한 곳만 고친다).
    public static partial class IntroBuilder
    {
        [MenuItem("Tools/Claude Game/메인 홀·포스터 손보기 (JUN Main)")]
        public static void JunHallPassFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Debug.Log(JunHallPass());
        }

        public static void JunHallPassBatch() => Debug.Log(JunHallPass());

        public static string JunHallPass()
        {
            Report.Clear();
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != Z2ScenePath) scene = EditorSceneManager.OpenScene(Z2ScenePath, OpenSceneMode.Single);

            var c = new Ctx { Scene = scene, Tiles = LoadIntroTiles() };
            c.Grid = ReadGrid(scene, c.Tiles);
            JunPassContext(c);

            PendingTextures.Clear();
            EntranceArt();
            ImportPending();

            JunHallWindows(c);
            JunHallVents(c);
            JunPosters(c);
            JunCaptureFromFront(c);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Report.AppendLine(ArtPolicyCheck.Report(scene));
            Report.Insert(0, "JUN RealHyunzun_Main 메인 홀·포스터 손보기 완료\n");
            return Report.ToString();
        }

        private const string JunPassRootName = "Main Hall Pass (2026-12-06 창문)";

        private static void JunPassContext(Ctx c)
        {
            Transform level = Find(c.Scene, "Left/" + LevelName).transform;
            Transform old = level.Find(JunPassRootName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            Transform root = Go(JunPassRootName, level, Vector2.zero).transform;
            c.Level = root;
            c.Props = Go("Props", root, Vector2.zero).transform;
            c.Decor = Go("Wall Decor", root, Vector2.zero).transform;
            c.Lights = c.HallLights = c.Props;
            GameObject view = Find(c.Scene, "Left/Raycast Renderer");
            c.View = view != null ? view.GetComponent<RaycastRenderer2D>() : null;
        }

        #region 1) 창

        private static void JunHallWindows(Ctx c)
        {
            int removed = 0;
            foreach (Transform t in c.Scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToList())
            {
                if (t == null || t.IsChildOf(c.Level)) continue;
                if (t.name is HallWindowName or HallWindowFrameName or "Window Sill (창턱)")
                {
                    Object.DestroyImmediate(t.gameObject);
                    removed++;
                }
            }
            HallWindows(c);
            Report.AppendLine($"창: 옛 창·창턱 {removed}개를 지우고 정문 옆 창 {HallWindowCells.Length}개를 새로 달았다 (유리 {HallGlassW} m × {HallGlassH} m, 창턱 {HallGlassBottom} m).");
        }

        #endregion

        #region 2) 메인 홀 환풍구

        // 없앤 메인 홀 덕트 (설계 칸). A3은 홀 위 토막 (20,7)-(20,4)만 뺀다.
        private static readonly Vector2Int[][] HallGoneDucts =
        {
            Run((17, 7), (28, 7)),
            Run((28, 7), (28, 11)),
            Run((19, 7), (19, 14)),
            Run((20, 7), (20, 4))
        };

        private static readonly string[] HallGoneMouths = { "Vent 메인 홀 (19,14)", "Vent 남자 화장실 (28,11)" };

        private static void JunHallVents(Ctx c)
        {
            GameObject rootGo = Find(c.Scene, "Left/" + LevelName + "/" + Z2VentRootName);
            VentNetwork network = rootGo != null ? rootGo.GetComponent<VentNetwork>() : null;
            if (network == null)
            {
                Report.AppendLine("환풍구: VentNetwork를 못 찾아 메인 홀 환풍구를 그대로 두었다.");
                return;
            }
            const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
            var old = typeof(VentNetwork).GetField("cells", flags)!.GetValue(network) as byte[];
            if (old == null || old.Length != VentW * VentH || network.Width != VentW || network.Origin != VentOrigin)
            {
                Report.AppendLine("환풍구: 씬의 덕트 격자가 빌더 값과 달라 메인 홀 환풍구를 그대로 두었다.");
                return;
            }
            byte[] cells = (byte[])old.Clone();

            var gone = new byte[cells.Length];
            foreach (Vector2Int[] run in HallGoneDucts)
                for (int i = 1; i < run.Length; i++)
                    MarkDuct(gone, run[i - 1], run[i]);
            // 남는 덕트 (빌더 표 + 2구역 ZonePlan 덕트)와 겹치는 칸은 지우지 않는다.
            var keep = new byte[cells.Length];
            foreach (Vector2Int[] run in VentDucts)
                for (int i = 1; i < run.Length; i++)
                    MarkDuct(keep, run[i - 1], run[i]);
            foreach (var (_, run) in Z2DuctRuns)
                for (int i = 1; i < run.Length; i++)
                    MarkDuct(keep, run[i - 1], run[i]);
            int cleared = 0;
            for (int i = 0; i < cells.Length; i++)
            {
                if (gone[i] == 0 || keep[i] != 0 || cells[i] == (byte)VentNetwork.Cell.Solid) continue;
                cells[i] = (byte)VentNetwork.Cell.Solid;
                cleared++;
            }

            var mouths = ((List<VentMouth>)typeof(VentNetwork).GetField("mouths", flags)!.GetValue(network) ?? new List<VentMouth>())
                .Where(m => m != null).ToList();
            int removed = 0;
            foreach (VentMouth m in mouths.Where(m => HallGoneMouths.Contains(m.name)).ToList())
            {
                mouths.Remove(m);
                Object.DestroyImmediate(m.gameObject);
                removed++;
            }
            var notes = ((List<VentNote>)typeof(VentNetwork).GetField("notes", flags)!.GetValue(network) ?? new List<VentNote>())
                .Where(n => n != null).ToList();
            var below = ((List<RaycastSprite2D>)typeof(VentNetwork).GetField("seenBelow", flags)!.GetValue(network) ?? new List<RaycastSprite2D>())
                .Where(s => s != null).ToList();

            network.Setup(c.View != null ? c.View : (RaycastRenderer2D)typeof(VentNetwork).GetField("view", flags)!.GetValue(network),
                VentOrigin, VentCellSize, VentW, VentH, cells, mouths);
            network.SetExtras(notes, below);
            EditorUtility.SetDirty(network);

            foreach (VentNote note in notes)
                if (network.At(note.At) == VentNetwork.Cell.Solid)
                    Report.AppendLine($"환풍구: 쪽지 {note.name}이(가) 지운 덕트 위에 남았다. 옮겨야 한다.");
            int[] blob = Z2VentBlobs(cells, VentW, VentH, out int blobs);
            var mouthless = new HashSet<int>(Enumerable.Range(0, blobs));
            for (int i = 0; i < cells.Length; i++)
                if (blob[i] >= 0 && cells[i] == (byte)VentNetwork.Cell.Mouth) mouthless.Remove(blob[i]);
            Report.AppendLine($"환풍구: 메인 홀 덕트 {cleared}칸과 입구 {removed}개를 없앴다 (도입부 철창 (16,12)은 남김). 덕트 덩어리 {blobs}개" +
                              (mouthless.Count > 0 ? $", 입구 없는 덩어리 {mouthless.Count}개가 있다!" : "."));
        }

        #endregion

        #region 3) 포스터·액자·안내판

        private enum WallSign { None, Poster, Board, Frame, Plate }

        // 크기는 "적어도 이만큼" (여러 번 돌려도 같다), 높이는 가운데 높이 (m). 게임 눈높이는 1.05 m (벽 2.1 m의 가운데).
        private static (float minLong, float center) SignRule(WallSign kind) => kind switch
        {
            WallSign.Poster => (1.0f, 1.15f),
            WallSign.Board => (1.3f, 1.2f),
            WallSign.Frame => (0.85f, 1.15f),
            _ => (0f, 1.4f) // 문 이름판: 높이 0.32 m 이상 (아래 JunPosters)
        };

        private const float PlateMinHeight = 0.32f;

        // 장치·설비·자국·창 따위는 손대지 않는다 (인수인계 문서 "대상이 아닌 것").
        private static readonly string[] NotSigns =
        {
            "aed_box", "extinguisher_box", "sanitizer", "hydrant", "clock", "cctv", "emergency_light", "exit_sign", "call_", "vent", "handrail",
            "headwall", "window", "glass_glare", "mirror", "decal", "blood", "scrawl", "caution_tape", "electrical_panel", "intercom", "nurse_call",
            "phone_wall", "lock_", "elev_panel", "tv_off", "siren", "door_auto", "wall_court", "queue_board", "biohazard"
        };

        private static WallSign KindOf(RaycastWallDecoration2D d)
        {
            if (d.GetComponent<PictureFrame>() != null) return WallSign.Frame;
            string img = d.Image != null ? d.Image.name : "";
            if (NotSigns.Any(img.Contains)) return WallSign.None;
            if (img.StartsWith("poster_") || img.StartsWith("notice") || img == "jun_dock_notice" || img == "board_calendar") return WallSign.Poster;
            if (img.StartsWith("board_") || img == "bulletin" || img.StartsWith("whiteboard")) return WallSign.Board;
            if (img.StartsWith("sign_") || img.StartsWith("z2n_sign_") || img.StartsWith("jun_sign_")) return WallSign.Plate;
            return WallSign.None;
        }

        // 벽면 위의 사각형 (가로 = 벽을 따라 유닛, 세로 = 높이 m)
        private struct JunRect
        {
            public float A0, A1, Z0, Z1;
            public bool Overlaps(JunRect o) => A0 < o.A1 - 0.005f && o.A0 < A1 - 0.005f && Z0 < o.Z1 - 0.005f && o.Z0 < Z1 - 0.005f;
        }

        private sealed class JunFace
        {
            public Vector2 Normal, Tangent;
            public float Plane;
            public readonly List<(RaycastWallDecoration2D d, JunRect r)> Items = new();
        }

        private static void JunPosters(Ctx c)
        {
            var all = c.Scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<RaycastWallDecoration2D>(true)).ToList();
            var boxes = c.Scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<RaycastBox2D>(true))
                .Where(b => b.gameObject.activeInHierarchy).ToList();

            // 같은 벽면(방향 + 면의 자리)끼리 묶는다
            var faces = new List<JunFace>();
            JunFace FaceOf(RaycastWallDecoration2D d)
            {
                Vector2 n = d.transform.up, p = d.transform.position;
                foreach (JunFace f in faces)
                    if (Vector2.Dot(f.Normal, n) > 0.99f && Mathf.Abs(Vector2.Dot(p, f.Normal) - f.Plane) < 0.06f) return f;
                var face = new JunFace { Normal = n, Tangent = d.transform.right, Plane = Vector2.Dot(p, n) };
                faces.Add(face);
                return face;
            }

            JunRect RectOf(RaycastWallDecoration2D d, JunFace f)
            {
                float a = Vector2.Dot(d.transform.position, f.Tangent);
                return new JunRect { A0 = a - d.Width * 0.5f, A1 = a + d.Width * 0.5f, Z0 = d.Elevation * Mpu, Z1 = (d.Elevation + d.Height) * Mpu };
            }

            var targets = new List<(RaycastWallDecoration2D d, WallSign kind)>();
            foreach (RaycastWallDecoration2D d in all)
            {
                if (d == null || d.Image == null && d.GetComponent<PictureFrame>() == null) continue;
                WallSign kind = KindOf(d);
                if (kind != WallSign.None) targets.Add((d, kind));
                else FaceOf(d).Items.Add((d, RectOf(d, FaceOf(d))));
            }

            // 큰 것부터 자리를 잡는다 (게시판 → 포스터 → 액자 → 이름판)
            int changed = 0, kept = 0, shrunk = 0;
            foreach (var (d, kind) in targets.OrderBy(t => t.kind switch { WallSign.Board => 0, WallSign.Poster => 1, WallSign.Frame => 2, _ => 3 }))
            {
                JunFace f = FaceOf(d);
                JunRect before = RectOf(d, f);
                if (PlaceSign(c, d, kind, f, boxes, out JunRect after, out bool reduced))
                {
                    changed++;
                    if (reduced) shrunk++;
                }
                else
                {
                    after = before;
                    kept++;
                }
                f.Items.Add((d, after));
            }
            Report.AppendLine($"포스터·안내판·액자: {targets.Count}개 중 {changed}개를 키우고 눈높이로 옮겼다" +
                              (shrunk > 0 ? $" (그중 {shrunk}개는 자리가 좁아 덜 키웠다)" : "") +
                              (kept > 0 ? $", {kept}개는 맞는 자리가 없어 그대로 두었다." : "."));
        }

        private static bool PlaceSign(Ctx c, RaycastWallDecoration2D d, WallSign kind, JunFace f, List<RaycastBox2D> boxes, out JunRect placed,
            out bool reduced)
        {
            placed = default;
            reduced = false;
            var frame = d.GetComponent<PictureFrame>();
            float w = d.Width * Mpu, h = d.Height * Mpu; // m
            if (frame != null)
            {
                Vector2 s = frame.Size;
                w = s.x * Mpu;
                h = s.y * Mpu;
            }
            if (w <= 0.01f || h <= 0.01f) return false;

            (float minLong, float center) = SignRule(kind);
            float grow = kind == WallSign.Plate ? Mathf.Max(1f, PlateMinHeight / h) : Mathf.Max(1f, minLong / Mathf.Max(w, h));

            // 벽 칸: 장식이 붙은 칸과, 벽을 따라 양옆으로 이어진 벽 칸 하나씩 (앞이 바닥이어야 한다)
            Vector2 n = f.Normal, t = f.Tangent;
            Vector2 wallPoint = (Vector2)d.transform.position - n * 0.512f;
            Vector2Int cell = Vector2Int.FloorToInt(wallPoint);
            var step = new Vector2Int(Mathf.RoundToInt(t.x), Mathf.RoundToInt(t.y));
            var front = new Vector2Int(Mathf.RoundToInt(n.x), Mathf.RoundToInt(n.y));
            bool Usable(Vector2Int k) => IsWall(c.Grid, k.x, k.y) && IsFloor(c.Grid, k.x + front.x, k.y + front.y);
            float cellA = Vector2.Dot(new Vector2(cell.x + 0.5f, cell.y + 0.5f), t);
            float lo = cellA - 0.5f, hi = cellA + 0.5f;
            if (Usable(cell - step)) lo -= 1f;
            if (Usable(cell + step)) hi += 1f;
            lo += 0.04f;
            hi -= 0.04f;

            // 앞에 놓인 가구 (벽에서 0.7유닛 안, 벽을 따라 겹치는 것): 그 위로만 걸 수 있다
            float a = Vector2.Dot(d.transform.position, t);
            var blockers = new List<JunRect>();
            foreach (RaycastBox2D b in boxes)
            {
                if (b.transform.IsChildOf(d.transform)) continue;
                float top = (b.Elevation + b.Height) * Mpu;
                if (top < 0.25f || b.Elevation * Mpu > 1.9f) continue;
                Vector2 half = b.Size * 0.5f;
                Vector2 bx = b.transform.right * half.x, by = b.transform.up * half.y, bc = b.transform.position;
                float minD = float.MaxValue, maxD = float.MinValue, minA = float.MaxValue, maxA = float.MinValue;
                foreach (Vector2 corner in new[] { bc - bx - by, bc - bx + by, bc + bx - by, bc + bx + by })
                {
                    float depth = Vector2.Dot(corner, n) - f.Plane, along = Vector2.Dot(corner, t);
                    minD = Mathf.Min(minD, depth);
                    maxD = Mathf.Max(maxD, depth);
                    minA = Mathf.Min(minA, along);
                    maxA = Mathf.Max(maxA, along);
                }
                if (maxD < -0.02f || minD > 0.7f || maxA < lo - 1f || minA > hi + 1f) continue;
                blockers.Add(new JunRect { A0 = minA, A1 = maxA, Z0 = 0f, Z1 = top });
            }
            var obstacles = f.Items.Select(i => i.r).Concat(blockers).ToList();

            var scales = new List<float>();
            for (float s = grow; s > 1.001f; s -= 0.1f) scales.Add(s);
            scales.Add(1f);
            foreach (float scale in scales)
            {
                float nw = w * scale, nh = h * scale;
                float width = nw / Mpu;
                if (width > hi - lo) continue;
                float ca = Mathf.Clamp(a, lo + width * 0.5f, hi - width * 0.5f);
                var bottoms = new List<float> { center - nh * 0.5f };
                foreach (JunRect o in obstacles)
                    if (o.A0 < ca + width * 0.5f && ca - width * 0.5f < o.A1)
                    {
                        bottoms.Add(o.Z1 + 0.04f);
                        bottoms.Add(o.Z0 - 0.04f - nh);
                    }
                foreach (float bottom in bottoms.Where(z => z >= 0.3f && z + nh <= 2.0f).OrderBy(z => Mathf.Abs(z + nh * 0.5f - center)))
                {
                    var r = new JunRect { A0 = ca - width * 0.5f, A1 = ca + width * 0.5f, Z0 = bottom, Z1 = bottom + nh };
                    if (obstacles.Any(o => o.Overlaps(r))) continue;
                    // 너무 높이 밀려나면 (가운데가 1.75 m 넘게) 차라리 그대로 둔다
                    if (r.Z0 + nh * 0.5f > 1.75f && kind != WallSign.Plate) continue;
                    ApplySign(d, frame, scale, ca - a, t, bottom, nh);
                    placed = r;
                    reduced = scale < grow - 0.001f;
                    return true;
                }
            }
            return false;
        }

        private static void ApplySign(RaycastWallDecoration2D d, PictureFrame frame, float scale, float shiftAlong, Vector2 tangent, float bottomM, float heightM)
        {
            Undo.RecordObject(d.transform, "포스터 옮기기");
            d.transform.position += (Vector3)(tangent * shiftAlong);
            if (frame != null)
            {
                var so = new SerializedObject(frame);
                so.FindProperty("height").floatValue *= scale;
                so.FindProperty("width").floatValue *= scale;
                so.FindProperty("elevation").floatValue = bottomM / Mpu;
                so.ApplyModifiedPropertiesWithoutUndo();
                Vector2 size = frame.Size;
                d.Configure(d.Image, size.x, size.y, bottomM / Mpu);
            }
            else
                d.Configure(d.Image, d.Width * scale, heightM / Mpu, bottomM / Mpu);
            EditorUtility.SetDirty(d);
            if (frame != null) EditorUtility.SetDirty(frame);
        }

        #endregion

        #region 4) 잡기 연출

        private static void JunCaptureFromFront(Ctx c)
        {
            GameObject enemy = Find(c.Scene, "Left/Enemy");
            MonsterCapture capture = enemy != null ? enemy.GetComponent<MonsterCapture>() : null;
            if (capture == null)
            {
                Report.AppendLine("잡기 연출: Left/Enemy의 MonsterCapture를 못 찾았다.");
                return;
            }
            S(capture, "faceFromFront", true);
            Report.AppendLine("잡기 연출: 07이 앞에서 덮치면 손 없이 바로 얼굴 (faceFromFront 켬, 앞 60°).");
        }

        #endregion
    }
}
