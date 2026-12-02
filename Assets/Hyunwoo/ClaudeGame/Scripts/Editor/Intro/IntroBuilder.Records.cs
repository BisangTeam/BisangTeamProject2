using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 도입부 기록물 일곱 편. 필수로 읽어야 하는 건 없다.
    // 임무 문서는 갈 길을, 인수인계·관리실 일지는 "잠금 해제음과 불빛에 무언가 온다"는 인과를 미리 깔아 둔다.
    // 뇌에 피가 돌면 몇몇 표현에 밑줄이 생긴다 (BrainAnnotations).
    // 문체: 사람이 손으로 쓴 것처럼 "~했다 / ~있다"로 끝나는 평서문. "~함, ~음" 같은 개조식 메모체는 쓰지 않는다.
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
@"이 종이를 읽고 있다면 너는 깨어난 것이다.

먼저 몸부터 살펴야 한다. 심장은 한 번에 정해진 양의 피만 내보낸다. 모든 기관에 혈관을 이어 두면 어느 곳에도 피가 넉넉히 돌지 않는다. 지금 필요한 기관에만 잇고 나머지는 끊어 두는 편이 낫다.

반입실을 나가면 작은 전실이 있고, 그 너머가 의료용품 창고다. 창고 끝의 방화문을 지나면 병원 안쪽이다. 너는 중앙 홀까지 가면 된다. 다음 지시는 거기에 남겨 두었다.

건물 안에는 너 말고도 움직이는 것이 있다. 되도록 소리를 내지 않는 게 좋다.

운영팀


(연필로 덧쓴 글씨) 방화문이 무겁다. 손에 힘을 줘야 열린다.");

            r.Intake = Rec(r, "I_02_Intake", "반입 확인서", "cover_receipt",
@"No. 0412

반입 일시   03:20
반입 경로   후문 외부 반입구 2번
품목        개체 1, 수액 2, 소모품 1상자

비고
개체는 의식이 없는 채로 들어왔다. 겉으로 보이는 상처는 없다. 냉장 물품과 같은 자리에 두지 말라고 해서 반입실 바닥에 따로 내려 두었다. 외부문은 기사가 나가면서 바깥에서 잠갔다.

인수자 서명 :");

            r.Stock = Rec(r, "I_03_Stock", "보조 창고 재고표", "cover_ledger",
@"월말 집계

거즈 (대)          40 → 38
수액 세트          25 → 25
혈액팩 O형         12 → 3
결박대              6 → 9
진정제 앰플         관리실 보관

혈액팩이 아홉 개나 비는데 누가 가져갔는지 아는 사람이 없다. 남은 것은 창고 냉장 카트로 옮겨 두었다. 탈의실 벤치에도 하나 두고 간 사람이 있는데, 그건 아직 그 자리에 있다.

결박대는 지난주에 세 개가 더 들어왔다. 어디에 쓰는지는 적혀 있지 않다.");

            r.Handover = Rec(r, "I_04_Handover", "야간 인수인계", "cover_memo_form",
@"관리실 CAM 04가 또 끊겼다. 이번 주에만 세 번째다. 이상하게도 중앙홀 문 잠금을 풀 때마다 그렇다. 해제음이 나고 문 옆에 초록 불이 들어오면 그걸 듣고 뭔가가 그쪽으로 온다는 말까지 나왔다.

그래서 H-1은 계속 잠가 두기로 했다. 꼭 열어야 할 일이 생기면 관리실 출입 통제반에서 열고 바로 자리를 피하는 게 좋겠다.

통로 B 환기구 덮개는 나사가 빠진 채로 덜렁거린다. 시설팀에는 이미 말해 두었다. 창고 쪽 방화문 경첩도 다시 뻑뻑해져서 혼자서는 잘 열리지 않는다.

새벽에 전화가 두 통 왔는데 둘 다 받기 전에 끊겼다.");
            AddLink(r.Handover, Link("CAM 04", "중앙홀 출입문 H-1을 비추는 카메라다. 통로 B가 끝나는 곳 벽 높이 달려 있다."));
            AddLink(r.Handover, Link("H-1", "중앙홀 출입문의 번호다. 관리실에서 원격으로 잠그고 푼다."));
            AddLink(r.Handover, Link("통로 B 환기구", "관리실 앞에서 중앙홀 쪽으로 꺾어 들어가는 통로의 벽 위쪽에 있는 환기구다."));

            r.Note = Rec(r, "I_05_Note", "사물함 쪽지", "cover_letter",
@"은정아

사물함 열쇠는 여기 넣어 둔다. 교대할 때 B 통로로는 다니지 마라. 조금 돌아가더라도 관리실 앞으로 가는 게 낫다.

어제 그 통로에서 천장을 긁는 소리를 들었다. 쥐가 내는 소리하고는 달랐다.

미숙");
            AddLink(r.Note, Link("B 통로", "관리실 앞에서 중앙홀로 가는 연결 통로다. 그 말고 지나갈 길은 없다."));

            r.Cleaning = Rec(r, "I_06_Cleaning", "청소 일지", "cover_schedule",
@"월요일. 탈의실과 직원 통로를 닦았다. 왁스는 칠하지 않았다.
화요일. 통로 B 벽에 긁힌 자국이 있어서 페인트로 덮었다.
수요일. 통로 B에 또 긁힌 자국이 생겼다. 어제와 같은 높이다.
목요일. 세 번째로 덮었다. 페인트가 다 떨어졌다.
금요일. 관리실에서 통로 B는 청소하지 말라고 했다.");

            r.ControlLog = Rec(r, "I_07_ControlLog", "관리실 근무 일지", "cover_guardlog",
@"02:10  순찰을 돌았다. 별일은 없었다.
02:45  CAM 04 화면이 잠깐 흔들렸다. 바람 때문인 것 같다.
03:05  운영팀에서 연락이 왔다. 반입이 하나 있다고 한다. 후문 외부문이 잠겼는지 봐 달라고 했다.
03:18  후문 반입이 끝났다. 차는 바로 나갔다.
03:19  H-1을 원격으로 열라는 지시가 왔다. 지난주 일이 있어서 일단 미뤄 두었다.
03:21  CAM 01로 반입실을 봤다. 개체는 움직이지 않는다.
03:24  통로 B 쪽에서 소리가 난다. 확인하러 간다.");
            AddLink(r.ControlLog, Link("CAM 01", "후문 물품 반입실을 비추는 카메라다."));
            AddLink(r.ControlLog, Link("H-1", "중앙홀 출입문의 번호다.", r.Handover, "그래서 H-1은 계속 잠가 두기로 했다."));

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
    }
}
