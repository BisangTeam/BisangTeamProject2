# JUN 메인 씬 미사용 스크립트와 씬 목록

2026년 12월 7일 `Hyunwoo` 브랜치의 작업 폴더에 저장된 [Assets/JUN/Scene/RealHyunzun_Main.unity](<../Assets/JUN/Scene/RealHyunzun_Main.unity>) 기준이다. 커밋 전 수정분을 포함했다. 빌드 설정에 활성화된 씬은 이 파일 하나다. [빌드 설정](<../ProjectSettings/EditorBuildSettings.asset>)

팀 런타임 스크립트 195개 중 **35개**에서 이 씬으로부터 이어지는 참조를 찾지 못했다. `Assets`에 있는 씬 39개 중 **38개**는 현재 게임 진행에서 열리지 않는다.

## 팀 런타임 스크립트 35개

폴더별 수는 Hyunwoo 19개, PSW 5개, Seokmin 4개, Seonho 7개다. JUN의 괴물·화면 효과 등 팀 런타임 코드에서는 후보가 0개다. JUN 폴더에 포함된 QuickDither는 아래 외부 코드 표에서 확인할 수 있다.

**다른 씬·에셋·C#에서도 직접 참조를 찾지 못한 9개**는 `FuelDrum.cs`, `Generator.cs`, `ItemPickup.cs`, `Keypad.cs`, `MorgueDrawer.cs`, `OutputUnlock.cs`, `Stairs.cs`, `Valve.cs`, `WallBumpMovement.cs`다. 나머지 26개는 다른 씬, 데이터 또는 에디터 코드 중 한 곳 이상에서 참조 흔적이 있다.

### `Assets/Hyunwoo/ClaudeGame/Scripts` (11개)

| 스크립트 | 기능 | 다른 사용처 예시 |
| --- | --- | --- |
| [FuelDrum.cs](<../Assets/Hyunwoo/ClaudeGame/Scripts/FuelDrum.cs>) | 드럼에서 경유 받기 | 다른 씬·에셋·C#에서 직접 참조 미검출 |
| [Generator.cs](<../Assets/Hyunwoo/ClaudeGame/Scripts/Generator.cs>) | 연료를 사용하는 발전기 상호작용 | 다른 씬·에셋·C#에서 직접 참조 미검출 |
| [HorrorGrateImpact.cs](<../Assets/Hyunwoo/ClaudeGame/Scripts/HorrorGrateImpact.cs>) | 철창을 휘게 하는 공포 연출 | `Hyunwoo/Scene2/RealHyunzun_Main_Horror.unity` 외 1개 씬 / 에디터 [HorrorGrateSetup.cs](<../Assets/Hyunwoo/ClaudeGame/Scripts/Editor/Intro/HorrorGrateSetup.cs>) |
| [ItemPickup.cs](<../Assets/Hyunwoo/ClaudeGame/Scripts/ItemPickup.cs>) | 상호작용으로 물품 획득 | 다른 씬·에셋·C#에서 직접 참조 미검출 |
| [Keypad.cs](<../Assets/Hyunwoo/ClaudeGame/Scripts/Keypad.cs>) | 비밀번호 입력 상호작용 | 다른 씬·에셋·C#에서 직접 참조 미검출 |
| [MissionZonePrompt.cs](<../Assets/Hyunwoo/ClaudeGame/Scripts/MissionZonePrompt.cs>) | 임무 트리거의 상호작용 안내 | 에디터 [ClaudeGameBuilder.Rooms.cs](<../Assets/Hyunwoo/ClaudeGame/Scripts/Editor/ClaudeGameBuilder.Rooms.cs>) |
| [MorgueDrawer.cs](<../Assets/Hyunwoo/ClaudeGame/Scripts/MorgueDrawer.cs>) | 안치실 서랍 열기·닫기 | 다른 씬·에셋·C#에서 직접 참조 미검출 |
| [OutputUnlock.cs](<../Assets/Hyunwoo/ClaudeGame/Scripts/OutputUnlock.cs>) | 이동·시야·혈류 출력 제한 해제 | 다른 씬·에셋·C#에서 직접 참조 미검출 |
| [Stairs.cs](<../Assets/Hyunwoo/ClaudeGame/Scripts/Stairs.cs>) | 계단 진입 후 지정 지점으로 이동 | 다른 씬·에셋·C#에서 직접 참조 미검출 |
| [SteamVeil.cs](<../Assets/Hyunwoo/ClaudeGame/Scripts/SteamVeil.cs>) | 증기 연출 | `Hyunwoo/Scene2/RealHyunzun_Main.unity` / 에디터 [IntroBuilder.Zone2Deep.cs](<../Assets/Hyunwoo/ClaudeGame/Scripts/Editor/Intro/IntroBuilder.Zone2Deep.cs>) |
| [Valve.cs](<../Assets/Hyunwoo/ClaudeGame/Scripts/Valve.cs>) | 밸브 열기 | 다른 씬·에셋·C#에서 직접 참조 미검출 |

### `Assets/Hyunwoo/_Scripts/Save` (6개)

| 스크립트 | 기능 | 다른 사용처 예시 |
| --- | --- | --- |
| [CheckpointDevice.cs](<../Assets/Hyunwoo/_Scripts/Save/CheckpointDevice.cs>) | 저장할 장치의 사용 상태와 문 상태 | `Hyunwoo/Scene2/RealHyunzun.unity` 외 6개 씬 |
| [CheckpointFile.cs](<../Assets/Hyunwoo/_Scripts/Save/CheckpointFile.cs>) | 체크포인트 파일 읽기·쓰기 | 에디터 [MissionManagerEditor.cs](<../Assets/PSW/Quest/Editor/MissionManagerEditor.cs>) / 코드 [CheckpointLaunch.cs](<../Assets/Hyunwoo/_Scripts/Save/CheckpointLaunch.cs>), [CheckpointSave.cs](<../Assets/Hyunwoo/_Scripts/Save/CheckpointSave.cs>) |
| [CheckpointLaunch.cs](<../Assets/Hyunwoo/_Scripts/Save/CheckpointLaunch.cs>) | 저장 경로나 첫 씬으로 이동 | `Scenes/SampleScene.unity` |
| [CheckpointPoint.cs](<../Assets/Hyunwoo/_Scripts/Save/CheckpointPoint.cs>) | 저장 지점 진입·이탈 감지 | `Hyunwoo/Scene2/RealHyunzun.unity` 외 6개 씬 |
| [CheckpointSave.cs](<../Assets/Hyunwoo/_Scripts/Save/CheckpointSave.cs>) | 플레이어와 장치 상태 저장·복원 | `Hyunwoo/Scene2/RealHyunzun.unity` 외 6개 씬 / 에디터 [ClaudeGameBuilder.Level.cs](<../Assets/Hyunwoo/ClaudeGame/Scripts/Editor/ClaudeGameBuilder.Level.cs>) |
| [CheckpointShortcut2D.cs](<../Assets/Hyunwoo/_Scripts/Save/CheckpointShortcut2D.cs>) | 저장 장치와 연결한 지름길 이동 | `Hyunwoo/Scene2/RealHyunzun.unity` 외 6개 씬 |

### `Assets/Hyunwoo/_Scripts/Write` (1개)

| 스크립트 | 기능 | 다른 사용처 예시 |
| --- | --- | --- |
| [UpPaper.cs](<../Assets/Hyunwoo/_Scripts/Write/UpPaper.cs>) | 종이가 위로 올라가는 트윈 | `Hyunwoo/Scene3/New Scene.unity` |

### `Assets/Hyunwoo/UI` (1개)

| 스크립트 | 기능 | 다른 사용처 예시 |
| --- | --- | --- |
| [GaugeSlider.cs](<../Assets/Hyunwoo/UI/GaugeSlider.cs>) | 장기 수치를 슬라이더에 표시 | `PSW/Mission/Example/MissionDemo.unity` 외 2개 씬 |

### `Assets/PSW/Mission` (3개)

| 스크립트 | 기능 | 다른 사용처 예시 |
| --- | --- | --- |
| [MissionTrigger2D.cs](<../Assets/PSW/Mission/MissionTrigger2D.cs>) | 구역 진입·상호작용을 임무에 전달 | `Hyunwoo/Scene2/RealHyunzun_Mission.unity` 외 1개 씬 / 에디터 [MissionManagerEditor.cs](<../Assets/PSW/Quest/Editor/MissionManagerEditor.cs>) |
| [MonsterDirector2D.cs](<../Assets/PSW/Mission/MonsterDirector2D.cs>) | 임무에 지정한 괴물 행동 재생 | `Hyunwoo/Scene2/RealHyunzun_Mission.unity` 외 1개 씬 |
| [StoryMissionSO.cs](<../Assets/PSW/Mission/StoryMissionSO.cs>) | 괴물 행동을 담는 임무 데이터 | `Hyunwoo/Scene2/RealHyunzun_Mission.unity` 외 1개 씬 / [N1_Glimpse.asset](<../Assets/Hyunwoo/ClaudeGame/Claude2/Missions/N1_Glimpse.asset>) 외 5개 에셋 / 에디터 [ClaudeGameBuilder.Records.cs](<../Assets/Hyunwoo/ClaudeGame/Scripts/Editor/ClaudeGameBuilder.Records.cs>) |

### `Assets/PSW/Quest` (1개)

| 스크립트 | 기능 | 다른 사용처 예시 |
| --- | --- | --- |
| [MissionTestUI.cs](<../Assets/PSW/Quest/MissionTestUI.cs>) | 버튼으로 임무 이벤트 시험 | `PSW/dd.unity` |

### `Assets/PSW/script` (1개)

| 스크립트 | 기능 | 다른 사용처 예시 |
| --- | --- | --- |
| [OneUsePassageExit2D.cs](<../Assets/PSW/script/OneUsePassageExit2D.cs>) | 한 번 통과한 출입구 처리 | `Hyunwoo/Scene2/HyunwooTestScene2.unity` |

### `Assets/Seokmin/Scipts` (4개)

| 스크립트 | 기능 | 다른 사용처 예시 |
| --- | --- | --- |
| [RaycastSteelDeskBuilder2D.cs](<../Assets/Seokmin/Scipts/RaycastSteelDeskBuilder2D.cs>) | 철제 책상 조립 | `Seokmin/Scenes/RealHyunzun.unity` |
| [RaycastSurgeryTableBuilder2D.cs](<../Assets/Seokmin/Scipts/RaycastSurgeryTableBuilder2D.cs>) | 수술대 조립 | `Seokmin/Scenes/RealHyunzun.unity` |
| [WallBumpFeedback.cs](<../Assets/Seokmin/Scipts/WallBumpFeedback.cs>) | 벽 충돌 이벤트를 구독하는 추상 클래스 | `Seokmin/Scenes/HyunwooTestScene2.unity` |
| [WallBumpMovement.cs](<../Assets/Seokmin/Scipts/WallBumpMovement.cs>) | 벽 충돌 시 화면 기준점 흔들기 | 다른 씬·에셋·C#에서 직접 참조 미검출 |

### `Assets/Seonho/01.Scripts` (7개)

| 스크립트 | 기능 | 다른 사용처 예시 |
| --- | --- | --- |
| [Document/Document.cs](<../Assets/Seonho/01.Scripts/Document/Document.cs>) | 문서 데이터의 제목·본문·삽화 표시 | `Seonho/00.Scene/Report.unity` |
| [Document/DocumentView.cs](<../Assets/Seonho/01.Scripts/Document/DocumentView.cs>) | 기록물 표시 연출 | `Seonho/00.Scene/Report.unity` |
| [Eye/Eye.cs](<../Assets/Seonho/01.Scripts/Eye/Eye.cs>) | 눈 게이지와 시선 동작 실험 | `Seonho/00.Scene/HeartChecker.unity` / [Eye.prefab](<../Assets/Seonho/02.Prefab/Eye.prefab>) 외 1개 에셋 |
| [Heart/HeartChange.cs](<../Assets/Seonho/01.Scripts/Heart/HeartChange.cs>) | 심장 크기 변화 연출 | `Seonho/00.Scene/HeartChecker.unity` / [Heart.prefab](<../Assets/Seonho/02.Prefab/Heart.prefab>) |
| [HeartRate/HeartRate.cs](<../Assets/Seonho/01.Scripts/HeartRate/HeartRate.cs>) | 심전도 선의 점을 순서대로 움직임 | `Seonho/00.Scene/HeartChecker.unity` |
| [HeartRate/HeartRateManager.cs](<../Assets/Seonho/01.Scripts/HeartRate/HeartRateManager.cs>) | 심전도 선과 박동 파형의 재생 순서 제어 | `Seonho/00.Scene/HeartChecker.unity` |
| [HeartRate/HeartRateWave.cs](<../Assets/Seonho/01.Scripts/HeartRate/HeartRateWave.cs>) | 심전도 파형 그리기 | `Seonho/00.Scene/HeartChecker.unity` |

## 이름이 비슷해도 메인 씬에서 쓰이는 파일

| 기능 | 메인 씬에서 확인한 연결 |
| --- | --- |
| 체크포인트 | `MonsterCapture.MoveToCheckpoint()`가 `IntroDirector.Checkpoint`를 읽어 잡힌 플레이어를 복귀시킨다. `PlayerInventory.cs`는 `CheckpointData.cs`에 선언된 `ItemQuantity`를 사용한다. |
| 비밀번호 | `NumberPad.cs`와 `NumberPadSpot.cs`가 씬에 붙어 있다. `NumberPad.cs`가 `Resources/NumberPadView.prefab`을 불러온다. |
| 걷기·벽 충돌 | `WalkFeedback.cs`가 메인 씬에 붙어 있고 `PlayBump()` 안에 화면 연출이 있다. 위 목록에 있는 파일은 별도 이벤트 구독자인 `WallBumpFeedback.cs`와 그 자식 `WallBumpMovement.cs`다. |
| 괴물 AI·1인칭 렌더링 | `MonsterFSM.cs`는 `MonsterFSM.Path.cs` 등과 한 클래스를 구성하고 상태 객체를 만든다. `RaycastRenderer2D.cs`가 `RaycastWallRenderer2D.cs`를 사용한다. |
| 기록물 | `RaycastDocumentReader.cs`에서 `RecordReaderPanel.prefab`을 불러올 수 있다. 프리팹에 연결된 스크립트도 참조에 포함했다. |

## 현재 게임에서 열리지 않는 씬 38개

폴더와 파일명을 이어 붙이면 정확한 경로가 된다. 환풍구의 `Vent walls …`는 `VentNetwork.cs`가 실행 중에 생성하는 물리 씬이므로 저장된 `.unity` 파일 수에는 들어가지 않는다.

| 폴더 | 개수 | 씬 파일명 | 확인할 용도 |
| --- | --- | --- | --- |
| `Assets/Hyunwoo/Raycasting2D/Scenes` | 2 | `Raycasting2D.unity`, `RaycastingEnvironmentDemo.unity` | 레이캐스팅 검증·데모 |
| `Assets/Hyunwoo/Scene` | 1 | `HyunwooTestScene.unity` | 이동·씬 테스트 |
| `Assets/Hyunwoo/Scene2` | 8 | `HyunwooTestScene2.unity`, `Hyunzun2.unity`, `RealHyunzun_GPT.unity`, `RealHyunzun_Main_Horror.unity`, `RealHyunzun_Main.unity`, `RealHyunzun_Mission.unity`, `RealHyunzun.unity`, `TestMap.unity` | 맵 작업본·미션·테스트 |
| `Assets/Hyunwoo/Scene3` | 1 | `New Scene.unity` | 종이 이동 스크립트가 붙은 씬 |
| `Assets/JUN/DideringShader/QuickDither-main/Pipelines/URP/ExampleScene` | 1 | `ExampleSceneURP.unity` | QuickDither 예제 |
| `Assets/JUN/Scene` | 5 | `HyunwooTestScene2.unity`, `Hyunzun 1.unity`, `Hyunzun.unity`, `RealHyunzun_NewMap.unity`, `RealHyunzun.unity` | JUN의 다른 맵·시험 씬 |
| `Assets/PSW/Mission/Example` | 1 | `MissionDemo.unity` | 임무 데모 |
| `Assets/PSW` | 1 | `dd.unity` | 임무 UI 시험 |
| `Assets/Retro Shaders Pro/Demo/Scenes` | 3 | `Bilinear3Demo.unity`, `CityDemo.unity`, `OutdoorDemo.unity` | 외부 셰이더 데모 |
| `Assets/Scenes` | 1 | `SampleScene.unity` | 프로젝트 샘플 씬 |
| `Assets/Seokmin/Scenes` | 4 | `HyunwooTestScene2 1.unity`, `HyunwooTestScene2.unity`, `RealHyunzun.unity`, `UITest.unity` | 맵·UI 작업 씬 |
| `Assets/Seonho/00.Scene` | 4 | `CtrlCV.unity`, `HeartChecker.unity`, `Report.unity`, `SpaceSound.unity` | 심박·기록물·소리 등 시험 씬 |
| `Assets/Settings/Scenes` | 1 | `URP2DSceneTemplate.unity` | Lit2DSceneTemplate에서 참조 |
| `Assets/_Recovery` | 5 | `0 (1).unity`, `0 (2).unity`, `0 (3).unity`, `0 (4).unity`, `0.unity` | Unity 복구본 |

**동명 씬** `Assets/Hyunwoo/Scene2/RealHyunzun_Main.unity`는 `IntroBuilder`의 도입부 재생성 메뉴가 여는 작업본이다. `RealHyunzun_Main_Horror.unity`는 공포 연출 미리보기 도구가 연다. JUN 메인 씬용 2구역 메뉴는 `IntroBuilder.NewZone2.cs`에서 JUN 경로를 직접 지정한다.

## 참조가 확인되지 않은 외부·샘플 런타임 스크립트 27개

아래 수는 각 패키지 안의 개별 C# 파일 기준이다. `DOTween`과 `NavMeshPlus`의 다른 파일들은 메인 씬에서 참조된다. `CRTSettings.cs`도 프로젝트 볼륨 설정에서 참조된다.

| 폴더 | 개수 | 파일명 |
| --- | --- | --- |
| `Assets/JUN/DideringShader/QuickDither-main` | 3 | `BitPalette.cs`, `PaletteTextureGenerator.cs`, `TexturePalette.cs` |
| `Assets/Plugins/Demigiant/DOTween/Modules` | 3 | `DOTweenModuleAudio.cs`, `DOTweenModuleSprite.cs`, `DOTweenModuleUnityVersion.cs` |
| `Assets/Retro Shaders Pro/Demo/Scripts` | 7 | `GooseFlight.cs`, `Hover.cs`, `MouseLook.cs`, `PlayerController.cs`, `RandomSway.cs`, `River.cs`, `Rotate.cs` |
| `Assets/Retro Shaders Pro/Scripts` | 1 | `FramerateLimiter.cs` |
| `Assets/Retro Shaders Pro/Scripts/Shaders` | 1 | `CRTEffect.cs` |
| `Assets/Retro Shaders Pro/Scripts/Shaders/Utility` | 1 | `RetroShaderUtility.cs` |
| `Assets/Seonho/NavMeshPlus-master/NavMeshPlus-master/NavMeshComponents/Scripts` | 10 | `AgentOverride2d.cs`, `AgentRotate2d.cs`, `AgentRotateSmooth2d.cs`, `CollectSourcesCache2d.cs`, `CollectTilemapSourcesCache2d.cs`, `NavMeshLink.cs`, `RootSources2d.cs`, `RotateAgentInstantly.cs`, `RotateAgentSmoothly.cs`, `WorldBounds2d.cs` |
| `Assets/TutorialInfo/Scripts` | 1 | `Readme.cs` |

별도로 `DOTweenModuleEPOOutline.cs`와 `DOTweenModuleUIToolkit.cs` 2개는 현재 정의된 컴파일 기호에서 구현이 꺼져 있다.

## 에디터·빌드 작업에 쓰는 스크립트 105개

이 파일들은 에디터 폴더 또는 `UNITY_EDITOR` 조건 안에 있다. `LowPolyGeometryBake.cs`와 `PictureFrame.Artwork.cs`는 빌드 중 씬을 처리한다. `ArtPolicyCheck.cs`는 그림 방침을 검사하고, `IntroBuilder.NewZone2.cs`는 JUN 메인 씬의 2구역을 다시 만든다.

| 폴더 | 개수 | 파일명 |
| --- | --- | --- |
| `Assets/Editor/ClauBridge` | 1 | `ClauBridge.cs` |
| `Assets/Hyunwoo/ClaudeGame/Scripts` | 1 | `PictureFrame.Artwork.cs` |
| `Assets/Hyunwoo/ClaudeGame/Scripts/Editor` | 15 | `ArtPolicyCheck.cs`, `ClaudeGameBuilder.cs`, `ClaudeGameBuilder.Level.cs`, `ClaudeGameBuilder.Map.cs`, `ClaudeGameBuilder.Records.cs`, `ClaudeGameBuilder.Rooms.cs`, `ClaudeGameBuilder.Textures.cs`, `HangulText.cs`, `LowPolyFixtures.cs`, `LowPolyGeometryBake.cs`, `PhotoFinish.cs`, `PixelCanvas.cs`, `ScenePreviewSprites.cs`, `TuneDrawer.cs`, `VentScenePreview.cs` |
| `Assets/Hyunwoo/ClaudeGame/Scripts/Editor/Intro` | 59 | `HorrorCctvSetup.cs`, `HorrorGrateSetup.cs`, `HorrorPreviewBuilder.cs`, `HorrorPreviewShortcuts.cs`, `HorrorScreenSetup.cs`, `IntroBuilder.Art.cs`, `IntroBuilder.BrainMap.cs`, `IntroBuilder.Cctv.cs`, `IntroBuilder.cs`, `IntroBuilder.FurnishArt.cs`, `IntroBuilder.Furniture.cs`, `IntroBuilder.Garden.cs`, `IntroBuilder.GardenArt.cs`, `IntroBuilder.Gimmicks.cs`, `IntroBuilder.Hall.cs`, `IntroBuilder.HallDress.cs`, `IntroBuilder.HallDressArt.cs`, `IntroBuilder.HorrorFeeds.cs`, `IntroBuilder.HospitalArt.cs`, `IntroBuilder.HospitalKit.cs`, `IntroBuilder.HospitalMap.cs`, `IntroBuilder.HospitalRecords.cs`, `IntroBuilder.IntroProps.cs`, `IntroBuilder.JunHallPass.cs`, `IntroBuilder.JunPolishArt.cs`, `IntroBuilder.JunPolishPass.cs`, `IntroBuilder.Kit.cs`, `IntroBuilder.LabAnte.cs`, `IntroBuilder.Map.cs`, `IntroBuilder.MeshProps.cs`, `IntroBuilder.MonsterSenses.cs`, `IntroBuilder.NewZone2.cs`, `IntroBuilder.NewZone2Art.cs`, `IntroBuilder.NewZone2Rooms.cs`, `IntroBuilder.OpsPaper.cs`, `IntroBuilder.PhotoFronts.cs`, `IntroBuilder.PhotoKit.cs`, `IntroBuilder.Placement.cs`, `IntroBuilder.Posters.cs`, `IntroBuilder.Records.cs`, `IntroBuilder.RoomLockers.cs`, `IntroBuilder.Rooms.cs`, `IntroBuilder.ScreenBreakArt.cs`, `IntroBuilder.Tiles.cs`, `IntroBuilder.Tuning.cs`, `IntroBuilder.VentArt.cs`, `IntroBuilder.Vents.cs`, `IntroBuilder.Zone1.cs`, `IntroBuilder.Zone2.cs`, `IntroBuilder.Zone2Art.cs`, `IntroBuilder.Zone2Deep.cs`, `IntroBuilder.Zone2Kit.cs`, `IntroBuilder.Zone2Map.cs`, `IntroBuilder.Zone2Staff.cs`, `IntroBuilder.Zone2Surgery.cs`, `IntroBuilder.Zone3.cs`, `IntroBuilder.Zone3Art.cs`, `IntroBuilder.Zone3Map.cs`, `IntroTileSync.cs` |
| `Assets/Hyunwoo/Raycasting2D/Editor` | 2 | `RaycastingSceneValidation.cs`, `RaycastTextureValidation.cs` |
| `Assets/JUN/DideringShader/QuickDither-main/Editor` | 3 | `BitPaletteEditor.cs`, `PaletteTextureGeneratorEditor.cs`, `TexturePaletteEditor.cs` |
| `Assets/PSW/Quest/Editor` | 1 | `MissionManagerEditor.cs` |
| `Assets/Retro Shaders Pro/Editor` | 1 | `CRTEffectEditor.cs` |
| `Assets/Retro Shaders Pro/Editor/Installer` | 2 | `RetroInstaller.cs`, `RetroInstallerWindow.cs` |
| `Assets/Retro Shaders Pro/Editor/Shaders` | 6 | `CRTMeshShaderGUI.cs`, `RetroLitShaderGUI.cs`, `RetroOutlineShaderGUI.cs`, `RetroShaderProperty.cs`, `RetroSkyboxShaderGUI.cs`, `RetroTerrainLitShaderGUI.cs` |
| `Assets/Seonho/NavMeshPlus-master/NavMeshPlus-master/NavMeshComponents/Editor` | 13 | `AgentOverride2dEditor.cs`, `CollectSources2dEditor.cs`, `CollectSourcesCache2dEditor.cs`, `NavMeshAgentAttributePropertyDrawer.cs`, `NavMeshAreaAttributePropertyDrawer.cs`, `NavMeshAssetManager.cs`, `NavMeshComponentsGUIUtility.cs`, `NavMeshLinkEditor.cs`, `NavMeshModifierEditor.cs`, `NavMeshModifierTilemapEditor.cs`, `NavMeshModifierVolumeEditor.cs`, `NavMeshSurfaceEditor.cs`, `RootSources2dEditor.cs` |
| `Assets/TutorialInfo/Scripts/Editor` | 1 | `ReadmeEditor.cs` |

## 조사 범위

- `Assets`의 `.cs` 345개와 `.unity` 39개를 조사했다. Unity가 관리하는 `Packages` 원본과 `Library/PackageCache`는 파일 수에서 제외했다.
- 메인 씬의 스크립트 GUID, 중첩 프리팹, ScriptableObject, 인스펙터에 저장된 참조, 프로젝트 전역 설정과 `Resources.Load` 경로를 따라갔다. 비활성 오브젝트도 포함했다.
- Windows 플레이어와 에디터의 컴파일 조건으로 현재 C# 소스를 각각 분석했다. `AddComponent<T>`, 상속, 인터페이스, 확장 메서드, `partial` 클래스, 런타임 초기화가 만드는 연결을 포함했다.
- 판정 단위는 파일이다. 타입만 참조하거나 특정 조건에서만 실행되는 코드도 연결된 파일로 센다. 실제 플레이에서 각 메서드가 몇 번 호출되는지는 측정하지 않았다.
