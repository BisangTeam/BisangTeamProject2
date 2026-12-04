using System.Collections.Generic;
using UnityEngine;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 메인 홀과 1구역(내과 병동·중정)의 평면. 도입부(IntroBuilder.Map.cs의 IntroRooms)는 그대로 두고 그 둘레에 짓는다.
    // 좌표는 도입부와 같은 설계 좌표(X 오른쪽, Y 아래쪽, 한 칸 = 1유닛 = 2.1m). 도입부는 x 0~16, y 5~20.
    // 건물 그림: 왼쪽 아래가 도입부, 가운데 아래가 메인 홀, 왼쪽 위가 1구역, 오른쪽(x 30~)이 2구역 이후.
    // 2구역(검사·처치부)은 IntroBuilder.Zone2Map.cs에 따로 있다. 병실 복도 끝 2구역 문(29,-8) 너머 환자 이송 통로(x 30~33, y -10~-6)를
    // 지나 동쪽 방화문(34,-8)으로 들어간다. 2구역 문은 옆 숫자판에 번호를 넣으면 열린다.
    //
    //      0         1         2         3
    //      01234567890123456789012345678901234
    // -17  ##############################
    // -16  #ddd#www#www#www#nnn#ppp#nnnn#          환자 휴게실 · 101 102 103호(6인실) · 린넨실 · 오물처리실 · 장비 보관실
    // -15  #ddd#www#www#www#nnn#ppp#nnnn#
    // -14  #ddd#www#www#www##D#w#D##nnnn#          w(20,-14)는 사물함 벽감
    // -13  #ddd#www#www#www#wwwwwwwDnnnn#          꺾인 복도 위 칸. 동쪽 끝 D는 장비 보관실 (길은 아래로 꺾인다)
    // -12  ##D###D#a#D###D##w#####w######
    // -11  #wwwwwwwwwwwwwwwww#nnn#wDnnnn#          병실 복도는 x 17에서 막히고 위로 꺾인다 · 배선실 · 병동 창고
    // -10  #w##D###D###D#a#D##nnnDw#nnnn#
    //  -9  #w#www#www#www#rrr#####w######          104 105 106호(4인실) · 샤워·목욕실
    //  -8  #w#www#www#www#rrr#nnnDwwwwwwX          직원 통로 · 꺾인 복도 아래 칸. 동쪽 끝 X가 2구역으로 가는 문 (잠김)
    //  -7  #w#www#www#www#rrr#nnn#####w##          w(27,-7)는 사물함 벽감
    //  -6  #H##################D#########          직원 통로 → 직원 복도 문 (20,-6)
    //  -5  #wwwwwwwwwwwwwwwwwwSnnnnnnnnn#          정원 복도(위) · 철문 S1 · 직원 복도
    //  -4  ##D#####w#~~~~~~~#w#####D##D#           ~ 는 거울 유리 (위쪽 유리문은 x 12)
    //  -3  #xxx#nn#w#ggggggg#w#nnn#nn#nn#          처치실 · 상담실 | 중정 | 투약 준비실 · 당직실 · 간호사 탈의실
    //  -1  #xxx#nnDw#ggggggg#w#nnn#nn#nn#
    //   0  ##D#####w#ggggggg#w##D########
    //   1  #nnnnnn#w#ggggggg#w#nnnnnDnnn#          물리치료실 | 중정 | 간호사실 · 간호사 휴게실
    //   3  #nnnnnn#w#~~~~~~~#w#nnnnn#nnn#           ~ 아래쪽 거울 유리 (유리문은 x 14)
    //   4  #nnnnnnSwwwwwwwwwwwwnnnnn#nnn#           철문 S2 · 정원 복도(아래) → 간호사실(병동 입구)
    //   5  [도입부 x 0~16]  ###D##########G###     메인 홀 북쪽 벽: (20,5) 1구역, (31,5) 2구역 (잠김)
    //   6  [도입부]        Lhhhhhhhhhhhhhhhhh#      472번 문은 출입 전실 동쪽 벽 (16,9)
    //   9  [도입부]        #hhhhhhhhhhhD##D###      화장실 문 (29,10) (32,10)
    //  11  [도입부]        #hhhhhhhhhhh#rr#rr#
    //  14  [도입부]        ###################      남쪽 벽 가운데가 정문 (밖에서 잠김, 벽 장식)
    //
    // 1구역 흐름: 메인 홀 (20,5) → 간호사실 앞 → 정원 복도 아래(B) → 양옆 복도(RL·RR) → 정원 복도 위(T) →
    //       서쪽 끝 방화문 → 병실 복도(W) → 103호 지나 막힌 끝에서 위로 → 꺾인 복도(ㄹ자: 동 → 남 → 동) → 2구역 문 (29,-8).
    // 병실 복도는 끝까지 한 줄로 보이지 않는다. 모퉁이 넷마다 앞이 막혀, 돌기 전에는 그 너머가 보이지 않는다.
    // 이어진 길이 둘: 중정을 도는 고리, 그리고 T → 서쪽 방화문 → 병실 복도 → 꺾인 복도 → 직원 통로 → 직원 복도 → 철문 S1 → T.
    // 지름길: 철문 S1(19,-5)은 직원 복도 쪽, S2(7,4)는 물리치료실 쪽에 빗장이 있다. 반대쪽에서는 열리지 않는다.
    // 중정: 양옆(x 9, 17)은 막힌 벽, 위아래는 복도 쪽에서 거울로 보이는 유리 벽. 유리문은 위(12,-3)와 아래(14,3)에 하나씩.
    public static partial class IntroBuilder
    {
        private static readonly Room[] HospitalRooms =
        {
            // ── 메인 홀: 위 넓은 띠와 아래 대기 공간, 오른쪽 아래 구석에 화장실 둘 ──
            R(17, 6, 33, 9, IntroZone.Hall, "메인 홀"),
            R(17, 10, 27, 13, IntroZone.Hall, "메인 홀"),
            R(29, 11, 30, 13, IntroZone.Restroom, "남자 화장실"),
            R(32, 11, 33, 13, IntroZone.Restroom, "여자 화장실"),

            // ── 1구역 북쪽: 병실 복도 위 방들 ──
            R(1, -16, 3, -13, IntroZone.Ward, "환자 휴게실"),
            R(5, -16, 7, -13, IntroZone.Ward, "101호"),
            R(9, -16, 11, -13, IntroZone.Ward, "102호"),
            R(13, -16, 15, -13, IntroZone.Ward, "103호"),
            R(17, -16, 19, -15, IntroZone.Care, "린넨실"),
            R(21, -16, 23, -15, IntroZone.Transfer, "오물처리실"),
            R(25, -16, 28, -13, IntroZone.Care, "장비 보관실"),
            R(8, -12, 8, -12, IntroZone.Ward, "병실 복도"),

            // ── 병실 복도와 서쪽 연결 복도 ──
            R(1, -11, 17, -11, IntroZone.Ward, "병실 복도"),
            R(1, -10, 1, -7, IntroZone.Ward, "병실 복도"),
            R(14, -10, 14, -10, IntroZone.Ward, "병실 복도"),

            // ── 꺾인 복도: 병실 복도 끝에서 위로 → 동쪽 → 아래로 → 동쪽 끝 2구역 문 ──
            R(17, -12, 17, -12, IntroZone.Ward, "병실 복도"),
            R(17, -13, 23, -13, IntroZone.Ward, "병실 복도"),
            R(20, -14, 20, -14, IntroZone.Ward, "병실 복도"),
            R(23, -12, 23, -9, IntroZone.Ward, "병실 복도"),
            R(23, -8, 28, -8, IntroZone.Ward, "병실 복도"),
            R(27, -7, 27, -7, IntroZone.Ward, "병실 복도"),

            // ── 병실 복도 아래 방들 ──
            R(3, -9, 5, -7, IntroZone.Ward, "104호"),
            R(7, -9, 9, -7, IntroZone.Ward, "105호"),
            R(11, -9, 13, -7, IntroZone.Ward, "106호"),
            R(15, -9, 17, -7, IntroZone.Restroom, "샤워·목욕실"),

            // ── 꺾인 복도 안쪽과 바깥쪽 방들 ──
            R(19, -11, 21, -10, IntroZone.Care, "배선실"),
            R(19, -8, 21, -7, IntroZone.Care, "직원 통로"),
            R(25, -11, 28, -10, IntroZone.Care, "병동 창고"),

            // ── 중정 둘레 복도 ──
            R(1, -5, 18, -5, IntroZone.Ward, "정원 복도"),
            R(10, -4, 16, -4, IntroZone.Ward, "정원 복도"),
            R(8, -4, 8, 3, IntroZone.Ward, "정원 복도"),
            R(18, -4, 18, 3, IntroZone.Ward, "정원 복도"),
            R(10, 3, 16, 3, IntroZone.Ward, "정원 복도"),
            R(8, 4, 19, 4, IntroZone.Ward, "정원 복도"),
            R(20, -5, 28, -5, IntroZone.Care, "직원 복도"),
            R(10, -3, 16, 2, IntroZone.Garden, "중정"),

            // ── 서쪽 방들 ──
            R(1, -3, 3, -1, IntroZone.Exam, "처치실"),
            R(5, -3, 6, -1, IntroZone.Care, "상담실"),
            R(1, 1, 6, 4, IntroZone.Care, "물리치료실"),

            // ── 동쪽 방들 ──
            R(20, -3, 22, -1, IntroZone.Care, "투약 준비실"),
            R(24, -3, 25, -1, IntroZone.Care, "당직실"),
            R(27, -3, 28, -1, IntroZone.Care, "간호사 탈의실"),
            R(20, 1, 24, 4, IntroZone.Care, "간호사실"),
            R(26, 1, 28, 4, IntroZone.Care, "간호사 휴게실"),

            // ── 2구역 문 너머 (번호로 연다). 동쪽 방화문(34,-8)으로 검사·처치부 대기실에 들어선다 ──
            R(30, -10, 33, -6, IntroZone.Lab, LabAnteName)
        };

        // 이름으로 찾는 문 (감독·연출이 쓴다)
        private const string DoorZone2Hall = "Door 2구역 (메인 홀 동쪽)";
        private const string DoorZone2Ward = "Door 2구역 (병실 복도 끝)";
        private const string DoorSteelStaff = "Door 철문 S1 (직원 복도 쪽 빗장)";
        private const string DoorSteelRehab = "Door 철문 S2 (물리치료실 쪽 빗장)";
        private const string DoorExamEntry = "Door 검사·처치부 (환자 이송 통로 동쪽)";
        // 예전 이름은 "연구동 전실"이었다 (2구역을 짓기 전, 안쪽 문이 잠겨 있던 때).
        private const string LabAnteName = "환자 이송 통로";
        // 2구역 문(29,-8) 옆 숫자판 번호. 배선실 위 덕트 막다른 곳의 쪽지(H_21)에 적혀 있다. 1~9 숫자만.
        private const string Zone2DoorCode = "7193";

        private static readonly DoorSpec[] HospitalDoors =
        {
            // 메인 홀
            D(20, 5, IntroDoor.Glass, "Door 1구역 병동 입구 (메인 홀)"),
            G(31, 5, IntroDoor.Fire, DoorZone2Hall, ""),
            D(29, 10, IntroDoor.Staff, "Door 남자 화장실"),
            D(32, 10, IntroDoor.Staff, "Door 여자 화장실"),

            // 병실 복도 위
            D(2, -12, IntroDoor.Ward, "Door 환자 휴게실"),
            D(6, -12, IntroDoor.Ward, "Door 101호"),
            D(10, -12, IntroDoor.Ward, "Door 102호"),
            D(14, -12, IntroDoor.Ward, "Door 103호"),

            // 병실 복도 아래
            D(4, -10, IntroDoor.Ward, "Door 104호"),
            D(8, -10, IntroDoor.Ward, "Door 105호"),
            D(12, -10, IntroDoor.Ward, "Door 106호"),
            D(16, -10, IntroDoor.Staff, "Door 샤워·목욕실"),
            D(1, -6, IntroDoor.Fire, "Door 병실 복도 방화문"),

            // 꺾인 복도
            D(18, -14, IntroDoor.Staff, "Door 린넨실"),
            D(22, -14, IntroDoor.Staff, "Door 오물처리실"),
            D(24, -13, IntroDoor.Staff, "Door 장비 보관실"),
            D(22, -10, IntroDoor.Staff, "Door 배선실"),
            D(24, -11, IntroDoor.Staff, "Door 병동 창고"),
            D(22, -8, IntroDoor.Staff, "Door 직원 통로 (병동 쪽)"),
            D(20, -6, IntroDoor.Staff, "Door 직원 통로 (직원 복도 쪽)"),
            G(29, -8, IntroDoor.Fire, DoorZone2Ward, "번호로 잠겨 있다."),
            D(34, -8, IntroDoor.Fire, DoorExamEntry),

            // 중정 둘레
            G(19, -5, IntroDoor.Bolted, DoorSteelStaff, ""),
            D(2, -4, IntroDoor.Clinic, "Door 처치실"),
            D(7, -2, IntroDoor.Staff, "Door 상담실"),
            D(2, 0, IntroDoor.Staff, "Door 처치실 ↔ 물리치료실"),
            G(7, 4, IntroDoor.Bolted, DoorSteelRehab, ""),
            D(21, 0, IntroDoor.Staff, "Door 투약 준비실"),
            D(24, -4, IntroDoor.Staff, "Door 당직실"),
            D(27, -4, IntroDoor.Staff, "Door 간호사 탈의실"),
            D(25, 1, IntroDoor.Staff, "Door 간호사 휴게실")
        };

        #region 구역 (괴물 배회·밝기)

        public enum Region
        {
            Intro,
            Hall,
            Zone1,
            Zone2
        }

        // 설계 좌표 영역. 위에서부터 먼저 맞는 것.
        private static readonly (Region region, RectInt area)[] Regions =
        {
            (Region.Zone1, new RectInt(0, -17, 30, 22)),
            (Region.Zone2, new RectInt(30, -37, 47, 42)),
            (Region.Hall, new RectInt(16, 5, 19, 10)),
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
