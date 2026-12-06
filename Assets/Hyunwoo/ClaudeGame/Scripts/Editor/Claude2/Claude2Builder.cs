using System.Collections.Generic;
using System.IO;
using System.Linq;
using Hyunwoo._Scripts.Gameplay;
using Hyunwoo._Scripts.RenderCore;
using Hyunwoo._Scripts.Save;
using Hyunwoo._Scripts.Write;
using Hyunwoo.HumanBodySystem;
using Hyunwoo.Raycasting2D.Scripts;
using NavMeshPlus.Components;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // RealHyunzun_Claude 2 씬을 처음부터 다시 만든다. 1편(RealHyunzun_Claude)의 런타임 부품과 소품 텍스처를 그대로 쓰고,
    // 맵·기록물·연출만 새로 깐다. 메뉴: Tools/Claude Game/Rebuild Scene 2
    // 그림 방침 (AGENTS.md, 예외 없음): 실사 로우폴리. 부피 있는 물체는 RaycastBox2D·LowPolyProp·LowPolyPlant 입체로, 겉면은 사진을 줄인 텍스처(PhotoSurface, Photo)로 만든다.
    // 만화풍·외곽선·단색 동그라미 잎·부피 있는 물체의 빌보드는 쓰지 않는다. 다시 지으면 보고 끝의 "그림 방침 검사" 줄을 확인한다.
    public static partial class Claude2Builder
    {
        public const string ScenePath = "Assets/Hyunwoo/Scene2/RealHyunzun_Claude 2.unity";
        private const string Root = "Assets/Hyunwoo/ClaudeGame/Claude2/";

        [MenuItem("Tools/Claude Game/Rebuild Scene 2")]
        public static void RebuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Debug.Log(Rebuild());
        }

        public static string Rebuild()
        {
            Report.Clear();
            string project = Directory.GetParent(Application.dataPath)!.FullName;
            foreach (string folder in new[] { "Records", "Missions", "NavMesh" })
                Directory.CreateDirectory(Path.Combine(project, Root + folder));
            foreach (string folder in new[] { "Decor", "Documents" })
                Directory.CreateDirectory(Path.Combine(project, TexRoot + folder));
            AssetDatabase.Refresh();

            // 씬을 먼저 연다. 나중에 열면 그 사이 만든 에셋 참조가 정리되어 사라진다.
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            BuildTextures();
            BuildArt();
            ImportPending();
            BuildDocuments();
            ImportSprites();

            Tiles2 tiles = BuildTiles();
            Records2 records = BuildRecords();
            Missions2 missions = BuildMissions();

            BuildLevel(scene, tiles, records, missions);
            BakeNavMesh(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Report.AppendLine(ArtPolicyCheck.Report(scene));
            Report.Insert(0, "RealHyunzun_Claude 2 재구성 완료\n");
            return Report.ToString();
        }

        #region 타일

        private sealed class Tiles2
        {
            public readonly Dictionary<Zone2, Tile> Wall = new();
            public readonly Dictionary<Zone2, Tile> Floor = new();
            public readonly Dictionary<Zone2, Texture2D> WallTexture = new();
            public readonly Dictionary<Zone2, Texture2D> FloorTexture = new();
        }

        private static Tiles2 BuildTiles()
        {
            var square = AssetDatabase.LoadAllAssetsAtPath("Assets/Hyunwoo/Raycasting2D/Tiles/WallSquare.png").OfType<Sprite>().FirstOrDefault();
            var t = new Tiles2();
            var wall = new Dictionary<Zone2, string>
            {
                [Zone2.Garage] = "wall_garage", [Zone2.Er] = "wall_er", [Zone2.Hall] = "wall_lobby", [Zone2.Stair] = "wall_service",
                [Zone2.Safe] = "wall_safe", [Zone2.GeneratorRoom] = "wall_machine", [Zone2.Outpatient] = "wall_lobby",
                [Zone2.Pharmacy] = "wall_lab", [Zone2.Radiology] = "wall_control", [Zone2.Ward] = "wall_ward", [Zone2.North] = "wall_ward",
                [Zone2.Control] = "wall_control", [Zone2.Research] = "wall_lab", [Zone2.Service] = "wall_service",
                [Zone2.Machine] = "wall_machine", [Zone2.Basement] = "wall_basement", [Zone2.Morgue] = "wall_morgue"
            };
            var floor = new Dictionary<Zone2, string>
            {
                [Zone2.Garage] = "floor_concrete", [Zone2.Er] = "floor_lab", [Zone2.Hall] = "floor_terrazzo", [Zone2.Stair] = "floor_concrete",
                [Zone2.Safe] = "floor_vinyl", [Zone2.GeneratorRoom] = "floor_industrial", [Zone2.Outpatient] = "floor_terrazzo",
                [Zone2.Pharmacy] = "floor_lab", [Zone2.Radiology] = "floor_vinyl", [Zone2.Ward] = "floor_vinyl", [Zone2.North] = "floor_vinyl",
                [Zone2.Control] = "floor_vinyl", [Zone2.Research] = "floor_lab", [Zone2.Service] = "floor_concrete",
                [Zone2.Machine] = "floor_industrial", [Zone2.Basement] = "floor_concrete", [Zone2.Morgue] = "floor_morgue"
            };
            foreach (Zone2 zone in System.Enum.GetValues(typeof(Zone2)))
            {
                t.WallTexture[zone] = Surface(wall[zone]);
                t.FloorTexture[zone] = Surface(floor[zone]);
                t.Wall[zone] = MakeTile("W2_" + zone, square, new Color(0.38f, 0.45f, 0.45f), Tile.ColliderType.Grid);
                t.Floor[zone] = MakeTile("F2_" + zone, square, new Color(0.72f, 0.74f, 0.7f), Tile.ColliderType.None);
            }
            AssetDatabase.SaveAssets();
            return t;
        }

        #endregion

        #region 씬 바탕

        private static void ClearOldContent(Ctx2 c)
        {
            foreach (string path in new[] { "Left/Raycast Sprites", "Left/Raycast Environment" })
            {
                GameObject group = Find(c.Scene, path);
                if (group == null) continue;
                for (int i = group.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(group.transform.GetChild(i).gameObject);
            }
            foreach (string name in new[] { "Claude Missions", "Claude Director", "Claude2 Missions", "Claude2 Director" })
            {
                GameObject old = c.Scene.GetRootGameObjects().FirstOrDefault(g => g.name == name);
                if (old != null) Object.DestroyImmediate(old);
            }
            // 1편 씬을 복사해 온 것이라 1편 레벨이 남아 있을 수 있다.
            Transform left = Find(c.Scene, "Left").transform;
            foreach (string name in new[] { "Claude Level", "Claude2 Level" })
            {
                Transform old = left.Find(name);
                if (old != null) Object.DestroyImmediate(old.gameObject);
            }
        }

        private static void PaintTilemaps(Ctx2 c)
        {
            var walls = Find(c.Scene, "Left/Raycast Map/Walls").GetComponent<Tilemap>();
            var loud = Find(c.Scene, "Left/Raycast Map/Walls_LoudPlace").GetComponent<Tilemap>();
            var bottom = Find(c.Scene, "Left/Raycast Map/Bottom").GetComponent<Tilemap>();
            walls.ClearAllTiles();
            loud.ClearAllTiles();
            bottom.ClearAllTiles();

            for (int x = 0; x < MapW; x++)
            for (int y = 0; y < MapH; y++)
            {
                int v = c.Grid[x, y];
                var cell = new Vector3Int(x, y, 0);
                if (v >= WallBase)
                {
                    Tile tile = c.Tiles.Wall[(Zone2)(v - WallBase)];
                    walls.SetTile(cell, tile);
                    loud.SetTile(cell, tile);
                }
                else if (v >= 0) bottom.SetTile(cell, c.Tiles.Floor[(Zone2)v]);
            }
            walls.CompressBounds();
            loud.CompressBounds();
            bottom.CompressBounds();

            var modifier = bottom.GetComponent<NavMeshModifierTilemap>();
            if (modifier == null) return;
            var so = new SerializedObject(modifier);
            SerializedProperty list = so.FindProperty("m_TileModifiers");
            list.arraySize = c.Tiles.Floor.Count;
            int i = 0;
            foreach (Tile tile in c.Tiles.Floor.Values)
            {
                SerializedProperty e = list.GetArrayElementAtIndex(i++);
                e.FindPropertyRelative("tile").objectReferenceValue = tile;
                e.FindPropertyRelative("overrideArea").boolValue = true;
                e.FindPropertyRelative("area").intValue = 0;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            modifier.CacheModifiers();
        }

        private static void SetupRenderer(Ctx2 c)
        {
            c.View = Find(c.Scene, "Left/Raycast Renderer").GetComponent<RaycastRenderer2D>();
            var so = new SerializedObject(c.View);
            Pairs(so.FindProperty("wallTextures"), c.Tiles.Wall, c.Tiles.WallTexture);
            Pairs(so.FindProperty("floorTextures"), c.Tiles.Floor, c.Tiles.FloorTexture);
            so.FindProperty("floorTilemap").objectReferenceValue = Find(c.Scene, "Left/Raycast Map/Bottom").GetComponent<Tilemap>();
            so.FindProperty("defaultWallTexture").objectReferenceValue = c.Tiles.WallTexture[Zone2.Ward];
            so.FindProperty("floorTexture").objectReferenceValue = c.Tiles.FloorTexture[Zone2.Ward];
            so.FindProperty("ceilingTexture").objectReferenceValue = Surface("ceiling");
            so.FindProperty("maxDistance").floatValue = 12f;
            so.FindProperty("ambientBrightness").floatValue = 0.5f;
            so.FindProperty("shadowStartDistance").floatValue = 2.2f;
            so.FindProperty("shadowEndDistance").floatValue = 12f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Pairs(SerializedProperty array, Dictionary<Zone2, Tile> tiles, Dictionary<Zone2, Texture2D> textures)
        {
            array.arraySize = tiles.Count;
            int i = 0;
            foreach (var pair in tiles)
            {
                SerializedProperty e = array.GetArrayElementAtIndex(i++);
                e.FindPropertyRelative("tile").objectReferenceValue = pair.Value;
                e.FindPropertyRelative("texture").objectReferenceValue = textures[pair.Key];
            }
        }

        private static void SetupPlayer(Ctx2 c)
        {
            c.Player = Find(c.Scene, "Left/Map Player");
            c.PlayerBody = c.Player.GetComponent<Rigidbody2D>();
            c.Inventory = c.Player.GetComponent<PlayerInventory>();
            c.Player.transform.SetPositionAndRotation(new Vector3(4.6f, 3.2f, 0f), Quaternion.Euler(0f, 0f, -90f));
            var save = c.Player.GetComponent<CheckpointSave>();
            if (save != null) Object.DestroyImmediate(save);

            var hiding = Add<HidingController2D>(c.Player);
            S(hiding, "playerMove", c.Player.GetComponent<PlayerMove>());
            S(hiding, "raycastRenderer", c.View);
            c.KeyRing = Add<KeyRing>(c.Player);

            var interactor = Add<PlayerInteractor>(c.Player);
            S(interactor, "wallMask", 1 << WallLayer);
            S(interactor, "move", c.Player.GetComponent<PlayerMove>());
            S(interactor, "hiding", hiding);
            S(interactor, "bodyCollider", c.Player.GetComponent<CircleCollider2D>());

            foreach (string path in new[] { "Camera/Main Camera", "Left/Map Player/Map Marker/MineMap" })
            {
                GameObject go = Find(c.Scene, path);
                var listener = go != null ? go.GetComponent<AudioListener>() : null;
                if (listener != null) listener.enabled = false;
            }
            c.Reader = Find(c.Scene, "Left/MapCanvas/Map Panel/Map View").GetComponent<RaycastDocumentReader>();
            GameObject controls = Find(c.Scene, "Left/MapCanvas/Map Panel/Map View/Controls");
            if (controls != null) controls.SetActive(false);
        }

        private static void SetupHud(Ctx2 c)
        {
            GameObject panel = Find(c.Scene, "Left/MapCanvas/Map Panel");
            Transform old = panel.transform.Find("Claude HUD");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var hudGo = new GameObject("Claude HUD", typeof(RectTransform));
            var rect = (RectTransform)hudGo.transform;
            rect.SetParent(panel.transform, false);
            var view = (RectTransform)Find(c.Scene, "Left/MapCanvas/Map Panel/Map View").transform;
            rect.anchorMin = view.anchorMin;
            rect.anchorMax = view.anchorMax;
            rect.offsetMin = view.offsetMin;
            rect.offsetMax = view.offsetMax;
            rect.SetSiblingIndex(view.GetSiblingIndex() + 1);
            hudGo.layer = view.gameObject.layer;
            c.Hud = hudGo.AddComponent<HudOverlay>();
            S(c.Hud, "mapArea", rect);
            S(c.Hud, "font", Font());
            S(c.Hud, "screenCamera", Find(c.Scene, "Camera/Main Camera").GetComponent<Camera>());
            S(c.Hud, "bloodOverlay", Find(c.Scene, "Right/PlayerUI/BloodCanvas").GetComponent<RawImage>());
            S(c.Player.GetComponent<PlayerInteractor>(), "hud", c.Hud);
        }

        private static void BakeNavMesh(Scene scene)
        {
            GameObject go = Find(scene, "Left/NavMesh");
            var surface = go != null ? go.GetComponent<NavMeshSurface>() : null;
            if (surface == null)
            {
                Report.AppendLine("NavMeshSurface 없음");
                return;
            }
            surface.BuildNavMesh();
            NavMeshData data = surface.navMeshData;
            if (data == null)
            {
                Report.AppendLine("NavMesh 굽기 실패");
                return;
            }
            const string path = Root + "NavMesh/NavMesh-Claude2.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(data, path);
            S(surface, "m_NavMeshData", data);
            NavMeshTriangulation triangulation = NavMesh.CalculateTriangulation();
            Report.AppendLine($"NavMesh 정점 {triangulation.vertices.Length}, 삼각형 {triangulation.indices.Length / 3}");
        }

        #endregion
    }
}
