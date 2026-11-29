using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    public enum Zone
    {
        Lobby,
        Ward,
        Service,
        Machine,
        Lab,
        Control,
        North
    }

    public static partial class ClaudeGameBuilder
    {
        // 칸 하나 = 1유닛 = 벽 높이(2.7m). 좌표는 왼쪽 아래 (0,0).
        private const int MapW = 32;
        private const int MapH = 25;

        private struct RoomDef
        {
            public RectInt Area;
            public Zone Zone;
            public string Name;
        }

        public enum DoorLook
        {
            Ward,
            Metal,
            Shutter,
            FireDoor
        }

        private struct DoorDef
        {
            public Vector2Int Cell;
            public DoorLook Look;
            public bool StartOpen;
            public string Name;
            public string LockedMessage;
        }

        private static readonly RoomDef[] Rooms =
        {
            R(12, 1, 18, 5, Zone.Lobby, "로비"),
            R(4, 3, 11, 3, Zone.Ward, "서관 복도(가로)"),
            R(3, 3, 3, 15, Zone.Ward, "서관 복도(세로)"),
            R(5, 5, 7, 7, Zone.Ward, "201호"),
            R(9, 5, 10, 7, Zone.Ward, "203호 격리실"),
            R(5, 9, 7, 11, Zone.Ward, "202호"),
            R(5, 13, 7, 15, Zone.Ward, "간호사실"),
            R(9, 9, 10, 15, Zone.Ward, "직원 탈의실"),
            R(12, 8, 13, 15, Zone.Ward, "약제실"),
            R(15, 7, 15, 16, Zone.Service, "북측 통로"),
            R(3, 17, 29, 17, Zone.North, "북측 중앙 복도"),
            R(3, 19, 6, 22, Zone.Ward, "기록보관실"),
            R(9, 19, 14, 23, Zone.Control, "중앙 관제실"),
            R(16, 19, 18, 21, Zone.Machine, "배전실"),
            R(20, 19, 23, 22, Zone.Lab, "책임연구원실"),
            R(17, 8, 21, 15, Zone.Lab, "실험실"),
            R(23, 8, 26, 15, Zone.Lab, "관찰 병실"),
            R(28, 7, 28, 16, Zone.Service, "동측 복도"),
            R(20, 3, 23, 3, Zone.Service, "기계실 통로"),
            R(24, 1, 30, 5, Zone.Machine, "동관 기계실")
        };

        private static readonly DoorDef[] Doors =
        {
            D(4, 6, DoorLook.Ward, false, "Door 201"),
            D(4, 10, DoorLook.Ward, false, "Door 202"),
            D(4, 14, DoorLook.Ward, true, "Door Nurse"),
            D(9, 4, DoorLook.Ward, false, "Door 203"),
            D(8, 14, DoorLook.Ward, false, "Door Lockers"),
            D(14, 11, DoorLook.Ward, false, "Door Pharmacy"),
            D(16, 10, DoorLook.Ward, false, "Door Lab West"),
            D(19, 16, DoorLook.Ward, false, "Door Lab North"),
            D(22, 12, DoorLook.Ward, false, "Door Lab Between"),
            D(27, 10, DoorLook.Ward, false, "Door Observation East"),
            D(5, 18, DoorLook.Ward, false, "Door Archive"),
            D(11, 18, DoorLook.Metal, false, "Door Control"),
            D(17, 18, DoorLook.Metal, false, "Door Relay"),
            D(21, 18, DoorLook.Ward, false, "Door Office"),
            G(19, 3, DoorLook.Metal, "Gate Service", "잠겨 있다. 전자 잠금장치에 불이 꺼져 있다."),
            G(15, 6, DoorLook.Shutter, "Gate Lobby Shutter", "셔터가 내려와 있다. 전원이 없다."),
            G(3, 16, DoorLook.FireDoor, "Gate Ward Fire Door", "방화문이 꿈쩍도 않는다. 자석 잠금이 걸려 있다."),
            G(28, 6, DoorLook.Shutter, "Gate Machine Shutter", "셔터가 내려와 있다.")
        };

        private static RoomDef R(int x0, int y0, int x1, int y1, Zone zone, string name) =>
            new() { Area = new RectInt(x0, y0, x1 - x0 + 1, y1 - y0 + 1), Zone = zone, Name = name };

        private static DoorDef D(int x, int y, DoorLook look, bool open, string name) =>
            new() { Cell = new Vector2Int(x, y), Look = look, StartOpen = open, Name = name };

        private static DoorDef G(int x, int y, DoorLook look, string name, string message) =>
            new() { Cell = new Vector2Int(x, y), Look = look, Name = name, LockedMessage = message };

        // -1 빈칸, 0~ 바닥(구역), 100+ 벽(구역)
        private const int Void = -1;
        private const int WallBase = 100;

        private static int[,] LayoutGrid()
        {
            var grid = new int[MapW, MapH];
            for (int x = 0; x < MapW; x++)
            for (int y = 0; y < MapH; y++) grid[x, y] = Void;

            foreach (RoomDef room in Rooms)
                foreach (Vector2Int cell in room.Area.allPositionsWithin)
                    grid[cell.x, cell.y] = (int)room.Zone;

            foreach (DoorDef door in Doors)
            {
                Zone zone = NeighbourZone(grid, door.Cell);
                grid[door.Cell.x, door.Cell.y] = (int)zone;
            }

            // 바닥 주변 빈칸은 벽. 맞닿은 바닥 구역의 벽 재질을 따른다.
            var walls = new List<(int x, int y, int zone)>();
            for (int x = 0; x < MapW; x++)
            for (int y = 0; y < MapH; y++)
            {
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

        private static Zone NeighbourZone(int[,] grid, Vector2Int cell)
        {
            foreach (Vector2Int d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                if (IsFloor(grid, cell.x + d.x, cell.y + d.y)) return (Zone)grid[cell.x + d.x, cell.y + d.y];
            return Zone.Ward;
        }

        private static bool In(int x, int y) => x >= 0 && y >= 0 && x < MapW && y < MapH;
        private static bool IsFloor(int[,] g, int x, int y) => In(x, y) && g[x, y] >= 0 && g[x, y] < WallBase;
        private static bool IsWall(int[,] g, int x, int y) => In(x, y) && g[x, y] >= WallBase;

        private static string Ascii(int[,] grid)
        {
            var doorCells = new HashSet<Vector2Int>();
            foreach (DoorDef door in Doors) doorCells.Add(door.Cell);
            var sb = new StringBuilder();
            for (int y = MapH - 1; y >= 0; y--)
            {
                sb.Append(y.ToString().PadLeft(3)).Append(' ');
                for (int x = 0; x < MapW; x++)
                {
                    int v = grid[x, y];
                    char c = v == Void ? ' ' : v >= WallBase ? "LWSMKCN"[v - WallBase] : '.';
                    if (doorCells.Contains(new Vector2Int(x, y))) c = 'D';
                    sb.Append(c);
                }
                sb.AppendLine();
            }
            File.WriteAllText(Path.Combine(Directory.GetParent(Application.dataPath)!.FullName, "Temp", "claude_map.txt"), sb.ToString());
            return sb.ToString();
        }
    }
}
