namespace Hyunwoo.ClaudeGame.EditorTools
{
    public static partial class IntroBuilder
    {
        // 확정된 방 사물함의 설계 좌표다. 새 방은 이름, 위치, 사물함 문이 바라볼 방향을 한 줄 추가한다.
        private static readonly (string room, float x, float y, float face)[] RoomLockers =
        {
            ("청소 도구함, 남자 화장실", 30.5f, 13.86f, FaceN),
            ("청소 도구함, 여자 화장실", 33.5f, 13.86f, FaceN),
            ("환자 휴게실", 3.86f, -15.5f, FaceW),
            ("오물처리실", 23.5f, -15.86f, FaceS),
            ("장비 보관실", 28.3f, -15.86f, FaceS),
            ("104호", 3.14f, -6.3f, FaceE),
            ("105호", 7.14f, -6.3f, FaceE),
            ("106호", 11.14f, -6.3f, FaceE),
            ("청소 도구함, 샤워·목욕실", 17.5f, -6.14f, FaceN),
            ("배선실", 20.7f, -9.14f, FaceN),
            ("상담실", 5.5f, -0.14f, FaceN),
            ("물리치료실", 6.5f, 1.14f, FaceS),
            ("물리치료실 2", 3.5f, 4.86f, FaceN),
            ("간호사실", 23.7f, 4.86f, FaceN),
            ("간호사실 2", 24.86f, 3.5f, FaceW),
            ("간호사 휴게실", 28.86f, 1.5f, FaceW),
            ("검사 대기실", 41.86f, -2.5f, FaceW),
            ("검사 대기실 2", 35.14f, -4.5f, FaceE),
            ("검사 대기실 3", 41.86f, -8.5f, FaceW),
            ("영상 검사 준비실", 41.5f, -11.14f, FaceN),
            ("영상 검사 준비실 2", 40.3f, -12.86f, FaceS),
            ("MRI 검사실", 30.5f, -18.86f, FaceS),
            ("MRI 검사실 2", 34.5f, -18.86f, FaceS),
            ("X선 촬영실", 38.5f, -17.86f, FaceS),
            ("CT 검사실", 43.5f, -18.86f, FaceS),
            ("CT 검사실 2", 40.5f, -18.86f, FaceS),
            ("영상 조종실", 31.14f, -21.5f, FaceE),
            ("영상 조종실 2", 34.5f, -20.14f, FaceN),
            ("중앙 수술 관제실", 46.14f, -17.5f, FaceE),
            ("중앙 수술 관제실 2", 52.86f, -16.5f, FaceW),
            ("중앙 수술 관제실 3", 47.14f, -11.5f, FaceE),
            ("중앙 회복실", 43.3f, -9.86f, FaceS),
            ("중앙 회복실 2", 43.14f, -1.5f, FaceE),
            ("중앙 회복실 3", 51.86f, -6.5f, FaceW),
            ("수술 전 대기실", 32.5f, -23.14f, FaceN),
            ("수술실 1", 36.14f, -27.5f, FaceE),
            ("수술실 1 2", 40.86f, -29.5f, FaceW),
            ("참관실", 43.5f, -28.14f, FaceN),
            ("마취 준비실", 44.3f, -26.86f, FaceS),
            ("수술실 2", 48.86f, -28.5f, FaceW),
            ("수술실 3", 50.14f, -28.5f, FaceE),
            ("손 세척실", 31.14f, -27.7f, FaceE),
            ("의무기록실", 54.5f, -14.14f, FaceN),
            ("과장실", 61.14f, -13.5f, FaceE),
            ("회의실", 63.5f, -6.14f, FaceN),
            ("공동 사무실", 54.14f, -6.5f, FaceE),
            ("공동 사무실 2", 54.14f, -9.5f, FaceE),
            ("의료진 휴게실", 56.5f, -1.14f, FaceN),
            ("의료진 휴게실 2", 54.5f, -3.86f, FaceS),
            ("의료 기록 보관소", 61.86f, -17.7f, FaceW),
            ("의료 기록 보관소 2", 54.14f, -20.5f, FaceE),
            ("세척실", 55.14f, -34.3f, FaceE),
            ("멸균실", 55.3f, -27.14f, FaceN),
            ("기계실", 73.86f, -33.5f, FaceW),
            ("증축 관제실", 72.3f, -27.14f, FaceN),
            ("B2 승강장", 106.5f, -20.14f, FaceN),
            ("B2 승강장 2", 102.5f, -20.14f, FaceN),
            ("연구원 사무실", 98.14f, -29.5f, FaceE),
            ("연구원 사무실 2", 98.14f, -34.5f, FaceE),
            ("연구 자료 보관실", 101.86f, -40.5f, FaceW),
            ("연구 자료 보관실 2", 98.14f, -36.5f, FaceE),
            ("중앙 제어실", 106.14f, -36.5f, FaceE),
            ("중앙 제어실 2", 113.5f, -29.14f, FaceN),
            ("중앙 제어실 3", 113.86f, -36.5f, FaceW),
            ("기관 제어 연구실", 105.14f, -41.5f, FaceE),
            ("기관 제어 연구실 2", 105.14f, -45.3f, FaceE),
            ("실험 관찰실", 116.5f, -45.86f, FaceS),
            ("실험 관찰실 2", 113.5f, -45.86f, FaceS),
            ("격리실", 120.86f, -39.5f, FaceW),
            ("수용 구역", 125.7f, -31.14f, FaceN),
            ("수용 구역 2", 125.5f, -33.86f, FaceS),
            ("내부 조종실", 132.5f, -19.14f, FaceN),
            ("내부 조종실 2", 132.5f, -23.86f, FaceS)
        };

        private static void BuildRoomLockers(Ctx c)
        {
            foreach (var locker in RoomLockers)
                HideLocker(c, locker.x, locker.y, locker.face, "Locker (" + locker.room + ")");
        }
    }
}
