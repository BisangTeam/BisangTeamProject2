using System.Collections.Generic;
using System.Linq;
using Hyunwoo.Mission;
using Seonho._09.SO.Scripts;
using UnityEditor;
using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 2편 기록물 45편과 임무 사슬.
    // 기록물 한 편 = RecordLinkSO 하나. 표지(Paper)는 문서 종류마다 따로 그렸고, 사진·도면은 Image에 붙여 휠로 넘긴다.
    public static partial class Claude2Builder
    {
        private sealed class Records2
        {
            public RecordLinkSO Order, Handoff, NurseLog, Intake;
            public RecordLinkSO GuardLog, Map, GenManual, Status, News;
            public RecordLinkSO Chart12, Chart07, Drawing, HeadNurse, Letter, GuardNote, Schedule;
            public RecordLinkSO Xray, Script, FuelSlip, PhoneSlips, Pharmacy;
            public RecordLinkSO MorgueLedger, Autopsy, Tag13, Plan, Consent, EngineerNote;
            public RecordLinkSO LimiterManual, Investigation, WorkLog, CrewPhoto;
            public RecordLinkSO LabLog, EcgSync, Surgery, PiMemo, FamilyPhoto, SafeHint, LastLetter;
            public RecordLinkSO ControlSpec, Wiring, Comms, Fax;
            public RecordLinkSO ReportComplete, ReportFailed, FollowUp;
            public readonly List<RecordLinkSO> All = new();
        }

        private sealed class Missions2
        {
            public MissionDataSO Arrive, Hall, Power, FacilityA, FacilityB;
            public StoryMissionSO Glimpse;
        }

        private static readonly List<RecordLinkSO> Made = new();

        private static Records2 BuildRecords()
        {
            Made.Clear();
            var r = new Records2();

            #region 응급실

            r.Order = Rec("C2_01_Order", "현장 투입 명령서", "cover_order",
@"문서번호  특의-현장-0412
보안등급  대외비 · 열람 후 회수

수신  관리번호 12 (현장 투입 개체)
발신  특수의료사업단 현장통제관
일시  11. 29. 03:40

1. 귀 개체는 국립해안의료원(폐쇄) 응급 후송로로 단독 진입한다. 후송로 셔터는 진입 즉시 폐쇄한다.
2. 본관 전력은 끊겨 있다. 방재실 비상 발전기를 가동할 것.
3. 아래 설비를 순서대로 가동한다.
  가. 동관 기계실 출력 제한 장치 (해제)
  나. 북관 중앙 관제실 원격 제어 설비 (가동)
4. 원내 잔류 개체(관리번호 07)와 접촉하지 말 것. 교전 금지.
5. 체내 혈류 배분은 현장 판단에 따른다.
6. 작업 완료 후 관제실에서 대기. 회수조 진입 예정.

※ 원내 기록물 열람 금지.");

            r.Handoff = Rec("C2_02_Handoff", "개체 후송 인수증", "cover_receipt",
@"특수의료사업단 · 개체 후송 인수증 (사본 2/3)

일시      11. 29. 03:20
출발      ○○ 격리시설 B동
도착      국립해안의료원 응급 후송로
후송 개체  관리번호 12 (1구)
상태      진정 투여 02:50 · 각성 예상 03:45
부속물    명령서 1부, 경유 20L 1통 (현장 지급)

인계자  (서명)
인수자  ________

※ 인수자 없음. 하역 후 셔터 폐쇄, 즉시 철수.");

            r.NurseLog = Rec("C2_03_NurseLog", "응급실 간호 기록 · 11월 3일", "cover_nurselog",
@"11월 3일 응급실 간호 기록 — 야간
작성  정은비 (인계 못 함)

02:10  본관 내선 끊김. 관제실 연락 안 됨.
02:18  서관에서 비명. 경비 최용수 씨 올라감.
02:24  환자복 차림 남자 1명 내원. 혼자 걸어 옴.
       양팔 정맥로에 수액줄이 꽂힌 채, 끝이 뜯겨 있음.
       이름을 물으니 '12'라고 함.
02:31  같은 환자, 소생실 앞에 멈춰 서서 벽에 귀를 댐.
       ""안 와요. 아직 안 와요."" 반복.
02:40  복도 끝 문 부서지는 소리. 환자 12 사라짐.
02:52  소생실 3번 환자 모니터 정지. 처치 못 함.
03:05  ", "img_ecg_flat");

            r.Intake = Rec("C2_04_Intake", "응급실 접수 대장 (발췌)", "cover_ledger",
@"응급실 접수 대장 — 보호입원(국가) 건만 발췌

접수번호  일자    시각   비고
98-0612  6. 20.  02:10  관리번호 01
98-0655  6. 27.  01:40  관리번호 02 · 03 · 04
98-0790  7. 18.  03:30  관리번호 05 · 06
98-1043  9.  9.  03:05  관리번호 07
98-1044  9.  9.  03:05  관리번호 12
98-1102  9. 30.  02:50  관리번호 13 · 14 — 취소

* 위 접수는 성명란을 비울 것. 진료비 청구 없음.
* 접수 당일 서관으로 바로 올릴 것. — 원무과장");

            #endregion

            #region 방재실·중앙 홀

            r.GuardLog = Rec("C2_05_GuardLog", "방재실 당직 일지", "cover_guardlog",
@"11월 2일 (월) 야간 당직  최용수

21:00  순찰 이상 없음. 연구동 격리문 잠김 확인.
23:30  관제동 출입 3명 (연구팀). 늦게까지 남는다고 함.
01:50  발전기 연료 점검. 예비 경유는 보일러실 드럼.
02:15  관제실 쪽 경보 한 번 울리고 끊김.
02:17  서관 203 격리실 비상벨.
02:20  수신반에 서관·관제동·연구동 불 전부 들어옴.
02:26  서관 올라감.

02:41  돌아옴. 서관에
       아니다. 쓸 수가 없다.
       불 끄지 마라. 그건 불 켜진 데로는 잘 안 온다.
       방화셔터 내렸다. 관리자 키는 내가 갖고 있는다.
       서관 샤워실에 간호사 한 명이 숨어 있다. 데리러 간다.");

            r.Map = Rec("C2_06_Map", "본관 안내도", "cover_brochure",
@"국립해안의료원 본관 안내

1층  응급실 · 중앙 홀 · 외래 로비 · 원무과 · 약제부 · 영상의학과
     서관 병동 (201~206) · 동관 (작업실 · 기계실 · 보일러실)
     북관 — 관제동 · 연구동 (관계자 외 출입 금지)
지하 영안실 · 부검실 · 기록보관실 · 세탁실
     (중앙 홀 남쪽 비상계단)

※ 휠을 내리면 층별 안내도가 있습니다.", "img_floorplan");

            r.GenManual = Rec("C2_07_GenManual", "비상 발전기 운전 수칙", "cover_card",
@"비상 발전기 운전 수칙 (방재실 비치용)

1. 연료 — 계기판 바늘이 E에 가까우면 경유를 보충한다.
   한 통(20L)이면 탱크의 3분의 1 남짓.
2. 시동 — 시동 버튼을 누른다. 두세 번 헛돌다 붙는다.
3. 가동 중에는 본관 비상 회로(조명 · 방재실 자석 잠금 ·
   방화셔터 제어반 · 카드 리더)에 전원이 들어간다.
4. 연료가 떨어지면 엔진이 서고 비상 회로도 끊긴다.
   방재실 문의 자석 잠금도 풀린다.

예비 경유: 보일러실 드럼 (손펌프) · 작업실 선반", "img_generator_steps");

            r.Status = Rec("C2_08_Status", "방재 수신반 기록 출력", "cover_dotmatrix",
@"** 방재 수신반 기록 출력 **  98/11/03

02:15:06  관제동   원격 신호 이상 (SYNC LOST)
02:16:40  서관     203 격리실 비상호출
02:17:12  연구동   격리 잠금 유지 (출력 제한 연동)
02:19:55  서관     방화문 개방 감지
02:23:31  관제동   출입문 강제 개방
02:31:02  응급실   방화문 개방 감지
02:40:18  방화셔터 동관 하강 (수동)
02:40:21  방화셔터 북측 하강 (수동)
02:58:47  주전원   차단
02:58:48  비상 발전기 기동
07:12:30  비상 발전기 연료 없음 — 정지");

            r.News = Rec("C2_09_News", "해안일보 11월 8일자 사회면", "cover_news",
@"국립해안의료원 41명 사망
당국 ""격리병동 미생물 유출""

지난 3일 새벽 국립해안의료원에서 의료진과 직원 41명이 숨진 사건에 대해 보건당국은 7일 ""격리병동에서 병원성 미생물이 유출된 사고""라고 밝혔다.

당국은 병원 반경 2km를 통제구역으로 묶고 유족의 시신 확인도 미루고 있다. 사망자 다수에게서 외상이 확인됐다는 유족 측 주장에는 ""답할 수 없다""고 했다.

입원 환자들의 행방은 ""전원 타 기관으로 이송했다""고만 밝혔다.");
            AttachTeamImage(r.News, "Assets/Hyunwoo/Assets/hospital.png");

            #endregion

            #region 서관

            r.Chart12 = Rec("C2_10_Chart12", "201호 12번 병상 간호 기록", "cover_chart",
@"서관 201호 12번 병상 — 간호 기록 (발췌)

※ 이름 대신 번호로 부를 것.

9/10  입실. 말수 적음. 자기 이름을 기억하지 못함.
9/24  1차 시술 후. 양 하지 혈류 집중. 보행 속도 기준치의 3배.
      스스로 놀라서 웃음.
10/8  벽 너머 203호 7번과 대화함.
      매일 밤 책을 소리 내어 읽어 줌 (7번 요청).
10/22 조종 세션 후 오른손을 한참 쳐다봄.
      ""제 손인데 남의 손 같아요.""
11/2  세션 일정 변경 통보. 불안해함.", "img_photo_12");

            r.Chart07 = Rec("C2_11_Chart07", "203호 격리실 7번 간호 기록", "cover_chart07",
@"서관 203호 격리실 7번 — 간호 기록 (발췌)

9/9   입실 (12번과 같은 날, 같은 시각).
9/20  1차 시술. 양안 혈류 집중. 암순응 수 초.
      빛에 극도로 예민함 — 낮에는 안대, 커튼 상시 닫음.
      불 켜진 복도로는 나오지 않으려 함.
10/8  12번이 읽어 주는 소리를 들으려고 벽에 붙어 잠.
10/30 세션 중 발작. 구속대 2개 파손.
      연구팀 지시로 출력 제한 상향.
11/2  면회 금지 (12번 포함).", "img_photo_07");

            r.Drawing = Rec("C2_12_Drawing", "203호 벽의 그림", "cover_tape",
@"203호 격리실 벽에 테이프로 붙어 있던 크레용 그림.

한 사람은 눈에 띠를 감고 있다.
두 사람 가슴에서 나온 줄이 벽의 네모 상자로 이어져 있다.
상자 밑에 꾹꾹 눌러 쓴 글씨가 있다.

(휠을 내려 그림을 본다)", "img_drawing");

            r.HeadNurse = Rec("C2_13_HeadNurse", "간호사실 메모", "cover_sticky",
@"— 세션 있는 날 밤에는 서관 불 끄지 말 것. 7번이 조용해짐.
— 12번이 '줄이 당겨진다'고 하면 바로 연구팀 호출 (내선 401)
— 정은비 선생 휴무 신청 → 반려 (연구동 지시)
— 혈액팩 약제부에 6개 남음. 냉장고 확인!

                                     오미란");

            r.Letter = Rec("C2_14_Letter", "부치지 못한 편지", "cover_letter",
@"엄마,

여기 환자들은 '자원자'래요. 서류엔 그렇게 적혀 있어요.
근데 12번은 자기 이름도 몰라요. 7번은 눈을 못 떠요.
밤마다 두 사람이 벽을 사이에 두고 책을 읽어요.
12번이 읽고 7번이 들어요.

연구동에서 온 사람들은 저 둘이 '같은 신호에 같이 반응한다'고
좋아해요. 뭐가 좋은지 모르겠어요.

휴가 신청했는데 반려됐어요.
11월 말에 집에 갈게요. 김치 보내지 마세요.

은비", "img_envelope");

            r.GuardNote = Rec("C2_15_GuardNote", "샤워실 안의 쪽지", "cover_torn",
@"샤워실 안에서 쓴다.
밖에 그게 있다. 숨소리가 난다.
여기 숨어 있던 간호사는 없다. 늦었다.

관리자 키 여기 둔다. 누가 오면 방재실 제어반에 꽂아라.
셔터는 내가 내렸다.

어두운 데로 다닌다. 불 끄지 마라.
                                  최용수");

            r.Schedule = Rec("C2_16_Schedule", "11월 조종 세션 일정표", "cover_schedule",
@"11월 조종 세션 일정 (서관 게시용)

화 · 목 02:00 ~ 02:40  정기 세션 (관제실 원격)
대상  01 · 03 · 05 · 07 · 12
      ※ 07 · 12는 동시 세션 (동조 확인용)

세션 중 서관 출입 금지.
세션 중 환자의 혈류가 의지와 다르게 움직여도
처치하지 말 것. 정상 반응임.
                         — 연구동 (내선 401)", "img_timetable");

            #endregion

            #region 외래

            r.Xray = Rec("C2_17_Xray", "영상의학과 판독 기록", "cover_xrayform",
@"영상의학과 판독 기록

환자  관리번호 12        촬영  흉부 · 사지 (10/1)

소견
1. 흉골 뒤 금속성 이물 (포트형 장치, 약 4cm).
2. 장치에서 사지와 머리로 가는 관 5개.
   관 끝은 각각 눈 · 귀 · 뇌 · 손 · 다리 쪽 큰 혈관에 닿음.
3. 같은 날 촬영한 관리번호 07 영상과 장치 위치 · 모양 동일.

판독의 의견: 이식 기록 없음. 확인 요망.
→ (붉은 펜) 확인 불필요. 연구동.", "img_xray_12");

            r.Script = Rec("C2_18_Script", "원무과 문의 응대 지침", "cover_memo_form",
@"11월 4일부 원무과 문의 응대 지침

1. ""격리병동 미생물 유출 사고""로 안내한다.
2. 입원 환자는 ""전원 타 기관 이송""으로 안내한다.
   이송 기관명은 답하지 않는다.
3. 직원 유족이 시신 확인을 요구하면
   ""방역 절차 완료 후 개별 연락""으로 안내한다.
4. 관리번호가 붙은 환자에 대해서는
   존재 자체를 확인해 주지 않는다.

                    — 특수의료사업단 협조 요청");

            r.FuelSlip = Rec("C2_19_FuelSlip", "유류 납품서", "cover_receipt_yellow",
@"유류 납품서 (인수증)

품명    경유 (비상 발전기용)
수량    200L 드럼 1 · 20L 통 4
납품처  국립해안의료원 시설과
보관    드럼 — 보일러실 (손펌프 부착)
        통 — 작업실 2 · 외래 로비 소화전 옆 1 · 지하 세탁실 1
일자    10. 28.

인수자  박정호 (설비주임)");

            r.PhoneSlips = Rec("C2_20_PhoneSlips", "전화 메모", "cover_phoneslip",
@"— 11/5 09:10  정은비 간호사 어머니. 딸과 연락 안 됨.
              ""김치 보냈는데 반송됐다""
— 11/5 11:40  최용수 씨 부인. 남편 시신은 언제 받느냐.
— 11/6 14:02  (이름 안 밝힘) ""201호 그 청년 어떻게 됐냐""
              → 답변 못 함
— 11/7 08:55  해안일보 기자. 사망자 외상 여부 질문.
              → 지침대로");

            r.Pharmacy = Rec("C2_21_Pharmacy", "약제부 출고 대장", "cover_pharm",
@"약제부 출고 대장 (10월~11월, 연구동 출고분)

10/01  헤파린 120병          연구동 (관리번호 전원)
10/15  혈관 확장제 60        연구동
10/29  진정제 (고용량) 40    서관 203 (07)
11/02  혈액팩 O형 30         연구동 · 서관
11/03  —                      (출고 담당 부재)

※ 남은 혈액팩은 약제부 냉장고와 관찰 병실 냉장고.");

            #endregion

            #region 지하

            r.MorgueLedger = Rec("C2_22_MorgueLedger", "영안실 안치 대장", "cover_morgue_ledger",
@"영안실 안치 대장 (11월 3일 ~ 4일)

서랍  성명        소속
 1    김영철      원무과
 2    이수정      간호부 (응급실)
 3    (미상)      연구동 — 신원 확인 불가
 4    오미란      간호부 (서관 수간호사)
 5    정은비      간호부 (응급실)
 6    한상우      연구동
 7    (미상)      연구동
 8    서진호      관제실
 9    박정호      시설과 (설비주임) — 소지품 동봉
10    — 비움 —   (사업단 지시 · 예약)

나머지 31구는 사업단이 반출.");

            r.Autopsy = Rec("C2_23_Autopsy", "검안 소견서 (약식)", "cover_team_form",
@"검안 소견서 (약식)

대상  안치 서랍 2 · 5 · 8
사인  다발성 골절 및 목 부위 손상

소견
1. 모든 손상이 정면에서, 짧은 시간에 가해짐.
2. 가해자의 악력이 성인 남성의 몇 배로 추정됨.
3. 미생물 · 감염 소견 없음.

검안의 의견: 외상. ""유출 사고""와 맞지 않음.
→ (사업단 수정) 사인: 감염성 질환. 재작성할 것.", "img_autopsy_body");

            r.Tag13 = Rec("C2_24_Tag13", "빈 서랍의 인식표", "cover_tag",
@"(10번 서랍의 빈 받침에 매여 있던 인식표)

관리번호 13
예약 — 11. 30. 이후
특수의료사업단", "img_toe_tag");

            r.Plan = Rec("C2_25_Plan", "사업 계획서 (발췌)", "cover_plan",
@"기관 출력 증강 및 원격 운용 사업 (가칭 '수신')
— 계획서 발췌 · 대외비

1. 목적
   특정 장기에 혈류를 집중시켜 초인적 출력을 얻은 개체를
   외부에서 장기 단위로 운용한다.
2. 구성
   가. 개체 — 혈관 포트 이식, 출력 제한 장치로 상한 관리
   나. 원격 제어 설비(현장) — 외부 동기 회선 — 수신소(사업단)
   다. 수신소는 동기 회선으로 모든 개체의 혈류 배분권을 가진다.
3. 시험 대상
   보호입원(국가) 환자 14명. 관리번호 01~14.
4. 기대 효과
   장기 단위 운용이 가능한 생체 병기.", "img_orgchart");

            r.Consent = Rec("C2_26_Consent", "연구 참여 동의서", "cover_team_form",
@"연구 참여 동의서

본인은 '혈류 배분 치료 연구'의 목적과 위험을
충분히 설명 들었으며, 자발적으로 참여합니다.
본인은 연구 중 장기 혈류가 외부 장치로 조절될 수
있음에 동의합니다.

참여자  관리번호 12
성명    (기재 안 함)
서명    (무인)
설명자  한서경 (책임연구원)
일자    98. 9. 10.", "img_thumbprint");

            r.EngineerNote = Rec("C2_27_EngineerNote", "소지품 봉투 안의 수첩", "cover_grid",
@"11/2  연구팀이 출력 제한 장치를 '풀어 보자'고 함. 거절.
      그거 풀면 7번만 풀리는 게 아니다. 묶인 놈 전부 풀린다.
      12번도.

      해제 키는 내가 갖고 다닌다.
      냉각수 밸브 세 개를 먼저 열지 않으면 장치가 타 버린다.
      보일러실 밸브 세 개. 순서는 상관없고, 전부.

      밸브 돌리는 소리가 동관 전체에 울린다. 조심.");

            #endregion

            #region 동관

            r.LimiterManual = Rec("C2_28_LimiterManual", "출력 제한 장치 운용 지침", "cover_manual",
@"출력 제한 장치 (OL-2) 운용 지침 — 시설과

1. 이 장치는 원내 모든 개체의 장기 출력 상한을 건다.
   개체별이 아니다. 해제하면 전원 해제된다.
2. 연구동 격리 잠금은 이 장치와 연동된다.
   제한이 걸린 동안 격리 잠금이 유지된다.
3. 해제 절차
   가. 보일러실 냉각수 밸브 세 개를 모두 연다.
   나. 해제 키(시설과 보관)를 꽂고 돌린다.
4. 해제 중 장치가 과열되면 즉시 키를 뺀다.", "img_limiter_diagram");

            r.Investigation = Rec("C2_29_Investigation", "11·3 사고 사후 조사 (설비 부문)", "cover_folder",
@"11·3 사고 사후 조사 — 설비 부문 (사업단 내부용)

1. 02:15 배전실 3번 차단기가 수동으로 내려짐.
   같은 시각 관제실 원격 신호 두절 (SYNC LOST).
2. 차단기를 내린 사람: 책임연구원 한서경으로 추정.
   (배전실 출입 기록 02:13, 본인 카드)
3. 신호가 끊기자 세션 중이던 개체들이 자기 몸의
   통제를 되찾음. 이후 직원 공격.
4. 복구 방안: 원격 제어 설비 재가동.
   외부 동기 회선 상태 확인 필수.");

            r.WorkLog = Rec("C2_30_WorkLog", "기계실 작업 일지", "cover_worklog",
@"기계실 작업 일지

10/12  출력 제한 장치 냉각 배관 누수 수리.
10/19  연구팀 요청으로 제한값 상향 (07 대응).
10/26  발전기 정기 점검. 시동 두세 번 헛돎. 정상.
11/01  관제실 서진호 씨가 동기 회선 점검 요청.
       배전실 차단기 번호표를 새로 붙임.
       1 본관 조명 · 2 서관 · 4 냉각
       3번은 한 실장님이 떼어 감. 이유는 안 알려 줌.
11/02  출력 제한 해제 요청 거절.");

            r.CrewPhoto = Rec("C2_31_CrewPhoto", "시설과 사진", "cover_photo_back",
@"작업실 벽에 압정으로 꽂혀 있던 사진.
보일러실 앞에서 찍었다. 다섯 명. 다들 웃고 있다.

뒷면: ""시설과 가을 회식 · 98. 10.""
가운데 사람 머리 위에 볼펜으로 '주임님'.

(휠을 내려 사진을 본다)", "img_crew_photo");

            #endregion

            #region 연구동

            r.LabLog = Rec("C2_32_LabLog", "연구 일지 — 혈류 배분", "cover_labnote",
@"연구 일지 — 혈류 배분

9/24  12번 하지 출력 3.1배.
10/8  07 · 12 동시 세션. 두 개체가 같은 반송파에 동시에 반응.
      한쪽 혈류를 움직이면 다른 쪽도 0.4초 뒤 따라옴.
10/9  (한) 둘이 벽 너머로 대화한다는 간호부 보고. 관련?
10/30 07 발작. 출력 제한 상향.
11/1  사업단: 연말까지 '수신소 이관' 시연 요구.
      시연 = 원격으로 개체를 걷게 하는 것.", "img_graph");

            r.EcgSync = Rec("C2_33_EcgSync", "동시 세션 심전도", "cover_ecg",
@"관찰 병실 — 07 · 12 동시 세션 심전도 (10/8 02:14)

위: 07   아래: 12
세션 시작 4분 뒤부터 두 심장의 박동이 겹친다.

연구팀 주석: ""동조. 원인 불명. 재현됨.""", "img_ecg_sync");

            r.Surgery = Rec("C2_34_Surgery", "수술 기록 — 혈관 포트 이식", "cover_surgery",
@"수술 기록 — 혈관 포트 이식

일자  98. 9. 18.        집도  한서경
대상  관리번호 07 (오전) · 12 (오후)

1. 흉골 뒤 포트 장치 삽입.
2. 포트에서 눈 · 귀 · 뇌 · 손 · 다리로 혈관 연결관 5개.
3. 각 연결관은 외부에서 열고 닫을 수 있음.
4. 출력 제한 장치 연동 확인.

비고: 두 개체 모두 회복 양호.
      12번이 깨어나자마자 07을 찾음.", "img_surgery_diagram");

            r.PiMemo = Rec("C2_35_PiMemo", "찢어진 메모", "cover_torn_sticky",
@"(찢어진 메모지. 급하게 쓴 글씨)

배전실. 세 번째.
밖으로 나가는 선은 그거 하나다.
그걸 내리면 여기서 아무리 켜도
밖에서는 못 잡는다.");

            r.FamilyPhoto = Rec("C2_36_FamilyPhoto", "책상 유리 밑의 사진", "cover_photo_back",
@"책상 유리 밑에 끼워 둔 사진.
한서경과 돌잔치 한복을 입은 아이.
뒷면에 볼펜 글씨가 있다.

(휠을 내려 앞면과 뒷면을 본다)", "img_family_front", "img_family_back");

            r.SafeHint = Rec("C2_37_SafeHint", "실험실 메모", "cover_sticky_blue",
@"실장님 금고 번호 바뀜.
따님 생일이래요. 책상 사진 뒤에 적혀 있다고.
(월일 네 자리)

                                — 상우");

            r.LastLetter = Rec("C2_38_LastLetter", "11월 3일 01:50 — 한서경", "cover_cream",
@"내일 사업단이 수신소 시연을 한다.
시연이 성공하면 열네 명은 사람이 아니라 장비가 된다.
07과 12는 서로를 알아본다. 장비는 그러지 않는다.

세션이 시작되면 배전실로 간다.
세 번째 차단기를 내리면 수신소는 신호를 잃는다.
그들은 자기 몸을 돌려받는다.
무슨 일이 생길지 안다.

윤서야, 미안해.");

            #endregion

            #region 관제동

            r.ControlSpec = Rec("C2_39_ControlSpec", "원격 제어 설비 운용 요약", "cover_spec",
@"원격 제어 설비 (RC-1) 운용 요약 — 관제실

1. 가동하면 원내 모든 개체의 혈관 포트와 연결된다.
2. 연결 정보는 외부 동기 회선을 통해 수신소로 넘어가고,
   이후 혈류 배분은 수신소가 맡는다.
3. 외부 동기 회선이 끊긴 상태에서 가동하면 '국지 모드'로 돈다.
   제어 신호가 밖으로 나가지 않는다.
4. 국지 모드는 시험용이다. 수신소에는 '연결 없음'으로 보고된다.");

            r.Wiring = Rec("C2_40_Wiring", "배전실 계통도 (사본)", "cover_blueprint",
@"배전실 계통도 사본. 관제실 벽에 붙어 있었다.
번호표 하나가 찢겨 나갔다.

(휠을 내려 도면을 본다)", "img_wiring");

            r.Comms = Rec("C2_41_Comms", "RC-1 교신 로그", "cover_dotmatrix_blue",
@"RC-1 교신 로그  98/11/03

02:00:00  세션 개시  대상 01 03 05 07 12
02:00:04  수신소 동기  OK
02:11:30  수신소 > 07 · 12 동시 보행 시연 준비
02:13:02  수신소 > 12 다리 혈류 +40
02:14:51  수신소 > 07 눈 혈류 +60
02:15:06  SYNC LOST
02:15:06  국지 모드 전환
02:15:07  ...
02:15:30  (응답 없음)");

            r.Fax = Rec("C2_42_Fax", "사업단 전문 (팩스)", "cover_fax",
@"FAX  11/28 22:17  특수의료사업단 → 현장통제관

1. 회수 개체 12 투입 승인.
2. 목표: 원격 제어 설비 복구, 수신소 재동기.
3. 07이 설비 접근을 막고 있음. 12는 07과 같은 반송파를
   쓰므로 07이 가까이 오면 '느낄' 수 있을 것.
4. 복구 실패 시 13 투입. 13은 준비됨.
5. 12의 기억 상태: 9월 이전 소거 확인.");

            #endregion

            #region 엔딩

            r.ReportComplete = Rec("C2_43_ReportComplete", "임무 완료 보고", "cover_order",
@"문서번호  특의-현장-0412-보1
보안등급  대외비

수신  특수의료사업단 현장통제관
발신  수신소 (자동 보고)
일시  11. 29. 05:12

1. 동관 출력 제한 장치 — 해제 확인
2. 북관 원격 제어 설비 — 가동 확인
3. 외부 동기 회선 — 정상
4. 원내 개체 2구 혈류 배분권 — 수신소 이관 완료
   관리번호 07  응답 정상
   관리번호 12  응답 정상
5. 회수조 진입 05:30.

※ 개체 12, 관제실 앞에서 대기 중. 이상 행동 없음.");

            r.ReportFailed = Rec("C2_44_ReportFailed", "임무 실패 보고", "cover_order_failed",
@"문서번호  특의-현장-0412-보1
보안등급  대외비

수신  특수의료사업단 현장통제관
발신  수신소 (자동 보고)
일시  11. 29. 05:12

1. 동관 출력 제한 장치 — 해제 확인
2. 북관 원격 제어 설비 — 가동 확인 (국지 모드)
3. 외부 동기 회선 — 연결 없음
4. 원내 개체 혈류 배분권 — 이관 실패
5. 관리번호 12 — 응답 없음

※ 회수조 진입 보류. 원내 잔류 개체 2.");

            r.FollowUp = Rec("C2_45_FollowUp", "현장 투입 명령서", "cover_order",
@"문서번호  특의-현장-0413
보안등급  대외비 · 열람 후 회수

수신  관리번호 13 (현장 투입 개체)
발신  특수의료사업단 현장통제관
일시  12. 14. 03:40

1. 귀 개체는 국립해안의료원(폐쇄) 응급 후송로로 단독 진입한다.
2. 북관 중앙 관제실 원격 제어 설비를 복구한다.
3. 원내 잔류 개체 2구(관리번호 07 · 12)와 접촉하지 말 것.
   교전 금지.
4. 배전실 외부 동기 회선을 먼저 복구할 것.

※ 원내 기록물 열람 금지.");

            #endregion

            Links2(r);
            r.All.AddRange(Made);
            AssetDatabase.SaveAssets();
            return r;
        }

        // 뇌에 피가 돌면 밑줄이 생기는 표현과 그 풀이. 이미 읽은 기록의 원문을 끌어다 보여 준다.
        private static void Links2(Records2 r)
        {
            L(r.Order,
                ("방재실 비상 발전기", "중앙 홀 남쪽 벽의 방재실 안, 발전기실에 있다.", r.GenManual, "가동 중에는 본관 비상 회로(조명 · 방재실 자석 잠금 · 방화셔터 제어반 · 카드 리더)에 전원이 들어간다."),
                ("출력 제한 장치", "개체의 장기 출력에 상한을 거는 장치.", r.LimiterManual, "이 장치는 원내 모든 개체의 장기 출력 상한을 건다. 개체별이 아니다."),
                ("원격 제어 설비", "개체의 혈관 포트를 바깥에서 움직이는 설비.", r.ControlSpec, "연결 정보는 외부 동기 회선을 통해 수신소로 넘어가고, 이후 혈류 배분은 수신소가 맡는다."),
                ("관리번호 07", "", r.Chart07, "빛에 극도로 예민함 — 낮에는 안대, 커튼 상시 닫음."));
            L(r.Handoff,
                ("경유 20L 1통", "후송로 어딘가에 같이 내려놓았을 것이다.", null, null),
                ("관리번호 12", "당신에게 붙은 번호.", r.Intake, "98-1044  9.  9.  03:05  관리번호 12"));
            L(r.NurseLog,
                ("'12'", "당신의 관리번호와 같다.", r.Order, "수신  관리번호 12 (현장 투입 개체)"),
                ("벽에 귀를 댐", "귀에 피가 몰리면 벽 너머의 숨소리가 들린다.", r.Fax, "12는 07과 같은 반송파를 쓰므로 07이 가까이 오면 '느낄' 수 있을 것."));
            L(r.Intake,
                ("관리번호 07", "", r.Chart07, "9/9   입실 (12번과 같은 날, 같은 시각)."),
                ("관리번호 13 · 14 — 취소", "취소된 번호가 어디로 갔는지는 적혀 있지 않다.", r.Tag13, "관리번호 13 / 예약 — 11. 30. 이후"));
            L(r.GuardLog,
                ("불 켜진 데로는 잘 안 온다", "07은 밝은 곳을 피한다. 발전기가 돌면 홀과 방재실은 밝다.", r.Chart07, "불 켜진 복도로는 나오지 않으려 함."),
                ("관리자 키", "방재실 방화셔터 제어반에 꽂는 열쇠.", r.GuardNote, "관리자 키 여기 둔다. 누가 오면 방재실 제어반에 꽂아라."),
                ("서관 샤워실", "서관 복도 동쪽, 간호사실 위.", null, null));
            L(r.Status,
                ("SYNC LOST", "외부와 이어진 동기 신호가 끊겼다는 뜻.", r.Investigation, "02:15 배전실 3번 차단기가 수동으로 내려짐. 같은 시각 관제실 원격 신호 두절 (SYNC LOST)."),
                ("출력 제한 연동", "", r.LimiterManual, "연구동 격리 잠금은 이 장치와 연동된다. 제한이 걸린 동안 격리 잠금이 유지된다."));
            L(r.News,
                ("미생물이 유출된 사고", "", r.Autopsy, "미생물 · 감염 소견 없음."),
                ("외상", "", r.Autopsy, "가해자의 악력이 성인 남성의 몇 배로 추정됨."));
            L(r.Chart12,
                ("조종 세션", "외부 설비로 환자의 장기 혈류를 움직이는 시험.", r.Schedule, "세션 중 환자의 혈류가 의지와 다르게 움직여도 처치하지 말 것. 정상 반응임."),
                ("7번", "", r.Chart07, "10/8  12번이 읽어 주는 소리를 들으려고 벽에 붙어 잠."),
                ("자기 이름을 기억하지 못함", "", r.Fax, "12의 기억 상태: 9월 이전 소거 확인."));
            L(r.Chart07,
                ("빛에 극도로 예민함", "어둠에서는 잘 보지만 밝은 곳을 싫어한다.", r.GuardLog, "불 끄지 마라. 그건 불 켜진 데로는 잘 안 온다."),
                ("출력 제한", "", r.LimiterManual, "해제하면 전원 해제된다."));
            L(r.Drawing,
                ("벽의 네모 상자", "원격 제어 설비를 그린 것 같다.", r.ControlSpec, "가동하면 원내 모든 개체의 혈관 포트와 연결된다."));
            L(r.HeadNurse,
                ("줄이 당겨진다", "", r.Chart12, "제 손인데 남의 손 같아요."),
                ("혈액팩", "혈액이 부족한 장기에 끌어다 놓으면 그 장기의 혈액이 찬다.", r.Pharmacy, "남은 혈액팩은 약제부 냉장고와 관찰 병실 냉장고."));
            L(r.Letter,
                ("같은 신호에 같이 반응한다", "", r.LabLog, "한쪽 혈류를 움직이면 다른 쪽도 0.4초 뒤 따라옴."),
                ("자원자", "", r.Consent, "서명    (무인)"));
            L(r.GuardNote,
                ("방재실 제어반", "방재실 서쪽 벽의 방화셔터 수동 조작반.", null, null));
            L(r.Schedule,
                ("동시 세션", "", r.EcgSync, "세션 시작 4분 뒤부터 두 심장의 박동이 겹친다."),
                ("관제실 원격", "", r.ControlSpec, "이후 혈류 배분은 수신소가 맡는다."));
            L(r.Xray,
                ("포트형 장치", "심장과 장기를 잇는 혈관이 여기서 갈라진다.", r.Surgery, "포트에서 눈 · 귀 · 뇌 · 손 · 다리로 혈관 연결관 5개."),
                ("관리번호 07", "", r.Surgery, "대상  관리번호 07 (오전) · 12 (오후)"));
            L(r.Script,
                ("미생물 유출 사고", "", r.Autopsy, "검안의 의견: 외상. \"유출 사고\"와 맞지 않음."));
            L(r.FuelSlip,
                ("드럼", "손펌프로 통을 채운다. 펌프 소리가 크다.", null, null),
                ("작업실 2", "동관 통로 북쪽, 기계실 옆.", null, null));
            L(r.PhoneSlips,
                ("정은비", "", r.MorgueLedger, " 5    정은비      간호부 (응급실)"),
                ("최용수", "", r.GuardNote, "관리자 키 여기 둔다."));
            L(r.MorgueLedger,
                ("소지품 동봉", "서랍 안에 함께 넣어 두었다.", r.LimiterManual, "해제 키(시설과 보관)를 꽂고 돌린다."),
                ("예약", "무엇을 위해 비워 둔 걸까.", r.Fax, "복구 실패 시 13 투입. 13은 준비됨."));
            L(r.Autopsy,
                ("악력", "", r.Chart07, "세션 중 발작. 구속대 2개 파손."));
            L(r.Plan,
                ("외부 동기 회선", "관제실 설비와 사업단 수신소를 잇는 선.", r.ControlSpec, "외부 동기 회선이 끊긴 상태에서 가동하면 '국지 모드'로 돈다."),
                ("수신소", "사업단 쪽 제어 시설.", r.Comms, "02:13:02  수신소 > 12 다리 혈류 +40"),
                ("관리번호 01~14", "", r.Intake, "98-1102  9. 30.  02:50  관리번호 13 · 14 — 취소"));
            L(r.Consent,
                ("한서경", "책임연구원.", r.LastLetter, "07과 12는 서로를 알아본다. 장비는 그러지 않는다."));
            L(r.EngineerNote,
                ("냉각수 밸브 세 개", "동관 보일러실 벽 배관에 달려 있다.", r.LimiterManual, "보일러실 냉각수 밸브 세 개를 모두 연다."));
            L(r.LimiterManual,
                ("해제 키", "시설과 박정호 주임이 갖고 다녔다.", r.MorgueLedger, " 9    박정호      시설과 (설비주임) — 소지품 동봉"),
                ("연구동 격리 잠금", "북쪽 연구동으로 가는 차단문 두 곳.", r.Status, "02:17:12  연구동   격리 잠금 유지 (출력 제한 연동)"));
            L(r.Investigation,
                ("3번 차단기", "", r.WorkLog, "3번은 한 실장님이 떼어 감. 이유는 안 알려 줌."),
                ("한서경", "", r.LastLetter, "세 번째 차단기를 내리면 수신소는 신호를 잃는다."),
                ("외부 동기 회선 상태 확인 필수", "", r.ControlSpec, "외부 동기 회선이 끊긴 상태에서 가동하면 '국지 모드'로 돈다."));
            L(r.WorkLog,
                ("한 실장님이 떼어 감", "", r.PiMemo, "배전실. 세 번째. 밖으로 나가는 선은 그거 하나다."));
            L(r.LabLog,
                ("반송파", "두 몸에 같은 신호가 실린다.", r.EcgSync, "연구팀 주석: \"동조. 원인 불명. 재현됨.\""),
                ("수신소 이관", "", r.Plan, "수신소는 동기 회선으로 모든 개체의 혈류 배분권을 가진다."));
            L(r.Surgery,
                ("12번이 깨어나자마자 07을 찾음", "", r.Letter, "밤마다 두 사람이 벽을 사이에 두고 책을 읽어요."));
            L(r.PiMemo,
                ("배전실", "관제동 서쪽 끝.", r.Investigation, "02:15 배전실 3번 차단기가 수동으로 내려짐."),
                ("밖에서는 못 잡는다", "", r.ControlSpec, "제어 신호가 밖으로 나가지 않는다."));
            L(r.SafeHint,
                ("따님 생일", "", r.FamilyPhoto, "한서경과 돌잔치 한복을 입은 아이."));
            L(r.LastLetter,
                ("세 번째 차단기", "", r.Wiring, "번호표 하나가 찢겨 나갔다."),
                ("그들은 자기 몸을 돌려받는다", "", r.Investigation, "신호가 끊기자 세션 중이던 개체들이 자기 몸의 통제를 되찾음."));
            L(r.ControlSpec,
                ("외부 동기 회선", "배전실 차단기 중 하나가 이 선이다.", r.PiMemo, "밖으로 나가는 선은 그거 하나다."),
                ("국지 모드", "설비는 돌지만 아무도 바깥에서 잡지 못한다.", null, null));
            L(r.Comms,
                ("SYNC LOST", "", r.Investigation, "02:15 배전실 3번 차단기가 수동으로 내려짐."));
            L(r.Fax,
                ("13 투입", "", r.Tag13, "관리번호 13 / 예약 — 11. 30. 이후"),
                ("'느낄' 수 있을 것", "귀에 피를 보내면 벽 너머 07의 숨소리가 들린다.", r.NurseLog, "같은 환자, 소생실 앞에 멈춰 서서 벽에 귀를 댐."));
        }

        private static void L(RecordLinkSO record, params (string term, string gloss, DocumentWritingDataSO related, string excerpt)[] links)
        {
            foreach (var link in links)
            {
                if (!record.Writing.Contains(link.term)) Report.AppendLine($"{record.name}: 본문에 '{link.term}'이 없음");
                record.links.Add(new RecordLink
                {
                    term = link.term,
                    gloss = string.IsNullOrEmpty(link.gloss) ? "관련 기록을 아직 읽지 않았다." : link.gloss,
                    related = link.related,
                    excerpt = link.excerpt
                });
            }
            EditorUtility.SetDirty(record);
        }

        private static RecordLinkSO Rec(string file, string theme, string cover, string writing, params string[] images)
        {
            string path = Root + "Records/" + file + ".asset";
            var record = AssetDatabase.LoadAssetAtPath<RecordLinkSO>(path);
            if (record == null)
            {
                record = ScriptableObject.CreateInstance<RecordLinkSO>();
                AssetDatabase.CreateAsset(record, path);
            }
            var so = new SerializedObject(record);
            so.FindProperty("<Theme>k__BackingField").stringValue = theme;
            so.FindProperty("<Writing>k__BackingField").stringValue = writing.Replace("\r\n", "\n");
            so.FindProperty("<Paper>k__BackingField").objectReferenceValue = DocSprite(cover);
            SerializedProperty pages = so.FindProperty("<Image>k__BackingField");
            pages.arraySize = images.Length;
            for (int i = 0; i < images.Length; i++) pages.GetArrayElementAtIndex(i).objectReferenceValue = DocSprite(images[i]);
            so.ApplyModifiedPropertiesWithoutUndo();
            record.links.Clear();
            Made.Add(record);
            return record;
        }

        private static void AttachTeamImage(RecordLinkSO record, string path)
        {
            Sprite sprite = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
            if (sprite == null) return;
            var so = new SerializedObject(record);
            SerializedProperty pages = so.FindProperty("<Image>k__BackingField");
            pages.arraySize = 1;
            pages.GetArrayElementAtIndex(0).objectReferenceValue = sprite;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Sprite DocSprite(string name)
        {
            if (name == "cover_team_form")
                return AssetDatabase.LoadAllAssetsAtPath("Assets/Seonho/04.Sprite/Document.png").OfType<Sprite>().FirstOrDefault();
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(DocDir + name + ".png");
            if (sprite == null) Report.AppendLine("문서 이미지 없음: " + name);
            return sprite;
        }

        #region 임무

        private static Missions2 BuildMissions()
        {
            var m = new Missions2();
            m.FacilityB = Mission<MissionDataSO>("N5_FacilityB", "c2-facility-b", "명령 2-나 · 원격 제어 설비", null,
                ("책임연구원의 출입 카드", "pi_card", 1),
                ("북관 관제동으로 들어간다", "control_open", 1),
                ("원격 제어 설비를 가동한다", "facility_b", 1));
            m.FacilityA = Mission<MissionDataSO>("N4_FacilityA", "c2-facility-a", "명령 2-가 · 출력 제한 장치", m.FacilityB,
                ("방재실에서 방화셔터를 올린다", "shutters", 1),
                ("시설과 해제 키를 찾는다", "limiter_key", 1),
                ("보일러실 냉각수 밸브를 연다", "valve", 3),
                ("기계실 출력 제한 장치를 푼다", "limiter", 1));
            m.Power = Mission<MissionDataSO>("N3_Power", "c2-power", "비상 전원", m.FacilityA,
                ("경유를 구한다", "fuel", 1),
                ("방재실 비상 발전기를 돌린다", "generator_on", 1));
            m.Hall = Mission<MissionDataSO>("N2_Hall", "c2-hall", "후송", m.Power);
            Objective(m.Hall, "응급실을 지나 중앙 홀로 간다", MissionEventType.EnterArea, "hall");
            m.Glimpse = Mission<StoryMissionSO>("N1_Glimpse", "c2-glimpse", "후송", m.Hall);
            Objective(m.Glimpse, "응급실을 지나 중앙 홀로 간다", MissionEventType.GameFlag, StoryMissionSO.SequenceFinished);
            m.Glimpse.monsterActions = new[]
            {
                new MonsterAction { type = MonsterActionType.Appear, pointName = "ER Glimpse A" },
                new MonsterAction { type = MonsterActionType.Wait, seconds = 1.6f },
                new MonsterAction { type = MonsterActionType.MoveTo, pointName = "ER Glimpse B", speed = 1.1f },
                new MonsterAction { type = MonsterActionType.Wait, seconds = 0.4f },
                new MonsterAction { type = MonsterActionType.MoveTo, pointName = "ER Glimpse C", speed = 1.5f },
                new MonsterAction { type = MonsterActionType.Disappear }
            };
            EditorUtility.SetDirty(m.Glimpse);
            m.Arrive = Mission<MissionDataSO>("N0_Arrive", "c2-arrive", "후송", m.Glimpse);
            Objective(m.Arrive, "응급실 안으로 들어간다", MissionEventType.EnterArea, "er_inside");
            AssetDatabase.SaveAssets();
            return m;
        }

        private static T Mission<T>(string file, string saveId, string title, MissionDataSO next,
            params (string description, string flag, int count)[] objectives) where T : MissionDataSO
        {
            string path = Root + "Missions/" + file + ".asset";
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
            mission.objectives = objectives.Select(o => new MissionObjective
            {
                description = o.description, eventType = MissionEventType.GameFlag, targetId = o.flag, requiredCount = o.count
            }).ToList();
            mission.nextMission = next;
            EditorUtility.SetDirty(mission);
            return mission;
        }

        private static void Objective(MissionDataSO mission, string description, MissionEventType type, string target)
        {
            mission.objectives = new List<MissionObjective>
            {
                new() { description = description, eventType = type, targetId = target, requiredCount = 1 }
            };
            EditorUtility.SetDirty(mission);
        }

        #endregion
    }
}
