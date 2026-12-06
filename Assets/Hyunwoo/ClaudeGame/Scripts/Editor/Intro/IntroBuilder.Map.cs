using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    public enum IntroZone
    {
        Bay,        // 후문 반입실: 하역장 콘크리트
        Logistics,  // 물품·린넨 창고, 반입 전실: 노출 배관 콘크리트
        Staff,      // 직원 휴게실·사무실·탈의실: 베이지 도장, 녹색 걸레받이
        Control,    // 관리실
        Passage,    // 직원 복도와 관리실 앞 통로
        Hall,       // 메인 홀
        // ── 메인 홀 이후 (IntroBuilder.HospitalMap.cs) ──
        Ward,       // 병동 복도·병실: 연베이지 벽, 비닐 바닥
        Care,       // 간호사실·처치실·직원 공간: 밝은 회색 패널
        Transfer,   // 환자 이송 통로: 노출 콘크리트
        Clinic,     // 외래 진료 복도·진료실: 회색 벽에 붉은 띠
        Exam,       // 검사·촬영실: 흰 타일
        Restricted, // 전용 엘리베이터 홀 (출입 제한)
        Restroom,   // 화장실·샤워실
        Lab,        // 지하 연구동 복도·연구실
        Office,     // 지하 사무실·기록 보관실
        Holding,    // 지하 수용 구역
        Core,       // 내부 조종실·최종 설비실
        Service,    // 지하 관리 통로
        Garden,     // 1구역 가운데 중정: 풀 바닥, 천장 대신 하늘. 위아래 거울 유리문으로 드나든다
        Surgery,    // 2구역 수술부: 연녹회색 수술실 타일
        Annex       // 2구역 끝 증축 구역: 거푸집 자국이 남은 노출 콘크리트
    }

    public enum IntroDoor
    {
        Metal,      // 물류 구역 철문
        Staff,      // 직원 구역 문
        Back,       // 후문 (열리지 않음)
        Heavy,      // 무거운 문 (손)
        Hall,       // 014번 중앙 홀 연결 출입문 (원격 잠금)
        Shutter,    // 셔터
        Ward,       // 병실 문 (작은 창)
        Fire,       // 병동 방화 양문
        Glass,      // 메인 홀 유리문
        Clinic,     // 진료실·검사실 문
        Security,   // 출입 제한 철문 (카드 리더)
        Elevator,   // 전용 엘리베이터 문
        Bolted,     // 안쪽 빗장이 걸린 문 (지름길)
        Lab,        // 지하 연구동 문
        Cell,       // 수용실 철문
        Blast,      // 회수 통로 차단 철문
        Theatre,    // 수술실 스테인리스 양문 (둥근 창)
        Steel       // 증축 구역 리벳 철문
    }

    // 도입부 평면 (2026-12-05 팀 기획안대로 다시 짰다). 설계 좌표(X 오른쪽, Y 아래쪽)로 적고, 유니티로 옮길 때만 뒤집는다.
    // 한 칸 = 1유닛 = 2.1m. 방 사이 벽은 한 칸, 문 칸만 뚫는다. 도입부는 x 0~16 × y 5~18의 반듯한 직사각형이고,
    // 동쪽 벽(x 16)이 곧 메인 홀 서쪽 벽, 아래 벽(y 18)이 건물 남쪽 외벽이다. 관리실 북쪽 벽(y 14)은 메인 홀 남쪽 벽과 한 줄이다.
    //
    //      0         1
    //      01234567890123456
    //   5  #################hh    위쪽(y 4 이하)은 1구역 (IntroBuilder.HospitalMap.cs)
    //   6  #####oooo#v#llll#hh    o 직원 사무실, v 직원 복도 북쪽 갈래(막다른 끝), l 직원 탈의실
    //   7  #rrr#ooooDvDllll#hh    r 직원 휴게실
    //   8  #rrrDoooo#v#llll#hh
    //   9  #rrr#oooo#v#llll#hh
    //  10  #rrr######v##M###hh    M 탈의실 환풍구 (덕트가 관리실까지 내려가고, 가운데 갈래 끝 V에서 메인 홀이 보인다)
    //  11  #rrrDcccccccccccLhh    c 직원 복도 (한 칸 너비). L 014번 문, 문을 지나면 바로 메인 홀
    //  12  ########H##p####Vhh    H 무거운 문 (나오면 오른쪽 끝에 014번 문), p 관리실 앞 통로, V 메인 홀 서쪽 벽 철창
    //  13  #ssss#aaaa#p#   #hh    s 물품 창고, a 반입 전실 (빈칸은 벽 속 덕트 자리)
    //  14  #ssssDaaaa#p#####hh
    //  15  ##D###aaaa#p#kkk#      k 관리실 (안에서 잠김)
    //  16  #bbbb#aaaa#pGkkk#      b 후문 반입실 (시작)
    //  17  #bbbbDaaaa#p#kkk#
    //  18  ##X##############      X 후문 (닫힘)
    //
    // 진행: 후문 반입실(시작) → 반입 전실(창고는 선택) → 무거운 문 → 직원 복도(동쪽 끝에 014번 문)
    //       → 관리실(안에서 잠김: 탈의실 환풍구로 기어 들어가 연다 · 번호 입력, CCTV) → 014번 문 → 메인 홀.
    // 메인 홀과 1구역의 평면과 문은 IntroBuilder.HospitalMap.cs, 진행은 Scripts/HospitalFlow.cs에 있다.
    // 예전 평면(y 5~20, 직원 전실·출입 전실)이 칠해진 씬은 다시 지을 때 한 번 새 평면으로 고쳐 칠한다 (IntroBuilder.Tiles.cs MigrateIntroLayout).
    public static partial class IntroBuilder
    {
        private const int MapW = 18;
        private const int MapH = 21;
        // 설계 y 0 → 유니티 y 20
        private const int Top = MapH - 1;

        // 소품이 바라보는 방향 (설계 기준, 앞면 = +up)
        private const float FaceN = 0f, FaceS = 180f, FaceE = -90f, FaceW = 90f;

        private struct Room
        {
            public RectInt Area; // 설계 좌표
            public IntroZone Zone;
            public string Name;
        }

        private struct DoorSpec
        {
            public Vector2Int Cell; // 설계 좌표
            public IntroDoor Look;
            public string Name;
            public string LockedMessage;
            public bool Temp;
        }

        // 도입부 방과 메인 홀 이후 방을 합친 전체. 메인 홀 이후는 IntroBuilder.HospitalMap.cs.
        private static Room[] _rooms;
        private static DoorSpec[] _doors;
        private static Room[] Rooms => _rooms ??= IntroRooms.Concat(HospitalRooms).Concat(Zone2Rooms).Concat(Zone3Rooms).ToArray();
        private static DoorSpec[] Doors => _doors ??= IntroDoors.Concat(HospitalDoors).Concat(Zone2Doors).Concat(Zone3Doors).ToArray();
        private const string DoorControl = "Door 관리실";

        private static readonly Room[] IntroRooms =
        {
            R(1, 16, 4, 17, IntroZone.Bay, StartRoomName),
            R(1, 13, 4, 14, IntroZone.Logistics, "물품 창고"),
            R(6, 13, 9, 17, IntroZone.Logistics, "반입 전실"),
            R(5, 11, 15, 11, IntroZone.Passage, "직원 전용 복도"),
            R(10, 6, 10, 10, IntroZone.Passage, "직원 전용 복도"),
            R(1, 7, 3, 11, IntroZone.Staff, "직원 휴게실"),
            R(5, 6, 8, 9, IntroZone.Staff, "직원 사무실"),
            R(12, 6, 15, 9, IntroZone.Staff, "직원 탈의실"),
            R(11, 12, 11, 17, IntroZone.Passage, "관리실 앞 통로"),
            R(13, 15, 15, 17, IntroZone.Control, "관리실")
        };

        // 기둥 (설계 좌표). 지금 평면에는 없다. 메인 홀 기둥은 소품(상자)으로 세운다.
        private static readonly Vector2Int[] Pillars = { };

        private static readonly DoorSpec[] IntroDoors =
        {
            G(2, 18, IntroDoor.Back, "Door Back (후문)", "나가는 문이다."),
            D(2, 15, IntroDoor.Metal, "Door 반입실 → 창고"),
            D(5, 17, IntroDoor.Metal, "Door 반입실 → 반입 전실"),
            D(5, 14, IntroDoor.Metal, "Door 창고 → 반입 전실"),
            D(8, 12, IntroDoor.Heavy, "Door Heavy (무거운 문)"),
            D(4, 11, IntroDoor.Staff, "Door 휴게실"),
            D(4, 8, IntroDoor.Staff, "Door 휴게실 ↔ 사무실"),
            D(9, 7, IntroDoor.Staff, "Door 사무실"),
            D(11, 7, IntroDoor.Staff, "Door 탈의·세면실"),
            // 안에서 잠겨 있다. 탈의실 환풍구로 기어 들어가 안에서 연다 (환풍구 튜토리얼, IntroBuilder.Vents.cs)
            G(12, 16, IntroDoor.Staff, DoorControl, "안에서 잠겨 있다."),
            G(16, 11, IntroDoor.Hall, "Door 014 (중앙 홀 연결 출입문)",
                "")
        };

        private static Room R(int x0, int y0, int x1, int y1, IntroZone zone, string name) =>
            new() { Area = new RectInt(x0, y0, x1 - x0 + 1, y1 - y0 + 1), Zone = zone, Name = name };

        private static DoorSpec D(int x, int y, IntroDoor look, string name) =>
            new() { Cell = new Vector2Int(x, y), Look = look, Name = name };

        private static DoorSpec G(int x, int y, IntroDoor look, string name, string message) =>
            new() { Cell = new Vector2Int(x, y), Look = look, Name = name, LockedMessage = message };

        private static DoorSpec T(int x, int y, string name) =>
            new() { Cell = new Vector2Int(x, y), Look = IntroDoor.Shutter, Name = name, LockedMessage = "", Temp = true };

        #region 좌표

        // 설계 칸 → 유니티 칸
        private static Vector2Int Cell(int x, int y) => new(x, Top - y);

        // 설계 연속 좌표 → 유니티 월드 좌표. 설계 칸 (x, y)의 가운데는 (x + 0.5, y + 0.5).
        private static Vector2 P(float x, float y) => new(x, Top + 1 - y);

        // 유니티 칸 → 설계 칸
        private static Vector2Int DesignCell(int ux, int uy) => new(ux, Top - uy);

        // 설계 칸 영역 → 유니티 칸 영역
        private static RectInt UnityRect(RectInt design) =>
            new(design.xMin, Top - (design.yMax - 1), design.width, design.height);

        #endregion

        #region 격자

        // -1 빈칸, 0~ 바닥(구역), 100+ 벽(구역). 유니티 칸 좌표로 담는다.
        private const int Void = -1;
        private const int WallBase = 100;

        // 지금 다루는 격자 크기. 코드 평면은 MapW×MapH, 손으로 그린 타일맵은 더 클 수 있다.
        private static int _gridW = MapW, _gridH = MapH;

        // 코드 평면 전체(도입부 + 메인 홀 이후 + 지하)가 들어가는 격자 크기. 설계 y가 음수(북쪽)면 유니티 y는 20보다 커진다.
        private static Vector2Int LayoutSize()
        {
            int maxX = MapW - 1, minY = 0;
            foreach (Room room in Rooms)
            {
                maxX = Mathf.Max(maxX, room.Area.xMax);
                minY = Mathf.Min(minY, room.Area.yMin - 1);
            }
            return new Vector2Int(maxX + 2, Top - minY + 2);
        }

        private static int[,] LayoutGrid() => LayoutGrid(Rooms, Doors);

        private static int[,] LayoutGrid(IEnumerable<Room> rooms, IEnumerable<DoorSpec> doors)
        {
            Vector2Int size = LayoutSize();
            _gridW = size.x;
            _gridH = size.y;
            var grid = new int[_gridW, _gridH];
            for (int x = 0; x < _gridW; x++)
            for (int y = 0; y < _gridH; y++) grid[x, y] = Void;
            Room[] roomList = rooms.ToArray();
            DoorSpec[] doorList = doors.ToArray();

            foreach (Room room in roomList)
                foreach (Vector2Int d in room.Area.allPositionsWithin)
                {
                    Vector2Int u = Cell(d.x, d.y);
                    grid[u.x, u.y] = (int)room.Zone;
                }
            foreach (DoorSpec door in doorList)
            {
                Vector2Int u = Cell(door.Cell.x, door.Cell.y);
                grid[u.x, u.y] = (int)NeighbourZone(grid, u, door.Look);
            }

            var pillars = new HashSet<Vector2Int>();
            foreach (Vector2Int p in Pillars) pillars.Add(Cell(p.x, p.y));
            var walls = new List<(int x, int y, int zone)>();
            for (int x = 0; x < _gridW; x++)
            for (int y = 0; y < _gridH; y++)
            {
                if (pillars.Contains(new Vector2Int(x, y)))
                {
                    walls.Add((x, y, grid[x, y]));
                    continue;
                }
                if (grid[x, y] != Void) continue;
                int zone = -1;
                foreach (Vector2Int d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                    if (IsFloor(grid, x + d.x, y + d.y)) { zone = grid[x + d.x, y + d.y]; break; }
                if (zone < 0)
                    for (int dx = -1; dx <= 1 && zone < 0; dx++)
                    for (int dy = -1; dy <= 1 && zone < 0; dy++)
                        if (IsFloor(grid, x + dx, y + dy)) zone = grid[x + dx, y + dy];
                if (zone >= 0) walls.Add((x, y, zone));
            }
            foreach (var wall in walls) grid[wall.x, wall.y] = WallBase + wall.zone;
            return grid;
        }

        // 문 칸의 바닥은 어느 쪽 방을 따를지: 물류→직원 방화문은 창고 쪽, H-1은 통로 쪽.
        private static IntroZone NeighbourZone(int[,] grid, Vector2Int cell, IntroDoor look)
        {
            Vector2Int[] order = look == IntroDoor.Heavy || look == IntroDoor.Hall
                ? new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right }
                : new[] { Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down };
            foreach (Vector2Int d in order)
                if (IsFloor(grid, cell.x + d.x, cell.y + d.y)) return (IntroZone)grid[cell.x + d.x, cell.y + d.y];
            return IntroZone.Staff;
        }

        private static bool In(int x, int y) => x >= 0 && y >= 0 && x < _gridW && y < _gridH;
        private static bool IsFloor(int[,] g, int x, int y) => In(x, y) && g[x, y] >= 0 && g[x, y] < WallBase;
        private static bool IsWall(int[,] g, int x, int y) => In(x, y) && g[x, y] >= WallBase;

        // 설계 칸 기준 검사
        private static bool DesignWall(int[,] g, int x, int y)
        {
            Vector2Int u = Cell(x, y);
            return IsWall(g, u.x, u.y);
        }

        // 구역 글자 (IntroZone 순서): 반입실 b, 물류 l, 직원 s, 관리실 c, 직원 복도·통로 k, 메인 홀 h,
        // 병동 w, 간호·직원 n, 이송 통로 p, 진료 m, 검사 x, 엘리베이터 e, 화장실 r, 지하 연구 a, 지하 사무 o, 수용 u, 조종·설비 K, 관리 통로 v,
        // 중정 g, 수술부 q, 증축 z
        private const string ZoneLetters = "blsckhwnpmxeraouKvgqz";

        // 위가 설계 y 0인 평면도. 문은 D, 방화문 H, 원격 잠금 L, 임시 출구 T.
        private static string Ascii(int[,] grid)
        {
            var marks = new Dictionary<Vector2Int, char>();
            foreach (DoorSpec door in Doors)
                marks[door.Cell] = door.Look switch
                {
                    IntroDoor.Heavy => 'H',
                    IntroDoor.Hall => 'L',
                    IntroDoor.Shutter => 'T',
                    IntroDoor.Back => 'X',
                    IntroDoor.Elevator => 'E',
                    IntroDoor.Bolted => 'B',
                    IntroDoor.Security => 'S',
                    IntroDoor.Blast => 'Z',
                    _ => door.LockedMessage != null ? 'G' : 'D'
                };
            var sb = new StringBuilder();
            sb.Append("    ");
            for (int x = 0; x < _gridW; x++) sb.Append(x % 10);
            sb.AppendLine();
            // 유니티 위쪽 줄부터 찍는다. 왼쪽 숫자는 설계 y (타일맵을 위로 늘리면 음수가 된다).
            for (int uy = _gridH - 1; uy >= 0; uy--)
            {
                int dy = Top - uy;
                sb.Append(dy.ToString().PadLeft(3)).Append(' ');
                for (int x = 0; x < _gridW; x++)
                {
                    int v = grid[x, uy];
                    char c = v == Void ? ' ' : v >= WallBase ? '#' : ZoneLetters[v];
                    if (marks.TryGetValue(new Vector2Int(x, dy), out char m)) c = m;
                    sb.Append(c);
                }
                sb.AppendLine();
            }
            File.WriteAllText(Path.Combine(Directory.GetParent(Application.dataPath)!.FullName, "Temp", "intro_map.txt"), sb.ToString());
            return sb.ToString();
        }

        #endregion
    }
}
