namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 3구역: 지하 비밀 연구부 (B2, 설계 x 97~133, y -47~-13). 병원 건물과 따로 떨어진 층이다. 뇌 지도에 1층과 함께 비치지 않도록 2구역 엘리베이터(x 73)에서 24칸 넘게 떨어뜨렸다.
    // 1층 전용 엘리베이터(2구역 (72~73, -24~-22))를 타고 내려오면 화면이 검은 사이 이 층의 엘리베이터 칸으로 옮겨진다 (UndergroundFlow).
    // 소품과 진행은 IntroBuilder.Zone3*.cs. 좌표는 다른 구역과 같은 설계 좌표 (X 오른쪽, Y 아래쪽, 한 칸 = 2.1m). 위가 북쪽.
    // 글자: e 엘리베이터 · r 승강장(산업용 바닥) · L 연구동 흰 벽 · o 사무·자료 · K 중앙 제어실 · h 수용 구역(검은 콘크리트)
    //       s 회수·설비 통로 · c 조종실·설비실 (기계) · ~ 관찰창
    //
    //              100       110       120       130
    //           7890123456789012345678901234567890123
    //     -47          ##################
    //     -46          #LLLLLLL#LLLL#LLL#
    //     -45          #LLLLLLL#LLLL~LLL#
    //     -44          #LLLLLLLDLLLL#LLL#
    //     -43          #LLLLLLL#LLLL##D##
    //     -42   ###### #LLLLLLL#LLLL~LLL#
    //     -41   #oooo######D######D##LLL#
    //     -40   #oooo#LLLLLLLLLLLLLLDLLL#
    //     -39   #ooooDLLLLLLLLLLLLLL#########
    //     -38   #oooo#LL#####D#######hhh#hhh#
    //     -37   #oooo#LL#KKKKKKKK#  #hhh#hhh#
    //     -36   ###D##LL#KKKKKKKK#  #hhh#hhh#
    //     -35   #oooo#LL#KKKKKKKK#####D###D########
    //     -34   #oooo#LL#KKKKKKKK#hh#hhhhhhhhh#sss#
    //     -33   #oooo#LLDKKKKKKKKGhhGhhhhhhhhhGsss#
    //     -32   #ooooDLL#KKKKKKKK#hh#hhhhhhhhh###s#
    //     -31   #oooo#LL#KKKKKKKK#####C###G#### #s#
    //     -30   #oooo#LL#KKKKKKKK#  #hhh#hhh#   #s#
    //     -29   ######LL##########  #hhh#hhh#   #s#
    //     -28        #LL#           #hhh#hhh#   #s#
    //     -27       ###D###         #########   #s#
    //     -26    ####rrrrr#                     #s#
    //     -25    #ee#rrrrr#                  ####Z###
    //     -24    #eeErrrrr#                  #cccccc#
    //     -23    #ee#rrrrr#         ##########cccccc#
    //     -22    ####rrrrr#         #ssssssss#cccccc#
    //     -21       #rrrrr#         #ssssssssGcccccc#
    //     -20       #######        #####D#####cccccc#
    //     -19                      #cccccccc#########
    //     -18                      #cccccccc#
    //     -17                      #cccccccc#
    //     -16                      #cccccccc#
    //     -15                      #cccccccc#
    //     -14                      #cccccccc#
    //     -13                      ##########
    //  (이 그림은 아래 Zone3Rooms·Zone3Doors에서 그대로 뽑았다. 방이나 문을 옮기면 그림도 다시 맞춘다.)
    //
    // 문: D 보통 문 · E 지하 엘리베이터 문 (101,-24) · G 잠긴 문: 수용 구역 문 (114,-33, 실험 관찰실 장치가 연다),
    //     전실 안쪽 문 (117,-33, 전실 쪽 손 빗장), 수용실 D 문 (123,-31, 열리지 않는다),
    //     회수 통로 문 (127,-33, 수용 위반이 나면 저절로 열린다), 설비 통로 문 (126,-21, 회수가 끝나면 열린다)
    //     C 수용실 C 문 (119,-31, 용접됨. 07이 안에서 부수고 나온다) · Z 회수 통로 차단문 (130,-25, 처음엔 열려 있고 회수 장치가 닫는다)
    //     설비실 문 (121,-20)은 보통 문이다. 보통 엔딩에서 몸이 이 문으로 걸어 나간다 (닫혀 있으면 몸이 연다).
    // 관찰창(~): 실험 관찰실 동쪽 벽 (117,-45)(117,-42) 너머가 격리실이다.
    //
    // 길: 엘리베이터 → 승강장 → 연구동 복도(서쪽) ─┬→ 연구원 사무실 ↔ 연구 자료 보관실 → 연구동 복도(북쪽)   (고리)
    //                                               ├→ 중앙 제어실(허브) ↔ 연구동 복도(북쪽)                  (고리)
    //                                               └→ 연구동 복도(북쪽) → 기관 제어 연구실 ↔ 실험 관찰실
    //                                                                    └→ 복도 동쪽 끝 문 (117,-40) → 격리실 둘 (관찰창으로 관찰실과 마주 본다)
    //     실험 관찰실의 수용 구역 출입 장치 → 중앙 제어실 동쪽 문이 풀린다 → 수용 구역 전실 (손으로 거는 빗장) → 어두운 수용 구역.
    //     수용 구역 동쪽 끝에 닿으면 수용실 C에서 07이 나온다 (마지막 추격) → 회수 통로 (ㄱ자) → 차단문 → 내부 조종실의 회수 장치.
    //     회수가 끝나면 설비 통로 → 중앙 제어 설비실 (최종 설비, 엔딩).
    // 고리: 서쪽 복도-사무실-자료 보관실-북쪽 복도, 서쪽 복도-중앙 제어실-북쪽 복도, 기관 제어 연구실-관찰실-북쪽 복도, 격리실 둘.
    public static partial class IntroBuilder
    {
        private const string DoorB2Elevator = "Door B2 엘리베이터";
        private const string DoorHolding = "Door 수용 구역 (중앙 제어실 쪽)";
        private const string DoorHoldingInner = "Door 수용 구역 (전실 안쪽, 손잡이 빗장)";
        private const string DoorCellC = "Door 수용실 C (용접됨)";
        private const string DoorCellD = "Door 수용실 D";
        private const string DoorPassage = "Door 회수 통로";
        private const string DoorShutter = "Door 회수 통로 차단문";
        private const string DoorPlant = "Door 설비 통로 (내부 조종실 쪽)";
        private const string DoorPlantRoom = "Door 중앙 제어 설비실";

        private static readonly Room[] Zone3Rooms =
        {
            // 도착
            R(99, -25, 100, -23, IntroZone.Restricted, "B2 전용 엘리베이터"),
            R(102, -26, 106, -21, IntroZone.Restricted, "B2 승강장"),
            // 연구동 복도 (서쪽 세로, 북쪽 가로)
            R(103, -38, 104, -28, IntroZone.Lab, "연구동 복도"),
            R(103, -40, 116, -39, IntroZone.Lab, "연구동 복도"),
            // 사무·자료
            R(98, -35, 101, -30, IntroZone.Office, "연구원 사무실"),
            R(98, -41, 101, -37, IntroZone.Office, "연구 자료 보관실"),
            // 중앙 제어실 (허브)
            R(106, -37, 113, -30, IntroZone.Control, "중앙 제어실"),
            // 북쪽 연구실들
            R(105, -46, 111, -42, IntroZone.Lab, "기관 제어 연구실"),
            R(113, -46, 116, -42, IntroZone.Lab, "실험 관찰실"),
            R(117, -45, 117, -45, IntroZone.Lab, WindowRoom),
            R(117, -42, 117, -42, IntroZone.Lab, WindowRoom),
            R(118, -46, 120, -44, IntroZone.Lab, "격리실"),
            R(118, -42, 120, -40, IntroZone.Lab, "격리실"),
            // 수용 구역 (어둡다)
            R(115, -34, 116, -32, IntroZone.Holding, "수용 구역 전실"),
            R(118, -34, 126, -32, IntroZone.Holding, "수용 구역"),
            R(118, -38, 120, -36, IntroZone.Holding, "수용실 A"),
            R(122, -38, 124, -36, IntroZone.Holding, "수용실 B"),
            R(118, -30, 120, -28, IntroZone.Holding, "수용실 C"),
            R(122, -30, 124, -28, IntroZone.Holding, "수용실 D"),
            // 회수 통로 (ㄱ자) → 내부 조종실 → 설비 통로 → 중앙 제어 설비실
            R(128, -34, 130, -33, IntroZone.Service, "회수 통로"),
            R(130, -32, 130, -26, IntroZone.Service, "회수 통로"),
            R(127, -24, 132, -20, IntroZone.Core, "내부 조종실"),
            R(118, -22, 125, -21, IntroZone.Service, "설비 통로"),
            R(117, -19, 124, -14, IntroZone.Core, "중앙 제어 설비실")
        };

        private static readonly DoorSpec[] Zone3Doors =
        {
            G(101, -24, IntroDoor.Elevator, DoorB2Elevator, ""),
            D(104, -27, IntroDoor.Lab, "Door 연구동 (승강장 쪽)"),
            D(102, -32, IntroDoor.Staff, "Door 연구원 사무실"),
            D(100, -36, IntroDoor.Staff, "Door 연구 자료 보관실 (사무실 쪽)"),
            D(102, -39, IntroDoor.Staff, "Door 연구 자료 보관실 (복도 쪽)"),
            D(105, -33, IntroDoor.Lab, "Door 중앙 제어실 (서쪽)"),
            D(110, -38, IntroDoor.Lab, "Door 중앙 제어실 (북쪽)"),
            D(108, -41, IntroDoor.Lab, "Door 기관 제어 연구실"),
            D(115, -41, IntroDoor.Lab, "Door 실험 관찰실"),
            D(112, -44, IntroDoor.Lab, "Door 연구실 ↔ 관찰실"),
            D(117, -40, IntroDoor.Cell, "Door 격리실 (복도 쪽)"),
            D(119, -43, IntroDoor.Cell, "Door 격리실 (안쪽)"),
            G(114, -33, IntroDoor.Security, DoorHolding, ""),
            G(117, -33, IntroDoor.Cell, DoorHoldingInner, ""),
            D(119, -35, IntroDoor.Cell, "Door 수용실 A"),
            D(123, -35, IntroDoor.Cell, "Door 수용실 B"),
            G(119, -31, IntroDoor.Cell, DoorCellC, ""),
            G(123, -31, IntroDoor.Cell, DoorCellD, ""),
            G(127, -33, IntroDoor.Blast, DoorPassage, ""),
            G(130, -25, IntroDoor.Blast, DoorShutter, ""),
            G(126, -21, IntroDoor.Security, DoorPlant, ""),
            D(121, -20, IntroDoor.Metal, DoorPlantRoom)
        };
    }
}
