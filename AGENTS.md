# AI 작업 규칙 (BisangTeamProject2)

이 프로젝트에서 일하는 모든 AI(Claude, Codex, Cursor, Copilot, Gemini, Windsurf 등)가 지켜야 할 규칙이다.
`CLAUDE.md`, `GEMINI.md`, `.github/copilot-instructions.md`, `.cursor/rules/art-policy.mdc`, `.windsurfrules`는 모두 이 파일을 가리킨다.
규칙을 고칠 때는 이 파일을 고치고, 위 파일들의 요약도 같이 맞춘다.

## 그림 방침: 실사 로우폴리 (가장 중요, 예외 없음)

2026-12-04에 정한 이 게임의 그림체다. **모든 그림과 물체는 실사 로우폴리로 만든다.**

이 규칙은 그림을 다루는 모든 작업에 적용된다. 새 방, 새 소품, 새 장치, 새 몬스터 둥지, 새 씬, 빌더 코드 한 줄, 테스트용 배치도 마찬가지다.
"임시로", "일단 자리만", "빨리 확인하려고", "나중에 바꿀 것"은 예외가 아니다. 임시로 만든 만화풍 그림은 그대로 남는다.
요청에 그림체가 적혀 있지 않아도 이 방침을 따른다. 사용자가 다른 그림체를 분명히 요청했을 때만 예외로 하고, 그때도 이 방침과 다르다는 것을 먼저 알린다.
옛 그림을 고칠 일이 생기면 그 김에 이 방침으로 바꾼다.

### 실사 로우폴리란

- **모양**: 면 수가 적은 입체. 실제 물건의 비율과 크기(미터)를 따른다. 면이 각져 보이는 것은 괜찮다.
- **겉면**: 사진에서 온 텍스처. 실제 재질의 색, 결, 때, 얼룩이 보인다. 해상도는 낮게(1 m에 대략 32~128픽셀) 두고 점 필터(Point) 그대로 쓴다.
- **느낌**: 1990년대 말~2000년대 초의 실사풍 3D 호러 게임. 게임 화면은 480×270으로 줄고 디더링되므로, 그 화면에서 자연스러워야 한다.

### 하지 않는다

- 만화·카툰풍: 굵은 외곽선, 한 가지 색으로 칠한 넓은 면, 지나치게 진한 색, 귀엽거나 단순하게 줄인 비율.
- 단색 동그라미(`PixelCanvas.Disc`)를 겹쳐 만든 잎, 덤불, 나무, 구름, 이끼. 이렇게 만든 동글동글한 덤불은 지우라는 요청을 받은 그림이다.
- 부피가 있는 물체(나무, 덤불, 풀 더미, 가구, 기계, 기둥, 등, 수레, 병, 컵 따위)를 납작한 빌보드(`RaycastSprite2D`) 한 장으로 세우기.
  빌보드는 늘 플레이어 쪽으로 돌아서 옆에서 봐도 같은 그림이고, 벽이나 유리 옆에 두면 그림 폭만큼 벽 너머로 삐져나온다.
- 이모지나 아이콘처럼 생긴 그림. 빨간 십자 하나, 초록 띠 하나처럼 기호만 남긴 그림도 여기에 든다.
- 작은 그림(폭 40픽셀 아래)에 한글 글자 쓰기. 480×270 화면에서 뭉개져 다른 글자로 읽힌다 ('음료'가 '음표'로). 글자가 꼭 필요하면 큰 판에 쓰거나, 바랜 자국만 남긴다.
- `Assets/Hyunwoo/Raycasting2D/Textures/`의 `Metal.png`, `Stone.png`, `Brick.png`, `Door.png`, `CeilingLamp.png`를 사진처럼 쓰기. 이것들은 사진이 아니라 만화풍 점 그림이다.

### 한다

- 부피가 있는 물체는 입체로 만든다.
  - 상자로 나눌 수 있는 것: `RaycastBox2D` 여러 개 (`IntroBuilder`의 `Box(...)`, 다른 빌더에서는 `LowPolyFixtures.Box(...)`).
  - 둥글거나 불규칙한 것: `RaycastMesh2D` 저폴리 메시 (`LowPolyProp`, `LowPolyPlant`).
- 텍스처는 사진을 줄여서 쓴다. 프로젝트에 있는 사진:
  - `Assets/Retro Shaders Pro/Demo/Textures/` — ambientCG 사진. 나무껍질(Bark006), 잔디(Grass001), 흙(Ground067), 모래·골판지(Ground033), 콘크리트(Concrete024), 벽돌, 나무판(Planks012), 담쟁이·사과 잎(TreeLeaves, TreeLeavesApple) 등.
  - `Assets/Hyunwoo/Raycasting2D/Textures/HospitalFurniture/` — 약품장, 사무용 책상, 드레싱 카트 따위 가구 사진.
  - `Assets/Hyunwoo/Raycasting2D/Textures/HospitalWallProps/` — 경광등, 손 씻기 포스터 따위 벽 소품 사진.
  - `Assets/Seonho/04.Sprite/Tile/` — 원선호의 벽·바닥·천장 사진(낡은 페인트 벽, 금속 패널 등). **읽어서 재료로만 쓰고, 파일은 고치지 않는다.**
  - 줄일 때는 `PixelCanvas.From`(영역 평균)이나 알파 가중 평균(`IntroBuilder.Photo`)을 쓴다. 점 샘플로 그냥 줄이면 멀리서 반짝거린다.
- 사진에 딱 맞는 물건이 없어 코드로 모양을 그려야 할 때도 겉면은 사진에서 가져온다.
  `IntroBuilder.PhotoSurface(w, h, Mat.Paint, 색, seed)`로 사진 결을 원하는 색으로 다시 칠한 판을 만들고, 그 위에 모양을 얹는다 (아래 "도구").
  경계는 외곽선 대신 `Relief`(빛은 왼쪽 위)로 턱과 홈을 주고, `Soften`으로 살짝 뭉개고, `GrimeUp`으로 아래쪽 때를 앉힌다.
- 크기는 실제 미터로 정한다. 맵 한 칸 = 2.1 m (`Mpu`), 벽 높이 = 1칸, 눈높이 = 1.05 m.
- 빌보드는 정말 납작하거나 아주 작은 것(종이, 기록물, 바닥 자국 따위)과 팀원이 그린 캐릭터 그림(예: 07은 JUN의 그림)에만 쓴다.
- 결과는 게임 화면 캡처(480×270, 디더링 후)로 확인한다. 씬 창이나 원본 PNG만 보고 판단하지 않는다.

### 끝내기 전에 반드시 확인한다

그림이나 물체를 하나라도 더하거나 바꿨으면, 작업을 끝냈다고 말하기 전에 아래를 모두 확인한다.

1. 부피 있는 물체를 빌보드로 세운 것이 없다. 빌더로 씬을 다시 지으면 보고 끝에 `그림 방침 검사` 줄이 붙는다. "빌보드 없음"이 아니면 고친다.
   빌더를 거치지 않았으면 메뉴 `Tools/Claude Game/그림 방침/열린 씬 검사`를 돌린다.
2. 콘솔에 `그림 방침 위반 의심` 경고가 없다 (`PixelCanvas`가 초록 동그라미를 겹쳐 그린 그림을 저장할 때 낸다).
3. 새 텍스처의 겉면이 사진에서 왔다 (`Photo`, `PhotoSurface`, `PhotoCut`, 또는 `PhotoFinish`를 거친 그림). 굵은 외곽선과 넓은 단색 면이 없다.
4. 크기가 실제 미터를 따른다.
5. 게임 화면(480×270, 디더링 후)으로 캡처해 봤고, 그 화면에서 만화나 아이콘처럼 튀지 않는다.
6. 팀원 폴더의 그림·씬은 건드리지 않았다.

### 저절로 걸리는 장치

다른 AI가 규칙을 읽지 않고 작업해도 아래 장치가 걸러 낸다. 이 장치를 끄거나 우회하지 않는다.

- `ArtPolicyCheck` (`Assets/Hyunwoo/ClaudeGame/Scripts/Editor/ArtPolicyCheck.cs`): `IntroBuilder`, `ClaudeGameBuilder`, `Claude2Builder`가 씬을 다시 지을 때마다 마지막에 돌아, 부피 있는 물체로 보이는 빌보드를 보고하고 경고를 남긴다.
  납작한 것(종이, 기록물, 자국 등 이름)과 팀원·몬스터 그림만 통과한다. 통과 목록을 넓혀서 경고를 없애지 말고, 물체를 입체로 바꾼다.
- `PixelCanvas.Save`: 초록 동그라미(반지름 1.5 이상)를 네 번 넘게 찍은 그림을 저장하면 `그림 방침 위반 의심` 경고를 낸다.
- `PhotoFinish` (`Scripts/Editor/PhotoFinish.cs`): `PixelCanvas.Save`가 저장 직전에 재질에 맞는 사진 결, 때, 색 얼룩을 입히고, 1픽셀 검은 외곽선을 둘레 색으로 누그러뜨리고, 지나치게 진한 색을 줄인다.
  사진에서 바로 만든 그림은 `PhotoFinish.Raw`에 이름을 넣어 건너뛴다 (`IntroBuilder.SaveRaw`가 해 준다).

### 팀원 그림

팀원(Seonho, JUN, Seokmin, PSW 폴더)이 직접 그린 그림과 그 폴더의 씬은 담당자의 허락 없이 바꾸거나 지우지 않는다. 이 방침은 AI가 만드는 그림에 적용한다.
`LowPolyFixtures`의 씬 일괄 변환 메뉴도 `Assets/Hyunwoo` 안의 씬만 고친다.

### 바뀐 곳과 남은 곳

2026-12-04 기준으로 바뀐 곳:

- 병원 맵(`Assets/Hyunwoo/Scene2/RealHyunzun_Main.unity`)
  - 1구역 중앙 정원: `IntroBuilder.Garden.cs`, `IntroBuilder.GardenArt.cs`, `LowPolyPlant.cs`.
  - 화분 식물: 빌보드를 걷어 내고 `LowPolyPlant` 입체로 바꿨다 (`IntroBuilder.MeshProps.cs`의 `PotLeaves`).
  - 둥근 소품: 천장 형광등(깨져 매달린 것 포함), 산소통·가스통, 바닥 주의 표지판, 정수기 물통, 책상 스탠드 갓, 무영등 갓은 `LowPolyProp` 저폴리 메시다. 정수기 몸통, 옷걸이와 가운, 키·체중계는 상자로 나눴다.
  - 책상 위 물건: 머그잔, 꽃병(마른 잎), 비커·플라스크·약병은 `LowPolyProp` 원통이고, 현미경과 시험관 꽂이는 상자로 나눴다 (`IntroBuilder.Furniture.cs`의 `DeskThings`). 빌보드 도우미(`Standee`, `Standing`)는 지웠다.
  - 사진 앞면: 진열장, 철제 비품함, 책상 서랍과 옆판은 `HospitalFurniture` 사진을 줄여 쓴다 (`IntroBuilder.PhotoFronts.cs`).
  - 사진 결로 다시 그린 소품 (`IntroBuilder.PhotoKit.cs`): 응급 카트, 의료폐기물 통, 소화기함, 자동심장충격기함, 구급함, 자판기, 맨 철문(`door_metal`), 뒷문·방화문, 경광등과 손 씻기 포스터(사진), 액자 사진 셋(호수, 꽃, 직원 단체 사진).
  - 처치실·화장실 벽: 콘크리트 사진 결을 깐 바랜 흰 타일(`wall_tile`, `TileWall()`).
  - 2구역(검사·처치부, `IntroBuilder.Zone2*.cs`)은 처음부터 이 방침으로 지었다.
- JUN의 `Assets/JUN/Scene/RealHyunzun_Main.unity` 2구역(검사·처치부): 2026-12-06에 `Docs/ZonePlan/plans/1-2구역.txt` 평면대로 새로 지었다 (`IntroBuilder.NewZone2*.cs`, 메뉴 `Tools/Claude Game/2구역 새로 짓기 (JUN Main · ZonePlan)`). 처음부터 이 방침으로 지었고, 문표는 `PhotoSurface` 판 위에 썼다. 이 씬의 다른 구역은 손대지 않았다.
  2026-12-07에 바뀐 평면(제어실·격리실·안치실·화장로실·수술실 셋 등 23곳)대로 다시 지었다. 제어실 앞은 고정 철창, 기록물 없음, 화장로는 `PhotoSurface` 금속 판 상자다 (인수인계 `Docs/Handoff/2026-12-07_zone2-zoneplan.md`).
- 같은 JUN 씬 2026-12-07 다듬기 (`IntroBuilder.JunPolishPass.cs`, 메뉴 `Tools/Claude Game/12-07 다듬기 (JUN Main)`, 인수인계 `Docs/Handoff/2026-12-07_polish-pass.md`): 벽 그림이던 소화전함·소화기함·자동심장충격기함을 깊이 있는 상자로, 쓰레기통 그림 상자를 원통 쓰레기통으로, 걸레 양동이를 입체로 바꿨다. 보행 거울은 늑목 상자로 바꿨다. 새 겉면은 모두 `PhotoSurface`다. 벽 타일이 방 안에서 섞이던 것은 `RaycastWallFaceSkin2D`(면마다 그림)로 맞췄다.
- 옛 씬: `RealHyunzun_Claude`, `RealHyunzun_Claude 2`와 `Assets/Hyunwoo`의 다른 씬(`RealHyunzun`, `_GPT`, `_Mission`, `_Main_IronGrate`, 시험 씬)에 있던 천장등·깨진 등·무영등·드레싱 카트·화분 빌보드를 `LowPolyFixtures`로 입체로 바꿨다.
  빌더(`ClaudeGameBuilder.Level`, `Claude2Builder.Kit`, `Claude2Builder.RoomsNorth`)도 처음부터 입체를 만든다.
- 발전기 계기판, 밸브 손잡이, 드럼통, 기름통, 휠체어 바퀴, 차단기 레버, 자판기 앞·옆면(`Textures/Props`)은 `IntroBuilder.PropPhotoArt()`가 사진 결로 그린다. `Claude2Builder`도 이 함수를 부른다.

아직 남은 곳 (손대는 김에 바꾼다):

- 납작한 판 그림(안내판, 층 표시, 키패드, 차단기 판, 게시판, 피 자국 따위)은 아직 코드로 모양을 칠하고 `PhotoFinish`만 거친다 (`IntroBuilder.FurnishArt.cs`, `IntroBuilder.Art.cs`, `IntroBuilder.HospitalArt.cs`, `ClaudeGameBuilder.Textures.cs`, `Claude2Builder.Art.cs`).
  다시 그릴 일이 있으면 `PhotoSurface` 판 위에 그린다.
- 병실 침대는 Seokmin의 것이라 바꾸지 않았다. 벽·바닥 대부분은 원선호의 사진 텍스처다.
- JUN의 씬(`Assets/JUN/Scene/`의 `RealHyunzun_Main 1·2`, `RealHyunzun`, `Hyunzun`, `Hyunzun 1`)에는 옛 빌보드(`plant.png`, `lamp_broken.png`, `CeilingLamp.png`)가 남아 있다. 담당자의 허락 없이 고치지 않으므로 그림 파일도 지우지 않는다.

### 도구

- `LowPolyPlant` (`Scripts/LowPolyPlant.cs`): 나무, 덤불, 풀, 화분 잎. `radius`(바닥 넓이)와 `height` 안으로 꼭짓점이 잘린다.
- `LowPolyProp` (`Scripts/LowPolyProp.cs`): 천장등(`CeilingLight`), 원통(`Cylinder`, 어깨와 목 포함), 세운 A자 판(`AFrame`), 갓(`Shade`). 크기는 미터로 적고, 텍스처는 네 칸 아틀라스(왼쪽 아래 몸통, 오른쪽 아래 뚜껑, 왼쪽 위 앞면, 오른쪽 위 테두리)다.
- `LowPolyFixtures` (`Scripts/Editor/LowPolyFixtures.cs`): 어느 빌더에서나 쓰는 입체 소품.
  - `Mesh(go, 텍스처, 종류, 크기m, 높이m, ...)`: `LowPolyProp` 메시를 붙인다. `IntroBuilder.MeshProp(...)`도 이것을 부른다.
  - `CeilingLight(go, broken)`, `SurgicalLamp(g, lit)`, `DressingTrolley(g)`, `Box(부모, 이름, 중심, 너비·길이·높이m, ...)`.
  - 메뉴 `Tools/Claude Game/그림 방침/...`: 열린 씬이나 `Assets/Hyunwoo`의 씬 전부에서 옛 빌보드(천장등, 깨진 등, 무영등, 드레싱 카트, 화분)를 입체로 바꾼다. 씬을 하나씩 따로 열어 NavMesh 참조가 끊기지 않게 한다.
- `IntroBuilder.PhotoKit.cs`: 사진 결 그림 도구.
  - `PhotoSurface(w, h, Mat, 색, seed, contrast, hue)`: 재질(`Paint`, `Metal`, `Plastic`, `Ceramic`, `Wood`, `Rubber`, `Card`) 사진의 한 부분을 줄여, 평균 색이 원하는 색이 되게 다시 칠한다. 사진의 밝기 결과 얼룩은 남는다.
  - `PhotoRect`, `ShadeRect`, `Relief`(외곽선 대신 턱·홈), `Soften`, `GrimeUp`(아래쪽 때), `CylinderShade`, `PrintFade`(바랜 인화지), `PhotoCut`(사진에서 물건만 잘라 냄), `SaveRaw`.
- `IntroBuilder.Photo(path, w, h, ...)`: 사진의 한 부분을 알파 가중 평균으로 줄인다. 가구 앞면은 `PhotoFront(...)`를 본다.
- `PhotoFinish.Apply(canvas, Finish.Wood, "이름")`: 코드로 그린 그림에 재질(Paint, Wood, Fabric, Card, Plastic, Paper)별 사진 결을 입힌다. `Save`가 이름으로 재질을 짐작해 자동으로 부르므로 보통은 직접 부를 일이 없다.
