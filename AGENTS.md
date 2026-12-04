# AI 작업 규칙 (BisangTeamProject2)

이 프로젝트에서 일하는 모든 AI(Claude, Codex, Cursor, Copilot, Gemini 등)가 지켜야 할 규칙이다.
`CLAUDE.md`, `GEMINI.md`, `.github/copilot-instructions.md`는 이 파일을 가리킨다. 규칙을 고칠 때는 이 파일을 고친다.

## 그림 방침: 실사 로우폴리 (가장 중요, 예외 없음)

2026-12-04에 정한 이 게임의 그림체다. **모든 그림은 실사 로우폴리로 통일한다.**
새로 만드는 그림과 물체는 처음부터 이 방침을 따르고, 옛 그림을 고칠 일이 생기면 그 김에 이 방침으로 바꾼다.
작업을 빨리 끝내려고 만화풍이나 대충 칠한 그림으로 돌아가지 않는다.

### 실사 로우폴리란

- **모양**: 면 수가 적은 입체. 실제 물건의 비율과 크기(미터)를 따른다. 면이 각져 보이는 것은 괜찮다.
- **겉면**: 사진에서 온 텍스처. 실제 재질의 색, 결, 때, 얼룩이 보인다. 해상도는 낮게(1 m에 대략 32~128픽셀) 두고 점 필터(Point) 그대로 쓴다.
- **느낌**: 1990년대 말~2000년대 초의 실사풍 3D 호러 게임. 게임 화면은 480×270으로 줄고 디더링되므로, 그 화면에서 자연스러워야 한다.

### 하지 않는다

- 만화·카툰풍: 굵은 외곽선, 한 가지 색으로 칠한 넓은 면, 지나치게 진한 색, 귀엽거나 단순하게 줄인 비율.
- 단색 동그라미(`PixelCanvas.Disc`)를 겹쳐 만든 잎, 덤불, 나무, 구름, 이끼. 이렇게 만든 동글동글한 덤불은 지우라는 요청을 받은 그림이다.
- 부피가 있는 물체(나무, 덤불, 풀 더미, 가구, 기계, 기둥, 등 따위)를 납작한 빌보드(`RaycastSprite2D`) 한 장으로 세우기.
  빌보드는 늘 플레이어 쪽으로 돌아서 옆에서 봐도 같은 그림이고, 벽이나 유리 옆에 두면 그림 폭만큼 벽 너머로 삐져나온다.
- 이모지나 아이콘처럼 생긴 그림.

### 한다

- 부피가 있는 물체는 입체로 만든다.
  - 상자로 나눌 수 있는 것: `RaycastBox2D` 여러 개 (`IntroBuilder`의 `Box(...)`).
  - 둥글거나 불규칙한 것: `RaycastMesh2D` 저폴리 메시. 예: `Assets/Hyunwoo/ClaudeGame/Scripts/LowPolyPlant.cs` (나무, 덤불, 풀).
- 텍스처는 사진을 줄여서 쓴다. 프로젝트에 이미 있는 사진 텍스처:
  - `Assets/Retro Shaders Pro/Demo/Textures/` — 나무껍질(Bark006), 잔디(Grass001), 흙(Ground067), 콘크리트(Concrete024), 벽돌, 나무판, 담쟁이 잎(TreeLeaves) 등
  - `Assets/Hyunwoo/Raycasting2D/Textures/` — Metal, Stone, Brick 등
  - 줄일 때는 `PixelCanvas.From`(영역 평균)이나 알파 가중 평균(`IntroBuilder.Photo`)을 쓴다. 점 샘플로 그냥 줄이면 멀리서 반짝거린다.
- 사진이 없어 코드로 그려야 할 때도 사진처럼 그린다: 채도를 낮춘 실제 색, 자잘한 노이즈와 결, 아래쪽 그늘, 때와 얼룩. 외곽선은 넣지 않는다.
- 크기는 실제 미터로 정한다. 맵 한 칸 = 2.1 m (`Mpu`), 벽 높이 = 1칸, 눈높이 = 1.05 m.
- 빌보드는 정말 납작하거나 아주 작은 것(종이, 기록물, 바닥 자국 따위)과 팀원이 그린 캐릭터 그림(예: 07은 JUN의 그림)에만 쓴다.
- 결과는 게임 화면 캡처(480×270, 디더링 후)로 확인한다. 씬 창이나 원본 PNG만 보고 판단하지 않는다.

### 팀원 그림

팀원(Seonho, JUN, Seokmin, PSW 폴더)이 직접 그린 그림은 담당자의 허락 없이 바꾸거나 지우지 않는다. 이 방침은 AI가 만드는 그림에 적용한다.

### 아직 바뀌지 않은 곳

2026-12-04 기준으로 `Assets/Hyunwoo/Scene2/RealHyunzun_Main.unity`(병원 맵)에서 바뀐 곳:

- 1구역 중앙 정원: `IntroBuilder.Garden.cs`, `IntroBuilder.GardenArt.cs`, `LowPolyPlant.cs`.
- 화분 식물(병원 전체): 빌보드를 걷어 내고 `LowPolyPlant` 입체로 바꿨다 (`IntroBuilder.MeshProps.cs`의 `PotLeaves`).
- 둥근 소품: 천장 형광등(깨져 매달린 것 포함), 산소통·가스통, 바닥 주의 표지판, 정수기 물통, 책상 스탠드 갓은 `LowPolyProp`(`Assets/Hyunwoo/ClaudeGame/Scripts/LowPolyProp.cs`) 저폴리 메시다. 정수기 몸통, 옷걸이와 가운, 키·체중계는 `RaycastBox2D` 상자로 나눴다.
- 사진 앞면: 진열장, 철제 비품함, 책상 서랍과 옆판은 `HospitalFurniture` 사진(약품장, 사무용 책상)을 줄여 쓴다 (`IntroBuilder.PhotoFronts.cs`).
- 처치실·화장실 벽: 검은 줄눈 타일(`wall_morgue`) 대신 콘크리트 사진 결을 깐 바랜 흰 타일(`wall_tile`, `TileWall()`)을 쓴다. 화장실 칸막이도 같은 타일이다.
- 코드로 칠한 소품 그림 전체: `PixelCanvas.Save`가 저장 직전에 `PhotoFinish`(`Scripts/Editor/PhotoFinish.cs`)로 재질에 맞는 사진 결, 때, 색 얼룩을 입힌다 (`Textures/Props`, `Intro/Textures`). 사진에서 바로 만든 그림은 `PhotoFinish.Raw`에 이름을 넣어 건너뛴다.
- 2구역(검사·처치부, `IntroBuilder.Zone2*.cs`)은 처음부터 이 방침으로 지었다. MRI·CT·멸균기·보일러·서가·수술등 같은 장비와 가구는 상자(`Box`, `Block`)와 `LowPolyProp` 메시이고, 그림은 `IntroBuilder.Zone2Art.cs`가 그려 `PhotoFinish`를 거친다. 빌보드나 벽 그림은 안내판, 기록물, 바닥 자국처럼 납작한 것에만 썼다.

아직 남은 곳 (손대는 김에 바꾼다):

- 코드로 칠한 그림의 바탕 모양 자체는 여전히 `IntroBuilder.FurnishArt.cs`, `IntroBuilder.Art.cs`, `IntroBuilder.HospitalArt.cs`, `ClaudeGameBuilder.Textures.cs`에 있다. 사진 마감이 덮어 주지만, 새로 그릴 때는 사진을 줄여 쓰는 쪽을 먼저 찾는다.
- 책상 위 작은 빌보드(머그잔, 꽃병, 현미경, 시험관 따위)는 작은 물건이라 그대로 두었다.
- 병실 침대는 Seokmin의 것이라 바꾸지 않았다. 벽·바닥 대부분은 원선호의 사진 텍스처다.
- 다른 씬(`ClaudeGameBuilder.Level`, `Claude2`)의 천장등은 아직 `CeilingLamp.png` 빌보드다.
- `Intro/Textures/plant.png`, `lamp_broken.png`은 그리는 코드를 지웠지만 JUN의 씬(`Assets/JUN/Scene/RealHyunzun_Main 1·2.unity`)과 `RealHyunzun_Main_IronGrate.unity`가 쓰고 있어서 파일만 남겨 두었다.

### 새 소품을 만들 때 쓰는 도구

- `LowPolyPlant`: 나무, 덤불, 풀, 화분 잎. `radius`(바닥 넓이)와 `height` 안으로 꼭짓점이 잘린다.
- `LowPolyProp`: 천장등(`CeilingLight`), 원통(`Cylinder`, 어깨와 목 포함), 세운 A자 판(`AFrame`), 갓(`Shade`). 크기는 미터로 적고, 텍스처는 네 칸 아틀라스(몸통, 뚜껑, 앞면, 테두리)다. 빌더에서는 `IntroBuilder.MeshProp(...)`으로 붙인다.
- `IntroBuilder.Photo(path, w, h, ...)`: 사진의 한 부분을 알파 가중 평균으로 줄인다. 가구 앞면은 `PhotoFront(...)`를 본다.
- `PhotoFinish.Apply(canvas, Finish.Wood, "이름")`: 코드로 그린 그림에 재질(Paint, Wood, Fabric, Card, Plastic, Paper)별 사진 결을 입힌다. `Save`가 이름으로 재질을 짐작해 자동으로 부르므로 보통은 직접 부를 일이 없다.
