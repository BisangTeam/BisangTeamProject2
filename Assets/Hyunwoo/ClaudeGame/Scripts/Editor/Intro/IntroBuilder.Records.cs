using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 도입부 기록물 일곱 편. 필수로 읽어야 하는 건 없다.
    // 임무 문서는 갈 길을, 인수인계·관리실 일지는 "잠금 해제음과 불빛에 무언가 온다"는 인과를 미리 깔아 둔다.
    // 뇌에 피가 돌면 몇몇 표현에 밑줄이 생긴다 (BrainAnnotations).
    public static partial class IntroBuilder
    {
        private const string CoverDir = TexRoot + "Documents/";

        private sealed class IntroRecords
        {
            public RecordLinkSO Mission, Intake, Stock, Handover, Note, Cleaning, ControlLog;
            public readonly List<RecordLinkSO> All = new();
        }

        private static IntroRecords BuildRecords()
        {
            var r = new IntroRecords();

            r.Mission = Rec(r, "I_01_Mission", "임무 문서", "cover_order",
@"개체 지급용 · 회수 대상

이 종이를 읽고 있다면 깨어난 것이다.

1. 몸부터 확인한다.
   심장은 한 번에 정해진 양만 내보낸다.
   필요한 기관에만 혈관을 잇고, 나머지는 끊어 둔다.

2. 반입실 → 전실 → 창고 순으로 들어간다.
   창고 끝 방화문 너머가 병원 안쪽이다.

3. 중앙 홀로 간다. 다음 지시는 거기 있다.

원내에 다른 개체가 남아 있다.
소리 나는 일은 피할 것.

운영팀


(연필로) 방화문 무거움. 손에 힘 줄 것.");

            r.Intake = Rec(r, "I_02_Intake", "반입 확인서", "cover_receipt",
@"반입 확인서                No. 0412

반입 일시   03:20
반입 경로   후문 · 외부 반입구 2번
품목        개체 1 / 수액 2 / 소모품 1상자
상태        의식 없음 · 외상 없음
인수        야간 관리실

- 개체는 냉장 물품과 같이 두지 말 것
- 반입 후 외부문은 바깥에서 시정

인수자 서명 :");

            r.Stock = Rec(r, "I_03_Stock", "보조 창고 재고표", "cover_ledger",
@"보조 창고 재고 (월말)

거즈 (대)          40 → 38
수액 세트          25 → 25
혈액팩 O형         12 → 3    어디 갔는지 확인 요망
결박대              6 → 9    추가 반입분
진정제 앰플         -        관리실 보관으로 변경
린넨               충분

혈액팩 남은 것은 창고 냉장 카트로 옮겨 둠.
탈의실 벤치에 하나 두고 간 사람 있음. 가져다 놓을 것.");

            r.Handover = Rec(r, "I_04_Handover", "야간 인수인계", "cover_memo_form",
@"인수인계 (야간 → 새벽)

- 관리실 CAM 04 또 끊김. 이번 주 세 번째.
  중앙홀 문 잠금 풀 때마다 그렇다.
  풀리는 소리, 초록 불 들어오는 거.
  그거 듣고 오는 것 같다는 말이 나옴.

- 그래서 H-1은 계속 잠가 둠.
  꼭 열어야 하면 관리실 출입 통제반에서 열고
  바로 자리를 피할 것.

- 통로 B 환기구 덮개 나사 빠져 있음. 시설팀에 말함.

- 방화문 경첩 또 뻑뻑함. 혼자서는 안 열림.

못 받은 전화 2통. 번호 안 남김.");
            AddLink(r.Handover, Link("CAM 04", "중앙홀 출입문 H-1을 비추는 카메라. 통로 B 끝 벽에 달려 있다."));
            AddLink(r.Handover, Link("H-1", "중앙홀 출입문의 번호. 관리실에서 원격으로 잠그고 푼다."));
            AddLink(r.Handover, Link("통로 B 환기구", "관리실 앞에서 중앙홀로 꺾어 들어가는 통로 천장 가까이의 환기구."));

            r.Note = Rec(r, "I_05_Note", "사물함 쪽지", "cover_letter",
@"은정 씨

사물함 열쇠 여기 둘게요.
교대할 때 B 통로로 다니지 말고
조금 돌아도 관리실 앞으로 가요.

어제 그 통로에서 천장 긁는 소리 났어요.
쥐는 아니에요.

미숙");
            AddLink(r.Note, Link("B 통로", "관리실 앞에서 중앙홀로 가는 연결 통로. 지나가는 다른 길은 없다."));

            r.Cleaning = Rec(r, "I_06_Cleaning", "청소 일지", "cover_schedule",
@"청소 일지 (직원 구역)

월   탈의실, 직원 통로. 왁스 안 함
화   통로 B 벽 긁힌 자국 페인트로 덮음
수   통로 B 또 긁힘. 같은 높이
목   덮음 (세 번째). 페인트 다 씀
금   관리실 요청으로 통로 B 청소 안 함");

            r.ControlLog = Rec(r, "I_07_ControlLog", "관리실 근무 일지", "cover_guardlog",
@"관리실 근무 일지

02:10  순찰. 이상 없음
02:45  CAM 04 화면 잠깐 흔들림. 바람인 듯
03:05  운영팀 연락. 반입 예정 1
       후문 외부문 시정 확인 바람
03:18  후문 반입 완료. 차량 나감
03:19  H-1 원격 해제 지시 받음
       → 보류. 지난주 일 때문에
03:21  CAM 01 반입실. 개체 움직임 없음
03:24  통로 B 쪽에서 소리. 확인하러 감");
            AddLink(r.ControlLog, Link("CAM 01", "후문 물품 반입실을 비추는 카메라."));
            AddLink(r.ControlLog, Link("H-1", "중앙홀 출입문의 번호.", r.Handover, "그래서 H-1은 계속 잠가 둠."));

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
            return record;
        }

        // 뇌 밑줄도 새로 만든 기록물에만 넣는다.
        private static void AddLink(RecordLinkSO record, RecordLink link)
        {
            if (Created.Contains(record)) record.links.Add(link);
        }

        private static RecordLink Link(string term, string gloss, RecordLinkSO related = null, string excerpt = null) =>
            new() { term = term, gloss = gloss, related = related, excerpt = excerpt };
    }
}
