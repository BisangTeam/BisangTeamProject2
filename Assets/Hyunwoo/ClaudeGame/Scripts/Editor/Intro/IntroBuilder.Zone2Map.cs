namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 2구역: 검사·처치부 (설계 x 30~73, y -36~4). 1구역 동쪽, 메인 홀 북쪽. 소품과 진행은 IntroBuilder.Zone2*.cs.
    // 좌표는 다른 구역과 같은 설계 좌표 (X 오른쪽, Y 아래쪽, 한 칸 = 2.1m). 아래 그림에서 위가 북쪽(y가 작은 쪽)이다.
    // 글자: m 접수(진료 벽) · x 영상의학(흰 타일) · K 관제 · n 회복·간호 · q 수술부(연녹 타일) · o 의료진 사무
    //       l 기록 보관소 · v 멸균·물류·기계 · z 증축(노출 콘크리트) · e 엘리베이터 홀 · a 환자 이송 통로 · p 환자 이송 복도
    //
    //         3         4         5         6         7    
    //        9012345678901234567890123456789012345678901234
    //    -37                 #######           ############
    //    -36                 #qqqqq#  ##########zzzzz#vvvv#
    //    -35                 #qqqqq#  #vvvv#vvvDzzzzzDvvvv#
    //    -34               #####D######vvvvDvvv####zz#vvvv#
    //    -33  ##############qqqqqqqqqqBvvvv#vvv#  #zz#vvvv#
    //    -32  #qqqqqqqqqqqqqq##D###D#####D##vvv#  #zz#vvvv#
    //    -31  ###D####D####D##qqq#qqq##vvvv#vvv#  ##z##D###
    //    -30  #qqqq#qqqqq#qqq#qqq#qqq##vvvv#vvv#   #z#KKK#
    //    -29  #qqqq#qqqqqqqqqqqqq#qqq##vvvvDvvv#   #zBKKK#
    //    -28  #qqqq#qqqqq#####qqq#qqq##vvvv#vvv#   #z#KKK#
    //    -27  ###D##qqqqq#qqq#qqq#qqq#######vvv#####G#K###
    //    -26  #pppp#qqqqq#qqq##D###D#########D#eeeeeeee#
    //    -25  #pppp###D####D#pppppppp#llllllll#eeeeeeee####
    //    -24  #ppppppppppppppp###p####llllllll#eee##eee#ee#
    //    -23  #######D######### #p#  #llllllll#eee##eeeEee#
    //    -22  #xxxxxxxxxxxxx#   #p#  #llllllllSeee##eee#ee#
    //    -21  #xxxx#####xxxx#   #p#  #llllllll#eeeeeeee####
    //    -20 ###xx##   ##xx## ###p####llllllll#eeeeeeee#
    //    -19 #xxxxx#####xxxx###KKKKK##llllllll##########
    //    -18 #xxxxx#xxx#xxxx##KKKKKKKKllllllll#
    //    -17 #xxxxx#xxx#xxxx##KKKKKKK##D#######
    //    -16 #xxxxx#xxx#xxxx##KKKKKKK#oooo#
    //    -15 #xxxxx#xxx#xxxx##KKKKKKK#oooo# #####
    //    -14 ##D#####D####D###KKKKKKK###D####ooo#
    //    -13 #xxxx#xxxxxxxxxxDKKKKKKKDoooooo#ooo#
    //    -12 #xxxxDxxxxxxxxxx##KKKKK#######oDooo#
    //    -11 ########D#########K#D#K##oooo#o#ooo#
    //    -10 #aaaa#mmmmmmm#nnnnnnnnn##oooo#o#####
    //     -9 #aaaa#mmmmmmm#nnnnnnnnn##ooooDo#ooo#
    //     -8 GaaaaDmmmmmmm#nnnnnnnnn##oooo#oDooo#
    //     -7 #aaaa#mmmmmmm#nnnnnnnnn##oooo#o#ooo#
    //     -6 #aaaa#mmmmmmmDnnnnnnnnn#######o#####
    //     -5 ######mmmmmmm#nnnnnnnnn#######D#####
    //     -4 ##mmmmmmmmmmm#nnnnnnnnn#ooooooo#ooo#
    //     -3 ##mmmmmmmmmmm#nnnnnnnnnDoooooooDooo#
    //     -2 ##mmm###D#####nnnnnnnnn#ooooooo#ooo#
    //     -1 ##mmm##nnnn# #######################
    //      0 ##mmm##nnnn#
    //      1 ##mmm##nnnn#
    //      2 ##mmm#######
    //      3 ##mmm#
    //      4 ##mmm#
    //      5 ##B###
    //
    // 문: D 보통 문 · B 한쪽에서만 푸는 빗장 문 (메인 홀 (31,5), 세척실 (54,-33), 증축 관제실 (69,-29))
    //     G 잠긴 문 (2구역 번호 문 (29,-8), 보관소 문 (55,-17), 제한 구역 철문 (68,-27)) · S 보관소 비상문 (62,-22) · E 전용 엘리베이터 (71,-23)
    // 관찰창(~): MRI·CT 조종실 (32~33,-20)(41~42,-20), 관제실 남쪽 (47,-11)(51,-11)·동쪽 (53,-18), 참관실 양옆 (41,-29)(45,-29), 증축 관제실 (70,-27)
    //
    // 길: 환자 이송 통로 → (34,-8) → 검사 대기실 ─┬→ 영상 검사 준비실 → 탈의실 → MRI / X선 / CT → 관제실
    //                                              └→ 중앙 회복실 (커튼 미로) → 관제실
    //     관제실(허브) ─┬→ 북쪽 트인 통로 → 환자 이송 복도 → 수술실 1·2·3 (양쪽 문) → 의료진 전용 복도 (고리 여럿)
    //                   └→ 동쪽 문 → 의료진 사무 구역 → 의무기록실 → 의료 기록 보관소 → 물류 이송 통로 → 세척실·멸균실
    //     물류 이송 통로 → 증축 복도 (좁아진다) → 기계실 → 증축 관제실 (원격 개방 장치) → 제한 구역 철문 → 엘리베이터 홀.
    // 반드시 지나는 곳: 의료진 사무 구역 (보관소는 의무기록실로만 들어간다). 수술부 → 세척실 문(54,-33)은 세척실 쪽 빗장이라
    //   수술부에서 멸균 쪽으로는 건너가지 못한다 (돌아오는 지름길). 회복실 ↔ 휴게실 문은 사무 구역 안쪽이라 막지 않는다.
    // 고리: 대기실-영상의학-관제실-회복실, 관제실-수술부 두 복도(수술실·손 세척실·참관실 문), 관제실-사무 구역-휴게실-회복실,
    //   보관소 서가 사이, 멸균 세 방, 엘리베이터 홀 기둥 둘레와 보관소 비상문(장치를 쓴 뒤).
    public static partial class IntroBuilder
    {
        // 이름으로 찾는 문 (연출이 쓴다)
        private const string DoorArchive = "Door 의료 기록 보관소 (과장실에서 연다)";
        private const string DoorWashBolt = "Door 세척실 (수술부 쪽, 세척실 쪽 빗장)";
        private const string DoorArchiveEmergency = "Door 보관소 비상문 (엘리베이터 홀)";
        private const string DoorRestricted = "Door 제한 구역 (증축 복도 끝)";
        private const string DoorAnnexBooth = "Door 증축 관제실 (안쪽 빗장)";
        private const string DoorElevator = "Door 전용 엘리베이터";

        // 관찰창 칸 이름. 방 이름 띄우기(AreaNames)에서 뺀다.
        private const string WindowRoom = "~관찰창";

        private static readonly Room[] Zone2Rooms =
        {
            // ── 01 검사 대기·접수 ──
            R(35, -10, 41, -3, IntroZone.Clinic, "검사 대기실"),
            R(34, -4, 34, -3, IntroZone.Clinic, "검사 대기실"),
            R(31, -4, 33, 4, IntroZone.Clinic, "외래 대기 복도"),
            R(36, -1, 39, 1, IntroZone.Care, "접수 직원실"),

            // ── 02 영상의학 ──
            R(30, -13, 33, -12, IntroZone.Exam, "환자 탈의실"),
            R(35, -13, 44, -12, IntroZone.Exam, "영상 검사 준비실"),
            R(30, -19, 34, -15, IntroZone.Exam, "MRI 검사실"),
            R(36, -18, 38, -15, IntroZone.Exam, "X선 촬영실"),
            R(40, -19, 43, -15, IntroZone.Exam, "CT 검사실"),
            R(31, -22, 34, -21, IntroZone.Exam, "영상 조종실"),
            R(35, -22, 39, -22, IntroZone.Exam, "영상 조종실"),
            R(40, -22, 43, -21, IntroZone.Exam, "영상 조종실"),
            R(32, -20, 33, -20, IntroZone.Exam, WindowRoom),
            R(41, -20, 42, -20, IntroZone.Exam, WindowRoom),

            // ── 05 중앙 수술 관제실 (팔각) ──
            R(47, -19, 51, -19, IntroZone.Control, "중앙 수술 관제실"),
            R(46, -18, 52, -13, IntroZone.Control, "중앙 수술 관제실"),
            R(47, -12, 51, -12, IntroZone.Control, "중앙 수술 관제실"),
            R(47, -11, 47, -11, IntroZone.Control, WindowRoom),
            R(51, -11, 51, -11, IntroZone.Control, WindowRoom),
            R(53, -18, 53, -18, IntroZone.Control, WindowRoom),
            R(49, -24, 49, -20, IntroZone.Care, "환자 이송 복도"),

            // ── 03 중앙 회복실 ──
            R(43, -10, 51, -2, IntroZone.Care, "중앙 회복실"),

            // ── 04 이중 복도 수술부 ──
            R(31, -26, 34, -24, IntroZone.Care, "수술 전 대기실"),
            R(35, -24, 45, -24, IntroZone.Care, "환자 이송 복도"),
            R(45, -25, 52, -25, IntroZone.Care, "환자 이송 복도"),
            R(36, -30, 40, -26, IntroZone.Surgery, "수술실 1"),
            R(42, -30, 44, -29, IntroZone.Surgery, "참관실"),
            R(41, -29, 41, -29, IntroZone.Surgery, WindowRoom),
            R(45, -29, 45, -29, IntroZone.Surgery, WindowRoom),
            R(42, -27, 44, -26, IntroZone.Surgery, "마취 준비실"),
            R(46, -31, 48, -27, IntroZone.Surgery, "수술실 2"),
            R(50, -31, 52, -27, IntroZone.Surgery, "수술실 3"),
            R(31, -30, 34, -28, IntroZone.Surgery, "손 세척실"),
            R(31, -32, 44, -32, IntroZone.Surgery, "의료진 전용 복도"),
            R(44, -33, 53, -33, IntroZone.Surgery, "의료진 전용 복도"),
            R(46, -36, 50, -35, IntroZone.Surgery, "수술 장비 보관실"),

            // ── 06 의료진 사무 구역 ──
            R(54, -13, 59, -13, IntroZone.Office, "의료진 복도"),
            R(59, -12, 59, -6, IntroZone.Office, "의료진 복도"),
            R(54, -16, 57, -15, IntroZone.Office, "의무기록실"),
            R(61, -14, 63, -11, IntroZone.Office, "과장실"),
            R(61, -9, 63, -7, IntroZone.Office, "회의실"),
            R(54, -11, 57, -7, IntroZone.Office, "공동 사무실"),
            R(53, -4, 59, -2, IntroZone.Office, "의료진 휴게실"),
            R(61, -4, 63, -2, IntroZone.Office, "당직실"),

            // ── 07 의료 기록 보관소 ──
            R(54, -25, 61, -18, IntroZone.Staff, "의료 기록 보관소"),

            // ── 08 멸균·물류 ──
            R(55, -35, 58, -33, IntroZone.Service, "세척실"),
            R(55, -31, 58, -28, IntroZone.Service, "멸균실"),
            R(60, -35, 62, -27, IntroZone.Service, "물류 이송 통로"),
            R(70, -36, 73, -32, IntroZone.Service, "기계실"),

            // ── 09 비정상적인 증축 구역 ──
            R(64, -36, 68, -35, IntroZone.Annex, "증축 복도"),
            R(67, -34, 68, -32, IntroZone.Annex, "증축 복도"),
            R(68, -31, 68, -28, IntroZone.Annex, "증축 복도"),
            R(70, -30, 72, -28, IntroZone.Control, "증축 관제실"),
            R(70, -27, 70, -27, IntroZone.Control, WindowRoom),
            // 엘리베이터 홀: 가운데 기계 기둥(x 66~67, y -24~-22)을 비워 고리로 돈다
            R(63, -26, 70, -25, IntroZone.Restricted, "엘리베이터 홀"),
            R(63, -24, 65, -22, IntroZone.Restricted, "엘리베이터 홀"),
            R(68, -24, 70, -22, IntroZone.Restricted, "엘리베이터 홀"),
            R(63, -21, 70, -20, IntroZone.Restricted, "엘리베이터 홀"),
            R(72, -24, 73, -22, IntroZone.Restricted, "전용 엘리베이터")
        };

        private static readonly DoorSpec[] Zone2Doors =
        {
            // 접수
            D(37, -2, IntroDoor.Staff, "Door 접수 직원실"),
            D(37, -11, IntroDoor.Clinic, "Door 영상의학 (대기실 북쪽)"),
            D(42, -6, IntroDoor.Fire, "Door 중앙 회복실 (대기실 동쪽)"),

            // 영상의학
            D(34, -12, IntroDoor.Staff, "Door 환자 탈의실"),
            D(31, -14, IntroDoor.Clinic, "Door MRI 검사실 (탈의실 쪽)"),
            D(37, -14, IntroDoor.Clinic, "Door X선 촬영실"),
            D(42, -14, IntroDoor.Clinic, "Door CT 검사실"),
            D(45, -13, IntroDoor.Staff, "Door 관제실 (영상의학 쪽)"),
            D(37, -23, IntroDoor.Staff, "Door 영상 조종실 (환자 이송 복도 쪽)"),

            // 관제실
            D(49, -11, IntroDoor.Glass, "Door 관제실 (회복실 쪽)"),
            D(53, -13, IntroDoor.Staff, "Door 의료진 구역 (관제실 동쪽)"),

            // 수술부
            D(33, -27, IntroDoor.Staff, "Door 손 세척실 (대기실 쪽)"),
            D(38, -25, IntroDoor.Theatre, "Door 수술실 1 (환자 쪽)"),
            D(43, -25, IntroDoor.Staff, "Door 마취 준비실"),
            D(47, -26, IntroDoor.Theatre, "Door 수술실 2 (환자 쪽)"),
            D(51, -26, IntroDoor.Theatre, "Door 수술실 3 (환자 쪽)"),
            D(33, -31, IntroDoor.Staff, "Door 손 세척실 (의료진 복도 쪽)"),
            D(38, -31, IntroDoor.Theatre, "Door 수술실 1 (의료진 쪽)"),
            D(43, -31, IntroDoor.Staff, "Door 참관실"),
            D(47, -32, IntroDoor.Theatre, "Door 수술실 2 (의료진 쪽)"),
            D(51, -32, IntroDoor.Theatre, "Door 수술실 3 (의료진 쪽)"),
            D(48, -34, IntroDoor.Staff, "Door 수술 장비 보관실"),
            G(54, -33, IntroDoor.Bolted, DoorWashBolt, ""),

            // 의료진 사무 구역
            D(56, -14, IntroDoor.Staff, "Door 의무기록실"),
            D(60, -12, IntroDoor.Staff, "Door 과장실"),
            D(60, -8, IntroDoor.Staff, "Door 회의실"),
            D(58, -9, IntroDoor.Staff, "Door 공동 사무실"),
            D(59, -5, IntroDoor.Staff, "Door 의료진 휴게실 (복도 쪽)"),
            D(52, -3, IntroDoor.Staff, "Door 의료진 휴게실 (회복실 쪽)"),
            D(60, -3, IntroDoor.Staff, "Door 당직실"),

            // 보관소 · 멸균 · 물류
            G(55, -17, IntroDoor.Fire, DoorArchive, "전자식으로 잠겨 있다."),
            D(61, -26, IntroDoor.Metal, "Door 물류 이송 통로 (보관소 쪽)"),
            G(62, -22, IntroDoor.Security, DoorArchiveEmergency, ""),
            D(57, -32, IntroDoor.Metal, "Door 멸균실 (세척실 쪽)"),
            D(59, -29, IntroDoor.Metal, "Door 멸균실 (물류 통로 쪽)"),
            D(59, -34, IntroDoor.Metal, "Door 세척실 (물류 통로 쪽)"),

            // 증축
            D(63, -35, IntroDoor.Steel, "Door 증축 구역"),
            D(69, -35, IntroDoor.Metal, "Door 기계실"),
            D(71, -31, IntroDoor.Staff, "Door 증축 관제실 (기계실 쪽)"),
            G(69, -29, IntroDoor.Bolted, DoorAnnexBooth, ""),
            G(68, -27, IntroDoor.Blast, DoorRestricted, ""),
            G(71, -23, IntroDoor.Elevator, DoorElevator, "")
        };
    }
}
