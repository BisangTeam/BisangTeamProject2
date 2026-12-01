# RealHyunzun_Main 도입부

후문 물품 반입실에서 눈을 떠 중앙 홀에 들어서기까지. `Assets/Hyunwoo/Scene2/RealHyunzun_Main.unity`
카메라·장기 UI·혈관·혈액팩·레이캐스트 렌더러는 RealHyunzun 것을 그대로 두고 맵·소품·문·연출만 깔았다.

## 다시 만들기

| 메뉴 | 하는 일 |
|---|---|
| `Tools/Claude Game/Rebuild Intro (Main)` | 타일맵, 소품, 문, 기록물, 텍스처, 감독을 처음부터 다시 만든다 |
| `Tools/Claude Game/Intro/Capture CCTV Frames (플레이 모드에서)` | 플레이 중 실제 화면을 카메라 자리에서 찍어 `Capture~/raw_*.png`에 저장하고 모니터 화면을 다시 굽는다 |
| `Tools/Claude Game/Intro/Rebake CCTV Screens` | 찍어 둔 원본으로 모니터 화면만 다시 굽는다 |

맵을 고쳐 통로 C나 H-1이 달라지면 CCTV를 다시 찍는다. 찍은 게 없으면 단순한 대체 그림이 들어간다.

- 평면(설계 좌표, Y 아래쪽): `Scripts/Editor/Intro/IntroBuilder.Map.cs`의 `Rooms`, `Doors`. 기획서 가안(28×38)을 20×29로 줄였다: 직원·연결 통로는 한 칸 폭, 방은 3~5칸
- 방마다 놓은 것: `IntroBuilder.Rooms.cs`
- 흐름: `Scripts/IntroDirector.cs`, 방화문: `Scripts/HeavyDoor.cs`

## 기록물 고치기

`Intro/Records/` 의 에셋을 프로젝트 창에서 골라 인스펙터에서 고친다. 다시 지어도 덮어쓰지 않는다.

| 에셋 | 기록물 | 놓인 곳 |
|---|---|---|
| `I_01_Mission` | 임무 문서 | 반입실 책상 |
| `I_02_Intake` | 반입 확인서 | 반입실 책상 |
| `I_03_Stock` | 보조 창고 재고표 | 보조 창고 캐비닛 위 |
| `I_04_Handover` | 야간 인수인계 | 직원 사무실 동쪽 책상 |
| `I_05_Note` | 사물함 쪽지 | 탈의실 벤치 |
| `I_06_Cleaning` | 청소 일지 | 청소도구실 상자 위 |
| `I_07_ControlLog` | 관리실 근무 일지 | 관리실 CCTV 책상 |

- Theme: 제목 / Writing: 본문 / Paper: 겉장 그림 / Image: 휠로 넘겨 보는 그림
- Links: 뇌에 피가 돌 때 밑줄이 생기는 표현(term)과 풀이(gloss)
- 처음 글로 되돌리려면 그 에셋을 지우고 `Rebuild Intro (Main)`을 누른다. 처음 글은 `IntroBuilder.Records.cs`에 있다.
- 놓인 자리를 옮기려면 `IntroBuilder.Rooms.cs`의 `Paper(...)` 줄을 고친다.
- 새 기록물을 늘리려면 Records 폴더에서 우클릭 → Create → SO → Claude → Linked Record로 만들고, 씬의 기존 기록물 오브젝트(`Left/Intro Level/Records`)를 복제해 RecordPickup의 Record 칸에 넣는다. 이렇게 손으로 놓은 것은 다시 지으면 사라지므로 Rooms.cs에도 한 줄 추가해 두는 편이 낫다.

## 흐름

| 단계 | 장소 | 배우는 것 / 일어나는 일 |
|---|---|---|
| 깨어남 | 후문 반입실 | 눈 혈액 0에서 시작. 눈을 클릭해 혈관을 이으면 보인다 |
| 반입실·창고 | 반입실 → 전실 → 창고 | 다리 혈액에 따라 걷기·회전 속도. 창고는 선반 두 줄이 엇갈린 지그재그 |
| 방화문 | 창고 남쪽 (13,7) | 손 혈액 55 이상이어야 열림. 모자라면 문이 조금 밀리다 멈추고 "손에 혈액이 부족합니다" |
| 직원 구역 | 직원 통로·탈의실·사무실·청소도구실 | 뇌(미니맵·기록 밑줄), 귀(관리실 기계음) |
| H-1 발견 | 연결 통로 C 끝 | 붉은 표시등. 관리실 출입 통제반이 이때부터 반응 |
| 원격 해제 | 관리실 | CAM 04를 들여다봄 → 표시등 초록 → 환기구 소리, 충격, 지직임, 신호 없음 |
| 중앙 홀 | (12,19) H-1 | 뜯긴 카메라와 떨어진 환기구 덮개를 지나 홀에 들어서면 불이 켜지고 도입부 끝 |

시작은 글자 없이 검은 화면에서 밝아진다. 제목 화면과 왼쪽 위 목표 표시는 쓰지 않는다. 안내는 화면 아래 힌트로만 띄운다.
괴물은 화면에 나오지 않는다. 씬의 `Left/Watcher`는 꺼 둔다.

## 공용 코드에서 바꾼 것

| 파일 | 내용 |
|---|---|
| `Hyunwoo/_Scripts/PlayerMove.cs` | S(뒤로) 이동 속도 배율 `backwardSpeedMultiplier` (기본 0.7), `TurnSpeedMultiplier` |
| `Hyunwoo/HumanBodySystem/LegModule.cs` | 다리 혈액 단계에 맞춰 A/D 회전 속도 배율을 정한다 (가장 낮을 때 0.45, 가장 높을 때 1) |
| `Hyunwoo/ClaudeGame/Scripts/HudOverlay.cs` | `crtOverlays`: 암전 중에는 CRT 격자를 끈다 (비워 두면 예전과 같다) |
| `Hyunwoo/_Scripts/RaycastObjectRenderer2D.cs` | 벽 장식을 앞에서 볼 때 그림이 좌우로 뒤집혀 그려지던 것을 바로잡음 (모든 씬의 벽 장식에 적용) |

## 미구현 / 임시

- 중앙 홀 서·동·남 출입구는 `[TEMP]` 셔터(잠김)와 간판만 있다. 세 구역은 아직 없다.
- 귀·뇌 전용 퍼즐은 만들지 않았다. 귀는 이 씬에서만 귀 혈액에 따라 전체 소리가 먹먹해지는 정도로, 뇌는 기존 미니맵·기록 밑줄로만 쓴다.
- NavMesh는 굽지 않았다 (도입부에 괴물이 다니지 않음).
- 이 씬은 `CheckpointSave`를 뺐다. 다른 씬의 저장 혈액량·위치가 섞이지 않게 하기 위해서다.
