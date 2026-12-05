# RealHyunzun_Main 리팩토링 결과와 코드 위치

대상 씬은 `Assets/Hyunwoo/Scene2/RealHyunzun_Main.unity`다. 아래 표에서 팀원이 수행평가 때 직접 열어 설명할 코드를 찾을 수 있다. 파일별 유지·수정·삭제·신규 상태와 작업 전 판단은 [스크립트 전체 목록](RealHyunzun_Main_Script_Index.csv)에 있다.

## 수행평가에서 보여 줄 다섯 가지

| 채점 요소 | 파일과 코드 | 플레이 중 하는 일 |
|---|---|---|
| 제네릭 | [PlayerInventory.cs](../Assets/Hyunwoo/_Scripts/Save/PlayerInventory.cs) · `List<Slot> slots`, `Add` | 아이템 ID, 수량, 최대치, 아이콘을 담는 `Slot`을 목록에 보관한다. 처음 획득한 종류는 목록에 추가한다. |
| 상속·다형성 | [LegModule.cs](../Assets/Hyunwoo/HumanBodySystem/LegModule.cs) · `LegModule : AbstractViscera`, `ApplyBloodStage` | 부모 클래스가 혈액 단계에 맞는 능력값을 고르면 다리의 재정의 함수가 이동 속도와 회전 속도에 적용한다. 인터페이스 예시는 [BloodSyringe.cs](../Assets/Hyunwoo/BloodPack/BloodSyringe.cs)의 `IBloodReservoir` 구현과 `Transfer`에서 확인할 수 있다. |
| 예외 처리 | [MiniMapFog.cs](../Assets/Seokmin/Scipts/MiniMapFog.cs) · `UseVisitFile` | 파일 읽기·쓰기 권한이나 입출력 오류를 잡아 경고를 남긴다. 이후 파일 접근은 중단하고 이번 플레이의 방문 지도는 메모리에서 계속 갱신한다. |
| 람다 | [PlayerInventory.cs](../Assets/Hyunwoo/_Scripts/Save/PlayerInventory.cs) · `FindSlot` | `slots.Find(slot => slot.id == id)`에서 슬롯을 한 개씩 받아 ID가 일치하는지 판단한다. `Count`, `IsFull`, `Add`, `TryConsume`가 이 검색을 공유한다. |
| 파일 입출력 | [MiniMapFog.cs](../Assets/Seokmin/Scipts/MiniMapFog.cs) · `LoadMap`, `QueueVisit`, `Update`, `ResetMap` | 게임을 시작할 때 `VisitedMap.txt`의 좌표를 읽는다. 새로 방문한 칸들을 모아 파일 끝에 한 번 추가하고, 초기화하면 파일을 지운다. |

## 기능별로 읽는 순서

| 기능 | 시작할 파일·함수 | 달라진 점 |
|---|---|---|
| 장기와 혈관 | `Player.Awake` → `AbstractViscera.ApplyAbility` → `LegModule.ApplyBloodStage` | 플레이어가 같은 계층의 심장과 장기를 한 번 연결한다. 초기 혈액량과 능력값은 `startingBlood`와 `abilityValue`로 이름을 고쳤고, `FormerlySerializedAs`가 기존 씬·프리팹 값을 이어받는다. 혈관의 시작·연결은 `insManager.StartVessel`과 `LineTest.AttachTo`에서 읽을 수 있다. |
| 병원 화면 | `RaycastRenderer2D.RenderFrame` → `DrawHospital` → `RaycastWallRenderer2D.DrawColumn` | 광선이 맞은 벽의 정면 깊이로 세로줄 높이를 계산한다. 중정 유리는 앞면에 고정된 창문 사진을 쓰고 뒤쪽에서 통과해 보인다. 입체 소품·식물의 기하 정보는 `LowPolyGeometryBake.OnProcessScene`에서 플레이어 빌드를 위해 준비한다. |
| 환풍구 | `VentCrawler.Crawl`, `FinishStroke`, `VentNetwork.BuildWalls` | 기어간 거리에 따라 손 혈액을 쓰고 덕트 전용 2D 물리 공간의 벽을 검사한다. 환풍구 지도는 준비한 통로 그림 위에서 플레이어 주변을 표시한다. |
| 기록·숫자판 | `RaycastDocumentReader.TryReadWorldDocument`, `ReadDocumentArchive.ShowPage`, `NumberPad.Open` | 월드 기록과 덕트 쪽지가 같은 열람 함수를 쓴다. `DocumentArchiveView`는 한 페이지에 5개 버튼을 재사용하며 한글을 원래 해상도에 그린다. `NumberPadView`에 숫자 키 9개를 배치했다. |
| 괴물·포획 | `TemporaryMonsterAI.FindReachableCells`, `MonsterCapture.LateUpdate` → `Respawn` | 일반 AI와 병원 AI가 이동 가능한 칸 찾기를 공유한다. 포획은 손과 시점 회전, 얼굴, 화면 잡음, 암전과 체크포인트 복귀 순서로 읽는다. |
| 소리·액자·카트 | `ProcAudio.Effect`, `PictureFrameSceneBaker.OnProcessScene`, `HandPushable.StepHold` | 효과음 91개를 WAV로 준비했다. 액자 사진도 빌드용 씬에 미리 합성한다. 수레를 밀 때는 손 혈액과 충돌로 제한되는 이동 거리를 구한다. |
| 씬 제작 | `IntroBuilder.BuildLevel` → `BuildRoomLockers` → `ApplyPlacementEdits` | 확정한 사물함 73개의 방 이름·위치·방향을 표에서 읽고, 팀원이 직접 옮긴 배치를 반영한다. 기록물 생성은 도입부와 병원 파일에, 벽 포스터·손잡이·TV 배치는 공용 배치 파일에 모았다. |

혈액팩의 액체는 `BloodPackLiquid.OnEnable`에서 팩 내부 윤곽을 아래부터 79% 채운다. 이전의 출렁임 계산은 제거했다. 장기 그림은 공통 `OrganMotion`에서 받은 혈액·박동 값을 사용한다. 예를 들어 손의 떨림과 다리의 보폭은 각각 `HandTremorMotion.Evaluate`와 `LegFlexMotion.Evaluate`에 있다.

## Windows 빌드에서 확인한 동작

`RealHyunzun_Main`을 시작 씬으로 지정한 Windows 테스트 빌드에서 비활성 오브젝트까지 검사해 Missing Script 0개를 확인했다. 테스트용 코드를 제거한 뒤 프로젝트 본래 제품명으로 다시 만든 Windows 빌드도 성공했다(오류 0개, 경고 7개). 전체 씬·프리팹 88개에서 작업 전보다 늘어난 참조 누락은 없었다.

| 확인한 구간 | 실행 결과 |
|---|---|
| 화면·그림 | 도입부와 중정 유리 안팎의 최종 480×270 화면 3장을 확인했다. 활성 상태의 입체 소품 333개 모두 정점이 있었고, 액자 9개 모두 앞면·낙하·테두리 텍스처를 읽었다. 그림 방침 검사에서 부피 있는 물체로 의심되는 빌보드는 0개였다. |
| 문·은신·환풍구 | 일반 문은 E를 눌러도 닫혀 있었고 F로 열고 닫혔다. 캐비닛에서 나오면 이동·충돌이 복원됐다. 환풍구 안에서는 괴물 포획이 차단됐고 F로 나가면 해당 방과 원래 시야로 돌아왔다. |
| 기록물·키패드 | 실제 기록 6개로 J 목록을 열었다. 첫 페이지에 5개가 표시됐고, 다음 페이지에서 6번째 기록을 다시 열었다. 기록을 닫으면 같은 페이지로 돌아왔다. 관리실에서 실제 정답을 입력하자 메인 홀 문 잠금이 풀렸고, 엘리베이터 호출 후 추격 체크포인트가 설정됐다. |
| 혈액 | 눈·다리에 혈관을 연결하고 혈액 20을 공급하자 각각 10씩 늘었고 연결하지 않은 손의 증가량은 0이었다. 혈액팩은 다리를 50 충전하고 재고가 1개에서 0개로 줄었다. 가득 찬 장기에는 팩이 남았다. |
| 맵 다시 생성 | 별도 프로젝트 복사본에서 `IntroBuilder.Rebuild` 실행 후 저장된 Main을 다시 열었다. 전후 모두 문 109개, 기록물 45개, 은신처 90개, 환풍구 입구 42개였고 사물함 배치 키 88개가 모두 일치했다. 환풍구 연결과 입체 소품 344개를 확인했고, 재생성한 씬에도 Missing Script와 그림 방침 위반은 0개였다. |

도입부부터 최종 엔딩까지 이어지는 전체 플레이와 밀어서 굴리는 휠체어의 이동은 이번 검증 범위에 포함하지 않았다. Main에서 직접 시험한 이동 소품은 손 혈액이 없을 때 밀리지 않는 수레다.

## 스크립트 수

| 비교 기준 | 작업 전 | 삭제 | 신규 | 현재 |
|---|---:|---:|---:|---:|
| `Assets` 아래 C# 파일 전체 | 343 | 20 | 3 | 326 |

기존 코드 중 78개 파일을 수정했다. 새 파일까지 포함한 C# 소스는 총 4,240줄 줄었다(주석과 빈 줄 포함). 전체 목록의 **현재 상태** 열에서 `삭제`를 고르면 기존 경로와 대체 기능을, `신규`를 고르면 추가된 코드의 역할을 볼 수 있다. **현재 Main 직접 컴포넌트 수**는 씬에 직렬화된 연결만 센다. 일반 C# 함수, 런타임에 생성한 UI와 프리팹을 통한 연결은 이 열에 포함되지 않는다.

| 제거한 기존 파일 | 기능이 옮겨 간 곳 |
|---|---|
| `ModuleOwner.cs`, `MonoModule.cs`, `IModule.cs`, `IAfterInitModule.cs`, `AbstractHumanBody.cs` | `Player.Awake`가 심장과 장기를 연결하고 `AbstractViscera`가 혈액 상태와 능력을 관리한다. |
| `MineMapEvent.cs`, `VerletIntegrationTest.cs` | 지도 범위는 `MineMap.SetViewSize`, 혈관 모양은 `LineTest`가 담당한다. |
| `RaycastMirrorPass2D.cs`, `RaycastClip2D.cs`, `DrawStruct.cs` | 중정 유리에 고정된 창문 표면을 그린다. 벽 세로줄 계산은 `RaycastWallRenderer2D.DrawColumn`에 있다. |
| `CurrentSpacePos.cs`, `RealizeSpace.cs`, `SpaceType.cs` | 옛 공간 잔향 판정 묶음을 제거했다. 현재 벽을 따라 들리는 소리는 `LoudPos.FindRoute`와 `ApplyHearing`에서 확인한다. |
| `ProcAudio.Scare.cs`, `SoundCut.cs` | 미리 만든 효과음과 미리 자른 녹음 클립을 `ProcAudio`·`SoundBank`가 제공한다. |
| `IntroBuilder.Dressing.cs`, `IntroBuilder.MoreRecords.cs` | `IntroBuilder.Kit`, `IntroBuilder.Records`, `IntroBuilder.HospitalRecords`로 함수를 옮겼다. |
| `RaycastingSceneBuilder.cs`, `RaycastTextureDemoSetup.cs`, `RaycastEnvironmentDemoSetup.cs` | 예전 레이캐스팅 데모를 생성하는 메뉴를 정리했다. 이미 저장된 데모 씬과 렌더링 검증 도구는 유지했다. |

새 C# 파일은 `BakedPropGeometry.cs`, `LowPolyGeometryBake.cs`, `PictureFrame.Artwork.cs`다. 플레이어에서 모양을 사용하고 편집기에서 미리 만드는 코드를 구분한다.

## 작업 전 조사 기록

다음 내용은 2026년 12월 5일 `4b787fb`에서 작성한 계획이다. 당시의 파일 수, 줄 번호, 조건부 삭제 제안은 비교를 위해 남겼다. 현재 적용 상태와 캡처 위치는 문서 상단의 결과와 수행평가 표에 정리했다.

<details>
<summary>작업 전 조사와 제안 펼치기</summary>

## 수행평가에서 유지할 C# 사용 예시

각 항목은 게임 기능에 쓰이는 예시 하나를 남긴다. 아래 줄 번호는 현재 코드 기준이다.

| 채점 요소 | 캡처할 위치 | 게임에서 하는 일 |
|---|---|---|
| 제네릭 | `PlayerInventory.cs` 19행 | `List<Slot>`에 소모품 슬롯을 보관한다. |
| 인터페이스·추상 클래스 상속 | `LegModule.cs` 6행, 17~20행 | `AbstractViscera`를 상속하고 `WorkFunction`을 재정의해 이동 속도를 적용한다. 인터페이스 구현 예시는 `BloodSyringe.cs` 10행의 `IBloodReservoir`다. |
| 예외 처리 | `PictureFrame.cs` 335~357행 | 사진 픽셀을 직접 읽다가 `UnityException`이 발생하면 GPU를 통해 읽는다. 액자 합성을 편집 시점으로 옮길 때도 실제 파일·텍스처 읽기 실패를 처리하는 예시 한 곳을 확보한다. |
| 람다 | `PlayerInventory.cs` 30행 | `slots.Find(entry => entry.id == id)`로 확인할 아이템의 슬롯을 찾는다. |
| 파일 입출력 | `MiniMapFog.cs` 41~46행, 67~75행, 160~164행 | `VisitedMap.txt`의 방문 좌표를 읽고 새 좌표를 추가한다. |

## 두 번째 검토 · Main에 꼭 필요한 계산부터

[전체 스크립트별 판단표](RealHyunzun_Main_Script_Index.csv)에는 `Assets`의 C# 파일 343개가 각각 한 줄씩 있다. 팀 코드·개발 도구 272개 중 에디터 파일은 77개, 나머지는 195개다. 여기에는 입력 자동 생성 파일 1개가 포함된다. 외부 라이브러리·샘플 71개는 사용처와 분리했다. 표의 ‘Main 씬에 직접 저장된 컴포넌트 수’는 씬 파일에서 센 값이다. 0인 파일 중에도 코드가 매 프레임 호출하는 렌더러와 프리팹에서 생성되는 혈관 코드가 있다.

### 게임 코드에서 예외처리는 얼마나 차지하나

에디터 밖 195개 파일에서 주석·문자열을 제외하면 `catch`는 3곳이다. `PictureFrame`의 사진 읽기 대체 경로가 1곳이고 기본 설정에서 꺼진 `CheckpointFile`의 읽기·쓰기가 2곳이다. 손볼 양이 많은 곳은 ‘연결이 없으면 씬에서 다시 찾기’, ‘실행 중에 버튼·이미지를 처음부터 만들기’, ‘쓰지 않는 옛 모드까지 처리하기’다.

| 실제 코드에서 만나는 조건 | 단순화할 방법 |
|---|---|
| 숫자판을 열 때마다 심장 찾기, 주석에서 본문 문자열을 비교해 어떤 기록인지 추측 | `NumberPad`에는 심장을 미리 연결한다. `RaycastPaperView.Show(data)`가 이미 받은 문서 데이터를 `BrainAnnotations`에 그대로 넘긴다. Main과 이 컴포넌트를 쓰는 다른 씬의 연결을 옮기면 해당 탐색과 대체 분기를 없앨 수 있다. |
| 카트의 누르고 밀기와 한 번 밀어 굴리기 | Main에 배치된 카트 3개는 모두 `Hold`다. Main 경로를 `Hold` 하나로 정리하면 `BeginShove`·`StepRoll`이 빠진다. 복구 씬 두 곳에서 사용하던 굴리기와 이후 휠체어 기획은 별도 취급한다. |
| 레이가 아무것도 맞히지 않음, 가득 찬 장기에 혈액팩을 놓음, 환풍구에서 07과 위치가 겹침 | 정상 플레이에서 매번 발생할 수 있는 **게임 규칙**이다. 각각 빈 시야 그리기, 팩 미소모, 포획 차단을 결정한다. 이 조건들은 한 곳에서 명시한다. |

### 1인칭 렌더러를 어디까지 줄일 수 있나

게임 내부의 1인칭 화면은 가로 320열이다. 세로줄 하나에 대해서는 다음 세 단계면 설명할 수 있다.

1. `RaycastView2D.GetDirection`으로 해당 열의 방향을 잡고 `Physics2D.Raycast`로 벽을 찾는다. 문틈이나 투명창이면 그 뒤의 벽을 선택할 수 있어야 한다.
2. `앞쪽 거리 = Vector2.Dot(충돌점 - 눈 위치, 정면 방향)`이다. 정면 벽 앞에서 오른쪽 끝까지의 대각선 거리가 길더라도 벽의 앞쪽 거리는 같다. 덕분에 곧은 벽이 화면 가장자리에서 작아지지 않는다.
3. `세로줄 높이 = 벽 높이 × 화면 비례값 ÷ 앞쪽 거리`다. 같은 벽이 두 배 멀어지면 절반 높이로 그린다. 해당 텍스처 한 줄을 칠하고 픽셀의 깊이를 기록한다.

| 대상 | 현재 계산 → 제안 | 달라지는 결과와 확인 기준 |
|---|---|---|
| 벽·시점 | `DrawStruct`에 들어 있는 ‘깊이, 벽의 위·아래 픽셀’ 계산을 이름으로 드러낸다. `RaycastRenderer2D`는 시점 준비 → 바닥·벽 → 입체 소품·캐릭터 → 화면 출력으로 읽히게 한다. | 벽 원근과 연결된 문틈은 그대로다. 가까이 붙은 벽, 화면 가장자리, 열리는 문을 비교한다. |
| 거리별 밝기 | `RaycastLighting2D.DistanceShade`의 `1 - t*t*(3 - 2*t)`를 `Mathf.SmoothStep(1f, 0f, t)`로 치환한다. 밝기 단계에서 눈의 혈액 비율을 적용하는 부분은 계속 둔다. | 동일한 감쇠 곡선이다. 눈 혈액이 단계 경계에서 오르내릴 때도 기존 완화 동작을 보존한다. |
| 실시간 유리 반사 | 반사면을 기준으로 좌표를 뒤집고 방을 한 번 더 그려 합성한다. 중정 유리 6개 앞면에 고정된 바랜 유리 표면을 쓴다면 `RenderMirrors`, `RaycastMirrorPass2D`, 반사용 `RaycastClip2D`, 상자·메시·바닥의 반사 전용 분기를 걷어낼 수 있다. 반사를 유지한다면 세 번 반복되는 벡터 반사식을 `Vector2.Reflect`로 바꿀 수 있다. | 고정 표면을 고르면 중정에 서서 움직일 때 실시간 반사가 움직이지 않는다. 유리의 뒷면 시야, 별도 투명 관찰창 10개, 철창 틈으로 보는 시야, 물리 충돌은 각각 보존한다. |
| 바닥·천장 | 화면의 한 가로줄은 같은 앞쪽 거리에 있다. `눈과 평면의 높이 차 × 화면 비례값 ÷ 화면 중심에서 그 줄까지의 거리`를 한 번 구하고, 그 줄을 따라 바닥 타일의 사진을 읽는다. 현재도 행마다 거리 계산을 공유한다. 반사를 대체하면 부분 영역만 그리는 옵션부터 줄일 수 있다. | 중정의 열린 하늘, 철망 밑·위의 표면, 가까이 있는 소품과의 가림을 확인한다. |
| 위치별 조명 | 단순안은 고정등이 비추는 밝기를 타일 또는 작은 셀 배열에 기록하고, 게임에서는 배열 값을 읽는 것이다. 전화기 램프, 콘솔 표시등, 07이 영향을 주는 조명은 상태가 바뀔 때 값을 갱신하거나 동적으로 더한다. | Main에 저장된 조명은 249개다. 모든 조명을 매 픽셀 순회하는 방식으로 되돌리면 부담이 커진다. 사전 계산의 셀이 클수록 경계가 각져 보일 수 있다. 조명 밀집 구간에서 전후 프레임 시간을 잰다. |
| 상자와 메시 | 상자 3,686개, 삼각형 메시 344개가 저장돼 있다. 그중 메시 모양을 공급하는 식물 103개와 소품 241개는 에디터에서 정점·삼각형·UV·색·법선을 미리 저장할 수 있다. 게임에서는 위치·회전과 가림을 적용한다. | 모양을 만드는 수학이 플레이 코드에서 빠진다. 삼각형의 어느 픽셀에 사진을 붙이고 무엇이 앞에 있는지 구하는 수학은 남는다. 깊이·알파 처리와 가까운 면 잘라내기를 지우면 침대 옆면, 나뭇잎, 철창 뒤 괴물 등이 잘못 보일 수 있다. |
| 환풍구 벽 | `VentNetwork.Cast`가 덕트의 격자 경계를 직접 순회한다. 제작할 때 벽과 빈칸 사이의 경계에 전용 2D 충돌선을 만들면 Unity의 레이캐스트가 같은 벽 탐색을 맡을 수 있다. 플레이어·괴물 충돌과 병원 벽 검사는 기존 레이어를 유지한다. | 코너에 붙었을 때와 출구에서 결과를 비교한다. 입구 42개 중 내다보기 전용이 7개다. 바닥 철망 28칸, 손 이동, 아래층 소리, 환풍구 안 포획 방지, 씬 창 경로 표시도 검증한다. |

현재처럼 플레이어가 자유롭게 움직이고 돌면서 실제 비율의 소품을 여러 각도에서 보려면 자체 2D 렌더러가 원근·가림을 계산해야 한다. **팀 코드에 삼각형을 그리는 수학까지 아예 없애려면 표현 방식도 바뀐다.** 예를 들어 칸과 시선 방향을 고정하고 미리 찍은 화면을 고르는 방식은 가능하지만, 연속 회전, 이동하는 07과 문, 철창 뒤 시야 조합에 대한 재설계가 필요하다. 현재 Main에는 거울 반사와 소품 생성 수학부터 줄이는 안을 권한다.

### 나머지 시스템에서 분량을 크게 줄이는 순서

| 우선 | 범위 | 실제 대체안 | 보존할 동작 또는 감수할 차이 |
|---|---|---|---|
| 1 | `ProcAudio`, `ProcAudio.Scare`, `SoundCut` | 현재 코드가 내는 소리를 편집 때 WAV로 내보낸다. 녹음에서 떼 쓰는 발소리·철문 소리도 미리 나눠 `SoundBank`에 둔다. 합성/대체 경로가 있는 효과음 속성 49개를 순서대로 매핑한다. | 전화·프린터·철망·잡음도 확보한 뒤 합성기를 뺀다. 음량, 루프 이음새, 여러 발소리, 귀 필터와 AI의 소리 감지는 유지한다. |
| 1 | `NumberPad`, `ReadDocumentArchive`, `BrainAnnotations`, `PictureFrame` | 숫자판은 버튼 프리팹, 기록물 목록은 한 Canvas의 재사용 행 5개, 주석은 전달받은 문서 에셋과 툴팁 프리팹을 쓴다. 액자의 테두리·사진·파손 상태는 인스펙터에서 사진을 바꿀 때 만든다. | 기록물 글씨를 디더링 바깥에 두고 F·클릭·J·ESC 경로를 확인한다. 액자 9개의 사진 교체와 낙하·소음은 유지한다. |
| 2 | `Player`, 장기, `MineMap`, 진행 연출 | 장기 5개와 심장을 한 번 연결해 제네릭 사전과 2차 초기화를 걷어낸다. 미니맵은 직접 호출한다. 인트로·지하 엔딩도 이미 연결된 장기 참조를 쓴다. | 기존 씬의 장기 초기값·연결 수·눈 경계 밝기·엔딩 혈관 연출·재시작을 확인한다. 구체적인 제거 파일은 아래 통합표에 있다. |
| 2 | `VentMap`, `MiniMapFog`, `LoudPos` | 환풍구 지도는 정적 덕트 그림 위에 플레이어와 소리 원 UI만 움직인다. 방문 여부는 드나든 칸에서 갱신한다. 귀의 소리 경로는 출발·도착 칸이나 장애물이 바뀔 때 다시 찾고 실제 양 끝 거리는 계속 반영한다. | 지도에 표시되는 범위와 발소리 오차는 장기 혈액에 반응해야 한다. 소리를 직선 거리 하나로 바꾸면 꺾인 복도를 통한 청각 단서가 달라진다. |
| 2 | `HandPushable`, `HidingController2D` | Main은 미는 카트 3개가 모두 Hold, 은신처 90개가 모두 캐비닛이다. 다른 모드를 옛 씬 경로로 분리하고 Main에는 시작·진행·완료 상태만 남긴다. | 카트와 몸의 벽 충돌, 손 혈액 소모, 캐비닛 문이 닫힐 때의 은신과 나올 때의 입력·충돌 복원은 실제 규칙이다. |
| 3 | `LineTest`, `VerletIntegrationTest`, `OrganMotion`, `BloodPackLiquid` | 혈관은 정해진 몇 개의 점과 처짐 곡선, 기관은 박동 애니메이션, 혈액팩은 마스크 이미지로 대체한다. | 꽂기·되감기·한 번 소모는 유지할 수 있다. 선의 관성, 기관별 잔떨림, 팩의 출렁임이 달라진다. |
| 3 | `TemporaryMonsterAI`, `MonsterCapture`, 구역 진행 | 포획은 한 코루틴에서 단계 순서대로 읽히게 하고, 연출용 참조는 미리 둔다. AI를 네 행동으로 줄이려면 ‘순찰 → 소리 조사 → 추격 → 마지막 위치 수색’을 후보로 삼는다. | 포획 정리는 현재 동작을 지키며 가능하다. 잠복·눈치채기 등을 없애는 선택은 추격 경험을 바꾼다. 07의 노출은 실제 화면 픽셀의 가림·밝기를 쓰므로 비교 검증해야 한다. |
| 제작 | `IntroBuilder*`, `RoomLockers`, 배치 기억 | 현재 저장된 텍스처 475장, 기록물 49개, 타일 에셋 42개는 그대로 쓸 수 있다. 확정된 캐비닛의 위치는 씬에 두고 방마다 자리를 점수로 고르는 코드를 제작 경로에서 뺄 수 있다. | 이후 방을 바꿀 때 자동 배치, 편집한 위치 복원, 안내도·NavMesh·CCTV·환풍구 갱신 중 무엇이 필요한지 먼저 정한다. 42개 빌더는 플레이 분량과 별개이고 그림 방침 검사와 환풍구 편집·미리보기는 유지한다. |

**적용 순서.** 같은 Main에서 비교 장면을 먼저 기록한다. 코드로 만드는 소리·UI를 에셋으로 옮긴 뒤, 장기 직접 연결과 Main 전용 상호작용을 정리한다. 렌더러는 거리 밝기 → 반사 유리 → 고정 조명 → 덕트 벽 → 소품 모양 데이터 저장 순으로 각각 따로 확인한다. 복도에서 회전하거나 침대에 붙었을 때, 유리·철창을 통해 07이 보일 때, 눈 혈액이 오르내릴 때, 덕트를 드나들 때를 같은 위치에서 비교한다. 입력·퍼즐·포획·지하 진행을 통과하고 내부 320열 화면과 최종 480×270 출력이 의도한 대로 보여야 완료다.

아래는 첫 조사에서 확인한 씬 의존성과 파일 단위의 통합 목록이다.

## 얼마나 많은 코드가 실제 플레이와 연결되어 있나

| 조사한 범위 | 확인한 결과 |
|---|---|
| Hyunwoo 폴더 | C# 파일 223개. 에디터 폴더 75개, 그 밖에 148개다. 후자에는 입력 자동 생성 파일도 들어 있다. |
| Main 씬 파일 자체 | 서로 다른 스크립트 GUID 중 107개가 프로젝트의 `Assets` 아래 C# 파일로 연결된다. 그중 Hyunwoo 파일은 83개다. |
| Main에서 참조한 프리팹·데이터까지 추적 | 프로젝트 `Assets` 아래 스크립트가 8종 더 발견된다. 예를 들어 혈관 선 프리팹의 `LineTest`와 기록물 패널의 `RaycastPaperView`가 있다. 코드가 직접 생성하는 일반 클래스는 이 수치 밖에 있다. |
| Main 제작 코드 | `IntroBuilder*.cs` 42개는 하나의 에디터 클래스를 기능·구역별로 나눈 파일이다. `Rebuild → BuildLevel → BuildHospital`을 따라가면 도입부와 1·2·3구역의 생성 코드를 찾을 수 있다. |
| 공유 빌드 설정 | 등록된 5개 씬에 Main이 없다. 첫 씬인 `SampleScene`의 기본 이동 대상은 `MissionDemo`다. 빌드 검증에서는 대상에 Main 경로를 명시해야 한다. |

삭제 판단에는 스크립트의 `.meta` GUID, 다른 씬·프리팹·데이터, C# 호출·생성, 에디터 빌더, 씬에 저장된 UnityEvent 메서드 이름을 사용했다. 플레이에 사용되지 않아도 다른 씬이 붙들고 있는 스크립트는 파일을 지우면 그 씬에 Missing Script가 남는다.

## 1. 먼저 삭제할 후보

| 파일 또는 함수 | 근거와 삭제 단위 |
|---|---|
| `Assets/Seonho/01.Scripts/StereophonicSound/RealizeSpace.cs`, `SpaceType.cs`, `CurrentSpacePos.cs` | 이전 방·복도 잔향 판정 세트. 추적 중인 씬·프리팹·데이터에서 세 GUID를 사용하지 않고, C# 타입 참조가 세 파일 안에서 끝난다. 선호 작업분에서 세 파일을 한 묶음으로 정리한다. 같은 폴더의 `LoudPos.cs`는 Main의 귀와 소리 처리에 쓰인다. |
| `IntroBuilder.Art.cs`의 `ZoneBoard` | 호출처를 찾지 못한 private 메서드다. 함수만 제거한다. |
| `IntroBuilder.Furniture.cs`의 `WallShelf`, `HeightScale` | 위와 같은 조건이다. 기존 가구 에셋은 이 작업과 별개다. |
| `IntroBuilder.HospitalKit.cs`의 `URectRoom`, `IntroBuilder.HospitalMap.cs`의 `RegionAt` | 위와 같은 조건이다. 사용 중인 같은 파일의 다른 함수는 유지한다. |

### 예전 씬이나 제작 메뉴를 폐기할 때의 후보

아래 런타임 스크립트의 위치는 `Assets/Hyunwoo/ClaudeGame/Scripts/`다. 옛 씬을 플레이 가능하게 보관하려면 런타임 스크립트도 함께 보관한다. 런타임 파일을 정리하는 단계에서는 해당 타입을 추가하거나 필드로 참조하는 옛 빌더·공유 코드도 함께 정리해야 한다.

| 조건 | 후보 |
|---|---|
| `RealHyunzun_Claude`와 그 전용 생성 경로를 정리할 때 | `HospitalDirector.cs`, `MissionZonePrompt.cs` |
| `RealHyunzun_Claude 2`와 그 전용 생성 경로를 정리할 때 | `HubDirector.cs`, `FuelDrum.cs`, `Generator.cs`, `ItemPickup.cs`, `Keypad.cs`, `MorgueDrawer.cs`, `SafeRoom.cs`, `SecurityMonitor.cs`, `Stairs.cs`, `Valve.cs` |
| 위 두 씬과 의존 코드를 모두 정리할 때 | `MonsterFrames.cs`, `OutputUnlock.cs` |
| `RealHyunzun_Claude 2`의 재생성 메뉴를 폐기할 때 | `Editor/Claude2/Claude2Builder.cs` 및 같은 폴더의 `Claude2Builder.{Art,Decor,Kit,Level,Map,Papers,Pictures,Records,RoomsEast,RoomsNorth,RoomsSouth,Sound}.cs`. 합계 13개다. 기존 씬을 그대로 여는 데에는 이 에디터 메뉴가 필요하지 않다. |
| 옛 레이캐스트 데모 생성·설정 메뉴를 폐기할 때 | `Assets/Hyunwoo/Raycasting2D/Editor/`의 `RaycastEnvironmentDemoSetup.cs`, `RaycastTextureDemoSetup.cs`, `RaycastingSceneBuilder.cs`. 같은 폴더의 검증 도구 두 개에는 가림·텍스처 검사 코드가 있어 별도로 판단한다. |

## 2. 합칠 스크립트와 남길 책임

| 순서 | 현재 코드 | 통합 방식 | 확인할 동작 |
|---|---|---|---|
| 1 | `Seokmin/Scipts/MineMapEvent.cs`, `MineMap.cs`, `Hyunwoo/HumanBodySystem/BrainModule.cs` | `BrainModule`이 `MineMap.SetViewSize(value)`를 직접 호출한다. 지금은 미니맵 하나가 자기 메서드를 이벤트에 등록한 뒤 같은 이벤트로 다시 호출한다. 참조를 옮긴 뒤 `MineMapEvent.cs` 한 개를 제거한다. | 뇌 혈액 0일 때 지도 숨김, 회복 시 표시, 혈액 단계별 범위, 환풍구 지도 전환 |
| 2 | `RecordPickup.cs`, `VentNote.cs`, `_Scripts/Write/RaycastDocumentReader.cs` | 월드 기록물을 열 때 중복된 카메라 선택, 열기 성공 확인, 읽음 처리, 효과음을 한 메서드로 모은다. Main에 배치된 일반 기록물 45개와 환풍구 쪽지 컴포넌트 3개는 각자 상호작용과 표시를 맡는다. | F로 열기와 환풍구 쪽지, 화면 클릭, J로 다시 보기, 효과음이 한 번만 재생되는지 |
| 3 | `HumanBodySystem/AbstractHumanBody.cs`와 `AbstractViscera.cs` | 유일한 자식인 `AbstractViscera`에 혈액량, 최대치, 변경 이벤트를 둔다. `AbstractHumanBody.cs`를 제거한다. 심장과 다섯 장기 컴포넌트는 각각 역할이 있다. `IBloodReservoir`는 주사기도 사용한다. | 인스펙터 최대치, 혈액팩·주사기 한 번 사용, 각 장기의 혈액량과 게이지 |
| 4 | `CoreLib/ModuleSystem/`의 `ModuleOwner.cs`, `IModule.cs`, `IAfterInitModule.cs`, `MonoModule.cs` | `Player.Awake`가 심장과 자식 장기를 한 번 찾아 연결하고, `Player.Update`가 입력 전달과 장기별 능력 적용을 담당한다. `HeartModule`의 빈 `Work` 호출이 사라진다. `CheckpointSave.Awake`의 옛 부모 타입 조회도 이관한 뒤 네 파일을 제거한다. | 장기 초기화, 입력 활성화와 해제, 연결 수에 따른 분배, 눈 혈액 경계에서 깜빡임, 기존 체크포인트의 장기 복원 |
| 5 | `RaycastRenderResources.cs`의 `Resize`와 `ResizeOffscreen` | 픽셀·깊이·스프라이트·벽 충돌 배열을 만드는 부분만 하나의 함수로 뽑는다. 화면 텍스처 생성은 본 화면 경로에 둔다. | 해상도 변경, 거울, 철창 뒤 가림, 기록물 클릭 |
| 6 | `IntroBuilder.Dressing.cs`와 `IntroBuilder.Kit.cs` / `IntroBuilder.MoreRecords.cs`와 기존 기록물 빌더 | 벽 포스터·손잡이·TV 배치 함수는 Kit으로 이동한다. `IntroDrafts`는 `IntroBuilder.Records.cs`, `HospitalDrafts`는 `IntroBuilder.HospitalRecords.cs`로 옮긴다. 두 에디터 파일을 줄일 수 있다. | 별도 작업 복사본에서 Main 재생성 후 기록물·장식 배치와 그림 방침 검사 |

위 통합만 적용할 때 없어지는 파일은 런타임 쪽 6개, 에디터 쪽 2개다. 기록물과 렌더 버퍼 통합은 파일 수 변화 없이 중복을 줄인다. 1번과 2번은 독립적으로 진행할 수 있다.

## 3. 남은 코드를 중급 수준으로 읽기 쉽게 하는 방법

- **장기 하나의 흐름부터 설명한다.** 뇌를 예로 들면 `혈액량 변경 → 미니맵 표시 여부 갱신`과 `혈액 단계 선택 → 미니맵 크기 적용`은 서로 다른 두 동작이다. 앞쪽은 기존 변화 이벤트, 뒤쪽은 직접 호출로 표현한다. 눈의 보간, 다리의 달리기 배수처럼 각 장기 고유의 규칙은 해당 파일에 둔다.
- **화면을 그리는 순서를 코드에서 그대로 읽게 한다.** `RaycastRenderer2D.RenderFrame`에서 시점·조명 준비, 바닥·벽 그리기, 물체 그리기, 최종 출력을 따라간다. `DrawStruct`는 '충돌한 벽이 화면의 어느 세로 구간을 차지하는가'를 나타낸다. 이름을 바꾼다면 `WallColumnProjection`처럼 계산 결과를 드러낸다. 벽과 거울이 같은 계산을 공유하고, 조명 캐시와 재사용 버퍼는 유지한다.
- **환풍구는 동작 단위로 읽히게 한다.** `VentCrawler.Update` 안에서 입력, 손 혈액에 따른 이동·소모, 출구·쪽지 상호작용을 함수로 나눈다. `VentNetwork`는 덕트의 모양과 연결, `VentStalker`는 아래층 괴물의 반응을 계속 담당한다. 출입·이동·연출은 서로 독립적으로 확인할 수 있다.
- **인스펙터와 함수명은 함께 옮긴다.** 예컨대 `abillityValue`의 철자를 고치면 기존 씬·프리팹 값을 보존하는 이전 이름 지정과 빌더의 `FindPropertyRelative("abillityValue")` 수정이 모두 필요하다. 씬 이벤트로 연결된 `OnRemoteUnlock`, `WakeZone2`, `Descend`도 이름만 바꾸면 연결이 끊긴다. 주석은 ‘심장 공급 뒤에 눈 밝기를 갱신하는 이유’처럼 실행 순서나 게임 규칙을 설명한다.

## 4. 파일을 지우면 함께 사라지는 기능

| 유지하거나 의존성을 먼저 옮길 대상 | 확인한 이유 |
|---|---|
| `LowBloodPulse.cs` | 플레이에서는 활성화 즉시 꺼진다. 하지만 CCTV 촬영 도구가 `HeightOffset`을 설정하고 렌더러가 읽는다. 촬영 시점 높이를 렌더러에 직접 전달하면 옛 미리보기 코드를 정리할 수 있다. 파일 자체를 지우기 전에는 팀원 씬을 포함한 기존 16개 씬의 GUID 참조를 처리해야 한다. |
| `MonsterChase2D.cs`, `TemporaryMonsterAI.Hospital.cs` | 전자는 Main에서 이동 컴포넌트가 꺼져 있어도 심박·은신 코드가 거리와 시야를 조회한다. 후자는 JUN의 `TemporaryMonsterAI`와 같은 클래스의 병원 동작 부분이다. |
| `TileMiniMap.cs`, `HeldPaperMotion.cs`, `RaycastPaperView.cs`, `LineTest.cs` | 지도 빌더가 옛 지도에서 방문·확대 설정과 배치 기준을 읽는다. 나머지는 기록물 패널 또는 혈관 선 프리팹에 붙어 있다. |
| `ClaudeGameBuilder*.cs`, `ArtPolicyCheck.cs`, `PhotoFinish.cs`, `VentScenePreview.cs` | Main 빌더도 이전 빌더의 공용 배치·직렬화·텍스처 함수를 쓴다. 그림 방침 검사, 사진 질감, 씬 창의 환풍구 경로 표시도 현재 제작 도구다. |
| `PlayerInventory.cs`, `MissionManager.cs`, `Controls.cs` | 혈액팩 등 소모품 수량은 Main에서 실제 사용한다. 체크포인트와 옛 빌드 씬에 임무 코드 의존성이 남아 있다. 입력 래퍼 `Controls.cs`는 `Controls.inputactions`에서 자동 생성된다. |

## 5. 정상 작동 확인 순서

1. 작업 전 같은 Main 경로로 시작해 도입부 암전·페이드, 기본 이동, 장기 상태를 기준으로 기록한다. 이후 표의 한 묶음씩 적용하고 게임·에디터 양쪽 컴파일과 변경 대상 씬·프리팹의 Missing Script 및 인스펙터 연결을 확인한다.
2. 뇌와 지도를 확인한 뒤, 장기 연결·해제와 혈액 균등 분배, 눈 밝기 단계 경계, 귀의 소리 변화, 달리기와 손자국 소모, 의료 소모품을 확인한다. 기록물은 F·클릭·환풍구 쪽지와 J 다시보기 경로를 각각 확인한다.
3. F 짧게/길게 누르기, 문 열기·엿보기, 캐비닛 입출입, 관리실 원격 해제와 CCTV, 07의 추격·포획·재시작, 환풍구 이동 중 아래층 소리와 철창 반응, 엘리베이터·지하 진행을 확인한다.
4. 렌더링을 건드렸다면 같은 위치의 최종 게임 화면과 조명 많은 복도의 프레임 시간을 전후 비교한다. 빌더를 건드렸다면 별도 작업 복사본에서 Main 재생성 후 한 번 더 플레이하고 그림 방침 검사도 확인한다. 마지막으로 Main을 대상으로 플레이어 빌드를 검증한다.

</details>
