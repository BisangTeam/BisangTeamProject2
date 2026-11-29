using System.Collections.Generic;
using Hyunwoo.Mission;
using Seonho._09.SO.Scripts;
using UnityEditor;
using UnityEngine;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    public static partial class ClaudeGameBuilder
    {
        private const string RecordDir = "Assets/Hyunwoo/ClaudeGame/Records/";
        private const string MissionDir = "Assets/Hyunwoo/ClaudeGame/Missions/";

        private sealed class Records
        {
            public RecordLinkSO Order, News, Investigation, Handover, BedChart, LimiterManual, ResearchLog, ControlSpec, Memo, Visit;
            public RecordLinkSO ReportComplete, ReportFailed, FollowUp;
            public readonly List<RecordLinkSO> All = new();
        }

        private sealed class Missions
        {
            public MissionDataSO Ward, NurseSwitch, FacilityA, FacilityB;
            public StoryMissionSO Glimpse;
        }

        private static Records BuildRecords()
        {
            var paper = AssetDatabase.LoadAssetAtPath<DocumentWritingDataSO>("Assets/Hyunwoo/Raycasting2D/Documents/NightShiftMemo.asset")?.Paper;
            var r = new Records();

            r.Order = Record("R01_Order", "현장 투입 명령서", paper,
@"문서번호  특의-현장-0412
보안등급  대외비 · 열람 후 회수

수신  관리번호 12 (현장 투입 개체)
발신  특수의료사업단 현장통제관
일시  11. 29. 03:40

1. 귀 개체는 국립해안의료원(폐쇄) 본관에 단독 진입한다.
2. 아래 설비를 순서대로 가동한다.
  가. 동관 기계실 출력 제한 장치 (해제)
  나. 북측 중앙 관제실 원격 제어 설비 (가동)
3. 동관 기계실 통로는 잠겨 있음. 서관 간호사실 배전 스위치로 열 것.
4. 원내 잔류 개체(관리번호 07)와 접촉하지 말 것. 교전 금지.
5. 체내 혈류 배분은 현장 판단에 따른다.
6. 작업 완료 후 관제실에서 대기. 회수조 진입 예정.

※ 원내 기록물 열람 금지.");

            r.News = Record("R02_News", "해안일보 11월 8일자 사회면", paper,
@"국립해안의료원 41명 사망
당국 ""격리병동 미생물 유출""

지난 3일 새벽 국립해안의료원에서 의료진과 직원 41명이 숨진 사건에 대해 보건당국은 7일 ""격리병동에서 병원성 미생물이 유출된 사고""라고 밝혔다.

당국은 병원 반경 2km를 통제구역으로 묶고 유족의 시신 확인도 미루고 있다. 사망자 다수에게서 외상이 확인됐다는 유족 측 주장에는 ""답할 수 없다""고 했다.

입원 환자들의 행방은 ""전원 타 기관으로 이송했다""고만 밝혔다.

숨진 시설관리팀 직원의 딸 김모(29)씨는 ""아버지가 지난달부터 밤마다 관제실 쪽에서 기계 돌아가는 소리가 난다고 했다""며 ""미생물 사고에 왜 군 차량이 먼저 왔느냐""고 말했다.

박은솔 기자");

            r.Investigation = Record("R03_Investigation", "사후 현장 조사 결과 (요약)", paper,
@"작성  특수의료사업단 현장조사반
근거  설비 로그, 복도 CCTV 3대 (2대 손상)

01:52  관제실 원격 신호 정상. 피험체 9명 전원 수면.
02:09  책임연구원 서 모, 관제실 출입.
02:13  같은 인원 배전실 출입.
02:14  배전실 2번 차단기 내림. 서관 조명 소등.
02:15  배전실 3번 차단기 내림. 라벨 훼손, 용도 미상.
       같은 시각 관제실 원격 신호 두절.
02:16  서관 병동 피험체 다수 각성.
02:31  CCTV 기록 중단.

조치
· 3번 차단기 원위치(올림). 관제실 설비가 꺼져 있어 신호 확인 불가.
· 잔류 개체 07이 관제실 일대를 벗어나지 않음.
  재가동 인원 투입 시 07 회피 필요.");

            r.Handover = Record("R04_Handover", "서관 야간 인계 (11/2)", paper,
@"201  특이사항 없음
202-12  저녁 거부. 손 떨림 계속
   밤에 가슴 아프다고 콜 2회 → 당직 noti
   ""원래 그런다""고 함. 그럼 왜 매일 재냐고...
203(07)  오늘도 벽 긁음. 손톱 거의 없음
   관찰실에서 연락 오면 문 절대 열지 말 것!!

- 관제실 쪽 기계 소리 때문에 다들 잠 못 잠
- 냉장 혈액팩 1개 남음 (약제실)
- 서관 배전 스위치 또 내려가 있었음. 올려놨음

김 → 박");

            r.BedChart = Record("R05_BedChart", "병상 기록지 · 202호 12번", paper,
@"관리번호  12
우세 기관  심장
출력 등급  2 → 3 (10/28 상향)

10/30  혈류 재분배 반응 양호. 다리, 눈 순으로 빠름.
10/31  외부 신호 수신 시 오른손 경련.
       본인 ""누가 대신 움직이는 느낌"".
11/01  수면 중 심박 38. 깨우면 기억 없음.
11/02");

            r.LimiterManual = Record("R06_LimiterManual", "출력 제한 장치 운용 지침 (부착)", paper,
@"1. 본 장치는 원내 전 피험체의 기관 출력 상한을 일괄 관리함.
2. 개체별 해제 불가. 해제 시 전원 동시 적용.
3. 해제 직후 수 분간 심박 상승, 통증 호소 가능.
4. 원격 제어 설비 가동 전 반드시 해제할 것.
   (제한 상태에서는 원격 신호가 기관까지 도달하지 않음)
5. 무단 조작 금지.

시설관리팀");

            r.ResearchLog = Record("R07_ResearchLog", "연구 일지 p.37", paper,
@"10/21  07, 12 동시 측정.
  07  우세 기관 눈. 암순응 2.8초. 소등 복도 끝 표식 판독.
  12  우세 기관 심장. 분배 학습 속도 최상위.
  둘 다 외부 신호 저항 있음. 07이 더 강함.

10/24  저항 개체는 출력 상한을 낮춰 관리하라는 지시.
  (상한을 풀면 신호도 잘 듣지만 저항도 커진다. 둘 다.)

10/29  국방 쪽 참관 2명. 12의 분배 시연에 만족.
  07은 시연 제외. 참관인이 07을 ""불량품""이라고 함.
  07이 유리 너머로 그 사람을 끝까지 봤다.");

            r.ControlSpec = Record("R08_ControlSpec", "원격 제어 설비 운용 요약", paper,
@"목적  원내 피험체의 기관 출력을 원격으로 배분·제어
송출  관제실 → 외부 동기 회선 → 국방 수신소

· 가동 즉시 수신소가 제어권을 가진다. 원내 조작 불가.
· 외부 동기 회선이 끊긴 채 가동하면 국지 모드로 기동한다.
  국지 모드에서는 기관 제어 신호가 나가지 않는다.
· 국지 모드 전환 시 수신소에 '연결 없음' 경보.
  복구에는 원내 인원이 필요함.");

            r.Memo = Record("R09_Memo", "찢어진 메모", paper,
@"11/2 밤

배전실. 세 번째.
라벨은 내가 뜯었다.
밖으로 나가는 선은 그거 하나다.

그걸 내리면 수신소는 아무것도 못 한다.
대신 여기 애들이 다 깬다.
07이 제일 먼저 깰 거다.

나는 못 나갈 거다.

다시 올리러 누가 오겠지.
그게 12라면 <s>미안하다</s>
네 심장은 네 거다.");

            r.Visit = Record("R10_Visit", "면회 신청서", paper,
@"환자명  한○진 (관리번호 07)
신청인  어머니
희망일  10월 25일

사유
아이 생일입니다.
케이크는 못 가져가는 거 알고 있습니다.
얼굴만 보고 가겠습니다.

처리  반려 (격리 병동 방침)
담당  원무과");

            r.ReportComplete = Record("E01_ReportComplete", "현장 보고 · 특의-현장-0413", paper,
@"문서번호  특의-현장-0413
보안등급  대외비

수신  국방 수신소
발신  특수의료사업단 현장통제관
일시  11. 29. 05:12

1. 관리번호 12, 지시 사항 전부 이행.
2. 원격 제어 설비 가동. 외부 동기 회선 연결 확인.
3. 원내 피험체 제어권 수신소 이관 완료.
  가. 관리번호 12 : 응답 정상
  나. 관리번호 07 : 응답 정상. 저항 수치 감소 중
4. 회수조 진입. 2개체 회수 예정.

※ 현장 투입 개체의 기록물 열람 여부: 확인 불필요.");

            r.ReportFailed = Record("E02_ReportFailed", "현장 보고 · 특의-현장-0413", paper,
@"문서번호  특의-현장-0413
보안등급  대외비

수신  국방 수신소
발신  특수의료사업단 현장통제관
일시  11. 29. 05:12

1. 관제실 설비 가동 신호 수신. 단, 국지 모드.
2. 외부 동기 회선 응답 없음. 제어권 이관 실패.
3. 관리번호 12 회수 신호 무응답. 정문에 나타나지 않음.
4. 잔류 개체 07, 관제실 앞에서 정지 상태로 확인됨.

현장 투입 임무 실패.");

            r.FollowUp = Record("E03_FollowUp", "현장 투입 명령서", paper,
@"문서번호  특의-현장-0415
보안등급  대외비 · 열람 후 회수

수신  관리번호 21 (현장 투입 개체)
발신  특수의료사업단 현장통제관
일시  12. 14. 03:40

1. 귀 개체는 국립해안의료원(폐쇄) 본관에 단독 진입한다.
2. 배전실 외부 동기 회선을 복구한 뒤 관제실 원격 제어 설비를 가동한다.
3. 원내 잔류 개체 2.
  가. 관리번호 07
  나. 관리번호 12
  접촉하지 말 것. 교전 금지.
4. 체내 혈류 배분은 현장 판단에 따른다.

※ 원내 기록물 열람 금지.");

            // 뇌 밑줄: 짧은 풀이, 관련 기록을 읽었다면 그 원문
            Links(r.Order,
                ("관리번호 12", "현장 투입 개체에게 붙은 번호.", r.BedChart, "관리번호 12 / 우세 기관 심장 / 출력 등급 2 → 3"),
                ("관리번호 07", "원내 잔류 개체. 교전 금지 대상.", r.Visit, "환자명 한○진 (관리번호 07)"),
                ("출력 제한 장치", "기관 출력의 상한을 거는 장치.", r.LimiterManual, "개체별 해제 불가. 해제 시 전원 동시 적용."),
                ("원격 제어 설비", "무엇을 원격으로 제어하는지는 적혀 있지 않다.", r.ControlSpec, "가동 즉시 수신소가 제어권을 가진다. 원내 조작 불가."),
                ("원내 기록물 열람 금지", "이유는 적혀 있지 않다.", r.Memo, "네 심장은 네 거다."));
            Links(r.News,
                ("격리병동", "서관 203호가 격리실로 쓰였다.", r.Handover, "203(07) 오늘도 벽 긁음. 손톱 거의 없음"),
                ("전원 타 기관으로 이송", "이송 기관은 공개되지 않았다.", r.Order, "수신 관리번호 12 (현장 투입 개체)"),
                ("기계 돌아가는 소리", "관제실은 북측에 있다.", r.Handover, "관제실 쪽 기계 소리 때문에 다들 잠 못 잠"));
            Links(r.Investigation,
                ("책임연구원 서 모", "사고 당일 관제실과 배전실에 들어간 사람. 사망자 명단에 있다.", r.Memo, "나는 못 나갈 거다."),
                ("3번 차단기", "배전실 차단기는 네 개다. 라벨이 없는 건 하나.", r.Memo, "배전실. 세 번째. 라벨은 내가 뜯었다."),
                ("원격 신호 두절", "관제실 설비와 바깥을 잇는 신호가 끊겼다.", r.ControlSpec, "외부 동기 회선이 끊긴 채 가동하면 국지 모드로 기동한다."),
                ("피험체 9명", "입원 환자 명부의 인원과 같다.", r.News, "입원 환자들의 행방은 \"전원 타 기관으로 이송했다\"고만 밝혔다."));
            Links(r.Handover,
                ("202-12", "202호 12번 병상.", r.BedChart, "외부 신호 수신 시 오른손 경련. 본인 \"누가 대신 움직이는 느낌\"."),
                ("203(07)", "서관 격리실. 관리번호 07.", r.Visit, "아이 생일입니다."),
                ("냉장 혈액팩", "약제실은 북측 통로 옆에 있다.", null, ""),
                ("관찰실", "실험동 동쪽의 관찰 병실.", r.ResearchLog, "07이 유리 너머로 그 사람을 끝까지 봤다."));
            Links(r.BedChart,
                ("외부 신호", "어디서 오는 신호인지 적혀 있지 않다.", r.ControlSpec, "송출 관제실 → 외부 동기 회선 → 국방 수신소"),
                ("출력 등급", "기관 출력 상한의 단계.", r.LimiterManual, "본 장치는 원내 전 피험체의 기관 출력 상한을 일괄 관리함."));
            Links(r.LimiterManual,
                ("전원 동시 적용", "원내 피험체 모두.", r.Order, "원내 잔류 개체(관리번호 07)와 접촉하지 말 것."),
                ("원격 신호가 기관까지 도달하지 않음", "제한을 풀어야 신호가 닿는다.", r.BedChart, "외부 신호 수신 시 오른손 경련."));
            Links(r.ResearchLog,
                ("분배 학습 속도 최상위", "혈류를 옮기는 법을 빨리 익힌다.", r.BedChart, "혈류 재분배 반응 양호. 다리, 눈 순으로 빠름."),
                ("외부 신호 저항", "원격 신호를 따르지 않으려는 반응.", r.ControlSpec, "가동 즉시 수신소가 제어권을 가진다."),
                ("국방 쪽 참관", "", r.ControlSpec, "송출 관제실 → 외부 동기 회선 → 국방 수신소"),
                ("불량품", "", r.Visit, "얼굴만 보고 가겠습니다."));
            Links(r.ControlSpec,
                ("외부 동기 회선", "관제실과 국방 수신소를 잇는 전용선.", r.Investigation, "02:15 배전실 3번 차단기 내림. 같은 시각 관제실 원격 신호 두절."),
                ("수신소가 제어권을 가진다", "원내에서는 되돌릴 수 없다.", r.BedChart, "본인 \"누가 대신 움직이는 느낌\"."),
                ("원내 인원", "", r.Order, "귀 개체는 국립해안의료원(폐쇄) 본관에 단독 진입한다."));
            Links(r.Memo,
                ("세 번째", "배전실 차단기는 네 개다.", r.Investigation, "02:15 배전실 3번 차단기 내림. 라벨 훼손, 용도 미상."),
                ("밖으로 나가는 선", "", r.ControlSpec, "관제실 → 외부 동기 회선 → 국방 수신소"),
                ("07이 제일 먼저", "", r.ResearchLog, "둘 다 외부 신호 저항 있음. 07이 더 강함."));
            Links(r.Visit,
                ("관리번호 07", "서관 203호 격리실.", r.ResearchLog, "참관인이 07을 \"불량품\"이라고 함."),
                ("반려", "같은 서랍에 반려된 신청서가 더 있다.", null, ""));

            r.All.AddRange(new[]
            {
                r.Order, r.News, r.Investigation, r.Handover, r.BedChart, r.LimiterManual, r.ResearchLog,
                r.ControlSpec, r.Memo, r.Visit, r.ReportComplete, r.ReportFailed, r.FollowUp
            });
            foreach (RecordLinkSO record in r.All) EditorUtility.SetDirty(record);
            AssetDatabase.SaveAssets();
            return r;
        }

        private static RecordLinkSO Record(string file, string theme, Sprite paper, string writing)
        {
            string path = RecordDir + file + ".asset";
            var record = AssetDatabase.LoadAssetAtPath<RecordLinkSO>(path);
            if (record == null)
            {
                record = ScriptableObject.CreateInstance<RecordLinkSO>();
                AssetDatabase.CreateAsset(record, path);
            }
            var so = new SerializedObject(record);
            so.FindProperty("<Theme>k__BackingField").stringValue = theme;
            so.FindProperty("<Writing>k__BackingField").stringValue = writing.Replace("\r\n", "\n");
            so.FindProperty("<Paper>k__BackingField").objectReferenceValue = paper;
            so.ApplyModifiedPropertiesWithoutUndo();
            record.links.Clear();
            return record;
        }

        private static void Links(RecordLinkSO record, params (string term, string gloss, DocumentWritingDataSO related, string excerpt)[] links)
        {
            foreach (var link in links)
            {
                if (!record.Writing.Contains(link.term)) Debug.LogWarning($"{record.name}: 본문에 '{link.term}'이 없습니다.");
                record.links.Add(new RecordLink
                {
                    term = link.term,
                    gloss = string.IsNullOrEmpty(link.gloss) ? "관련 기록을 아직 읽지 않았다." : link.gloss,
                    related = link.related,
                    excerpt = link.excerpt
                });
            }
        }

        private static void AttachNewspaperScan(RecordLinkSO news)
        {
            var sprites = new List<Sprite>();
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath("Assets/Hyunwoo/Assets/hospital.png"))
                if (asset is Sprite sprite) sprites.Add(sprite);
            if (sprites.Count == 0) return;
            var so = new SerializedObject(news);
            SerializedProperty images = so.FindProperty("<Image>k__BackingField");
            images.arraySize = 1;
            images.GetArrayElementAtIndex(0).objectReferenceValue = sprites[0];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Missions BuildMissions()
        {
            var m = new Missions
            {
                FacilityB = Mission<MissionDataSO>("M5_FacilityB", "m5-facility-b", "명령 2-나",
                    "북측 중앙 관제실 · 원격 제어 설비 가동", MissionEventType.Interact, "facility_b", null)
            };
            m.FacilityA = Mission<MissionDataSO>("M4_FacilityA", "m4-facility-a", "명령 2-가",
                "동관 기계실 · 출력 제한 장치 해제", MissionEventType.Interact, "facility_a", m.FacilityB);
            m.NurseSwitch = Mission<MissionDataSO>("M3_NurseSwitch", "m3-nurse-switch", "명령 3",
                "서관 간호사실 배전 스위치", MissionEventType.Interact, "nurse_switch", m.FacilityA);
            m.Glimpse = Mission<StoryMissionSO>("M2_Glimpse", "m2-glimpse", "명령 3",
                "서관 간호사실 배전 스위치", MissionEventType.GameFlag, StoryMissionSO.SequenceFinished, m.NurseSwitch);
            m.Glimpse.monsterActions = new[]
            {
                new MonsterAction { type = MonsterActionType.Appear, pointName = "Glimpse A" },
                new MonsterAction { type = MonsterActionType.Wait, seconds = 1.1f },
                new MonsterAction { type = MonsterActionType.MoveTo, pointName = "Glimpse B", speed = 1.4f },
                new MonsterAction { type = MonsterActionType.Wait, seconds = 0.35f },
                new MonsterAction { type = MonsterActionType.MoveTo, pointName = "Glimpse C", speed = 1.6f },
                new MonsterAction { type = MonsterActionType.Disappear }
            };
            EditorUtility.SetDirty(m.Glimpse);
            m.Ward = Mission<MissionDataSO>("M1_Ward", "m1-ward", "명령 3",
                "서관 간호사실 배전 스위치", MissionEventType.EnterArea, "ward_hall", m.Glimpse);
            AssetDatabase.SaveAssets();
            return m;
        }

        private static T Mission<T>(string file, string saveId, string title, string description, MissionEventType type,
            string target, MissionDataSO next) where T : MissionDataSO
        {
            string path = MissionDir + file + ".asset";
            var mission = AssetDatabase.LoadAssetAtPath<T>(path);
            if (mission == null)
            {
                mission = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(mission, path);
            }
            var so = new SerializedObject(mission);
            so.FindProperty("saveId").stringValue = saveId;
            so.ApplyModifiedPropertiesWithoutUndo();
            mission.missionTitle = title;
            mission.objectives = new List<MissionObjective>
            {
                new() { description = description, eventType = type, targetId = target, requiredCount = 1 }
            };
            mission.nextMission = next;
            EditorUtility.SetDirty(mission);
            return mission;
        }
    }
}
