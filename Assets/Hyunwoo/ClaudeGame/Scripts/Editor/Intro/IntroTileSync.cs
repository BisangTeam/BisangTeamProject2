using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // RealHyunzun_Main에서 타일 팔레트로 칠할 때 벽·바닥을 알맞은 타일맵에 맞춰 준다.
    //   - 벽 타일(IW_)은 어디에 칠해도 Walls로 가고, 같은 칸의 바닥은 지운다.
    //   - 바닥 타일(IF_)은 어디에 칠해도 Bottom으로 가고, 같은 칸의 벽은 지운다.
    //   - Walls가 바뀌면 소리 길찾기용 Walls_LoudPlace도 같이 바꾼다.
    // 그래서 팔레트에서 Active Tilemap을 신경 쓰지 않고 칠해도 된다. 다른 씬에서는 아무것도 하지 않는다.
    // 끄려면 메뉴 Tools/Claude Game/Intro/Auto Sort Painted Tiles 체크를 푼다.
    [InitializeOnLoad]
    internal static class IntroTileSync
    {
        private const string MenuPath = "Tools/Claude Game/Intro/Auto Sort Painted Tiles";
        private const string PrefKey = "IntroTileSync.Enabled";
        private static bool _busy;

        static IntroTileSync()
        {
            Tilemap.tilemapTileChanged -= OnTilesChanged;
            Tilemap.tilemapTileChanged += OnTilesChanged;
        }

        private static bool Enabled => EditorPrefs.GetBool(PrefKey, true);

        [MenuItem(MenuPath)]
        private static void Toggle() => EditorPrefs.SetBool(PrefKey, !Enabled);

        [MenuItem(MenuPath, true)]
        private static bool ToggleValidate()
        {
            Menu.SetChecked(MenuPath, Enabled);
            return true;
        }

        private static void OnTilesChanged(Tilemap map, Tilemap.SyncTile[] changes)
        {
            if (_busy || !Enabled || Application.isPlaying || map == null) return;
            if (map.gameObject.scene.path != IntroBuilder.ScenePath) return;
            Transform group = map.transform.parent;
            if (group == null || group.name != "Raycast Map") return;
            Tilemap walls = Get(group, "Walls"), bottom = Get(group, "Bottom"), loud = Get(group, "Walls_LoudPlace");
            if (walls == null || bottom == null || (map != walls && map != bottom)) return;

            _busy = true;
            try
            {
                var touched = loud != null ? new Object[] { walls, bottom, loud } : new Object[] { walls, bottom };
                Undo.RecordObjects(touched, "도입부 타일 맞추기");
                foreach (Tilemap.SyncTile change in changes)
                {
                    Vector3Int cell = change.position;
                    TileBase tile = change.tile;
                    string name = tile != null ? tile.name : string.Empty;
                    bool wallTile = name.StartsWith(IntroBuilder.WallPrefix);
                    bool floorTile = name.StartsWith(IntroBuilder.FloorPrefix);

                    if (map == walls)
                    {
                        if (floorTile)
                        {
                            // 바닥 타일을 벽 층에 칠했다: 바닥 층으로 옮긴다.
                            walls.SetTile(cell, null);
                            bottom.SetTile(cell, tile);
                            if (loud != null) loud.SetTile(cell, null);
                        }
                        else
                        {
                            // 벽을 칠했거나 지웠다.
                            if (loud != null) loud.SetTile(cell, tile);
                            if (tile != null && bottom.HasTile(cell)) bottom.SetTile(cell, null);
                        }
                    }
                    else if (wallTile)
                    {
                        // 벽 타일을 바닥 층에 칠했다: 벽 층으로 옮긴다.
                        bottom.SetTile(cell, null);
                        walls.SetTile(cell, tile);
                        if (loud != null) loud.SetTile(cell, tile);
                    }
                    else if (tile != null && walls.HasTile(cell))
                    {
                        // 벽 자리에 바닥을 칠했다: 벽을 걷어낸다.
                        walls.SetTile(cell, null);
                        if (loud != null) loud.SetTile(cell, null);
                    }
                }
            }
            finally
            {
                _busy = false;
            }
        }

        private static Tilemap Get(Transform group, string name)
        {
            Transform child = group.Find(name);
            return child != null ? child.GetComponent<Tilemap>() : null;
        }
    }
}
