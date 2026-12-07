using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 12-07 다듬기(IntroBuilder.JunPolishPass.cs)에서 쓰는 그림과 기록물.
    // 그림: 모두 사진 결(PhotoSurface) 위에 그리고 Relief·GrimeUp으로 턱과 때를 준다. 외곽선·넓은 단색 면 없이 (AGENTS.md "실사 로우폴리").
    // 기록물: 사람이 쓴 평서문 "~했다 / ~있다". 개조식 "~함, ~음"은 쓰지 않는다. 제목을 본문 첫 줄에 되풀이하지 않는다.
    public static partial class IntroBuilder
    {
        private const string PolishRecordDir = Root + "Records/Polish/";
        private const string JunHallMap = "Assets/JUN/Map/floor_map_hall.png";

        #region 그림

        private static void PolishArt()
        {
            // ── 벽에 붙은 함의 옆판·윗면: 빨간 칠 철판, 흰 칠 철판 ──
            PixelCanvas red = PhotoSurface(16, 32, Mat.Paint, Rgb(126, 38, 32), 8101, 1.0f, 0.25f);
            Relief(red, 0, 0, 16, 32, false, 0.12f);
            GrimeUp(red, 0.22f);
            Soften(red, 0.2f);
            SaveRaw(red, "cabinet_red_side");
            PixelCanvas white = PhotoSurface(16, 32, Mat.Paint, Rgb(196, 194, 184), 8102, 0.8f, 0.2f);
            Relief(white, 0, 0, 16, 32, false, 0.1f);
            GrimeUp(white, 0.25f);
            Soften(white, 0.2f);
            SaveRaw(white, "cabinet_white_side");

            // ── 쓰레기통: 회색 플라스틱 원통, 세로 골, 위 테두리 ──
            PixelCanvas bin = PhotoSurface(32, 32, Mat.Plastic, Rgb(92, 96, 94), 8110, 0.6f);
            for (int x = 1; x < 32; x += 4) ShadeRect(bin, x, 3, 1, 24, 0.82f);
            Relief(bin, 0, 27, 32, 5, false, 0.12f);
            ShadeRect(bin, 0, 0, 32, 2, 0.7f);
            GrimeUp(bin, 0.3f);
            Soften(bin, 0.2f);
            PixelCanvas binLid = PhotoSurface(32, 32, Mat.Plastic, Rgb(72, 76, 74), 8111, 0.5f);
            Relief(binLid, 5, 5, 22, 22, true, 0.12f);
            PolishAtlas("mesh_trash_bin", bin, binLid, bin, binLid);

            // ── 약품 통: 바랜 흰 플라스틱, 파란 상표 종이 (글자 없음), 파란 뚜껑 ──
            PixelCanvas jug = PhotoSurface(32, 32, Mat.Plastic, Rgb(196, 192, 170), 8130, 0.5f);
            PhotoRect(jug, 4, 8, 24, 12, Mat.Card, Rgb(78, 112, 146), 8131, 0.6f);
            ShadeRect(jug, 4, 13, 24, 1, 0.85f);
            jug.Drip(jug.Rand(6, 26), 30, jug.Rand(6, 12), Rgb(150, 140, 96), 0.35f);
            GrimeUp(jug, 0.3f);
            Soften(jug, 0.2f);
            PixelCanvas jugLid = PhotoSurface(32, 32, Mat.Plastic, Rgb(44, 82, 140), 8132, 0.5f);
            PolishAtlas("mesh_chem_jug", jug, jugLid, jug, jugLid);

            // ── 걸레 양동이: 노란 플라스틱 통, 탁한 물, 짜개(회색) ──
            PixelCanvas bucket = PhotoSurface(32, 24, Mat.Plastic, Rgb(190, 152, 40), 8120, 0.7f, 0.2f);
            Relief(bucket, 0, 19, 32, 5, false, 0.15f);
            ShadeRect(bucket, 0, 0, 32, 3, 0.55f);
            GrimeUp(bucket, 0.4f);
            Soften(bucket, 0.2f);
            SaveRaw(bucket, "mop_bucket_side");
            PixelCanvas water = PhotoSurface(24, 24, Mat.Plastic, Rgb(190, 152, 40), 8121, 0.6f);
            PhotoRect(water, 3, 3, 18, 18, Mat.Paint, Rgb(72, 74, 58), 8122, 0.5f);
            Relief(water, 3, 3, 18, 18, true, 0.2f);
            SaveRaw(water, "mop_bucket_top");
            PixelCanvas wringer = PhotoSurface(16, 16, Mat.Plastic, Rgb(74, 76, 76), 8123, 0.5f);
            Relief(wringer, 1, 1, 14, 14, false, 0.12f);
            GrimeUp(wringer, 0.3f);
            SaveRaw(wringer, "mop_wringer");

            // ── 대걸레 술, 비 솔, 자루 ──
            PixelCanvas strands = PhotoSurface(16, 24, Mat.Card, Rgb(150, 146, 128), 8124, 1.1f);
            for (int x = 0; x < 16; x += 2) ShadeRect(strands, x, 0, 1, 24, 0.78f);
            GrimeUp(strands, 0.55f, 0.5f);
            Soften(strands, 0.15f);
            SaveRaw(strands, "mop_strands");
            PixelCanvas bristle = PhotoSurface(24, 8, Mat.Card, Rgb(120, 46, 36), 8125, 1.0f);
            for (int x = 0; x < 24; x += 2) ShadeRect(bristle, x, 0, 1, 5, 0.75f);
            PhotoRect(bristle, 0, 5, 24, 3, Mat.Plastic, Rgb(60, 60, 58), 8127, 0.5f);
            GrimeUp(bristle, 0.4f);
            SaveRaw(bristle, "broom_bristle");
            PixelCanvas handle = PhotoSurface(4, 32, Mat.Metal, Rgb(150, 150, 146), 8126, 0.6f);
            GrimeUp(handle, 0.3f);
            SaveRaw(handle, "mop_handle");

            // ── 접어 쌓은 천: 수술복(청록), 수건(흰), 담요(회청). 접힌 줄은 조금 어둡게 ──
            FoldedStack("scrub_stack", Rgb(86, 132, 132), 8140);
            FoldedStack("towel_stack", Rgb(198, 196, 186), 8141);
            FoldedStack("blanket_stack", Rgb(112, 122, 142), 8142);

            // ── 늑목: 바랜 니스 칠 나무 ──
            PixelCanvas rung = PhotoSurface(32, 8, Mat.Wood, Rgb(150, 112, 70), 8150, 0.9f, 0.2f);
            GrimeUp(rung, 0.2f);
            SaveRaw(rung, "wallbar_wood");

            // ── 책임자 사무실 안내도: JUN의 1층 안내도 사본에서 '현위치'만 사무실로 옮긴다 (JUN 파일은 건드리지 않는다) ──
            OfficeFloorMap();
        }

        private static void FoldedStack(string name, Color32 color, int seed)
        {
            PixelCanvas p = PhotoSurface(24, 16, Mat.Card, color, seed, 0.8f, 0.2f);
            for (int y = 1; y < 16; y += 4) ShadeRect(p, 0, y, 24, 1, 0.72f);
            for (int y = 2; y < 16; y += 4) ShadeRect(p, 0, y, 24, 1, 1.08f);
            GrimeUp(p, 0.15f);
            Soften(p, 0.2f);
            SaveRaw(p, name);
        }

        // LowPolyProp 아틀라스를 사진 마감 없이 저장한다 (이미 사진 결이다).
        private static void PolishAtlas(string name, PixelCanvas body, PixelCanvas lid, PixelCanvas face, PixelCanvas trim)
        {
            PhotoFinish.Raw.Add(name.ToLowerInvariant());
            SaveAtlas(name, body, lid, face, trim);
        }

        // 안내도 그림 위의 설계 좌표 → 그림 칸 (위가 0인 좌표). 2구역 x 25~51이 그림 오른쪽 절반이다.
        private static Vector2Int MapPixel(float x, float y, int w, int h) =>
            new(Mathf.RoundToInt((14f + x / 51f * 411f) * w / 440f), Mathf.RoundToInt((40f + (y + 17f) / 36f * 290f) * h / 336f));

        private static void OfficeFloorMap()
        {
            var source = AssetDatabase.LoadAssetAtPath<Texture2D>(JunHallMap);
            if (source == null)
            {
                Report.AppendLine("안내도: JUN의 floor_map_hall.png가 없어 책임자 사무실 안내도를 만들지 못했다.");
                return;
            }
            int w = source.width, h = source.height;
            Color32[] src = PixelCanvas.ReadPixels(source);
            var p = new PixelCanvas(w, h, 8160);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                p.Set(x, y, src[y * w + x]);

            // 옛 '현위치' 점과 글자: 메인 홀(그림 왼쪽 아래 절반)에 있는 진한 빨강
            int minX = w, minY = h, maxX = -1, maxY = -1;
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w * 6 / 10; x++)
            {
                Color32 c = p.Get(x, y);
                if (c.r < 150 || c.g > 90 || c.b > 90 || c.r - c.g < 90) continue;
                minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x);
                minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y);
            }
            if (maxX >= 0 && maxX - minX < 70 && maxY - minY < 24)
            {
                // 메인 홀 바탕색(점 왼쪽)으로 덮는다
                Color32 floor = p.Get(Mathf.Max(0, minX - 6), (minY + maxY) / 2);
                for (int y = minY - 1; y <= maxY + 1; y++)
                for (int x = minX - 1; x <= maxX + 1; x++)
                    if (p.Inside(x, y)) p.Set(x, y, floor);
                Report.AppendLine($"안내도: 옛 현위치 표시 ({minX}..{maxX}, {minY}..{maxY})를 지웠다.");
            }
            else Report.AppendLine("안내도: 옛 현위치 표시를 찾지 못했다 (그대로 두고 새 표시만 그린다).");

            // 책임자 사무실 (42,8) 자리에 새 점과 글자
            Vector2Int at = MapPixel(42.5f, 8.5f, w, h);
            int cx = at.x, cy = h - 1 - at.y;
            for (int y = -4; y <= 4; y++)
            for (int x = -4; x <= 4; x++)
            {
                float d = Mathf.Sqrt(x * x + y * y);
                if (d <= 3.6f) p.Set(cx + x, cy + y, d > 2.6f ? Rgb(150, 26, 22) : Rgb(206, 40, 32));
            }
            HangulText.Draw(p, cx + 7, cy - 4, "현위치", Rgb(196, 36, 30));
            SaveRaw(p, "floor_map_office");
        }

        #endregion

        #region 기록물

        // 이 다듬기가 새로 쓴 기록물. 다시 돌릴 때마다 글을 새로 넣는다.
        private static RecordLinkSO PolishRec(string file, string theme, string cover, string writing)
        {
            if (!AssetDatabase.IsValidFolder(PolishRecordDir.TrimEnd('/')))
                AssetDatabase.CreateFolder(Root + "Records", "Polish");
            string path = PolishRecordDir + file + ".asset";
            var record = AssetDatabase.LoadAssetAtPath<RecordLinkSO>(path);
            if (record == null)
            {
                record = ScriptableObject.CreateInstance<RecordLinkSO>();
                AssetDatabase.CreateAsset(record, path);
            }
            var so = new SerializedObject(record);
            so.FindProperty("<Theme>k__BackingField").stringValue = theme;
            so.FindProperty("<Writing>k__BackingField").stringValue = writing.Replace("\r\n", "\n");
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(CoverDir + cover + ".png");
            if (sprite == null) Report.AppendLine("문서 표지 없음: " + cover);
            so.FindProperty("<Paper>k__BackingField").objectReferenceValue = sprite;
            so.FindProperty("<Image>k__BackingField").arraySize = 0;
            so.ApplyModifiedPropertiesWithoutUndo();
            record.links.Clear();
            EditorUtility.SetDirty(record);
            AssetDatabase.SaveAssetIfDirty(record);
            return record;
        }

        // 예전 빌더가 쓰고 지금 씬에는 놓이지 않은 기록물 (JUN의 이야기와 어긋나지 않는 것만)
        private static RecordLinkSO OldRec(string file)
        {
            var record = AssetDatabase.LoadAssetAtPath<RecordLinkSO>(Root + "Records/" + file + ".asset");
            if (record == null) Report.AppendLine("기록물 없음: " + file);
            return record;
        }

        private sealed class PolishRecords
        {
            public RecordLinkSO Dayroom, Ward101, Ward102, WardBoard, LostFound, StatusBoard, LabCork, Equipment, Cctv,
                ResearchB, Intake, LabNote, Observe07, DutyHandover, TransferList;
        }

        private static PolishRecords PolishWriteRecords()
        {
            var r = new PolishRecords();
            r.Dayroom = PolishRec("P_01_DayroomNote", "휴게실 건의함 쪽지", "cover_memo_form",
@"휴게실 텔레비전이 사흘째 나오지 않는다. 간호사실에 말했더니 고칠 사람이 내려오지 않는다고 했다.

밤에 이 방에 앉아 있으면 벽 안에서 바람 소리가 난다. 환기구가 병실까지 이어져 있다고 들었다. 그런데 바람치고는 소리가 너무 고르다.

104호 아주머니는 그 소리가 사람 숨소리 같다고 했다. 나는 웃었는데, 그 뒤로는 이 방에 혼자 오지 않는다.");

            r.Ward101 = PolishRec("P_02_GuardianNote", "보호자 메모", "cover_letter",
@"아버지, 내일 다시 올게요. 면회가 갑자기 막혔대요. 간호사 선생님이 전화로 알려 준다고 했는데 아직 연락이 없어요.

약 드시기 전에 물 꼭 드시고, 밤에는 복도에 나가지 마세요. 밤에는 무슨 소리가 나도 문을 열지 말라고 했대요.

바지 주머니에 동전 넣어 뒀어요. 자판기 쓰세요.

막내가");

            r.Ward102 = PolishRec("P_03_CareDiary", "간병 일지", "cover_nurselog",
@"점심은 반 공기 드셨다. 오후에 채혈이 또 있었다. 이번 주에만 네 번째다. 무슨 검사냐고 물었더니 재검이라고만 했다.

옆 침대 환자는 아침에 특별병실로 옮겼다. 짐은 그대로 두고 갔다. 저녁이 되도록 아무도 가지러 오지 않았다.

밤에 복도에서 바퀴 소리가 나면 커튼을 치라고 간호사가 말했다. 이유를 물으니 다른 환자들이 놀란다고 했다.");

            r.WardBoard = PolishRec("P_04_WardNotice", "병동 게시판 공지", "cover_order",
@"이번 달 셋째 주부터 병동 면회를 잠시 멈춥니다. 보호자 연락은 간호사실에서 따로 드립니다.

야간 소등은 밤 열 시입니다. 소등 뒤에는 병실 밖으로 나오지 마십시오. 복도에서 소리가 나도 직원이 확인하니 문을 열지 마십시오.

환기 설비 공사로 벽 안에서 소리가 날 수 있습니다. 공사 날짜는 시설관리팀이 따로 알립니다.

병동 간호부");

            r.LostFound = PolishRec("P_05_LostFound", "분실물 보관 목록", "cover_ledger",
@"검은 테 안경 한 개. 106호 앞 복도에서 주웠다.

금속 줄 손목시계 한 개. 멈춰 있다. 특별병실 이송 통로 앞에 떨어져 있었다.

이름 없는 슬리퍼 한 켤레. 린넨 보관실 구석에 있었다.

환자 팔찌 한 개. 번호 칸이 칼로 긁혀 있어 읽을 수 없다.

찾아가실 분은 간호사실로 오십시오. 한 달이 지나도 찾아가지 않은 물건은 폐기합니다.");

            r.StatusBoard = PolishRec("P_06_WardStatus", "병동 현황판", "cover_schedule",
@"101호 세 명, 102호 세 명, 104호 두 명, 105호 한 명, 106호 두 명. 103호는 비어 있다.

오늘 전원 두 명. 옮겨 간 병원 이름 칸은 비어 있다.

특별병실 칸은 젖은 걸레로 지운 자국만 남았다. 지운 자리 아래로 0412라는 숫자가 희미하게 비친다.");

            r.LabCork = PolishRec("P_07_LabBoard", "연구원 사무실 게시 메모", "cover_memo_form",
@"제어실 출입증은 퇴실할 때 반드시 반납한다. 지난주에만 두 장이 사라졌다.

수용 구역에는 혼자 들어가지 않는다. 07 앞에서는 말을 하지 않는다. 사람의 말을 명령으로 알아들은 일이 있었다.

중앙 통제 설비 점검 시간에는 모든 문이 잠깐 풀린다. 그 시간에는 복도에 서 있지 않는다.

이 종이를 뗀 사람은 다시 붙여 놓을 것.");

            r.Equipment = PolishRec("P_08_EquipmentNote", "장비 점검표 뒷면 메모", "cover_dotmatrix",
@"들것 보호대 세 개가 또 끊어졌다. 가죽이 끊어진 게 아니라 쇠고리가 휘었다. 사람 힘으로 휠 수 있는 고리가 아니다.

이송 상자 바닥에 안에서 긁은 자국이 있다. 사포로 갈아 냈는데 다음 날 또 생겼다.

B2로 내려가는 승강기는 이제 우리 장비실 열쇠로 열리지 않는다. 내려보낸 들것은 돌아오지 않는다.");

            r.Cctv = PolishRec("P_09_CctvLog", "관제 근무 메모", "cover_guardlog",
@"02시 10분. 7번 화면에서 B2 수용 복도 끝 문이 열렸다. 지나간 사람은 없었다.

02시 31분. 모든 화면이 한 번 꺼졌다가 켜졌다. 그 뒤로 B2 화면이 들어오지 않는다.

02시 40분. 연구원 쪽 전화를 받지 않는다. 지시대로 1층 이송 통로를 잠갔다.

화면에는 아무도 없는데 내 뒤 복도에서 발소리가 난다. 나는 이 자리를 떠나지 않는다.");

            r.ResearchB = PolishRec("P_10_ResearcherMemo", "연구원 업무 메모", "cover_labnote",
@"08의 혈액 배분이 오늘도 기준을 벗어났다. 한 기관에 피를 몰았다가 우리가 정한 값보다 빨리 되돌린다. 아무도 가르친 적이 없다.

책임자는 연동을 서두르라고 한다. 07 때처럼 연결이 끊기면 어떻게 하느냐고 묻자, 끊기지 않게 하면 된다고 했다.

오늘 보고서에는 안정이라고 적었다. 내일은 무엇이라고 적어야 할지 모르겠다.");

            r.Intake = PolishRec("P_11_Intake", "B2 반입 물품 목록", "cover_receipt",
@"혈액팩 마흔 단위를 냉장고 B로 옮겼다. 원래 붙어 있던 표시 번호를 지우고 우리 번호를 붙였다.

일회용 주사기 두 상자 가운데 한 상자는 제어실로 올려 보냈다.

새 결박대 여섯 개가 들어왔다. 예전 것은 모두 끊어졌다.

1층 원무과 도장이 찍힌 서류는 받지 않는다. 반입은 후문으로만 한다.");

            r.LabNote = PolishRec("P_12_LabNote", "실험 노트 한 장", "cover_labnote",
@"기관 하나에 피를 넣으면 그 기관이 좋아진다. 여기까지는 우리가 이미 알던 것이다.

셋 이상에 한꺼번에 피를 나누면 결과가 거꾸로 간다. 심장이 따라가지 못하고, 나눠 받은 기관이 모두 조금씩 말라 간다. 많이 이을수록 하나하나는 덜 받는다.

그래서 피험체는 늘 둘에서 멈춘다. 우리가 가르치지 않았는데도 그렇다.");

            r.Observe07 = PolishRec("P_13_Observe07", "관찰대 기록", "cover_chart07",
@"07은 오늘도 관찰창 앞에 서 있었다. 명령을 내리지 않았는데 우리 쪽을 본다.

조명을 끄면 소리 나는 쪽으로 고개를 돌린다. 숨을 참고 있으면 한참 뒤에 돌아선다. 눈보다 귀를 먼저 쓰는 것 같다.

설비 연결을 풀자 손가락이 먼저 움직였다. 기록에는 이상 반응 없음으로 적으라는 지시를 받았다.");

            r.DutyHandover = PolishRec("P_14_DutyHandover", "당직 교대 메모", "cover_memo_form",
@"교대할 사람이 내려오지 않는다. 승강기 표시등은 B2에 멈춰 있다.

제어반 경고등이 계속 깜박인다. 운용 지침대로라면 설비를 다시 켜야 한다. 그런데 설비를 멈춘 사람이 우리 쪽 사람이라는 말이 돈다.

나는 아무것도 누르지 않았다. 다음 사람이 이 메모를 보면, 켜기 전에 한 번만 더 생각해 주기 바란다.");

            r.TransferList = PolishRec("P_15_TransferList", "이송 대기 명단", "cover_chart",
@"0412, 0415, 0419. 셋 다 검사를 마치고 이 방에서 기다린다. 이름 칸은 비운다.

0415는 보호대를 두 번 풀었다. 세 번째에는 손목 대신 위팔을 묶었다.

승강기 호출은 책임자 사무실에서만 한다. 기다리는 동안 말을 걸지 않는다. 대답이 돌아오면 바로 보고한다.");
            return r;
        }

        #endregion
    }
}
