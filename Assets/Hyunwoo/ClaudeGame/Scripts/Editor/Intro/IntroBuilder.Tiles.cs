using System.Collections.Generic;
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 도입부 벽·바닥 타일과 타일 팔레트.
    // 타일 그림은 실제 벽·바닥 텍스처를 줄인 것이라 씬 뷰와 팔레트에서 어떤 타일인지 보인다 (게임 화면에는 쓰이지 않는다).
    // 구역마다 테두리 색이 다르다: 반입실 주황, 물류 갈색, 직원 초록, 관리실 파랑, 출입 전실 청록, 메인 홀 크림.
    // 벽 타일은 가장자리가 어둡고 굵다.
    //
    // 맵 고치기: Window → 2D → Tile Palette에서 "도입부 타일 팔레트"를 골라 칠한다.
    // RealHyunzun_Main에서는 어느 타일맵을 골라 칠하든 벽은 Walls(+Walls_LoudPlace)로, 바닥은 Bottom으로 알아서 옮겨진다 (IntroTileSync).
    public static partial class IntroBuilder
    {
        private const string PalettePath = Root + "Tiles/도입부 타일 팔레트.prefab";
        private const string TileSpriteDir = Root + "Tiles/Sprites/";
        public const string WallPrefix = "IW_";
        public const string FloorPrefix = "IF_";

        private static readonly Dictionary<IntroZone, Color32> ZoneMark = new()
        {
            [IntroZone.Bay] = new Color32(214, 160, 60, 255),
            [IntroZone.Logistics] = new Color32(150, 100, 60, 255),
            [IntroZone.Staff] = new Color32(76, 150, 96, 255),
            [IntroZone.Control] = new Color32(76, 116, 190, 255),
            [IntroZone.Passage] = new Color32(64, 156, 156, 255),
            [IntroZone.Hall] = new Color32(226, 214, 172, 255),
            [IntroZone.Ward] = new Color32(206, 170, 196, 255),
            [IntroZone.Care] = new Color32(150, 196, 214, 255),
            [IntroZone.Transfer] = new Color32(120, 110, 104, 255),
            [IntroZone.Clinic] = new Color32(196, 90, 84, 255),
            [IntroZone.Exam] = new Color32(232, 236, 240, 255),
            [IntroZone.Restricted] = new Color32(230, 200, 40, 255),
            [IntroZone.Restroom] = new Color32(90, 180, 200, 255),
            [IntroZone.Lab] = new Color32(140, 200, 140, 255),
            [IntroZone.Office] = new Color32(170, 150, 210, 255),
            [IntroZone.Holding] = new Color32(150, 40, 40, 255),
            [IntroZone.Core] = new Color32(240, 120, 30, 255),
            [IntroZone.Service] = new Color32(80, 90, 110, 255),
            [IntroZone.Garden] = new Color32(70, 150, 60, 255),
            [IntroZone.Surgery] = new Color32(120, 190, 170, 255),
            [IntroZone.Annex] = new Color32(170, 166, 150, 255)
        };

        private sealed class IntroTiles
        {
            public readonly Dictionary<IntroZone, Tile> Wall = new();
            public readonly Dictionary<IntroZone, Tile> Floor = new();
            public readonly Dictionary<IntroZone, Texture2D> WallTexture = new();
            public readonly Dictionary<IntroZone, Texture2D> FloorTexture = new();
        }

        private static IntroTiles BuildTiles()
        {
            var t = new IntroTiles();
            var wall = new Dictionary<IntroZone, string>
            {
                [IntroZone.Bay] = "wall_garage", [IntroZone.Logistics] = "wall_basement", [IntroZone.Staff] = "wall_safe",
                [IntroZone.Control] = "wall_control", [IntroZone.Passage] = "wall_safe", [IntroZone.Hall] = "wall_lobby",
                [IntroZone.Ward] = "wall_ward", [IntroZone.Care] = "wall_safe", [IntroZone.Transfer] = "wall_service",
                [IntroZone.Clinic] = "wall_er", [IntroZone.Exam] = "wall_tile", [IntroZone.Restricted] = "wall_machine",
                [IntroZone.Restroom] = "wall_tile", [IntroZone.Lab] = "wall_lab", [IntroZone.Office] = "wall_control",
                [IntroZone.Holding] = "wall_basement", [IntroZone.Core] = "wall_machine", [IntroZone.Service] = "wall_service",
                [IntroZone.Garden] = "wall_ward", [IntroZone.Surgery] = "wall_or", [IntroZone.Annex] = "wall_annex"
            };
            var floor = new Dictionary<IntroZone, string>
            {
                [IntroZone.Bay] = "floor_concrete", [IntroZone.Logistics] = "floor_industrial", [IntroZone.Staff] = "floor_vinyl",
                [IntroZone.Control] = "floor_vinyl", [IntroZone.Passage] = "floor_vinyl", [IntroZone.Hall] = "floor_terrazzo",
                [IntroZone.Ward] = "floor_vinyl", [IntroZone.Care] = "floor_vinyl", [IntroZone.Transfer] = "floor_concrete",
                [IntroZone.Clinic] = "floor_terrazzo", [IntroZone.Exam] = "floor_lab", [IntroZone.Restricted] = "floor_industrial",
                [IntroZone.Restroom] = "floor_morgue", [IntroZone.Lab] = "floor_lab", [IntroZone.Office] = "floor_vinyl",
                [IntroZone.Holding] = "floor_concrete", [IntroZone.Core] = "floor_industrial", [IntroZone.Service] = "floor_industrial",
                [IntroZone.Garden] = "floor_garden", [IntroZone.Surgery] = "floor_lab", [IntroZone.Annex] = "floor_concrete"
            };
            // 정원 바닥·하늘은 Intro/Textures에 코드로 그린다. 타일 그림이 그 텍스처를 줄여 쓰므로 타일보다 먼저 만든다.
            GardenSurfaces();
            TileWall();
            // 2구역 벽 (수술실 타일, 증축 콘크리트). IntroBuilder.Zone2Art.cs
            Zone2Surfaces();
            foreach (IntroZone zone in System.Enum.GetValues(typeof(IntroZone)))
            {
                t.WallTexture[zone] = Surface(wall[zone]) ?? T(wall[zone]);
                t.FloorTexture[zone] = Surface(floor[zone]) ?? T(floor[zone]);
                Sprite wallSprite = TileSprite(WallPrefix + zone, t.WallTexture[zone], zone, true);
                Sprite floorSprite = TileSprite(FloorPrefix + zone, t.FloorTexture[zone], zone, false);
                t.Wall[zone] = MakeIntroTile(WallPrefix + zone, wallSprite, Tile.ColliderType.Grid);
                t.Floor[zone] = MakeIntroTile(FloorPrefix + zone, floorSprite, Tile.ColliderType.None);
            }
            AssetDatabase.SaveAssets();
            return t;
        }

        private static Tile MakeIntroTile(string name, Sprite sprite, Tile.ColliderType collider)
        {
            string path = Root + "Tiles/" + name + ".asset";
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                AssetDatabase.CreateAsset(tile, path);
            }
            tile.sprite = sprite;
            tile.color = Color.white;
            tile.colliderType = collider;
            EditorUtility.SetDirty(tile);
            return tile;
        }

        // 32×32 타일 그림: 텍스처를 줄이고 구역 색 테두리를 두른다. 벽은 어둡게, 테두리를 굵게.
        private static Sprite TileSprite(string name, Texture2D source, IntroZone zone, bool isWall)
        {
            const int size = 32;
            PixelCanvas p = source != null ? PixelCanvas.From(source, size, size) : new PixelCanvas(size, size, 1);
            if (source == null) p.Fill(new Color32(120, 120, 116, 255));
            Color32 mark = ZoneMark[zone];
            if (isWall)
            {
                for (int i = 0; i < p.C.Length; i++) p.Scale(i % size, i / size, 0.62f);
                p.Frame(0, 0, size, size, new Color32(20, 22, 22, 255));
                p.Frame(1, 1, size - 2, size - 2, new Color32(20, 22, 22, 255));
                p.Rect(2, size - 6, size - 4, 4, mark);
            }
            else
            {
                p.Frame(0, 0, size, size, mark);
            }

            string path = TileSpriteDir + name + ".png";
            string full = Path.Combine(Directory.GetParent(Application.dataPath)!.FullName, path);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.SetPixels32(p.C);
            tex.Apply();
            File.WriteAllBytes(full, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            if (AssetImporter.GetAtPath(path) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = size;
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // 팔레트는 없을 때만 만든다. 팀이 팔레트에 타일을 더 넣어도 덮어쓰지 않는다.
        // 윗줄 벽, 아랫줄 바닥 (왼쪽부터 IntroZone 순서: 반입실, 물류, 직원, 관리실, 출입 전실, 메인 홀, 병동 …).
        // 이미 있는 팔레트에는 빠진 구역 타일만 오른쪽에 덧붙인다.
        private static void BuildPalette(IntroTiles tiles)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PalettePath) != null)
            {
                AppendPalette(tiles);
                return;
            }
            var root = new GameObject(Path.GetFileNameWithoutExtension(PalettePath));
            var grid = root.AddComponent<Grid>();
            grid.cellSize = Vector3.one;
            var layer = new GameObject("Layer1");
            layer.transform.SetParent(root.transform, false);
            var map = layer.AddComponent<Tilemap>();
            layer.AddComponent<TilemapRenderer>();
            int x = 0;
            foreach (IntroZone zone in System.Enum.GetValues(typeof(IntroZone)))
            {
                map.SetTile(new Vector3Int(x, 1, 0), tiles.Wall[zone]);
                map.SetTile(new Vector3Int(x, 0, 0), tiles.Floor[zone]);
                x++;
            }
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PalettePath);
            Object.DestroyImmediate(root);
            var settings = ScriptableObject.CreateInstance<GridPalette>();
            settings.name = "Palette Settings";
            settings.cellSizing = GridPalette.CellSizing.Automatic;
            AssetDatabase.AddObjectToAsset(settings, prefab);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(PalettePath);
            Report.AppendLine("타일 팔레트를 만들었다: " + PalettePath);
        }

        private static void AppendPalette(IntroTiles tiles)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(PalettePath);
            var map = root.GetComponentInChildren<Tilemap>();
            if (map == null)
            {
                PrefabUtility.UnloadPrefabContents(root);
                return;
            }
            map.CompressBounds();
            var present = new HashSet<TileBase>();
            foreach (Vector3Int cell in map.cellBounds.allPositionsWithin)
            {
                TileBase tile = map.GetTile(cell);
                if (tile != null) present.Add(tile);
            }
            int x = map.cellBounds.xMax, added = 0;
            foreach (IntroZone zone in System.Enum.GetValues(typeof(IntroZone)))
            {
                if (present.Contains(tiles.Wall[zone]) && present.Contains(tiles.Floor[zone])) continue;
                map.SetTile(new Vector3Int(x, 1, 0), tiles.Wall[zone]);
                map.SetTile(new Vector3Int(x, 0, 0), tiles.Floor[zone]);
                x++;
                added++;
            }
            if (added > 0)
            {
                PrefabUtility.SaveAsPrefabAsset(root, PalettePath);
                Report.AppendLine($"타일 팔레트에 구역 타일 {added}쌍을 덧붙였다.");
            }
            PrefabUtility.UnloadPrefabContents(root);
        }

        #region 메인 홀 이후 칠하기

        // 칠해진 맵에 메인 홀 이후 구역 타일이 하나라도 있으면 이미 병원 전체가 칠해진 것으로 본다.
        private static bool HasHospitalTiles(Scene scene, IntroTiles tiles)
        {
            GameObject go = Find(scene, "Left/Raycast Map/Bottom");
            var bottom = go != null ? go.GetComponent<Tilemap>() : null;
            if (bottom == null) return false;
            foreach (IntroZone zone in System.Enum.GetValues(typeof(IntroZone)))
                if (zone > IntroZone.Hall && bottom.ContainsTile(tiles.Floor[zone])) return true;
            return false;
        }

        // 도입부(손으로 칠한 맵)는 그대로 두고 나머지 칸만 코드 평면으로 채운 격자.
        private static int[,] MergeHospitalGrid(Scene scene, IntroTiles tiles, out HashSet<Vector2Int> keep)
        {
            int[,] painted = ReadGrid(scene, tiles);
            int pw = _gridW, ph = _gridH;
            int[,] grid = LayoutGrid();
            keep = IntroFootprint();
            foreach (Vector2Int cell in keep)
            {
                if (cell.x < 0 || cell.y < 0 || cell.x >= _gridW || cell.y >= _gridH) continue;
                grid[cell.x, cell.y] = cell.x < pw && cell.y < ph ? painted[cell.x, cell.y] : Void;
            }
            return grid;
        }

        // 472번 문을 출입 전실 북쪽 벽(14,5)에서 동쪽 벽(16,9)으로 옮겼다. 두 칸 다 도입부(손으로 칠한 맵) 안이라
        // 다시 칠할 때 빠진다. 그래서 칠해진 맵에 옛 자리가 남아 있으면 이 두 칸만 직접 고친다. 다른 도입부 칸은 건드리지 않는다.
        // 그대로 두면 새 자리는 벽에 묻혀 지나갈 수 없고, 옛 자리는 뚫린 채로 출입 전실과 1구역 아래 복도가 바로 이어진다.
        private static bool MoveHallDoorTiles(Scene scene)
        {
            var walls = Find(scene, "Left/Raycast Map/Walls").GetComponent<Tilemap>();
            var bottom = Find(scene, "Left/Raycast Map/Bottom").GetComponent<Tilemap>();
            Vector2Int o = Cell(14, 5), n = Cell(16, 9);
            var oldDoor = new Vector3Int(o.x, o.y, 0);
            var newDoor = new Vector3Int(n.x, n.y, 0);
            bool changed = false;
            if (walls.GetTile(oldDoor) == null)
            {
                // 같은 벽줄의 이웃 벽 그림을 그대로 쓴다.
                TileBase wall = walls.GetTile(oldDoor + Vector3Int.left) ?? walls.GetTile(oldDoor + Vector3Int.right);
                bottom.SetTile(oldDoor, null);
                walls.SetTile(oldDoor, wall);
                changed = true;
            }
            if (walls.GetTile(newDoor) != null || bottom.GetTile(newDoor) == null)
            {
                // 출입 전실 쪽(서쪽) 바닥 그림을 문 칸까지 깐다.
                walls.SetTile(newDoor, null);
                bottom.SetTile(newDoor, bottom.GetTile(newDoor + Vector3Int.left));
                changed = true;
            }
            return changed;
        }

        // 병원 전체를 칠한 뒤에 코드 평면에 더한 방. 칠해진 맵을 다시 칠하지 않고 이 방들만 채운다.
        // 2구역(Zone2Rooms)과 3구역(Zone3Rooms, 지하)은 통째로 나중에 더한 방이다.
        private static readonly string[] AddedRooms =
            { LabAnteName, "2구역 전체 (IntroBuilder.Zone2Map.cs)", "3구역 전체 (IntroBuilder.Zone3Map.cs)" };

        private static bool IsAdded(Room room) =>
            System.Array.IndexOf(AddedRooms, room.Name) >= 0 || System.Array.IndexOf(Zone2Rooms, room) >= 0 ||
            System.Array.IndexOf(Zone3Rooms, room) >= 0;

        // 더한 방의 바닥 칸은 바닥으로(옛 평면에서 그 자리에 벽이 칠해져 있었으면 바닥으로 바꾼다),
        // 둘레 벽 칸은 아무것도 칠해지지 않은 칸만 벽으로 칠한다. 그 밖의 칸(도입부, 손으로 고친 곳)은 건드리지 않는다.
        private static int PaintAddedRooms(Scene scene, IntroTiles tiles)
        {
            var walls = Find(scene, "Left/Raycast Map/Walls").GetComponent<Tilemap>();
            var bottom = Find(scene, "Left/Raycast Map/Bottom").GetComponent<Tilemap>();
            int[,] layout = LayoutGrid();
            int changed = 0;
            foreach (Room room in HospitalRooms.Concat(Zone2Rooms).Concat(Zone3Rooms))
            {
                if (!IsAdded(room)) continue;
                for (int x = room.Area.xMin - 1; x <= room.Area.xMax; x++)
                for (int y = room.Area.yMin - 1; y <= room.Area.yMax; y++)
                {
                    Vector2Int u = Cell(x, y);
                    if (!In(u.x, u.y)) continue;
                    var cell = new Vector3Int(u.x, u.y, 0);
                    int v = layout[u.x, u.y];
                    bool inside = room.Area.Contains(new Vector2Int(x, y));
                    if (inside)
                    {
                        if (v < 0 || v >= WallBase || (walls.GetTile(cell) == null && bottom.GetTile(cell) != null)) continue;
                        walls.SetTile(cell, null);
                        bottom.SetTile(cell, tiles.Floor[(IntroZone)v]);
                        changed++;
                        continue;
                    }
                    if (walls.GetTile(cell) != null || bottom.GetTile(cell) != null) continue;
                    if (v >= WallBase) walls.SetTile(cell, tiles.Wall[(IntroZone)(v - WallBase)]);
                    else if (v >= 0) bottom.SetTile(cell, tiles.Floor[(IntroZone)v]);
                    else continue;
                    changed++;
                }
            }
            if (changed > 0)
            {
                walls.CompressBounds();
                bottom.CompressBounds();
                // 벽 충돌체(Walls, Walls_LoudPlace)는 저절로 다시 만들어지지 않아 지운 벽이 그대로 막고 있다.
                foreach (var col in Find(scene, "Left/Raycast Map").GetComponentsInChildren<TilemapCollider2D>(true))
                    col.ProcessTilemapChanges();
            }
            return changed;
        }

        // keep 칸(도입부)은 건드리지 않고, 나머지 칸의 타일을 지우고 격자대로 다시 칠한다.
        private static void PaintOutside(Ctx c, HashSet<Vector2Int> keep)
        {
            var walls = Find(c.Scene, "Left/Raycast Map/Walls").GetComponent<Tilemap>();
            var bottom = Find(c.Scene, "Left/Raycast Map/Bottom").GetComponent<Tilemap>();
            walls.CompressBounds();
            bottom.CompressBounds();
            var old = new List<Vector3Int>();
            foreach (Vector3Int cell in walls.cellBounds.allPositionsWithin) old.Add(cell);
            foreach (Vector3Int cell in bottom.cellBounds.allPositionsWithin) old.Add(cell);
            foreach (Vector3Int cell in old)
            {
                if (keep.Contains((Vector2Int)cell)) continue;
                walls.SetTile(cell, null);
                bottom.SetTile(cell, null);
            }
            for (int x = 0; x < c.Grid.GetLength(0); x++)
            for (int y = 0; y < c.Grid.GetLength(1); y++)
            {
                if (keep.Contains(new Vector2Int(x, y))) continue;
                int v = c.Grid[x, y];
                var cell = new Vector3Int(x, y, 0);
                if (v >= WallBase) walls.SetTile(cell, c.Tiles.Wall[(IntroZone)(v - WallBase)]);
                else if (v >= 0) bottom.SetTile(cell, c.Tiles.Floor[(IntroZone)v]);
            }
            walls.CompressBounds();
            bottom.CompressBounds();
            MirrorLoudPlace(c.Scene);
        }

        #endregion

        #region 씬 타일맵 읽기

        private static bool HasPaintedMap(Scene scene, IntroTiles tiles)
        {
            GameObject go = Find(scene, "Left/Raycast Map/Walls");
            var walls = go != null ? go.GetComponent<Tilemap>() : null;
            if (walls == null) return false;
            foreach (Tile tile in tiles.Wall.Values)
                if (walls.ContainsTile(tile)) return true;
            return false;
        }

        // 씬에 칠해진 벽·바닥을 격자로 읽는다. 처음 평면보다 넓게 칠했으면 격자도 그만큼 넓힌다.
        private static int[,] ReadGrid(Scene scene, IntroTiles tiles)
        {
            var walls = Find(scene, "Left/Raycast Map/Walls").GetComponent<Tilemap>();
            var bottom = Find(scene, "Left/Raycast Map/Bottom").GetComponent<Tilemap>();
            var wallZone = new Dictionary<TileBase, IntroZone>();
            var floorZone = new Dictionary<TileBase, IntroZone>();
            foreach (var pair in tiles.Wall) wallZone[pair.Value] = pair.Key;
            foreach (var pair in tiles.Floor) floorZone[pair.Value] = pair.Key;

            walls.CompressBounds();
            bottom.CompressBounds();
            BoundsInt a = walls.cellBounds, b = bottom.cellBounds;
            int xMax = Mathf.Max(a.xMax, b.xMax), yMax = Mathf.Max(a.yMax, b.yMax);
            if (Mathf.Min(a.xMin, b.xMin) < 0 || Mathf.Min(a.yMin, b.yMin) < 0)
                Report.AppendLine("주의: x·y가 0보다 작은 칸에 칠한 타일은 소품 배치와 안내도에서 빠진다.");
            _gridW = Mathf.Max(MapW, xMax);
            _gridH = Mathf.Max(MapH, yMax);
            var grid = new int[_gridW, _gridH];
            for (int x = 0; x < _gridW; x++)
            for (int y = 0; y < _gridH; y++)
            {
                var cell = new Vector3Int(x, y, 0);
                TileBase wall = walls.GetTile(cell);
                if (wall != null)
                {
                    grid[x, y] = WallBase + (int)(wallZone.TryGetValue(wall, out IntroZone wz) ? wz : IntroZone.Staff);
                    continue;
                }
                TileBase floor = bottom.GetTile(cell);
                grid[x, y] = floor != null ? (int)(floorZone.TryGetValue(floor, out IntroZone fz) ? fz : IntroZone.Staff) : Void;
            }
            return grid;
        }

        // 소리 길찾기(LoudPos)가 쓰는 Walls_LoudPlace를 Walls와 같게 맞춘다.
        private static void MirrorLoudPlace(Scene scene)
        {
            var walls = Find(scene, "Left/Raycast Map/Walls").GetComponent<Tilemap>();
            GameObject go = Find(scene, "Left/Raycast Map/Walls_LoudPlace");
            if (go == null) return;
            var loud = go.GetComponent<Tilemap>();
            loud.ClearAllTiles();
            foreach (Vector3Int cell in walls.cellBounds.allPositionsWithin)
            {
                TileBase tile = walls.GetTile(cell);
                if (tile != null) loud.SetTile(cell, tile);
            }
            loud.CompressBounds();
        }

        #endregion
    }
}
