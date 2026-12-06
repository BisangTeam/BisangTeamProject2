using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 도입부 기록물 일곱 편 (2026-12-05 팀 문서 "비상종합병원 - 도입부 기록물"). 제목과 글은 문서 그대로 옮겼고 고치지 않는다.
    // 필수로 읽어야 하는 건 없다. 환기시설 보수 요청서가 탈의실 환풍구 → 관리실 길을, 출입문 정기 점검 기록이 중앙 홀 문 번호 014를 알려 준다.
    // 병원 이름은 '비상종합병원'으로 쓴다. 기록물에 밑줄(BrainAnnotations 링크)은 달지 않는다 — 문서에 없는 글을 더하지 않으려고.
    // 예전 도입부 기록물 I_02~I_07은 JUN의 씬(RealHyunzun_Main 1·2)이 아직 가리키고 있어서 에셋은 지우지 않고 이 맵에서만 뺐다.
    public static partial class IntroBuilder
    {
        private const string CoverDir = TexRoot + "Documents/";

        private sealed class IntroRecords
        {
            // 반입 전실, 중앙 홀 문 옆 벽, 직원 휴게실(책상·냉장고), 관리실(책상·게시판), 물품 창고
            public RecordLinkSO BayHandover, EntryNotice, VentRequest, DoorCheck, RestMemo, LeaveSchedule, IntakeCheck;
            public HospitalRecordSet Hospital;
            public readonly List<RecordLinkSO> All = new();
        }

        private static IntroRecords BuildRecords()
        {
            var r = new IntroRecords();
            IntroRecordSet(r);
            r.Hospital = BuildHospitalRecords(r);

            foreach (RecordLinkSO record in Created) EditorUtility.SetDirty(record);
            AssetDatabase.SaveAssets();
            if (r.All.Count > Created.Count)
                Report.AppendLine($"기록물 {r.All.Count - Created.Count}편은 이미 있어서 내용을 건드리지 않았습니다 (Intro/Records/*.asset).");
            return r;
        }

        // 이번 재구성에서 새로 만든 기록물. 이미 있던 에셋은 팀이 인스펙터에서 고친 내용을 그대로 둔다.
        private static readonly HashSet<RecordLinkSO> Created = new();

        // 에셋이 없을 때만 아래 글로 새로 만든다. 처음 글로 되돌리려면 에셋을 지우고 다시 짓는다.
        private static RecordLinkSO Rec(IntroRecords r, string file, string theme, string cover, string writing)
        {
            if (r.All.Count == 0) Created.Clear();
            string path = Root + "Records/" + file + ".asset";
            var record = AssetDatabase.LoadAssetAtPath<RecordLinkSO>(path);
            r.All.Add(record);
            if (record != null) return record;

            record = ScriptableObject.CreateInstance<RecordLinkSO>();
            AssetDatabase.CreateAsset(record, path);
            r.All[^1] = record;
            Created.Add(record);
            var so = new SerializedObject(record);
            so.FindProperty("<Theme>k__BackingField").stringValue = theme;
            so.FindProperty("<Writing>k__BackingField").stringValue = writing.Replace("\r\n", "\n");
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(CoverDir + cover + ".png");
            if (sprite == null) Report.AppendLine("문서 표지 없음: " + cover);
            so.FindProperty("<Paper>k__BackingField").objectReferenceValue = sprite;
            so.FindProperty("<Image>k__BackingField").arraySize = 0;
            so.ApplyModifiedPropertiesWithoutUndo();
            record.links.Clear();
            // 바로 저장해 둔다. 같은 경로를 지우고 다시 만들 때 디스크에 빈 에셋이 남는 일이 있었다.
            EditorUtility.SetDirty(record);
            AssetDatabase.SaveAssetIfDirty(record);
            return record;
        }

        // 뇌 밑줄도 새로 만든 기록물에만 넣는다.
        private static void AddLink(RecordLinkSO record, RecordLink link)
        {
            if (!Created.Contains(record)) return;
            record.links.Add(link);
            EditorUtility.SetDirty(record);
            AssetDatabase.SaveAssetIfDirty(record);
        }

        private static RecordLink Link(string term, string gloss, RecordLinkSO related = null, string excerpt = null) =>
            new() { term = term, gloss = gloss, related = related, excerpt = excerpt };

        // 문서의 일곱 편. 이미 있던 I_08~I_12는 같은 GUID에 글만 새로 넣었다 (제목이 같은 자리를 이어 쓴다).
        // 본문 첫 줄의 굵은 제목은 그대로 두되, 기록물 제목과 똑같은 줄(출입문 정기 점검 기록)은 열람 화면 제목과 겹쳐 뺐다.
        // 종이 배경(표지)은 글자가 인쇄되지 않은 것만 쓴다. 다른 문서 이름(접수 대장, 개체 후송 인수증, 국립해안의료원 등)이 찍힌 표지는 이 글과 어긋난다.
        private static void IntroRecordSet(IntroRecords r)
        {
            r.BayHandover = Rec(r, "I_13_BayHandover", "반입실 업무 인수인계서", "cover_letter",
@"후문 반입실 업무 인수인계

비상종합병원 내 의료 물품은 반드시 후문 반입실을 통해 전달해 주십시오.

반입된 물품은 수량 확인 후 지정된 창고에 보관하며, 환자 및 보호자의 직원용 통로 출입을 금합니다.

야간 근무자는 업무 종료 전 반입실과 창고의 잠금 상태를 확인해 주시기 바랍니다.");

            r.EntryNotice = Rec(r, "I_08_EntryNotice", "출입 통제 안내문", "cover_tape",
@"직원용 통로 출입 통제 안내

직원용 통로와 중앙 홀 사이의 출입문은 보안상의 이유로 상시 잠금 상태를 유지합니다.

출입이 필요한 직원은 관리실에 개방을 요청해 주십시오.

해당 출입문의 개방 및 잠금은 관리실에서 원격으로 제어됩니다.");

            r.VentRequest = Rec(r, "I_09_VentRequest", "환기시설 보수 요청서", "cover_cream",
@"환기시설 보수 요청

탈의실 환풍구에서 지속적으로 소음이 발생하고 있습니다.

지난주에는 직원 관리실에서도 쥐가 발견되었습니다. 확인 결과 두 공간의 환기 통로가 서로 연결되어 있다고 합니다.

탈의실 측 환풍구 덮개는 고정 장치가 파손된 상태입니다.

교체 부품이 도착하는 대로 보수 부탁드립니다.

— 시설관리 담당자");

            // 표는 열람 화면 글꼴(Galmuri11: 한글 11, 숫자 7, 띄어쓰기 5px)에 맞춰 띄어 쓴 칸으로 옮겼다.
            r.DoorCheck = Rec(r, "I_10_DoorLedger", "출입문 정기 점검 기록", "cover_grid", DoorCheckTable);

            r.RestMemo = Rec(r, "I_11_RestMemo", "직원 휴게실 메모", "cover_sticky",
@"냉장고에 있는 푸딩 제 겁니다.

어제도 없어졌는데, 이번에는 진짜 먹지 마세요.");

            r.LeaveSchedule = Rec(r, "I_12_LeaveSchedule", "직원 휴가 일정표", "cover_torn",
@"최현우 과장 — 금요일 연차

김현준 주임 — 월요일부터 복귀

이번 주 회식은 다음 주로 연기합니다.

다들 이번 주만 힘냅시다!");

            r.IntakeCheck = Rec(r, "I_14_IntakeCheck", "반입 물품 확인서", "cover_dotmatrix",
@"일반 의료 소모품 — 확인 완료

검사 장비 — 확인 완료

별도 관리 대상 — 확인 보류

※ 별도 관리 대상의 상세 내역은 일반 업무 기록에 기재하지 말 것.");
        }

        // 출입문 정기 점검 기록의 표. 식별번호는 중앙 홀 문 번호판·관리실 숫자판(HallDoorCode)과 같아야 한다.
        private static readonly (string id, string place, string result)[] DoorCheckRows =
        {
            ("010", "후문 반입실", "정상"),
            ("011", "물품 창고", "정상"),
            ("012", "직원용 통로", "정상"),
            ("013", "병동 연결 출입문", "정상"),
            (HallDoorCode, "중앙 홀 연결 출입문", "정상")
        };

        private static string DoorCheckTable
        {
            get
            {
                // 열 시작 위치(px)에 가장 가깝게 띄어쓰기(5px)를 채운다.
                const int col2 = 59, col3 = 172, space = 5;
                static int Width(string s)
                {
                    int w = 0;
                    foreach (char ch in s) w += ch == ' ' ? 5 : ch < 128 ? 7 : 11;
                    return w;
                }
                static string Pad(string s, int from, int to) =>
                    s + new string(' ', Mathf.Max(1, Mathf.RoundToInt((to - from - Width(s)) / (float)space)));
                var sb = new System.Text.StringBuilder();
                string Row(string a, string b, string c)
                {
                    string first = Pad(a, 0, col2);
                    return first + Pad(b, Width(first), col3) + c;
                }
                sb.AppendLine(Row("식별번호", "설치 위치", "점검 결과"));
                foreach (var (id, place, result) in DoorCheckRows) sb.AppendLine(Row(id, place, result));
                sb.AppendLine();
                sb.Append("원격 제어 시 해당 출입문의 식별번호를 확인할 것.");
                return sb.ToString();
            }
        }
    }
}
