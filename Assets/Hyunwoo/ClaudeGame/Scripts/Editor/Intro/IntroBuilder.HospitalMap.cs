using System.Collections.Generic;
using UnityEngine;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 메인 홀부터 최종 설비실까지의 평면. 도입부(IntroBuilder.Map.cs의 IntroRooms)는 그대로 두고 그 둘레에 건물을 완성한다.
    // 좌표는 도입부와 같은 설계 좌표(X 오른쪽, Y 아래쪽, 한 칸 = 1유닛 = 2.1m). 도입부는 x 0~16, y 5~20.
    //
    // 지상층 (x 0~42, y -22~20). 위가 북쪽.
    //
    //      0         1         2         3         4
    //      0123456789012345678901234567890123456789012
    // -22  ###########################################
    // -21  #wwwww#wwww#wwww#w#ppp#pppppp#mmmmmmmmmmmm#     101 102 103호 · 이송 대기실 · 환자 이송 통로 · 진료동 복도
    // -19  #wwwww#wwww#wwww#w#ppp#######mmm#mm#mmmm#n#
    // -17  #www#wwwwwwwwwwwww#www#xxxxxx#xx#mm#mmmm#n#     병동 복도(고리) · 방사선 촬영실 · 채혈실
    // -15  #www#w#nnnn#nnnn#w#www#xxxxxx##########mm#n#
    // -10  #www#w#nnnnnn#nn#w#www#ee#eeeeee#mm#xxxx#n#     간호사실 · 투약 준비실 · 전용 엘리베이터
    //  -6  #www#wwwwwwwwwwwww#www#####...#mm#mmmm#n#
    //  -3  #rrr#w#wwww#wwwww#nnnn#nnnnn#nnn#mm#mmmm#n#     샤워실 · 보호자 휴게실 · 병동 입구 · 당직실 · 의무기록실
    //   0  #####D####G#######################mm#mmmm#n#
    //   2  #wwwwwwwwwGhhhhhhhhhhhhhhhhhhhhh#mm#mmmm#n#     환자 휴게실 · 메인 홀(위 띠)
    //   5  [도입부 x0~16]  #hhhhhhhhhhhhhh#mm#mmmm#n#     메인 홀 본체 · 외래 진료 복도 · 진료실 · 직원 통로
    //  10  [도입부]   #rrrr#hhhhhhhhhhhhhhBmm#mmmm#n#     지름길 문 B (진료동 쪽 빗장)
    //  17  [도입부]       #ssss#hhhh#ssss#mm#nnnnnn#     외래 약국 · 정문 · 경비실 · 진료동 관리실
    //  20  ###########       ###########################
    //
    // 흐름: 472번 문 → 메인 홀(위 띠 서쪽) → 병동 입구(14,0) 또는 환자 휴게실(10,2) → 병동 고리 복도 →
    //       북동쪽 끝 이송 대기실 → 환자 이송 통로 → 진료동 복도 → (기록) → 진료동 관리실에서 엘리베이터 호출 →
    //       준비실에서 괴물 → 전용 엘리베이터 홀(32,-9) → 지하.
    // 지름길: 외래 진료 복도에서 (32,10) 빗장을 풀면 메인 홀과 바로 이어진다.
    //
    // 지하 (설계 x 50~89, y -17~9). 지상과 떨어진 곳에 그리고 엘리베이터로 옮긴다 (렌더러가 한 층만 그린다).
    // 지하 좌표는 B(u, v) = (50 + u, -18 + v)로 적는다.
    //
    //      u 0         1         2         3
    //        0123456789012345678901234567890123456789
    //  v 2   ######aaaaaaaaaaaaaaaaaaaaaa###########     연구동 북쪽 복도 = 수용 구역 고리의 북쪽
    //    4   #ooooo#aa#aaaaa#u#uuuu#uuuu#u#              기록 보관실 · 장비 보관실 · 관찰실 | 수용실 A
    //    9   #ooooo#aa#aaaaa#u#uuuu#uuuu#u#uuu#KKKKK#     회의실 · 연구실 · 세척·탈의실 | 수용실 B · 회수 통로 · 내부 조종실
    //   14   #ooooo#aa#aaaaa#u#uuuu#uuuu#u#    #KKKKK#     연구원 사무실 · 실험 준비실 · 수용실 C(어두운 방) | 처리실
    //   20   ######aa#aaaaa#uuuuuuuuuuuuuG#KKKKKKKK#      고리 남쪽 · 최종 설비실
    //   24   #ee#aaaaaa#                                 엘리베이터 · B2 엘리베이터 홀
    //
    // 흐름: B2 홀 → 연구동 복도 → 사무실·기록 (괴물 없음) → 수용 구역 → 수용실 C 앞에서 괴물 → 사이렌(조종실) →
    //       회수 통로 → 내부 조종실 장치(뒤에서 차단문이 닫힘, 회수) → 설비 통로 → 최종 설비실.
    //       최종 설비실 서쪽 문(회수 뒤 열림)으로 수용 구역에 되돌아갈 수 있고, 설비 통로로 조종실에 돌아갈 수 있다.
    public static partial class IntroBuilder
    {
        private const int BasementX = 50, BasementY = -18;

        private static Vector2 B(float u, float v) => new(BasementX + u, BasementY + v);

        private static readonly Room[] HospitalRooms =
        {
            // ── 메인 홀: 위 띠(472번 문이 열리는 곳), 본체, 정문 앞 ──
            R(11, 1, 31, 4, IntroZone.Hall, "메인 홀"),
            R(18, 5, 31, 15, IntroZone.Hall, "메인 홀"),
            R(23, 16, 26, 19, IntroZone.Hall, "메인 홀"),
            R(13, 12, 16, 13, IntroZone.Restroom, "화장실"),
            R(18, 17, 21, 19, IntroZone.Staff, "외래 약국"),
            R(28, 17, 31, 19, IntroZone.Staff, "경비실"),

            // ── 병동: 고리 복도와 바깥쪽 병실, 안쪽 간호 공간 ──
            R(5, -17, 17, -17, IntroZone.Ward, "병동 복도"),
            R(5, -6, 17, -6, IntroZone.Ward, "병동 복도"),
            R(5, -16, 5, -7, IntroZone.Ward, "병동 복도"),
            R(17, -16, 17, -7, IntroZone.Ward, "병동 복도"),
            R(5, -5, 5, -1, IntroZone.Ward, "병동 복도"),
            R(17, -21, 17, -18, IntroZone.Ward, "병동 복도"),
            R(1, -21, 5, -19, IntroZone.Ward, "101호"),
            R(7, -21, 10, -19, IntroZone.Ward, "102호"),
            R(12, -21, 15, -19, IntroZone.Ward, "103호"),
            R(1, -17, 3, -14, IntroZone.Ward, "104호"),
            R(19, -17, 21, -14, IntroZone.Ward, "105호"),
            R(1, -12, 3, -6, IntroZone.Ward, "106호"),
            R(19, -12, 21, -6, IntroZone.Ward, "107호"),
            R(7, -15, 10, -12, IntroZone.Care, "처치실"),
            R(12, -15, 15, -12, IntroZone.Care, "린넨·물품실"),
            R(7, -10, 12, -8, IntroZone.Care, "간호사실"),
            R(8, -7, 11, -7, IntroZone.Care, "간호사실"),
            R(14, -10, 15, -8, IntroZone.Care, "투약 준비실"),
            R(1, -4, 3, -1, IntroZone.Restroom, "샤워·화장실"),
            R(7, -4, 10, -1, IntroZone.Ward, "보호자 휴게실"),
            R(12, -4, 16, -1, IntroZone.Ward, "병동 입구"),
            R(18, -4, 21, -1, IntroZone.Care, "병동 당직실"),
            R(1, 1, 9, 4, IntroZone.Ward, "환자 휴게실"),

            // ── 환자 이송 통로 ──
            R(19, -21, 21, -19, IntroZone.Transfer, "이송 대기실"),
            R(23, -21, 28, -20, IntroZone.Transfer, "환자 이송 통로"),

            // ── 진료·검사동 ──
            R(30, -21, 41, -20, IntroZone.Clinic, "진료동 복도"),
            R(33, -19, 34, 19, IntroZone.Clinic, "진료동 복도"),
            R(41, -19, 41, 15, IntroZone.Care, "진료동 직원 통로"),
            R(23, -18, 28, -13, IntroZone.Exam, "방사선 촬영실"),
            R(30, -18, 31, -16, IntroZone.Exam, "촬영 조정실"),
            R(30, -14, 31, -13, IntroZone.Exam, "촬영 탈의실"),
            R(26, -11, 31, -7, IntroZone.Restricted, "전용 엘리베이터 홀"),
            R(23, -10, 24, -9, IntroZone.Restricted, "엘리베이터"),
            R(23, -5, 27, -1, IntroZone.Care, "의무기록실"),
            R(29, -5, 31, -1, IntroZone.Care, "진료동 직원 휴게실"),
            R(36, -18, 39, -15, IntroZone.Clinic, "채혈실"),
            R(36, -13, 39, -9, IntroZone.Exam, "검체 검사실"),
            R(36, -7, 39, -4, IntroZone.Clinic, "주사·처치실"),
            R(36, -2, 39, 1, IntroZone.Clinic, "진료실 1"),
            R(36, 3, 39, 6, IntroZone.Clinic, "진료실 2"),
            R(36, 8, 39, 11, IntroZone.Clinic, "진료실 3"),
            R(36, 13, 39, 15, IntroZone.Care, "의료기기 준비실"),
            R(36, 17, 41, 19, IntroZone.Control, "진료동 관리실"),

            // ── 지하 연구시설 ──
            RB(2, 24, 3, 25, IntroZone.Restricted, "엘리베이터"),
            RB(5, 22, 10, 26, IntroZone.Lab, "B2 엘리베이터 홀"),
            RB(7, 3, 8, 20, IntroZone.Lab, "연구동 복도"),
            RB(7, 2, 28, 2, IntroZone.Lab, "연구동 복도"),
            RB(1, 15, 5, 19, IntroZone.Office, "연구원 사무실"),
            RB(1, 9, 5, 13, IntroZone.Office, "회의실"),
            RB(1, 3, 5, 7, IntroZone.Office, "기록 보관실"),
            RB(10, 16, 14, 20, IntroZone.Lab, "실험 준비실"),
            RB(10, 10, 14, 14, IntroZone.Lab, "연구실"),
            RB(10, 4, 14, 8, IntroZone.Lab, "장비 보관실"),
            RB(16, 3, 16, 20, IntroZone.Holding, "수용 구역"),
            RB(28, 3, 28, 20, IntroZone.Holding, "수용 구역"),
            RB(17, 20, 27, 20, IntroZone.Holding, "수용 구역"),
            RB(18, 4, 21, 7, IntroZone.Holding, "관찰실"),
            RB(23, 4, 26, 7, IntroZone.Holding, "수용실 A"),
            RB(18, 9, 21, 12, IntroZone.Holding, "세척·탈의실"),
            RB(23, 9, 26, 12, IntroZone.Holding, "수용실 B"),
            RB(18, 14, 21, 18, IntroZone.Holding, "수용실 C"),
            RB(23, 14, 26, 18, IntroZone.Holding, "처리실"),
            RB(30, 9, 32, 13, IntroZone.Holding, "회수 통로"),
            RB(34, 8, 38, 14, IntroZone.Core, "내부 조종실"),
            RB(36, 16, 36, 17, IntroZone.Service, "설비 통로"),
            RB(30, 19, 37, 25, IntroZone.Core, "중앙 제어 설비실")
        };

        // 이름으로 찾는 문 (감독·연출이 쓴다)
        private const string DoorShortcut = "Door 진료동 지름길 (빗장)";
        private const string DoorElevatorHall = "Door 전용 엘리베이터 홀 (출입 제한)";
        private const string DoorCarUp = "Door 엘리베이터 (1층)";
        private const string DoorCarDown = "Door 엘리베이터 (지하)";
        private const string DoorPrep = "Door 의료기기 준비실";
        private const string DoorDarkRoom = "Door 수용실 C (어두운 방)";
        private const string DoorRecoveryOuter = "Door 회수 통로";
        private const string DoorRecoveryBlast = "Door 회수 통로 차단문";
        private const string DoorControlExit = "Door 내부 조종실 → 설비 통로";
        private const string DoorFinalWest = "Door 최종 설비실 (수용 구역 쪽)";

        private static readonly DoorSpec[] HospitalDoors =
        {
            // 메인 홀
            D(17, 12, IntroDoor.Staff, "Door 화장실"),
            D(22, 18, IntroDoor.Staff, "Door 외래 약국"),
            D(27, 18, IntroDoor.Staff, "Door 경비실"),
            G(32, 10, IntroDoor.Bolted, DoorShortcut, ""),
            D(14, 0, IntroDoor.Glass, "Door 병동 입구 (메인 홀)"),
            D(10, 2, IntroDoor.Glass, "Door 환자 휴게실 (메인 홀)"),

            // 병동
            D(5, -18, IntroDoor.Ward, "Door 101호"),
            D(8, -18, IntroDoor.Ward, "Door 102호"),
            D(13, -18, IntroDoor.Ward, "Door 103호"),
            D(4, -15, IntroDoor.Ward, "Door 104호"),
            D(18, -15, IntroDoor.Ward, "Door 105호"),
            D(4, -9, IntroDoor.Ward, "Door 106호"),
            D(18, -9, IntroDoor.Ward, "Door 107호"),
            D(8, -16, IntroDoor.Clinic, "Door 처치실 (복도)"),
            D(8, -11, IntroDoor.Staff, "Door 처치실 ↔ 간호사실"),
            D(14, -16, IntroDoor.Staff, "Door 린넨·물품실 (북)"),
            D(16, -13, IntroDoor.Staff, "Door 린넨·물품실 (동)"),
            D(6, -9, IntroDoor.Staff, "Door 간호사실 (서)"),
            D(16, -9, IntroDoor.Staff, "Door 투약 준비실 (동)"),
            D(13, -9, IntroDoor.Staff, "Door 투약 준비실 ↔ 간호사실"),
            D(4, -2, IntroDoor.Staff, "Door 샤워·화장실"),
            D(6, -3, IntroDoor.Ward, "Door 보호자 휴게실"),
            D(14, -5, IntroDoor.Fire, "Door 병동 방화문"),
            D(17, -2, IntroDoor.Staff, "Door 병동 당직실"),
            D(5, 0, IntroDoor.Ward, "Door 환자 휴게실 (병동)"),

            // 환자 이송 통로
            D(18, -20, IntroDoor.Fire, "Door 이송 대기실"),
            D(22, -20, IntroDoor.Fire, "Door 환자 이송 통로 (병동 쪽)"),
            D(29, -20, IntroDoor.Fire, "Door 환자 이송 통로 (진료동 쪽)"),

            // 진료·검사동
            D(32, -17, IntroDoor.Clinic, "Door 촬영 조정실"),
            D(29, -17, IntroDoor.Clinic, "Door 조정실 ↔ 촬영실"),
            D(32, -13, IntroDoor.Clinic, "Door 촬영 탈의실"),
            D(29, -14, IntroDoor.Clinic, "Door 탈의실 ↔ 촬영실"),
            G(32, -9, IntroDoor.Security, DoorElevatorHall, ""),
            G(25, -9, IntroDoor.Elevator, DoorCarUp, ""),
            D(28, -3, IntroDoor.Staff, "Door 의무기록실"),
            D(32, -3, IntroDoor.Staff, "Door 진료동 직원 휴게실"),
            D(35, -16, IntroDoor.Clinic, "Door 채혈실"),
            D(40, -17, IntroDoor.Staff, "Door 채혈실 (직원)"),
            D(35, -11, IntroDoor.Clinic, "Door 검체 검사실"),
            D(40, -12, IntroDoor.Staff, "Door 검체 검사실 (직원)"),
            D(35, -5, IntroDoor.Clinic, "Door 주사·처치실"),
            D(40, -6, IntroDoor.Staff, "Door 주사·처치실 (직원)"),
            D(35, 0, IntroDoor.Clinic, "Door 진료실 1"),
            D(40, -1, IntroDoor.Staff, "Door 진료실 1 (직원)"),
            D(35, 4, IntroDoor.Clinic, "Door 진료실 2"),
            D(40, 5, IntroDoor.Staff, "Door 진료실 2 (직원)"),
            D(35, 9, IntroDoor.Clinic, "Door 진료실 3"),
            D(40, 10, IntroDoor.Staff, "Door 진료실 3 (직원)"),
            G(35, 14, IntroDoor.Staff, DoorPrep, ""),
            D(35, 18, IntroDoor.Staff, "Door 진료동 관리실"),
            D(41, 16, IntroDoor.Staff, "Door 진료동 관리실 (직원 통로)"),

            // 지하
            GB(4, 25, IntroDoor.Elevator, DoorCarDown, ""),
            DB(7, 21, IntroDoor.Security, "Door B2 보안 출입문"),
            DB(6, 17, IntroDoor.Lab, "Door 연구원 사무실"),
            DB(6, 11, IntroDoor.Lab, "Door 회의실"),
            DB(6, 5, IntroDoor.Lab, "Door 기록 보관실"),
            DB(9, 18, IntroDoor.Lab, "Door 실험 준비실"),
            DB(9, 12, IntroDoor.Lab, "Door 연구실"),
            DB(15, 12, IntroDoor.Lab, "Door 연구실 (수용 구역)"),
            DB(9, 6, IntroDoor.Lab, "Door 장비 보관실"),
            DB(17, 5, IntroDoor.Lab, "Door 관찰실"),
            DB(27, 6, IntroDoor.Cell, "Door 수용실 A"),
            DB(17, 11, IntroDoor.Lab, "Door 세척·탈의실"),
            DB(27, 10, IntroDoor.Cell, "Door 수용실 B"),
            GB(19, 19, IntroDoor.Cell, DoorDarkRoom, ""),
            DB(25, 19, IntroDoor.Cell, "Door 처리실"),
            GB(29, 11, IntroDoor.Security, DoorRecoveryOuter, ""),
            GB(33, 11, IntroDoor.Blast, DoorRecoveryBlast, ""),
            GB(36, 15, IntroDoor.Lab, DoorControlExit, ""),
            DB(36, 18, IntroDoor.Lab, "Door 설비 통로 → 최종 설비실"),
            GB(29, 20, IntroDoor.Lab, DoorFinalWest, "")
        };

        private static Room RB(int u0, int v0, int u1, int v1, IntroZone zone, string name) =>
            R(BasementX + u0, BasementY + v0, BasementX + u1, BasementY + v1, zone, name);

        private static DoorSpec DB(int u, int v, IntroDoor look, string name) => D(BasementX + u, BasementY + v, look, name);

        private static DoorSpec GB(int u, int v, IntroDoor look, string name, string message) =>
            G(BasementX + u, BasementY + v, look, name, message);

        #region 구역 (괴물 배회·밝기)

        public enum Region
        {
            Intro,
            Hall,
            Ward,
            Clinic,
            Basement
        }

        // 설계 좌표 영역. 위에서부터 먼저 맞는 것.
        private static readonly (Region region, RectInt area)[] Regions =
        {
            (Region.Basement, new RectInt(BasementX - 1, BasementY, 42, 30)),
            (Region.Ward, new RectInt(0, -22, 23, 22)),
            (Region.Ward, new RectInt(0, 0, 10, 5)),
            (Region.Clinic, new RectInt(22, -22, 21, 22)),
            (Region.Clinic, new RectInt(32, 0, 11, 21)),
            (Region.Hall, new RectInt(10, 0, 22, 21)),
            (Region.Intro, new RectInt(0, 5, 17, 16))
        };

        private static Region RegionAt(Vector2 design)
        {
            var cell = new Vector2Int(Mathf.FloorToInt(design.x), Mathf.FloorToInt(design.y));
            foreach (var (region, area) in Regions)
                if (area.Contains(cell)) return region;
            return Region.Intro;
        }

        // 도입부가 차지하는 칸 (방 바닥과 그 둘레 벽). 메인 홀 이후를 다시 칠할 때 이 칸은 건드리지 않는다.
        private static HashSet<Vector2Int> IntroFootprint()
        {
            var cells = new HashSet<Vector2Int>();
            foreach (Room room in IntroRooms)
                foreach (Vector2Int d in room.Area.allPositionsWithin)
                    for (int dx = -1; dx <= 1; dx++)
                    for (int dy = -1; dy <= 1; dy++)
                        cells.Add(Cell(d.x + dx, d.y + dy));
            foreach (DoorSpec door in IntroDoors) cells.Add(Cell(door.Cell.x, door.Cell.y));
            return cells;
        }

        #endregion
    }
}
