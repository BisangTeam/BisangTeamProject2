using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Hyunwoo._Scripts.Gameplay;
using Hyunwoo._Scripts.RenderObjects;
using Hyunwoo._Scripts.Write;
using Hyunwoo.HumanBodySystem;
using Hyunwoo.Raycasting2D.Scripts;
using Jun.Enemies;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 천장 위 환풍구 덕트를 깐다. 도입부 탈의실 → 관리실(튜토리얼), 메인 홀·1구역, 2구역 앞쪽, 2구역 안쪽(보관소 너머) 네 덩어리이고 서로 이어지지 않는다.
    //  · 덕트는 설계 칸 가운데를 잇는 한 줄 통로다 (덕트 한 칸 0.5유닛 = 1.05m, 설계 한 칸에 덕트 두 칸).
    //  · 입구는 방 벽 아래쪽 환기구 철망이다. 덕트 쪽 구멍 칸은 그 벽 칸 가운데에 있다 (벽 속으로 내려가는 수직 통로).
    //  · 철창(bars)이 박힌 구멍은 드나들 수 없고, 덕트 안에서 얼굴을 대고 방을 내다보기만 한다 (팀의 IronGrille 그림으로 짓는다).
    //    잠긴 문·빗장 너머(간호사 탈의실, 물리치료실, 환자 이송 통로, 2구역 보관소·엘리베이터 홀)와 도입부에서 본 메인 홀은 철창으로만 보인다.
    //  · 철망 칸은 덕트 바닥에 철망을 깐 곳이다. 덕트에서는 아래 방이 내려다보이고, 방에서는 천장에 철망이 보인다.
    //  · 덕트의 역할: 환자 이송 통로(2구역 문 너머)를 철창으로 찾고, 배선실 위 막다른 곳의 쪽지에서 2구역 문 번호를 얻는다.
    //    2구역에서는 두 번째 길이다. 걸어서 갈 수 있는 곳끼리만 잇고, 잠긴 곳(보관소, 엘리베이터 홀)은 철창으로만 들여다본다.
    //    07은 덕트에 들어오지 않는다 (VentStalker는 아래에서 따라올 뿐이다).
    // 지켜야 할 것: 중정(x 10~16, y -3~2) 위로는 지나가지 않는다 (하늘이다). 정원 복도 위(y -5)는 x 18에서 끊는다.
    //   x 19~20으로 이으면 철문 S1(19,-5)을 건너뛰는 길이 된다. 꺾인 복도 끝 y -8은 x 28까지만 (2구역 문 앞).
    //   2구역 앞쪽 덩어리는 보관소 문(55,-17)·세척실 빗장(54,-33)을 넘지 않는다. 안쪽 덩어리는 보관소부터 시작한다.
    // 런타임: VentNetwork(덕트 칸·그리기), VentMouth(입구·철창), VentCrawler(기어가기·내다보기), VentNote(쪽지),
    //   VentMap(뇌 지도), VentStalker(07).
    public static partial class IntroBuilder
    {
        private const float VentCellSize = 0.5f;
        // 설계 칸 (x, y)의 가운데가 덕트 칸 (2x+3, 39-2y)의 가운데에 오도록 잡은 원점 (유니티 월드)
        // 2026-12-07: JUN 씬 2구역 평면의 덕트가 y 18까지 내려가 격자를 아래로 네 칸 늘렸다 (예전 원점 (-1.25, 4.75), 높이 106).
        //   예전 격자로 지은 씬은 Z2Vents가 칸을 옮겨 담는다 (Z2RegridVents).
        private static readonly Vector2 VentOrigin = new(-1.25f, 0.75f);
        private const int VentW = 152, VentH = 114; // 설계 x 74, y 19 ~ -37
        private const string VentMapName = "Vent Map (환풍구 안 뇌 지도)";
        private const string Organs = "Right/PlayerUI/Player Panel/Player/";

        // 덕트 (설계 칸을 잇는 꺾은선)
        // 덕트는 두 덩어리로 나뉜다. 서로 이어지지 않는다 (잠긴 문·반드시 지나야 하는 곳을 덕트로 건너뛰지 않게).
        //  1) 도입부 튜토리얼: 탈의실 남쪽 벽 아래 → 직원 전용 복도 위(천장 철망) → 벽 속 → 관리실 (관리실 문은 안에서 잠겨 있다).
        //     환기시설 보수 요청서에 적힌 그대로 두 방의 환기 통로가 이어져 있다. 가운데에서 동쪽으로 갈라진 끝의 철창으로 메인 홀이 보인다.
        //  2) 메인 홀 · 1구역: 014번 문을 지난 뒤. 빗장 지름길(S1, S2)과 2구역 문 너머는 철창으로만 보인다.
        private static readonly Vector2Int[][] VentDucts =
        {
            // ── 도입부 튜토리얼 (2026-12-05 새 평면) ──
            Run((13, 10), (13, 14)),               // 탈의실 남쪽 벽 → 복도 위 → 관리실 북쪽 벽으로 내려간다
            Run((13, 12), (16, 12)),               // 가운데 갈래: 벽 속을 지나 메인 홀 서쪽 벽 철창 (014번 문 바로 남쪽)

            // ── 메인 홀 ──
            // 2026-12-06 사용자 요청으로 메인 홀에는 환풍구를 두지 않는다 (도입부 철창 (16,12)만 남는다).
            // 예전 덕트 A (17,7)-(28,7), A1 남자 화장실 (28,7)-(28,11), A2 홀 남쪽 벽 (19,7)-(19,14), 홀 천장 철망 (25,7)·(19,11)을 뺐다.
            Run((20, 4), (20, 2)),                 // A3: 정원 복도(아래)에서 간호사실로 (예전에는 홀 위 (20,7)부터 내려왔다)

            // ── 1구역 남쪽: 정원 복도 아래 · 간호사실 · 간호사 휴게실 ──
            Run((8, 4), (20, 4)),                  // B: 정원 복도(아래)
            Run((20, 2), (28, 2)),                 // N1: 간호사실 → 간호사 휴게실
            Run((28, 2), (28, 5)),                 // 휴게실 남쪽 벽으로 (탁자 반대편, 소파 옆)
            Run((28, 2), (28, -3), (26, -3)),      // 간호사 탈의실 천장을 지나 서쪽 벽 철창으로 (직원 복도·S1 너머라 내려가지 못한다)
            Run((8, 2), (7, 2)),                   // 물리치료실 철창 (S2 빗장 안쪽이라 내려가지 못한다)

            // ── 중정 둘레 ──
            Run((18, 4), (18, -5)),                // C: 정원 복도(동)
            Run((18, -3), (19, -3)),               // 투약 준비실로
            Run((8, 4), (8, -5)),                  // E: 정원 복도(서)
            Run((1, -5), (18, -5)),                // D: 정원 복도(위). x 18에서 끝난다
            Run((4, -5), (4, -2)),                 // 처치실과 상담실 사이 벽 속으로 내려가 처치실로
            Run((4, -5), (4, -7)),                 // 104호 천장 철망까지 (벽마다 침대·옷장이라 내려가는 곳은 없다)
            Run((8, -5), (8, -7)),                 // 105호 천장 철망까지
            Run((16, -5), (16, -6)),               // 샤워·목욕실로

            // ── 병실 복도 ──
            Run((1, -5), (1, -11)),                // 서쪽 연결 복도
            Run((1, -11), (17, -11)),              // W: 병실 복도
            Run((1, -11), (0, -11)),               // 병실 복도 서쪽 끝 벽 철창 (복도 전체가 내다보인다)
            Run((3, -11), (3, -12)),               // 환자 휴게실로
            Run((11, -11), (11, -14)),             // 102호 천장 철망까지 (내려가는 곳은 없다)

            // ── 꺾인 복도 ──
            Run((17, -11), (17, -13), (23, -13), (23, -8), (28, -8)),
            Run((17, -11), (20, -11)),             // 배선실 위 막다른 곳 (숨어든 직원의 쪽지)
            Run((17, -13), (17, -17)),             // 린넨실 위를 지나 안쪽 벽으로
            Run((23, -12), (26, -12)),             // 장비 보관실로
            Run((28, -8), (28, -9)),               // 병동 창고로 (2구역 문 바로 앞에서 꺾는다)
            Run((28, -8), (28, -7), (29, -7)),     // 2구역 문 옆 벽 속 → 환자 이송 통로 철창

            // ── 2구역 앞쪽: 검사 대기·영상의학·회복실·관제실·수술부·사무 구역 (보관소 문 앞까지) ──
            Run((36, -12), (36, -5), (32, -5), (32, 1), (30, 1)), // 검사 대기실 위 → 외래 대기 복도 서쪽 벽
            Run((36, -5), (36, 0), (40, 0)),       // 접수 직원실 동쪽 벽
            Run((30, -12), (44, -12)),             // 영상 검사 준비실 위
            Run((30, -12), (29, -12)),             // 환자 탈의실 서쪽 벽
            Run((39, -12), (39, -11)),             // 검사 대기실 북쪽 벽
            Run((35, -12), (35, -17)),             // MRI 검사실 동쪽 벽
            Run((42, -12), (42, -33)),             // CT 검사실·영상 조종실·마취 준비실·참관실 위를 지나 의료진 복도로
            Run((42, -21), (37, -21)),             // 영상 조종실 남쪽 벽
            Run((42, -19), (46, -19)),             // 관제실 서쪽 벽
            Run((44, -12), (45, -12), (45, -3), (64, -3)), // 회복실 서쪽 위 → 휴게실 → 당직실 동쪽 벽
            Run((51, -3), (51, -1)),               // 회복실 남쪽 벽
            Run((55, -1), (55, -6)),               // 휴게실 남쪽 벽 · 공동 사무실 남쪽 벽
            Run((51, -3), (51, -9), (53, -9)),     // 공동 사무실 서쪽 벽
            Run((58, -3), (58, -17)),              // 의무기록실 위 → 보관소 남쪽 벽 철창 (보관소 문은 과장실에서 연다)
            Run((42, -24), (30, -24)),             // 환자 이송 복도 위 → 수술 전 대기실 서쪽 벽
            Run((32, -24), (32, -29), (30, -29)),  // 손 세척실 서쪽 벽
            Run((32, -29), (32, -32), (42, -32)),  // 의료진 전용 복도 위 (고리)
            Run((42, -32), (44, -32), (44, -33), (49, -33)),
            Run((49, -28), (49, -35), (51, -35)),  // 수술실 3 서쪽 벽 · 수술 장비 보관실 동쪽 벽

            // ── 2구역 안쪽: 보관소·멸균·물류·기계실 (엘리베이터 홀은 철창) ──
            Run((53, -22), (60, -22)),             // 보관소 서쪽 벽 → 나·다 열 사이 통로 위
            Run((60, -19), (60, -34)),             // 보관소 동쪽 위 → 물류 이송 통로 위
            Run((60, -20), (62, -20)),             // 엘리베이터 홀 서쪽 벽 철창 (장치를 켜기 전에는 잠긴 곳)
            Run((60, -29), (54, -29)),             // 멸균실 위 → 서쪽 벽
            Run((57, -29), (57, -36)),             // 세척실 북쪽 벽
            Run((60, -30), (63, -30)),             // 물류 이송 통로 동쪽 벽
            Run((60, -33), (74, -33))              // 증축 복도 위를 건너 기계실 동쪽 벽
        };

        // 방으로 내려가는 곳: 벽 칸, 철망이 바라보는 쪽(방 쪽, 설계 N/S/E/W), 방 이름, 철창(내려가지 못하고 내다보기만).
        // 침대·세면대·사물함이 막지 않고 기어 나와 설 자리가 있는 벽만 골랐다
        // (101~106호는 벽마다 침대·옷장이 붙어 있어 내지 않고, 104·105호는 천장 철망만 둔다).
        private static readonly (int x, int y, char face, string room, bool bars)[] VentMouthSpecs =
        {
            (13, 10, 'N', "탈의실", false),         // 덮개 고정 장치가 부서진 탈의실 환풍구. 여기서 바람 소리가 난다.
            (13, 14, 'S', "관리실", false),
            (16, 12, 'E', "메인 홀 (도입부 철창)", true),

            (28, 5, 'N', "간호사 휴게실", false),
            (26, -3, 'E', "간호사 탈의실", true),
            (7, 2, 'W', "물리치료실", true),
            (19, -3, 'E', "투약 준비실", false),
            (4, -2, 'W', "처치실", false),
            (16, -6, 'N', "샤워·목욕실", false),
            (3, -12, 'N', "환자 휴게실", false),
            (0, -11, 'E', "병실 복도", true),
            (17, -17, 'S', "린넨실", false),
            (26, -12, 'N', "장비 보관실", false),
            (28, -9, 'N', "병동 창고", false),
            (18, -11, 'E', "배선실", false),          // 2026-12-04: 쪽지(H_21)까지 두 칸. 병동 창고 메모(H_30)가 알려 준다
            (29, -7, 'E', "환자 이송 통로", true),

            // 2구역 앞쪽
            (30, 1, 'E', "외래 대기 복도", false),
            (40, 0, 'W', "접수 직원실", false),
            (29, -12, 'E', "환자 탈의실", false),
            (39, -11, 'S', "검사 대기실", false),
            (35, -17, 'W', "MRI 검사실", false),
            (37, -21, 'N', "영상 조종실", false),
            (46, -19, 'E', "중앙 수술 관제실", false),
            (42, -33, 'S', "의료진 전용 복도", false),
            (64, -3, 'W', "당직실", false),
            (51, -1, 'N', "중앙 회복실", false),
            (55, -1, 'N', "의료진 휴게실", false),
            (55, -6, 'N', "공동 사무실", false),
            (53, -9, 'E', "공동 사무실", false),
            (58, -17, 'N', "의료 기록 보관소", true),
            (30, -24, 'E', "수술 전 대기실", false),
            (30, -29, 'E', "손 세척실", false),
            (49, -28, 'E', "수술실 3", false),
            (51, -35, 'W', "수술 장비 보관실", false),

            // 2구역 안쪽 (보관소 너머)
            (53, -22, 'E', "의료 기록 보관소", false),
            (62, -20, 'E', "엘리베이터 홀", true),
            (54, -29, 'E', "멸균실", false),
            (57, -36, 'S', "세척실", false),
            (63, -30, 'W', "물류 이송 통로", false),
            (74, -33, 'W', "기계실", false)
        };

        // 철망 칸 (설계 칸). 덕트 위에 있어야 한다.
        private static readonly (int x, int y)[] VentGrateCells =
        {
            // 도입부: 직원 전용 복도 천장 (탈의실 → 관리실 덕트가 지나는 곳)
            (13, 11),
            (22, 2), (12, 4), (18, 0), (8, -1), (6, -5), (14, -5),
            (5, -11), (9, -11), (13, -11), (1, -8), (20, -13), (23, -10), (26, -8), (11, -14), (4, -7), (8, -7),
            // 2구역: 검사 대기실, 회복실 둘, CT실, 마취 준비실, 영상 검사 준비실 둘 / 멸균실, 물류 통로, 보관소
            (36, -7), (45, -8), (51, -6), (42, -17), (42, -26), (35, -13), (40, -12),
            (56, -29), (60, -32), (57, -22)
        };

        private static Vector2Int[] Run(params (int x, int y)[] points) => points.Select(p => new Vector2Int(p.x, p.y)).ToArray();

        // 설계 칸 가운데가 들어가는 덕트 칸
        private static Vector2Int VentCellOf(Vector2Int design)
        {
            Vector2 world = P(design.x + 0.5f, design.y + 0.5f);
            return new Vector2Int(Mathf.FloorToInt((world.x - VentOrigin.x) / VentCellSize),
                Mathf.FloorToInt((world.y - VentOrigin.y) / VentCellSize));
        }

        private static bool VentIn(Vector2Int v) => v.x >= 0 && v.y >= 0 && v.x < VentW && v.y < VentH;

        private static void BuildVents(Ctx c)
        {
            Transform root = Go("Vents (환풍구)", c.Level, Vector2.zero).transform;
            var cells = new byte[VentW * VentH];

            foreach (Vector2Int[] duct in VentDucts)
                for (int i = 1; i < duct.Length; i++)
                    MarkDuct(cells, duct[i - 1], duct[i]);

            foreach (var (x, y) in VentGrateCells)
            {
                Vector2Int v = VentCellOf(new Vector2Int(x, y));
                if (!VentIn(v) || cells[v.y * VentW + v.x] == (byte)VentNetwork.Cell.Solid)
                {
                    Report.AppendLine($"환풍구: 철망 ({x},{y})이 덕트 위에 있지 않다.");
                    continue;
                }
                cells[v.y * VentW + v.x] = (byte)VentNetwork.Cell.Grate;
            }

            var mouths = new List<VentMouth>();
            foreach (var spec in VentMouthSpecs)
            {
                Vector2Int v = VentCellOf(new Vector2Int(spec.x, spec.y));
                if (!VentIn(v) || cells[v.y * VentW + v.x] == (byte)VentNetwork.Cell.Solid)
                {
                    Report.AppendLine($"환풍구: 입구 ({spec.x},{spec.y}) {spec.room}에 덕트가 닿지 않는다.");
                    continue;
                }
                cells[v.y * VentW + v.x] = (byte)VentNetwork.Cell.Mouth;
                mouths.Add(spec.bars
                    ? BuildVentBars(c, root, spec.x, spec.y, spec.face, spec.room)
                    : BuildVentMouth(c, root, spec.x, spec.y, spec.face, spec.room));
            }

            List<VentNote> notes = BuildVentNotes(c, root, cells);
            GameObject enemy = Find(c.Scene, "Left/Enemy");
            var below = new List<RaycastSprite2D>();
            Transform visual = enemy != null ? enemy.transform.Find("Visual") : null;
            if (visual != null && visual.TryGetComponent(out RaycastSprite2D monsterSprite)) below.Add(monsterSprite);
            else Report.AppendLine("환풍구: Left/Enemy/Visual(07 그림)을 못 찾아 철망 아래 07이 보이지 않는다.");

            var network = root.gameObject.AddComponent<VentNetwork>();
            network.Setup(c.View, VentOrigin, VentCellSize, VentW, VentH, cells, mouths);
            network.SetTextures(T("duct_wall"), T("duct_floor"), T("duct_ceiling"), T("duct_grate"), T("duct_shaft"), T("ceiling_grate"));
            network.SetExtras(notes, below);
            EditorUtility.SetDirty(network);

            WireVentCrawler(c, network);
            WireVentMap(c, network);
            WireVentStalker(c.Scene);
            CheckVents(c, cells, mouths);
            VentAscii(c, cells, mouths, notes);
        }

        // 덕트 바닥의 쪽지와 핏자국. 배선실 위 막다른 곳에 숨어든 직원이 2구역 문 번호를 남겼다.
        private static List<VentNote> BuildVentNotes(Ctx c, Transform root, byte[] cells)
        {
            var notes = new List<VentNote>();
            Transform group = Go("Duct Floor (덕트 바닥 쪽지·핏자국)", root, Vector2.zero).transform;
            notes.Add(DuctThing(group, "Note (쪽지) H_21", PropTex("paper_memo"), 20.62f, -10.44f, 23f, new Vector2(0.17f, 0.21f),
                c.Records.Hospital.DuctNote, c.Reader));
            notes.Add(DuctThing(group, "Blood (손자국)", T("blood_smear"), 20.3f, -10.62f, -12f, new Vector2(0.3f, 0.26f), null, null));
            notes.Add(DuctThing(group, "Blood (끌린 자국)", T("blood_drag"), 19.35f, -10.5f, 90f, new Vector2(0.2f, 0.9f), null, null));
            foreach (VentNote note in notes)
            {
                Vector2Int v = new(Mathf.FloorToInt((note.At.x - VentOrigin.x) / VentCellSize),
                    Mathf.FloorToInt((note.At.y - VentOrigin.y) / VentCellSize));
                if (!VentIn(v) || cells[v.y * VentW + v.x] == (byte)VentNetwork.Cell.Solid)
                    Report.AppendLine($"환풍구: {note.name}이(가) 덕트 밖에 있다.");
            }
            return notes;
        }

        private static VentNote DuctThing(Transform parent, string name, Texture2D image, float x, float y, float angle, Vector2 size,
            RecordLinkSO record, RaycastDocumentReader reader)
        {
            if (image == null) Report.AppendLine($"환풍구: {name} 그림이 없다.");
            GameObject go = Go(name, parent, P(x, y), angle);
            var note = go.AddComponent<VentNote>();
            note.Setup(image, size, record, reader);
            EditorUtility.SetDirty(note);
            return note;
        }

        // 두 설계 칸 가운데 사이를 덕트로 잇는다 (가로나 세로로만).
        private static void MarkDuct(byte[] cells, Vector2Int from, Vector2Int to)
        {
            if (from.x != to.x && from.y != to.y)
            {
                Report.AppendLine($"환풍구: 덕트 {from}-{to}가 비스듬하다. 가로나 세로로만 잇는다.");
                return;
            }
            Vector2Int a = VentCellOf(from), b = VentCellOf(to);
            Vector2Int step = new(System.Math.Sign(b.x - a.x), System.Math.Sign(b.y - a.y));
            for (Vector2Int v = a;; v += step)
            {
                if (VentIn(v) && cells[v.y * VentW + v.x] == (byte)VentNetwork.Cell.Solid)
                    cells[v.y * VentW + v.x] = (byte)VentNetwork.Cell.Duct;
                if (v == b || step == Vector2Int.zero) break;
            }
        }

        // 방 벽 아래 환기구 철망. 처음에는 선호 님의 루버 환풍구 그림, 뜯고 나면 검은 구멍과 바닥에 떨어진 철망.
        private static VentMouth BuildVentMouth(Ctx c, Transform root, int x, int y, char face, string room)
        {
            Vector2Int u = Cell(x, y);
            Vector2Int n = face switch { 'N' => Vector2Int.up, 'S' => Vector2Int.down, 'E' => Vector2Int.right, _ => Vector2Int.left };
            var wallCenter = new Vector2(u.x + 0.5f, u.y + 0.5f);
            float angle = Mathf.Atan2(n.y, n.x) * Mathf.Rad2Deg - 90f;

            GameObject go = Go($"Vent {room} ({x},{y})", root, wallCenter + (Vector2)n * 0.56f, angle);
            var mouth = go.AddComponent<VentMouth>();
            Transform roomPoint = Go("Room Point", go.transform, wallCenter + (Vector2)n * 0.85f, angle).transform;

            // 바닥에서 3cm 위, 너비 0.88m · 높이 0.44m
            GameObject closed = Decor(c, SeonhoArt("vent"), x, y, face, 0f, 0.03f, 0.42f, 0.21f, go.transform, "Grille (닫힘)");
            GameObject open = Go("Opened (뜯김)", go.transform, wallCenter, angle);
            Decor(c, T("vent_mouth_open"), x, y, face, 0f, 0.03f, 0.42f, 0.21f, open.transform, "Hole");

            // 뜯어 낸 철망은 구멍 옆 바닥에 비스듬히 놓인다. 방 안쪽으로 칸이 더 있는 쪽에 둔다.
            Vector2Int dn = face switch { 'N' => new(0, -1), 'S' => new(0, 1), 'E' => new(1, 0), _ => new(-1, 0) };
            var dt = new Vector2Int(Mathf.Abs(dn.y), Mathf.Abs(dn.x));
            Vector2Int roomCell = new(x + dn.x, y + dn.y);
            Vector2Int beside = Cell(roomCell.x + dt.x, roomCell.y + dt.y);
            int side = IsFloor(c.Grid, beside.x, beside.y) ? 1 : -1;
            Vector2 lying = new Vector2(x + 0.5f, y + 0.5f) + (Vector2)dn * 0.98f + (Vector2)dt * (0.3f * side);
            FloorDecal(c, SeonhoArt("vent"), lying.x, lying.y, angle + 17f * side, 0.88f, 0.44f, open.transform);
            open.SetActive(false);

            mouth.Setup(wallCenter, roomPoint, closed, open, room);
            EditorUtility.SetDirty(mouth);
            return mouth;
        }

        // 철창이 박힌 환기구. 팀이 만든 철창(Raycasting2D/IronGrille)의 창살·문설주 그림으로 벽 아래 구멍 크기만 하게 짓는다.
        // 방에서는 검은 구멍 앞에 철창이 보이고 드나들 수 없다. 덕트 안에서는 여기에 얼굴을 대고 방을 내다본다 (VentCrawler).
        private const string GrilleTex = "Assets/Hyunwoo/Raycasting2D/Textures/IronGrille/";

        private static VentMouth BuildVentBars(Ctx c, Transform root, int x, int y, char face, string room)
        {
            Vector2Int u = Cell(x, y);
            Vector2Int n = face switch { 'N' => Vector2Int.up, 'S' => Vector2Int.down, 'E' => Vector2Int.right, _ => Vector2Int.left };
            var wallCenter = new Vector2(u.x + 0.5f, u.y + 0.5f);
            float angle = Mathf.Atan2(n.y, n.x) * Mathf.Rad2Deg - 90f;

            GameObject go = Go($"Vent Bars {room} ({x},{y})", root, wallCenter + (Vector2)n * 0.56f, angle);
            var mouth = go.AddComponent<VentMouth>();
            Transform roomPoint = Go("Room Point", go.transform, wallCenter + (Vector2)n * 0.85f, angle).transform;
            Transform peekPoint = Go("Peek Point (눈을 대는 자리)", go.transform, wallCenter + (Vector2)n * 0.53f, angle).transform;

            GameObject hole = Go("Hole (구멍)", go.transform, wallCenter, angle);
            Decor(c, T("vent_mouth_open"), x, y, face, 0f, 0.03f, 0.42f, 0.21f, hole.transform, "Hole");

            // 단위 m. 벽면에서 방 쪽으로 6cm까지. 구멍(0.88 × 0.44m, 바닥에서 6cm)을 조금 넘게 감싼다.
            Transform bars = Go("Bars (철창)", go.transform, wallCenter + (Vector2)n * 0.5f, angle).transform;
            Texture2D Grille(string file) => AssetDatabase.LoadAssetAtPath<Texture2D>(GrilleTex + file + ".png");
            Texture2D jambL = Grille("LeftJamb"), jambR = Grille("RightJamb"), ret = Grille("JambReturn");
            Texture2D head = Grille("HeadRail"), sill = Grille("Sill"), stock = Grille("StockEnd");
            Texture2D[] pickets = { Grille("PicketA"), Grille("PicketB"), Grille("PicketC"), Grille("PicketD") };
            if (head == null || pickets[0] == null) Report.AppendLine("환풍구: IronGrille 철창 그림을 못 찾았다 (" + GrilleTex + ").");
            Box(bars, "Sill", 0f, 0.03f, 0.98f, 0.06f, 0.04f, 0.04f, DarkC, sill, sill, ret, head);
            Box(bars, "Head rail", 0f, 0.03f, 0.98f, 0.06f, 0.52f, 0.04f, DarkC, head, head, ret, sill);
            Box(bars, "Left jamb", -0.47f, 0.03f, 0.04f, 0.06f, 0.04f, 0.52f, DarkC, jambL, jambR, ret, stock);
            Box(bars, "Right jamb", 0.47f, 0.03f, 0.04f, 0.06f, 0.04f, 0.52f, DarkC, jambR, jambL, ret, stock);
            for (int i = 0; i < 6; i++)
            {
                float bx = (i - 2.5f) * 0.135f;
                Texture2D p = pickets[i % pickets.Length], q = pickets[(i + 1) % pickets.Length];
                Box(bars, "Bar " + (i + 1), bx, 0.03f, 0.024f, 0.024f, 0.08f, 0.44f, DarkC, p, q, ret, stock);
            }
            Solid(bars, 0.98f, 0.06f, 0f, 0.03f);

            mouth.Setup(wallCenter, roomPoint, null, hole, room);
            mouth.SetupBars(peekPoint, bars.gameObject);
            EditorUtility.SetDirty(mouth);
            return mouth;
        }

        // Map Player에 붙이는 기어가기
        private static void WireVentCrawler(Ctx c, VentNetwork network)
        {
            var crawler = Add<VentCrawler>(c.Player);
            S(crawler, "network", network);
            S(crawler, "view", c.View);
            S(crawler, "move", c.Player.GetComponent<PlayerMove>());
            S(crawler, "interactor", c.Player.GetComponent<PlayerInteractor>());
            GameObject hand = Find(c.Scene, Organs + "Hand");
            S(crawler, "hand", hand != null ? hand.GetComponent<HandModule>() : null);
            S(crawler, "hud", c.Hud);
            S(crawler, "bodyCollider", c.Player.GetComponent<CircleCollider2D>());
            S(crawler, "barTexture", AssetDatabase.LoadAssetAtPath<Texture2D>(GrilleTex + "PicketA.png"));

            // 덕트 안에서는 숨기·문 열기·벽에 손자국 내기를 멈춘다.
            var pause = new List<Object>();
            foreach (Behaviour b in new Behaviour[]
                         { c.Player.GetComponent<HidingController2D>(), c.Player.GetComponent<RaycastDoorInteractor2D>() })
                if (b != null) pause.Add(b);
            pause.AddRange(c.Scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<WallMarker2D>(true)));
            SArray(crawler, "pauseInside", pause);
        }

        // 덕트 안에서 평소 미니맵(석민의 TileMiniMap) 대신 그리는 뇌 지도. 미니맵의 자식으로 둬서 뇌에 피가 없으면 같이 꺼진다.
        private static void WireVentMap(Ctx c, VentNetwork network)
        {
            TileMiniMap mini = c.Scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<TileMiniMap>(true)).FirstOrDefault();
            if (mini == null)
            {
                Report.AppendLine("환풍구: TileMiniMap을 못 찾아 덕트 안 뇌 지도를 못 붙였다.");
                return;
            }
            Transform old = mini.transform.Find(VentMapName);
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var go = new GameObject(VentMapName, typeof(RectTransform), typeof(CanvasRenderer));
            go.layer = mini.gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(mini.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var map = go.AddComponent<VentMap>();

            var miniSo = new SerializedObject(mini);
            S(map, "network", network);
            S(map, "player", c.Player.transform);
            S(map, "zoom", miniSo.FindProperty("zoom").objectReferenceValue);
            // 덕트 안에서는 뇌 지도(BrainMap)를 끄고 덕트 지도를 그린다. 뇌 지도가 없으면 석민의 미니맵을 끈다.
            Transform brain = mini.transform.Find(BrainMapName);
            BrainMap brainMap = brain != null ? brain.GetComponent<BrainMap>() : null;
            S(map, "normalMap", brainMap != null ? (Object)brainMap : mini);
            // 뇌 지도에도 덕트 길과 입구를 그린다 (BrainMap.CacheDucts).
            if (brainMap != null) S(brainMap, "vents", network);
            S(map, "walls", miniSo.FindProperty("walls").objectReferenceValue);
            GameObject ear = Find(c.Scene, Organs + "Ear");
            S(map, "ear", ear != null ? ear.GetComponent<EarModule>() : null);
            S(map, "monster", c.H != null ? c.H.Monster : null);
        }

        // 07이 아래층에서 덕트 속 소리를 쫓는다. 07 감각 연결(MonsterSenses)에서도 부른다.
        private static void WireVentStalker(Scene scene)
        {
            GameObject enemy = Find(scene, "Left/Enemy");
            GameObject player = Find(scene, "Left/Map Player");
            if (enemy == null || player == null) return;
            var stalker = Add<VentStalker>(enemy);
            S(stalker, "ai", enemy.GetComponent<MonsterFSM>());
            S(enemy.GetComponent<MonsterFSM>(), "vent", player.GetComponent<VentCrawler>());
            S(stalker, "visual", enemy.GetComponentInChildren<EnemyVisual>(true));
            S(stalker, "crawler", player.GetComponent<VentCrawler>());
        }

        // 07은 JUN이 만든 모습 그대로 보인다: Visual의 RaycastSprite2D를 EnemyVisual·Animator가 8방향 걷기·멈춤·알아챔 그림으로 바꾼다.
        // 예전에 붙였던 입체 몸(MonsterModel3D, RaycastMesh2D)이 남아 있으면 떼어 낸다. 스크립트를 지운 뒤라 빈 컴포넌트로 남은 것도 뗀다.
        private static void RemoveMonsterModel(GameObject enemy)
        {
            Transform visual = enemy.transform.Find("Visual");
            if (visual == null)
            {
                Report.AppendLine("Left/Enemy/Visual을 못 찾았다.");
                return;
            }
            int removed = 0;
            if (visual.GetComponents<Component>().Any(part => part == null))
            {
                try
                {
                    removed += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(visual.gameObject);
                }
                catch (System.Exception e)
                {
                    Report.AppendLine("07: Visual의 빈 컴포넌트를 떼지 못했다 (" + e.Message + "). 인스펙터에서 Missing Script를 지울 것.");
                }
            }
            foreach (RaycastMesh2D mesh in visual.GetComponents<RaycastMesh2D>())
            {
                Object.DestroyImmediate(mesh, true);
                removed++;
            }
            foreach (Component part in visual.GetComponents<Component>())
            {
                if (part == null || part.GetType().Name != "MonsterModel3D") continue;
                Object.DestroyImmediate(part, true);
                removed++;
            }
            if (removed > 0) Report.AppendLine($"07: 예전 입체 몸 컴포넌트 {removed}개를 떼고 JUN의 07 그림으로 돌렸다.");
            if (visual.GetComponent<EnemyVisual>() == null || visual.GetComponent<Animator>() == null)
                Report.AppendLine("07: Visual에 EnemyVisual이나 Animator가 없다. JUN의 Enemy 1 프리팹을 확인할 것.");
        }

        // 덕트가 몇 덩어리로 나뉘는지, 덩어리마다 어느 방으로 내려가는지 적는다.
        // 덩어리끼리는 이어지면 안 된다 (도입부 ↔ 메인 홀은 014번 문, 철창 너머는 잠긴 문·빗장 너머).
        private static void CheckVents(Ctx c, byte[] cells, List<VentMouth> mouths)
        {
            int open = cells.Count(v => v != (byte)VentNetwork.Cell.Solid);
            var part = new Dictionary<Vector2Int, int>();
            int parts = 0;
            for (int y = 0; y < VentH; y++)
            for (int x = 0; x < VentW; x++)
            {
                var first = new Vector2Int(x, y);
                if (cells[y * VentW + x] == (byte)VentNetwork.Cell.Solid || part.ContainsKey(first)) continue;
                part[first] = parts;
                var queue = new Queue<Vector2Int>();
                queue.Enqueue(first);
                while (queue.Count > 0)
                {
                    Vector2Int v = queue.Dequeue();
                    foreach (Vector2Int d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                    {
                        Vector2Int w = v + d;
                        if (!VentIn(w) || cells[w.y * VentW + w.x] == (byte)VentNetwork.Cell.Solid || part.ContainsKey(w)) continue;
                        part[w] = parts;
                        queue.Enqueue(w);
                    }
                }
                parts++;
            }
            for (int i = 0; i < parts; i++)
            {
                IEnumerable<string> rooms = mouths.Where(m =>
                        part.TryGetValue(new Vector2Int(Mathf.FloorToInt((m.VentPoint.x - VentOrigin.x) / VentCellSize),
                            Mathf.FloorToInt((m.VentPoint.y - VentOrigin.y) / VentCellSize)), out int p) && p == i)
                    .Select(m => m.Barred ? m.RoomName + "(철창)" : m.RoomName);
                Report.AppendLine($"환풍구 덩어리 {i + 1}: {string.Join(", ", rooms)}");
            }
            if (parts != 4) Report.AppendLine($"환풍구: 덩어리가 {parts}개다. 도입부 튜토리얼, 메인 홀·1구역, 2구역 앞쪽, 2구역 안쪽, 네 개여야 한다.");

            // 철망 앞(벽면에서 ClearDepth까지, 철망 너비)에 가구·소품·다른 벽 장식이 없는지, 서서 철망을 볼 수 있는지.
            // 기어 나온 플레이어가 서는 자리(벽면에서 0.35)와 몸 둘레까지 본다.
            // 손으로 옮긴 소품도 이 자리에서 본다. 바닥 얼룩(높이가 거의 없는 상자)은 괜찮다.
            const float ClearDepth = 0.75f;
            // 이번에 칠한 타일(2구역 따위)이 벽 충돌체에 아직 반영되지 않았을 수 있다.
            foreach (var tiles in c.Scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<UnityEngine.Tilemaps.TilemapCollider2D>(true)))
                tiles.ProcessTilemapChanges();
            Physics2D.SyncTransforms();
            Collider2D playerCollider = c.Player.GetComponent<Collider2D>();
            RaycastBox2D[] boxes = c.Level.GetComponentsInChildren<RaycastBox2D>(false);
            RaycastSprite2D[] sprites = c.Level.GetComponentsInChildren<RaycastSprite2D>(false);
            RaycastWallDecoration2D[] decor = c.Level.GetComponentsInChildren<RaycastWallDecoration2D>(false);
            foreach (VentMouth mouth in mouths)
            {
                Vector2Int design = DesignCell(Mathf.FloorToInt(mouth.RoomPoint.x), Mathf.FloorToInt(mouth.RoomPoint.y));
                Vector2Int u = Cell(design.x, design.y);
                if (!IsFloor(c.Grid, u.x, u.y)) Report.AppendLine($"환풍구: {mouth.name} 앞 ({design.x},{design.y})이 바닥이 아니다.");

                Vector2 n = mouth.transform.up;
                var tangent = new Vector2(Mathf.Abs(n.y), Mathf.Abs(n.x));
                Vector2 face = mouth.VentPoint + n * 0.5f;
                Vector2 zone = face + n * (ClearDepth * 0.5f);
                var blockers = new HashSet<string>();
                foreach (Collider2D hit in Physics2D.OverlapBoxAll(zone, new Vector2(0.5f, ClearDepth), mouth.transform.eulerAngles.z))
                {
                    if (hit.isTrigger || hit == playerCollider || hit.transform.IsChildOf(mouth.transform)) continue;
                    if (hit.gameObject.layer == WallLayer || hit.GetComponent<UnityEngine.Tilemaps.TilemapCollider2D>() != null) continue;
                    blockers.Add(hit.name);
                }
                foreach (RaycastBox2D box in boxes)
                    if (!box.transform.IsChildOf(mouth.transform) && box.Elevation < 0.3f && box.Height > 0.02f &&
                        BoxInZone(box, zone, n, tangent, ClearDepth * 0.5f)) blockers.Add(box.name);
                foreach (RaycastSprite2D sprite in sprites)
                {
                    Vector2 off = (Vector2)sprite.transform.position - zone;
                    if (Mathf.Abs(Vector2.Dot(off, tangent)) < 0.35f && Mathf.Abs(Vector2.Dot(off, n)) < ClearDepth * 0.5f + 0.1f) blockers.Add(sprite.name);
                }
                foreach (RaycastWallDecoration2D d in decor)
                {
                    if (d.transform.IsChildOf(mouth.transform)) continue;
                    if (Vector2.Distance(d.transform.position, face) < 0.4f && Vector2.Dot(d.transform.up, n) > 0.9f) blockers.Add(d.name);
                }
                foreach (string blocker in blockers) Report.AppendLine($"환풍구: {mouth.name} 앞을 {blocker}이(가) 막는다.");
                if (Physics2D.Linecast(mouth.RoomPoint, mouth.FocusPoint, 1 << WallLayer))
                    Report.AppendLine($"환풍구: {mouth.name} 앞에서 철망이 벽에 가려 보이지 않는다.");
            }
            int grates = cells.Count(v => v == (byte)VentNetwork.Cell.Grate);
            Report.AppendLine($"환풍구: 덕트 {open}칸 (철망 {grates}, 내려가는 곳 {mouths.Count}). 평면은 Logs/vent_map.txt");
        }

        // 상자 바닥면이 철망 앞 구역(가로 0.54, 깊이 halfDepth*2)과 겹치는가
        private static bool BoxInZone(RaycastBox2D box, Vector2 zone, Vector2 n, Vector2 tangent, float halfDepth)
        {
            Transform t = box.transform;
            Vector2 half = box.Size * 0.5f * Mathf.Max(t.lossyScale.x, t.lossyScale.y);
            Vector2 c = t.position;
            Vector2 ax = t.right, ay = t.up;
            Vector2[] corners = { c, c + ax * half.x + ay * half.y, c - ax * half.x + ay * half.y, c + ax * half.x - ay * half.y, c - ax * half.x - ay * half.y };
            foreach (Vector2 p in corners)
            {
                Vector2 d = p - zone;
                if (Mathf.Abs(Vector2.Dot(d, tangent)) < 0.27f && Mathf.Abs(Vector2.Dot(d, n)) < halfDepth) return true;
            }
            Vector2 z = zone - c;
            return Mathf.Abs(Vector2.Dot(z, ax)) < half.x + 0.05f && Mathf.Abs(Vector2.Dot(z, ay)) < half.y + 0.05f;
        }

        // 덕트 평면을 글자로 (덕트 칸 하나가 한 글자). 벽 #, 바닥 ., 덕트 =, 철망 G, 내려가는 곳 M, 철창 X, 쪽지 N.
        private static void VentAscii(Ctx c, byte[] cells, List<VentMouth> mouths, List<VentNote> notes)
        {
            Vector2Int VentCell(Vector2 world) => new(Mathf.FloorToInt((world.x - VentOrigin.x) / VentCellSize),
                Mathf.FloorToInt((world.y - VentOrigin.y) / VentCellSize));
            var bars = new HashSet<Vector2Int>(mouths.Where(m => m.Barred).Select(m => VentCell(m.VentPoint)));
            var paper = new HashSet<Vector2Int>(notes.Where(n => n.Record != null).Select(n => VentCell(n.At)));
            var sb = new StringBuilder();
            for (int vy = VentH - 1; vy >= 0; vy--)
            {
                for (int vx = 0; vx < VentW; vx++)
                {
                    var kind = (VentNetwork.Cell)cells[vy * VentW + vx];
                    Vector2 world = VentOrigin + new Vector2(vx + 0.5f, vy + 0.5f) * VentCellSize;
                    int ux = Mathf.FloorToInt(world.x), uy = Mathf.FloorToInt(world.y);
                    var here = new Vector2Int(vx, vy);
                    char ch = kind switch
                    {
                        _ when paper.Contains(here) => 'N',
                        VentNetwork.Cell.Duct => '=',
                        VentNetwork.Cell.Grate => 'G',
                        VentNetwork.Cell.Mouth => bars.Contains(here) ? 'X' : 'M',
                        _ => IsWall(c.Grid, ux, uy) ? '#' : IsFloor(c.Grid, ux, uy) ? '.' : ' '
                    };
                    sb.Append(ch);
                }
                sb.AppendLine();
            }
            // Temp는 배치 모드가 끝나면 지워지므로 Logs에 둔다 (git에 올라가지 않는다).
            string logs = Path.Combine(Directory.GetParent(Application.dataPath)!.FullName, "Logs");
            Directory.CreateDirectory(logs);
            File.WriteAllText(Path.Combine(logs, "vent_map.txt"), sb.ToString());
        }
    }
}
