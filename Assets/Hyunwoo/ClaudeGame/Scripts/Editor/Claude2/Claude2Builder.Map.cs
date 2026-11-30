using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    public enum Zone2
    {
        Garage,
        Er,
        Hall,
        Stair,
        Safe,
        GeneratorRoom,
        Outpatient,
        Pharmacy,
        Radiology,
        Ward,
        North,
        Control,
        Research,
        Service,
        Machine,
        Basement,
        Morgue
    }

    public enum Door2
    {
        Ward,
        Metal,
        Shutter,
        FireDoor,
        Card,
        Research,
        Bars
    }

    // 본관 1층과 지하 1층. 한 칸 = 1유닛 = 2.7m. 지하는 x 64 이후에 따로 떨어져 있고 계단으로만 오간다.
    public static partial class Claude2Builder
    {
        private const int MapW = 84;
        private const int MapH = 46;
        private const int BasementX = 60;

        private struct Room
        {
            public RectInt Area;
            public Zone2 Zone;
            public string Name;
        }

        private struct DoorSpec
        {
            public Vector2Int Cell;
            public Door2 Look;
            public bool StartOpen;
            public string Name;
            public bool Locked;
            public string LockedMessage;
        }

        private static readonly Room[] Rooms =
        {
            R(1, 1, 8, 6, Zone2.Garage, "구급차 하역장"),
            R(10, 1, 16, 5, Zone2.Er, "응급실 분류소"),
            R(18, 1, 21, 3, Zone2.Er, "응급실 비품실"),
            R(10, 7, 16, 11, Zone2.Er, "응급 처치 구역"),
            R(18, 7, 21, 10, Zone2.Er, "소생실"),
            R(13, 13, 13, 15, Zone2.Er, "응급실 뒤 통로"),
            R(13, 16, 21, 16, Zone2.Er, "응급실 뒤 통로"),
            R(22, 13, 33, 20, Zone2.Hall, "본관 중앙 홀"),
            R(23, 9, 24, 11, Zone2.Stair, "비상계단"),
            R(26, 8, 30, 11, Zone2.Safe, "방재실"),
            R(32, 8, 35, 11, Zone2.GeneratorRoom, "발전기실"),
            R(35, 15, 40, 15, Zone2.Outpatient, "외래 연결 복도"),
            R(40, 8, 40, 14, Zone2.Outpatient, "외래 연결 복도"),
            R(36, 1, 46, 6, Zone2.Outpatient, "외래 로비"),
            R(37, 9, 38, 13, Zone2.Pharmacy, "약제부"),
            R(42, 8, 46, 11, Zone2.Outpatient, "원무과"),
            R(48, 8, 51, 11, Zone2.Outpatient, "외래 진료실"),
            R(48, 1, 53, 5, Zone2.Radiology, "영상의학과"),
            R(9, 18, 20, 18, Zone2.Ward, "서관 병동"),
            R(12, 19, 12, 33, Zone2.Ward, "서관 병동"),
            R(8, 20, 10, 22, Zone2.Ward, "201호"),
            R(14, 20, 16, 22, Zone2.Ward, "202호"),
            R(8, 24, 10, 26, Zone2.Ward, "203호 격리실"),
            R(14, 24, 16, 26, Zone2.Ward, "간호사실"),
            R(8, 28, 10, 30, Zone2.Ward, "205호"),
            R(14, 28, 16, 30, Zone2.Ward, "샤워실"),
            R(8, 32, 10, 33, Zone2.Ward, "린넨 창고"),
            R(18, 20, 20, 26, Zone2.Ward, "환자 휴게실"),
            R(12, 35, 33, 35, Zone2.North, "북측 복도"),
            R(35, 35, 57, 35, Zone2.North, "연구동 복도"),
            R(27, 22, 27, 34, Zone2.North, "중앙 북쪽 통로"),
            R(17, 37, 22, 38, Zone2.Control, "관제동"),
            R(24, 37, 31, 42, Zone2.Control, "중앙 관제실"),
            R(17, 40, 22, 42, Zone2.Control, "서버실"),
            R(15, 37, 15, 42, Zone2.Control, "관제동"),
            R(9, 37, 13, 41, Zone2.Control, "배전실"),
            R(33, 37, 38, 41, Zone2.Research, "실험실"),
            R(40, 37, 44, 41, Zone2.Research, "수술실"),
            R(47, 37, 51, 42, Zone2.Research, "책임연구원실"),
            R(53, 37, 57, 40, Zone2.Research, "표본 보관실"),
            R(44, 28, 50, 33, Zone2.Research, "관찰 병실"),
            R(38, 29, 42, 33, Zone2.Research, "처치 준비실"),
            R(35, 17, 52, 17, Zone2.Service, "동관 통로"),
            R(36, 19, 41, 23, Zone2.Machine, "작업실"),
            R(43, 19, 51, 25, Zone2.Machine, "동관 기계실"),
            R(53, 15, 58, 21, Zone2.Machine, "보일러실"),
            R(56, 23, 56, 33, Zone2.Service, "동측 복도"),
            R(64, 3, 65, 6, Zone2.Basement, "지하 1층"),
            R(66, 5, 79, 5, Zone2.Basement, "지하 복도"),
            R(72, 6, 72, 16, Zone2.Basement, "지하 복도"),
            R(66, 7, 70, 12, Zone2.Morgue, "영안실"),
            R(74, 7, 78, 10, Zone2.Morgue, "부검실"),
            R(74, 12, 79, 16, Zone2.Basement, "지하 기록보관실"),
            R(66, 14, 70, 17, Zone2.Basement, "세탁실"),
            R(67, 1, 71, 3, Zone2.Basement, "배관실")
        };

        private static readonly Vector2Int[] Pillars = { new(25, 15), new(30, 15), new(25, 18), new(30, 18) };

        private static readonly DoorSpec[] Doors =
        {
            D(9, 3, Door2.Ward, true, "Door Bay"),
            D(17, 2, Door2.Ward, false, "Door ER Storage"),
            D(13, 6, Door2.Ward, false, "Door ER Treatment"),
            D(17, 9, Door2.Ward, false, "Door Resus"),
            D(13, 12, Door2.FireDoor, true, "Door ER Exit"),
            D(23, 12, Door2.Metal, false, "Door Stairs"),
            D(28, 12, Door2.Metal, false, "Door Safe Room"),
            D(31, 9, Door2.Metal, false, "Door Generator"),
            D(34, 15, Door2.Ward, false, "Door Outpatient"),
            D(40, 7, Door2.Ward, false, "Door Lobby"),
            D(39, 11, Door2.Ward, false, "Door Pharmacy"),
            D(41, 9, Door2.Ward, false, "Door Admin"),
            D(47, 9, Door2.Ward, false, "Door Clinic"),
            D(47, 3, Door2.Metal, false, "Door Radiology"),
            D(21, 18, Door2.FireDoor, false, "Door Ward"),
            D(11, 21, Door2.Ward, false, "Door 201"),
            D(13, 21, Door2.Ward, false, "Door 202"),
            D(11, 25, Door2.Ward, false, "Door 203"),
            D(13, 25, Door2.Ward, true, "Door Nurse"),
            D(11, 29, Door2.Ward, false, "Door 205"),
            D(13, 29, Door2.Ward, false, "Door Shower"),
            D(11, 32, Door2.Ward, false, "Door Linen"),
            D(17, 25, Door2.Ward, false, "Door Day Room"),
            G(27, 21, Door2.Shutter, "Gate North Shutter", "방화셔터가 내려와 있다. 방재실 제어반에서 올릴 수 있을 것 같다."),
            G(12, 34, Door2.Bars, "Gate Ward Back", "꿈쩍도 않는다. 반대편에 빗장이 걸려 있다."),
            G(34, 35, Door2.Research, "Gate Research West", "격리 차단문이다. 어딘가의 장치와 잠금이 물려 있다."),
            G(20, 36, Door2.Card, "Gate Control", "카드 리더에 빨간 불이 들어와 있다. 출입 카드가 필요하다."),
            D(23, 38, Door2.Metal, false, "Door Control Room"),
            D(19, 39, Door2.Metal, false, "Door Server"),
            D(16, 37, Door2.Ward, false, "Door Inner Corridor"),
            D(14, 39, Door2.Metal, false, "Door Relay"),
            D(35, 36, Door2.Ward, false, "Door Lab"),
            D(42, 36, Door2.Ward, false, "Door OR"),
            D(49, 36, Door2.Ward, false, "Door PI Office"),
            D(55, 36, Door2.Metal, false, "Door Specimen"),
            D(47, 34, Door2.Ward, false, "Door Observation"),
            D(43, 31, Door2.Ward, true, "Door Prep"),
            G(34, 17, Door2.Shutter, "Gate East Shutter", "방화셔터가 내려와 있다. 방재실 제어반에서 올릴 수 있을 것 같다."),
            D(39, 18, Door2.Metal, false, "Door Workshop"),
            D(47, 18, Door2.Metal, false, "Door Machine"),
            D(56, 22, Door2.Metal, false, "Door East Corridor"),
            G(56, 34, Door2.Research, "Gate Research East", "격리 차단문이다. 어딘가의 장치와 잠금이 물려 있다."),
            D(71, 9, Door2.Metal, false, "Door Morgue"),
            D(73, 8, Door2.Ward, false, "Door Autopsy"),
            D(73, 14, Door2.Ward, false, "Door Archive B1"),
            D(71, 15, Door2.Ward, false, "Door Laundry"),
            D(69, 4, Door2.Metal, false, "Door Pipes")
        };

        private static Room R(int x0, int y0, int x1, int y1, Zone2 zone, string name) =>
            new() { Area = new RectInt(x0, y0, x1 - x0 + 1, y1 - y0 + 1), Zone = zone, Name = name };

        private static DoorSpec D(int x, int y, Door2 look, bool open, string name) =>
            new() { Cell = new Vector2Int(x, y), Look = look, StartOpen = open, Name = name };

        private static DoorSpec G(int x, int y, Door2 look, string name, string message) =>
            new() { Cell = new Vector2Int(x, y), Look = look, Name = name, Locked = true, LockedMessage = message };

        // -1 빈칸, 0~ 바닥(구역), 100+ 벽(구역)
        private const int Void = -1;
        private const int WallBase = 100;

        private static int[,] LayoutGrid()
        {
            var grid = new int[MapW, MapH];
            for (int x = 0; x < MapW; x++)
            for (int y = 0; y < MapH; y++) grid[x, y] = Void;

            foreach (Room room in Rooms)
                foreach (Vector2Int cell in room.Area.allPositionsWithin)
                    grid[cell.x, cell.y] = (int)room.Zone;
            foreach (DoorSpec door in Doors)
                grid[door.Cell.x, door.Cell.y] = (int)NeighbourZone(grid, door.Cell);

            // 바닥 둘레의 빈칸은 벽. 맞닿은 바닥 구역의 벽 재질을 따른다. 홀 기둥도 벽으로 바꾼다.
            var pillars = new HashSet<Vector2Int>(Pillars);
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

        private static Zone2 NeighbourZone(int[,] grid, Vector2Int cell)
        {
            foreach (Vector2Int d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                if (IsFloor(grid, cell.x + d.x, cell.y + d.y)) return (Zone2)grid[cell.x + d.x, cell.y + d.y];
            return Zone2.Ward;
        }

        private static bool In(int x, int y) => x >= 0 && y >= 0 && x < MapW && y < MapH;
        private static bool IsFloor(int[,] g, int x, int y) => In(x, y) && g[x, y] >= 0 && g[x, y] < WallBase;
        private static bool IsWall(int[,] g, int x, int y) => In(x, y) && g[x, y] >= WallBase;

        private static string Ascii(int[,] grid)
        {
            var doorCells = new HashSet<Vector2Int>();
            foreach (DoorSpec door in Doors) doorCells.Add(door.Cell);
            var sb = new StringBuilder();
            for (int y = MapH - 1; y >= 0; y--)
            {
                sb.Append(y.ToString().PadLeft(3)).Append(' ');
                for (int x = 0; x < MapW; x++)
                {
                    int v = grid[x, y];
                    char c = v == Void ? ' ' : v >= WallBase ? '#' : "aehksgopxwncrkmbt"[v];
                    if (doorCells.Contains(new Vector2Int(x, y))) c = 'D';
                    sb.Append(c);
                }
                sb.AppendLine();
            }
            File.WriteAllText(Path.Combine(Directory.GetParent(Application.dataPath)!.FullName, "Temp", "claude2_map.txt"), sb.ToString());
            return sb.ToString();
        }
    }
}
