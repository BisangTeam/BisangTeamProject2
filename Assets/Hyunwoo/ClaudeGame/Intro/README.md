# RealHyunzun_Main 병원 전체 맵

`Assets/Hyunwoo/Scene2/RealHyunzun_Main.unity`
후문 반입실에서 눈을 떠 지하 최종 설비실에 이르기까지 한 건물로 이어진 맵이다.
카메라·장기 UI·혈관·혈액팩·레이캐스트 렌더러·괴물 AI는 팀 것을 그대로 쓰고, 맵·소품·문·장치·진행만 새로 깔았다.

- 도입부(후문 반입실 ~ 472번 문)는 사용자가 칠한 타일과 연출을 그대로 둔다.
- 메인 홀은 다시 만들었고, 병동·진료동·전용 엘리베이터·지하 연구 시설·내부 조종실·중앙 제어 설비실을 새로 붙였다.
- 렌더러가 한 층만 그리기 때문에 지하는 지상과 떨어진 자리(x 50~89)에 그려 두고 엘리베이터가 플레이어를 옮긴다.

## 평면

`Rebuild`가 찍어 주는 평면 그대로다. 위가 북쪽, 왼쪽 숫자는 설계 y. 왼쪽 덩어리(x 0~42)가 지상층, 오른쪽(x 50~89)이 지하층이다.

```
    012345678901234567890123456789012345678901234567890123456789012345678901234567890123456789
-22 ###########################################
-21 #wwwww#wwww#wwww#w#ppp#pppppp#mmmmmmmmmmmm#
-20 #wwwww#wwww#wwww#wDpppDppppppDmmmmmmmmmmmm#
-19 #wwwww#wwww#wwww#w#ppp###########mm######n#
-18 #####D##D####D###w#####xxxxxx#xx#mm#mmmm#n#
-17 #www#wwwwwwwwwwwww#www#xxxxxxDxxDmm#mmmmDn#             ########################
-16 #www#w##D#####D##w#www#xxxxxx#xx#mmDmmmm#n#       #######aaaaaaaaaaaaaaaaaaaaaa#
-15 #wwwDw#nnnn#nnnn#wDwww#xxxxxx####mm#mmmm#n#       #ooooo#aa#######u###########u#
-14 #www#w#nnnn#nnnn#w#www#xxxxxxDxx#mm######n#       #ooooo#aa#aaaaa#u#uuuu#uuuu#u#
-13 #####w#nnnn#nnnnDw#####xxxxxx#xxDmm#xxxx#n#       #oooooDaa#aaaaa#uDuuuu#uuuu#u#
-12 #www#w#nnnn#nnnn#w#www###########mm#xxxxDn#       #ooooo#aaDaaaaa#u#uuuu#uuuuDu#
-11 #www#w##D########w#www####eeeeee#mmDxxxx#n#       #ooooo#aa#aaaaa#u#uuuu#uuuu#u#   #######
-10 #www#w#nnnnnn#nn#w#www#ee#eeeeee#mm#xxxx#n#       #######aa#aaaaa#u###########u#####KKKKK#
 -9 #wwwDwDnnnnnnDnnDwDwww#eeEeeeeeeSmm#xxxx#n#       #ooooo#aa#######u#uuuu#uuuu#u#uuu#KKKKK#
 -8 #www#w#nnnnnn#nn#w#www####eeeeee#mm######n#       #ooooo#aa#aaaaa#u#uuuu#uuuuDu#uuu#KKKKK#
 -7 #www#w##nnnn#####w#www#  #eeeeee#mm#mmmm#n#       #oooooDaa#aaaaa#uDuuuu#uuuu#uSuuuZKKKKK#
 -6 #www#wwwwwwwwwwwww#www###########mm#mmmmDn#       #ooooo#aaDaaaaaDu#uuuu#uuuu#u#uuu#KKKKK#
 -5 #####w########D########nnnnn#nnn#mmDmmmm#n#       #ooooo#aa#aaaaa#u###########u#uuu#KKKKK#
 -4 #rrr#w#wwww#wwwww#nnnn#nnnnn#nnn#mm#mmmm#n#       #######aa#aaaaa#u#uuuu#uuuu#u#####KKKKK#
 -3 #rrr#wDwwww#wwwww#nnnn#nnnnnDnnnDmm######n#       #ooooo#aa#######u#uuuu#uuuu#u#   ###G###
 -2 #rrrDw#wwww#wwwwwDnnnn#nnnnn#nnn#mm#mmmm#n#       #ooooo#aa#aaaaa#u#uuuu#uuuu#u#     #v#
 -1 #rrr#w#wwww#wwwww#nnnn#nnnnn#nnn#mm#mmmmDn#       #oooooDaa#aaaaa#u#uuuu#uuuu#u#     #v#
  0 #####D########D##################mmDmmmm#n#       #ooooo#aaDaaaaa#u#uuuu#uuuu#u#######D##
  1 #wwwwwwwww#hhhhhhhhhhhhhhhhhhhhh#mm#mmmm#n#       #ooooo#aa#aaaaa#u##G#####D##u#KKKKKKKK#
  2 #wwwwwwwwwDhhhhhhhhhhhhhhhhhhhhh#mm######n#       #######aa#aaaaa#uuuuuuuuuuuuuGKKKKKKKK#
  3 #wwwwwwwww#hhhhhhhhhhhhhhhhhhhhh#mm#mmmm#n#           ###S######################KKKKKKKK#
  4 #wwwwwwwww#hhhhhhhhhhhhhhhhhhhhh#mmDmmmm#n#           #aaaaaa#                 #KKKKKKKK#
  5 ##############L###hhhhhhhhhhhhhh#mm#mmmmDn#        ####aaaaaa#                 #KKKKKKKK#
  6 #ssss#ssss#kkkkk##hhhhhhhhhhhhhh#mm#mmmm#n#        #ee#aaaaaa#                 #KKKKKKKK#
  7 #ssssDssss#kkkkk##hhhhhhhhhhhhhh#mm######n#        #eeEaaaaaa#                 #KKKKKKKK#
  8 #ssss#ssss#kkkkk##hhhhhhhhhhhhhh#mm#mmmm#n#        ####aaaaaa#                 ##########
  9 ##D#####D##kkkkk##hhhhhhhhhhhhhh#mmDmmmm#n#           ########
 10 #sssssssssDkkkkk##hhhhhhhhhhhhhhBmm#mmmmDn#
 11 ##D###ssss#k######hhhhhhhhhhhhhh#mm#mmmm#n#
 12 #ssss#ssss#k#rrrrDhhhhhhhhhhhhhh#mm######n#
 13 #ssss#ssss#k#rrrr#hhhhhhhhhhhhhh#mm#nnnn#n#
 14 ########H##k######hhhhhhhhhhhhhh#mmGnnnn#n#
 15 #llll#llll#k#ccc##hhhhhhhhhhhhhh#mm#nnnn#n#
 16 #llllDllll#kDccc#######hhhh######mm######D#
 17 ##D###llll#k#ccc##ssss#hhhh#ssss#mm#cccccc#
 18 #bbbb#llll########ssssDhhhhDssss#mmDcccccc#
 19 #bbbbDllll#      #ssss#hhhh#ssss#mm#cccccc#
 20 ##X########      ##########################
```

구역 글자: b 후문 반입실 · l 물류 · s 직원/약국/경비 · c 관리실 · k 출입 전실 · h 메인 홀 · w 병동 · n 간호·직원 공간 ·
p 환자 이송 통로 · m 외래 진료 · x 검사·촬영 · e 엘리베이터 · r 화장실·샤워실 · a 지하 연구동 · o 지하 사무 · u 수용 구역 ·
K 내부 조종실·중앙 제어 설비실 · v 설비 통로.
문 글자: D 문 · G 이야기 진행 전까지 잠긴 문 · L 472번 문 · H 무거운 문 · X 후문 · B 지름길 빗장 문 · S 출입 통제문 · E 엘리베이터 · Z 회수 통로 차단문.

방 이름과 칸 범위는 `Scripts/Editor/Intro/IntroBuilder.HospitalMap.cs`의 `HospitalRooms`, 문은 `HospitalDoors`에 있다.

## 진행

| 단계 | 장소 | 일어나는 일 |
|---|---|---|
| 깨어남 ~ 472번 문 | 도입부 | 그대로다. 무거운 문은 F를 길게 눌러 민다(손 혈액 40쯤이면 열린다). 472번은 관리실 숫자판, CCTV 연출 |
| 메인 홀 | (14,5) | 들어서면 홀 불이 켜진다. 정문은 밖에서 사슬로 감겨 있고, 진료동 쪽 문(32,10)은 반대편에서 빗장이 걸려 있다 |
| 병동 | 북쪽 유리문(14,0) 또는 환자 휴게실(10,2) | 병동에 들어서면 07이 깨어나 병동 고리 복도를 돈다 |
| 이송 통로 찾기 | 병동 북동쪽 끝 이송 대기실 | 열쇠는 없다. 고리를 돌다 보면 열린 이송 대기실 문과 환자 이송 통로가 나온다 |
| 진료동 | 진료동 복도(31,-20)부터 | 들어서면 07은 병동에 남는다. 진료실·검사실·의무기록실을 둘러볼 수 있다 |
| 지름길 | 외래 진료 복도 서쪽 끝 (32,10) | 빗장을 풀면 메인 홀과 바로 이어진다 |
| 엘리베이터 | 전용 엘리베이터 홀 (24,-9) | 출입 통제문이 잠겨 있고 버튼도 반응하지 않는다 |
| 호출 | 진료동 관리실 조작대 | "엘리베이터 호출". 통제문이 풀리고, 승강로에서 엘리베이터가 올라오는 소리가 들린다. 3.5초 뒤 의료기기 준비실에서 07이 튀어나온다 |
| 피하거나 숨기 | 진료동 | 엘리베이터가 올라오는 데 30초쯤 걸린다. 사물함에 숨거나 복도를 돌아 따돌린다 |
| 내려가기 | 엘리베이터 안 조작반 | 표시등이 1층이 되고 문이 열리면 "B2 누르기". 암전 뒤 지하에 내린다 |
| 지하 | B2 엘리베이터 홀, 연구동 | 처음엔 07이 없다. 사무실·회의실·기록 보관실·연구실에 기록물 |
| 수용 구역 | 연구동 북쪽 복도에서 이어지는 고리 | 어두운 수용실 C 앞에 가면 07이 문을 부수고 나온다. 내부 조종실 사이렌이 울리고 회수 통로가 열린다 |
| 회수 | 내부 조종실 회수 장치 | "회수 시작". 뒤에서 차단문이 닫히고 사이렌과 07 소리가 멎는다. 화면에 "실험체 회수 완료" |
| 중앙 제어 설비실 | 설비 통로를 지나 | 회수 뒤 서쪽 문도 풀려 수용 구역으로 되돌아갈 수 있다. 설비 통로로 조종실에도 돌아갈 수 있다 |
| 일반 엔딩 | 중앙 제어 장치 | "제어 장치 가동" |
| 숨겨진 엔딩 | 분전반, 비상 정지 레버 | 3번 차단기를 내린 뒤 레버를 당긴다. 3번을 내리기 전에는 레버가 움직이지 않는다 |
| 끝 | 화면이 검게 된 뒤 | R을 누르면 처음부터 |

기록물은 어느 것도 진행 조건이 아니다. 읽으면 길과 장치, 이 병원에서 있었던 일을 짐작할 수 있다.
숨겨진 엔딩의 순서는 연구원 사무실의 정지 경위서에 적혀 있다.

## 이어지는 길

- 병동은 고리 복도라서 07을 피해 돌아 나갈 수 있다. 출입구도 둘(유리문, 환자 휴게실)이다.
- 진료동 복도는 외래 진료 복도와 직원 통로가 양쪽에서 이어져, 관리실을 두 문으로 드나들 수 있다.
- 지름길 빗장을 풀면 메인 홀 ↔ 진료동이 짧게 이어진다. 진료동 쪽에서만 풀 수 있다.
- 지하 수용 구역은 관찰실·수용실을 둘러싼 고리다. 연구실 문과 북쪽 복도 두 곳으로 들어간다.
- 회수 뒤에는 중앙 제어 설비실 서쪽 문이 풀려 수용 구역 남쪽과 이어진다. 설비 통로로 내부 조종실에도 돌아갈 수 있다.

## 07 (괴물)

팀의 `StalkerAI`를 그대로 쓴다. 소리(UseSpot의 `noise`, 발소리)를 듣고 찾아오고, 보이면 쫓는다. 잡히면 마지막 체크포인트로 돌아간다. 이미 연 문과 장치는 그대로다.

| 언제 | 어디서 |
|---|---|
| 병동에 들어설 때 | 병동을 돈다 |
| 진료동에 들어설 때 | 플레이어 눈에 띄지 않을 때 치운다. 병동으로 돌아가면 다시 깨운다 |
| 엘리베이터 호출 3.5초 뒤 | 의료기기 준비실에서 튀어나온다 |
| 엘리베이터를 타면 | 지상에 남는다 |
| 수용실 C 앞 | 문을 부수고 나온다 |
| 회수 장치를 켜면 | 사라진다. 이후 지하에는 나오지 않는다 |

NavMesh는 `Intro/NavMesh/NavMesh-Hospital.asset`에 굽는다 (`Rebuild`할 때마다). 다른 씬이 쓰는 `HyunwooTestScene2/NavMesh-NavMesh.asset`은 건드리지 않는다.
이야기 진행 전까지 잠긴 문에는 NavMesh를 막는 장애물이 붙어 있어서, 07도 그 문을 지나가지 못한다.

## 체크포인트

병동 진입(유리문, 환자 휴게실) · 진료동 진입 · 진료동 관리실(복도 문, 직원 통로 문) · B2 엘리베이터 홀 · 수용 구역(북쪽 복도, 연구실 문) · 내부 조종실 · 중앙 제어 설비실(설비 통로, 수용 구역 쪽).
지나가기만 하면 저장된다. 화면에는 아무것도 뜨지 않는다.

## 숨을 곳과 혈액팩

숨을 곳은 사물함뿐이다 (`HideLocker`). 메인 홀 1 (경비실), 병동 4, 진료동 9, 지하 12.
혈액팩은 사람이 피를 다루거나 보관할 만한 자리에만 두었다: 병동 2 (처치실, 투약 준비실), 진료동 2 (채혈실, 검체 검사실 냉장고 옆), 지하 2 (B2 경비 책상, 실험 준비실). 도입부에 있던 것은 그대로다.

## 신체기관

| 기관 | 쓰이는 곳 |
|---|---|
| 귀 | 엘리베이터가 올라오는 승강로 소리, 준비실 쪽 07 발소리, 지하 사이렌 방향. 피가 적으면 먹먹하다 |
| 손 | 무거운 문(도입부). 지름길 빗장, 호출 장치, 차단기·레버 같은 조작 |
| 다리 | 호출 뒤 엘리베이터가 올 때까지, 수용실 C에서 조종실까지 07을 따돌리는 구간 |
| 뇌 | 기록물의 밑줄 표현(Links). 숨겨진 엔딩의 근거가 기록물 셋에 나뉘어 있다 |

눈은 팀 설계(피가 적을수록 멀리가 어둡다)를 그대로 두었고, 빛에 기대는 새 장치는 만들지 않았다.

마우스를 장기나 주사기·혈액팩에 올리면 실루엣을 따라 흰 선이 한 줄 둘린다. 화면은 480x270으로 줄여 디더링하므로 선도 그 해상도의 한 픽셀 두께로 그려서 끊기지 않게 했다 (`BloodPack/HoverOutline.shader`). 반투명한 선은 디더링 때문에 점선이 되어서, 평소에는 선을 그리지 않는다 (`MedicalHover`의 `restAlpha`).

## 무거운 문 (도입부 철문)

문 앞에서 F를 누르고 있는 동안 문짝이 조금씩 밀린다. 그동안 손의 피가 빠지는데, 처음에는 천천히(문이 초당 3) 빠지다가 끝에 갈수록 빨라진다(초당 11.7). 손이 원래 쓰는 피(초당 5)도 그대로 빠진다.
끝까지 미는 데 3초가 걸리고 모두 37쯤이 든다. 그래서 손에 40쯤 있을 때 밀기 시작하면 겨우 열리고, 35쯤이면 거의 다 밀었다가 놓친다.
미는 동안에는 심장이 손으로 보내는 피를 받지 않는다. 혈관이 이어져 있어도 결과가 같도록, 열 수 있는지는 밀기 시작할 때 손에 든 피로만 정해진다.

- 도중에 F를 떼면 문이 천천히 제자리로 돌아온다. 다시 누르면 남은 자리부터 이어서 민다.
- 손의 피가 0이 되면 힘이 빠져 문이 쾅 닫히고 "손에 혈액량이 부족합니다"가 뜬다.
- 끝까지 밀면 문이 제 힘으로 마저 열린다. 한 번 열린 문은 다시 닫히지 않는다.

숫자는 `HeavyDoor`의 `pushSeconds`, `startDrain`, `endDrain`이다 (`IntroBuilder.cs`에서 넣는다).

## 씬 창에서 소품 고치기

레이캐스트 화면에만 그려지던 소품, 벽 장식, 빌보드, 조명을 씬 창에서도 위에서 본 그림으로 볼 수 있다 (`Scripts/Editor/ScenePreviewSprites.cs`).
그림은 씬 파일에 저장되지 않는 숨은 스프라이트라서 게임에도, 씬 변경 기록에도 나오지 않는다. 메뉴 `Tools/Claude Game/씬 창에 소품 그림 보기`로 끄고 켠다.

- 상자는 윗면 텍스처를 바닥 크기대로 깐 그림이다. 높은 상자가 위에 보인다.
- 벽 장식은 벽에서 방 쪽으로 눕힌 그림이다. 그림 위쪽이 벽에 닿아 있다.
- 빌보드(화분 잎, 천장등 등)는 늘 똑바로 선 그림이고, 그림 없는 조명은 노란 점이다.
- 씬 창 위의 AI Navigation 오버레이에서 NavMesh·장애물 표시를 켜 두면 파란 칠이 그림을 덮는다. 소품을 고칠 때는 꺼 두는 편이 보기 좋다.

그림을 누르면 그 소품 전체가 선택된다(`PlacedObject`가 붙어 있다). 옮기기, 돌리기, 지우기, 복제를 그대로 하면 된다.
크기를 바꿀 때는 Transform의 Scale이 아니라 상자(`RaycastBox2D`)의 Size나 장식의 Width·Height를 고친다. 레이캐스트 화면은 Scale을 쓰지 않는다.

`Rebuild Intro (Main)`을 다시 눌러도 손으로 고친 배치는 남는다 (`IntroBuilder.Placement.cs`).

| 씬에서 한 일 | 다시 지었을 때 |
|---|---|
| 소품을 옮기거나 돌렸다 | 새로 지은 같은 소품을 그 자리로 옮긴다 |
| 소품을 지웠다 | 다시 만들지 않는다 |
| 묶음(Props, Wall Decor, Lights, Records, Items, Ambient Sounds) 안에서 복제하거나 새로 놓았다 | `Left/직접 놓은 오브젝트`로 옮겨 그대로 둔다 |
| 빌더 소품을 `Left/직접 놓은 오브젝트`로 끌어다 놓았다 | 빌더가 그 소품을 더 만들지 않는다. 텍스처나 크기 같은 컴포넌트 값을 고친 소품은 이렇게 옮겨 두어야 남는다 |

`직접 놓은 오브젝트`는 빌더가 건드리지 않는다. 손으로 새 물건을 만들 때는 처음부터 여기에 두면 된다.
코드에서 소품의 이름이나 처음 자리를 바꾸면 그 소품에 대해 손으로 고친 것은 잊힌다. 손으로 지운 물건을 되살리려면 `Intro Level`의 `PlacedObjectRegistry`를 지우고 다시 짓는다 (이때 옮긴 것도 모두 코드 자리로 돌아간다).
기록물·혈액팩·장치처럼 진행에 쓰이는 물건을 지우면 그 진행이 막힐 수 있다.

## 맵 고치기 (타일 팔레트)

1. `Window → 2D → Tile Palette`를 열고 팔레트 목록에서 **도입부 타일 팔레트**를 고른다 (`Intro/Tiles/도입부 타일 팔레트.prefab`).
2. 윗줄이 벽, 아랫줄이 바닥이다. 타일 그림은 실제 벽·바닥 텍스처를 줄인 것이고, 테두리 색이 구역을 나타낸다.
3. 씬 뷰에 칠한다. 이 씬에서는 칠하는 순간 자동으로 정리된다.
   - 벽 타일은 `Walls`로 가고 같은 칸의 바닥은 지워진다. 소리 길찾기용 `Walls_LoudPlace`에도 같이 칠해진다.
   - 바닥 타일은 `Bottom`으로 가고 같은 칸의 벽은 지워진다 (벽 자리에 바닥을 칠하면 길이 뚫린다).
   - 자동 정리를 끄려면 `Tools/Claude Game/Intro/Auto Sort Painted Tiles` 체크를 푼다.
4. `Rebuild Intro (Main)`을 눌러도 칠한 맵은 그대로 남는다. 관리실 벽 안내도도 칠한 맵을 따라 다시 그려진다.

주의: 문·트리거·지점은 `Rebuild`할 때마다 코드 좌표로 다시 만들어진다. 손으로 고친 것이 남는 것은 위 "씬 창에서 소품 고치기"의 묶음뿐이다.
문 자리를 바꾸려면 `IntroBuilder.Map.cs`의 `Doors`나 `IntroBuilder.HospitalMap.cs`의 `HospitalDoors`를 고친다.

## 다시 만들기

| 메뉴 | 하는 일 |
|---|---|
| `Tools/Claude Game/Rebuild Intro (Main)` | 소품, 문, 텍스처, 진행, NavMesh를 다시 만든다. 칠해 둔 타일맵, 이미 있는 기록물, 씬에서 손으로 고친 소품 배치는 그대로 둔다 |
| `Tools/Claude Game/Intro/Reset Hospital Tiles (도입부 제외)` | 도입부 타일은 남기고 메인 홀 이후 타일만 코드의 평면으로 다시 칠한다 |
| `Tools/Claude Game/Intro/Reset Tilemap To Default Layout` | 도입부까지 전부 코드의 평면으로 다시 칠한다 |
| `Tools/Claude Game/Intro/Capture CCTV Frames (플레이 모드에서)` | 플레이 중 실제 화면을 카메라 자리에서 찍어 `Capture~/raw_*.png`에 저장하고 모니터 화면을 다시 굽는다 |
| `Tools/Claude Game/Intro/Rebake CCTV Screens` | 찍어 둔 원본으로 모니터 화면만 다시 굽는다 |

출입 전실이나 472번 문이 달라지면 CCTV를 다시 찍는다.

| 무엇 | 어디 |
|---|---|
| 도입부 평면 | `Scripts/Editor/Intro/IntroBuilder.Map.cs` (`IntroRooms`, `Doors`) |
| 메인 홀 이후 평면 | `IntroBuilder.HospitalMap.cs` (`HospitalRooms`, `HospitalDoors`, 지하는 `B(u, v)` 좌표) |
| 구역별 소품·장치 | `IntroBuilder.Rooms.cs` (도입부), `.Hall.cs`, `.Ward.cs`, `.Clinic.cs`, `.Basement.cs` |
| 간판·안내판·화면 그림 | `IntroBuilder.HospitalArt.cs` (코드로 그려 `Intro/Textures`에 저장) |
| 기록물 글 | `IntroBuilder.Records.cs` (도입부), `IntroBuilder.HospitalRecords.cs` |
| 진행 | `Scripts/IntroDirector.cs` (도입부), `Scripts/HospitalFlow.cs` (메인 홀 이후), `Scripts/ElevatorButton.cs` |

## 숫자 입력 (NumberPad)

`Scripts/NumberPad.cs`는 1~9 아홉 칸(휴대폰 숫자판 배열) 입력 창이고, `Scripts/NumberPadSpot.cs`는 바라보고 F를 누르면 그 창을 여는 장치다.
기록물을 펼칠 때처럼 맵 화면 위에 바로 뜬다: 위에 한 줄 제목(`title`), 입력한 숫자, 흰 네모 숫자 키 아홉 개뿐이다.
다른 비밀번호 장치를 만들 때는 오브젝트에 `NumberPadSpot`을 붙이고 `code`(1~9 숫자), `title`, `onSolved`만 채우면 된다.
씬에 `NumberPad`가 하나 있어야 한다 (`Intro Director` 오브젝트에 있다). 마우스로 누르거나 키보드 1~9. F나 Esc, 또는 키 바깥을 누르면 닫힌다. 창이 떠 있는 동안 장기 클릭(혈관 잇기)은 막힌다.

## 화면에 띄우는 말

목표나 임무 안내는 없다. 띄우는 것은 이것뿐이다.

- 처음 "기관을 눌러 혈액을 공급할 수 있다." (`IntroDirector`의 `startMessage`)
- 무거운 문을 밀다가 손의 피가 바닥났을 때 "손에 혈액량이 부족합니다" (`HeavyDoor`의 `failMessage`), 후문을 열려 할 때 "나가는 문이다."
- 각 구역에 처음 들어갈 때 구역 이름 (`AreaNames`)
- 상호작용 안내 (F 문 열기, F 엘리베이터 호출, F B2 누르기 같은 것)
- 엔딩 뒤 "R  처음부터"

잠긴 문이나 아직 반응하지 않는 장치는 아무 말도 띄우지 않는다. 표시등, 화면, 소리로만 알 수 있다.

## 기록물 고치기

`Intro/Records/` 의 에셋을 프로젝트 창에서 골라 인스펙터에서 고친다. 다시 지어도 덮어쓰지 않는다.
처음 글로 되돌리려면 그 에셋을 지우고 `Rebuild Intro (Main)`을 누른다.

| 에셋 | 기록물 | 놓인 곳 |
|---|---|---|
| `I_02_Intake` | 반입 확인서 | 반입 전실 검수대 |
| `I_03_Stock` | 소모품 재고표 | 물품·린넨 창고 린넨 팔레트 위 |
| `I_04_Handover` | 야간 인수인계 | 직원 사무실 오른쪽 책상 |
| `I_05_Note` | 사물함 쪽지 | 탈의·세면실 벤치 |
| `I_06_Cleaning` | 청소 일지 | 탈의·세면실 벤치 |
| `I_07_ControlLog` | 관리실 근무 일지 | 관리실 CCTV 책상 |
| `H_01_Reception` | 원무과 전화 메모 | 메인 홀 원무과 창구 |
| `H_02_Guard` | 경비 순찰표 | 경비실 CCTV 책상 |
| `H_03_NurseLog` | 간호 기록지 | 간호사실 카운터 |
| `H_04_PatientNote` | 106호 쪽지 | 106호 |
| `H_05_TransferBook` | 환자 이송 대장 | 이송 대기실 대장 받침대 |
| `H_06_DutyNote` | 당직실 메모 | 병동 당직실 |
| `H_07_TransferRule` | 특수 환자 이송 절차 | 의무기록실 책상 |
| `H_08_Specimen` | 검체 반출 기록 | 검체 검사실 |
| `H_09_ClinicMemo` | 진료실 메모 | 진료실 2 |
| `H_10_ControlRule` | 진료동 관리실 근무 수칙 | 진료동 관리실 책상 |
| `H_11_Imaging` | 영상 판독 소견 | 촬영 조정실 책상 |
| `H_12_B2Log` | B2 출입 기록 | B2 엘리베이터 홀 경비 책상 |
| `H_13_BloodStudy` | 혈중 농도와 기관 반응 | 실험 준비실 |
| `H_14_Agreement` | 협력 협약서 사본 | 회의실 |
| `H_15_ControlTest` | 원격 제어 시험 보고 | 관찰실 |
| `H_16_StopReport` | 정지 경위서 | 연구원 사무실 |
| `H_17_SubjectTable` | 피험체 대조표 | 기록 보관실 |
| `H_18_Accident` | 사고 보고 (작성 중) | 연구실 |
| `H_19_BreachRule` | 수용 위반 대응 수칙 | 장비 보관실 |

- Theme: 제목 / Writing: 본문 / Paper: 겉장 그림 / Image: 휠로 넘겨 보는 그림
- Links: 뇌에 피가 돌 때 밑줄이 생기는 표현(term)과 풀이(gloss)
- 지상층 기록은 지하를 직접 말하지 않는다 ("아래층", "B2", "전용 엘리베이터" 정도까지만).

## 소리

새 소리 파일은 없다. 팀 소리와 원래 있던 합성음(`ProcAudio`, `ProcLoopClip`)만 쓴다.

| 소리 | 나는 곳 |
|---|---|
| 삑삑 (아주 작게) | 반입 전실 심전도 모니터, 병동 105호 심전도 |
| 기계 웅웅 | 관리실 CCTV 장비, 메인 홀 자판기, 촬영실 대기 전원, 검체 냉장고, 지하 연구동·내부 조종실 |
| 환기구 | 탈의·세면실, 메인 홀, 이송 통로, 진료동, B2 홀 |
| 물방울 | 탈의·세면실, 병동 샤워실, 수용 구역, 세척실 |
| 승강로 | 엘리베이터 홀. 호출 뒤 엘리베이터가 올라오는 동안 |
| 사이렌 | 내부 조종실. 수용실 C가 열리면 울리고 회수하면 멎는다 |
| 발전기 | 중앙 제어 설비실 |

귀: 피가 없으면 전체 소리가 30% 크기로 아주 먹먹하게 들리고, 피가 찰수록 크고 또렷해진다.

## 공용 코드에서 바꾼 것

| 파일 | 내용 |
|---|---|
| `Hyunwoo/_Scripts/PlayerMove.cs` | S(뒤로) 이동 속도 배율 `backwardSpeedMultiplier` (기본 0.7), `TurnSpeedMultiplier` |
| `Hyunwoo/HumanBodySystem/LegModule.cs` | 다리 혈액 단계에 맞춰 A/D 회전 속도 배율 (가장 낮을 때 0.45, 가장 높을 때 1) |
| `Hyunwoo/BloodPack/MedicalHover.cs` | 테두리를 새로 만들었다. 마우스를 올리면 실루엣 바깥에 저해상도 한 픽셀짜리 흰 선(`HoverOutline.shader`, `HoverOutlineMesh.cs`, `Resources/HoverOutline.mat`). 예전 UGUI `Outline` 두 겹은 없앴다 (모든 씬) |
| `Hyunwoo/Scene2/LowResCameraOutput.cs` | 화면 크기로 그린 UI가 저해상도 한 칸에 몇 픽셀씩 들어가는지를 셰이더 전역값 `_LowResPixelGrid`로 알린다 |
| `Hyunwoo/_Scripts/RaycastDoor2D.cs` | `SetOpenAmount`: 꺼 둔 문을 다른 스크립트가 조금씩 움직일 때 쓴다 (무거운 문) |
| `Hyunwoo/ClaudeGame/Scripts/HudOverlay.cs` | `crtOverlays`: 암전 중에는 CRT 격자를 끈다. 상호작용 안내 띠를 글자 길이에 맞춘다 |
| `Hyunwoo/ClaudeGame/Scripts/PlayerInteractor.cs`, `SupplyPickup.cs`, `UseSpot.cs` | 잠긴 문·혈액팩·장치 메시지가 비어 있으면 띄우지 않는다 |
| `Hyunwoo/_Scripts/RaycastObjectRenderer2D.cs` | 벽 장식이 좌우로 뒤집혀 그려지던 것을 바로잡음 (모든 씬) |

새로 만든 런타임 스크립트: `HospitalFlow.cs` (메인 홀 이후 진행), `ElevatorButton.cs` (엘리베이터 안 조작반), `PlacedObject.cs`·`PlacedObjectRegistry.cs` (손으로 고친 배치 표시, 게임 중에는 하는 일이 없다).
이 씬 값만 바꾼 것: 최고 회전 속도 120 → 170, 눈 혈액이 낮을 때 어둠 세기 3 → 3.7.
눈 혈액이 낮으면 넓은 방(메인 홀 등)은 4칸 너머가 거의 검게 보인다. 팀의 눈 설계 그대로다.

## 미구현 / 확인 못 한 것

- 무거운 문(손 혈액)은 도입부에만 있다. 지하에는 쓰지 않았다 (회수 뒤 갇힐 수 있는 자리라서).
- 주사기를 줍는 장치는 없다. 혈액은 혈액팩으로만 얻는다.
- 진료동 방들과 지하 방들은 하나씩 화면으로 다 보지는 못했다 (주요 자리만 찍어 봤다).
- 07이 실제로 쫓아오는 상황에서 사물함에 숨어 따돌리는 것은 손으로 해 보지 않았다.
- 이 씬은 `CheckpointSave`를 뺐다. 다른 씬의 저장 혈액량·위치가 섞이지 않게 하기 위해서다. 게임을 껐다 켜면 처음부터다.
