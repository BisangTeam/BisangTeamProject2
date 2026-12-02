using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    public enum IntroZone
    {
        Bay,        // 후문 반입실: 하역장 콘크리트
        Logistics,  // 전실·창고·보조 창고: 노출 배관 콘크리트
        Staff,      // 직원 통로·탈의실·사무실·청소도구실: 베이지 도장, 녹색 걸레받이
        Control,    // 관리실
        Passage,    // 중앙홀 연결 통로
        Hall        // 중앙 홀
    }

    public enum IntroDoor
    {
        Metal,      // 물류 구역 철문
        Staff,      // 직원 구역 문
        Back,       // 외부 반입구 (열리지 않음)
        Heavy,      // 방화문 (손)
        Hall,       // H-1 (원격 잠금)
        Shutter     // 다음 구역 (임시)
    }

    // 도입부 평면. 설계 좌표(X 오른쪽, Y 아래쪽)로 적고, 유니티로 옮길 때만 뒤집는다.
    // 한 칸 = 1유닛. 방 사이 벽은 한 칸, 문 칸만 뚫는다.
    // 기획서 가안(28×38)보다 좁게 줄였다: 직원 통로와 연결 통로는 한 칸 폭, 방은 3~5칸.
    // 연결 관계와 진행 순서(반입실 → 전실 → 창고 → 방화문 → 직원 통로 → 연결 통로 A·B·C → H-1 → 중앙 홀)는 같다.
    public static partial class IntroBuilder
    {
        private const int MapW = 20;
        private const int MapH = 29;
        // 설계 y 0 → 유니티 y 28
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

        private static readonly Room[] Rooms =
        {
            R(2, 2, 6, 5, IntroZone.Bay, "후문 물품 반입실"),
            R(8, 3, 9, 4, IntroZone.Logistics, "반입 전실"),
            R(11, 2, 15, 6, IntroZone.Logistics, "의료용품 창고"),
            R(3, 7, 5, 9, IntroZone.Logistics, "보조 창고"),
            R(13, 8, 13, 12, IntroZone.Staff, "직원 통로"),
            R(7, 12, 13, 12, IntroZone.Staff, "직원 통로"),
            R(15, 8, 18, 10, IntroZone.Staff, "직원 탈의실"),
            R(9, 8, 11, 10, IntroZone.Staff, "직원 사무실"),
            R(15, 12, 16, 14, IntroZone.Staff, "청소도구실"),
            R(2, 11, 5, 14, IntroZone.Control, "관리실"),
            R(8, 13, 8, 15, IntroZone.Passage, "중앙홀 연결 통로"),
            R(8, 16, 12, 16, IntroZone.Passage, "중앙홀 연결 통로"),
            R(12, 17, 13, 18, IntroZone.Passage, "중앙홀 연결 통로"),
            R(6, 20, 17, 26, IntroZone.Hall, "중앙 홀")
        };

        // 중앙 홀 기둥 (설계 좌표)
        private static readonly Vector2Int[] Pillars = { new(9, 23), new(16, 23) };

        private static readonly DoorSpec[] Doors =
        {
            G(4, 1, IntroDoor.Back, "Door Back (외부 반입구)", "바깥에서 빗장이 걸려 있다. 꿈쩍도 하지 않는다."),
            D(7, 4, IntroDoor.Metal, "Door Bay → Ante"),
            D(10, 3, IntroDoor.Metal, "Door Ante → Storage"),
            D(4, 6, IntroDoor.Metal, "Door Bay → Aux Storage"),
            D(13, 7, IntroDoor.Heavy, "Door Heavy (방화문)"),
            D(14, 9, IntroDoor.Staff, "Door Locker Room"),
            D(10, 11, IntroDoor.Staff, "Door Office"),
            D(14, 12, IntroDoor.Staff, "Door Janitor"),
            D(6, 12, IntroDoor.Staff, "Door Control Room"),
            G(12, 19, IntroDoor.Hall, "Door H-1 (중앙홀 출입문)",
                "전자 잠금 장치에 붉은 불이 켜져 있다. 「H-1 원격 잠금 · 해제는 관리실 출입 통제반」"),
            T(5, 23, "[TEMP] Exit West (서관 연결 예정)"),
            T(18, 23, "[TEMP] Exit East (동관 연결 예정)"),
            T(11, 27, "[TEMP] Exit South (남관 연결 예정)")
        };

        private static Room R(int x0, int y0, int x1, int y1, IntroZone zone, string name) =>
            new() { Area = new RectInt(x0, y0, x1 - x0 + 1, y1 - y0 + 1), Zone = zone, Name = name };

        private static DoorSpec D(int x, int y, IntroDoor look, string name) =>
            new() { Cell = new Vector2Int(x, y), Look = look, Name = name };

        private static DoorSpec G(int x, int y, IntroDoor look, string name, string message) =>
            new() { Cell = new Vector2Int(x, y), Look = look, Name = name, LockedMessage = message };

        private static DoorSpec T(int x, int y, string name) =>
            new() { Cell = new Vector2Int(x, y), Look = IntroDoor.Shutter, Name = name, LockedMessage = "셔터가 내려와 있다. 아직은 이쪽으로 갈 수 없다.", Temp = true };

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

        private static int[,] LayoutGrid()
        {
            var grid = new int[MapW, MapH];
            for (int x = 0; x < MapW; x++)
            for (int y = 0; y < MapH; y++) grid[x, y] = Void;

            foreach (Room room in Rooms)
                foreach (Vector2Int d in room.Area.allPositionsWithin)
                {
                    Vector2Int u = Cell(d.x, d.y);
                    grid[u.x, u.y] = (int)room.Zone;
                }
            foreach (DoorSpec door in Doors)
            {
                Vector2Int u = Cell(door.Cell.x, door.Cell.y);
                grid[u.x, u.y] = (int)NeighbourZone(grid, u, door.Look);
            }

            var pillars = new HashSet<Vector2Int>();
            foreach (Vector2Int p in Pillars) pillars.Add(Cell(p.x, p.y));
            var walls = new List<(int x, int y, int zone)>();
            for (int x = 0; x < MapW; x++)
            for (int y = 0; y < MapH; y++)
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

        private static bool In(int x, int y) => x >= 0 && y >= 0 && x < MapW && y < MapH;
        private static bool IsFloor(int[,] g, int x, int y) => In(x, y) && g[x, y] >= 0 && g[x, y] < WallBase;
        private static bool IsWall(int[,] g, int x, int y) => In(x, y) && g[x, y] >= WallBase;

        // 설계 칸 기준 검사
        private static bool DesignWall(int[,] g, int x, int y)
        {
            Vector2Int u = Cell(x, y);
            return IsWall(g, u.x, u.y);
        }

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
                    _ => 'D'
                };
            var sb = new StringBuilder();
            sb.Append("    ");
            for (int x = 0; x < MapW; x++) sb.Append(x % 10);
            sb.AppendLine();
            for (int dy = 0; dy < MapH; dy++)
            {
                sb.Append(dy.ToString().PadLeft(3)).Append(' ');
                for (int x = 0; x < MapW; x++)
                {
                    Vector2Int u = Cell(x, dy);
                    int v = grid[u.x, u.y];
                    char c = v == Void ? ' ' : v >= WallBase ? '#' : "blsckh"[v];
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
