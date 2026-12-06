using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // RealHyunzun_Claude 씬을 처음부터 다시 만든다.
    // 텍스처·타일·기록물·임무 에셋을 만들고, 기존 RealHyunzun 구성(카메라, 장기 UI, 렌더러)은 그대로 둔 채
    // 맵과 소품, 07, 연출 오브젝트만 새로 깐다.
    // 그림 방침 (AGENTS.md, 예외 없음): 실사 로우폴리. 부피 있는 물체는 RaycastBox2D·LowPolyProp·LowPolyPlant 입체로, 겉면은 사진을 줄인 텍스처(PhotoSurface, Photo)로 만든다.
    // 만화풍·외곽선·단색 동그라미 잎·부피 있는 물체의 빌보드는 쓰지 않는다. 다시 지으면 보고 끝의 "그림 방침 검사" 줄을 확인한다.
    public static partial class ClaudeGameBuilder
    {
        public const string ScenePath = "Assets/Hyunwoo/Scene2/RealHyunzun_Claude.unity";
        private const string Root = "Assets/Hyunwoo/ClaudeGame/";
        internal const string TileDir = Root + "Tiles/";
        internal const int WallLayer = 3;

        internal static readonly StringBuilder Report = new();

        [MenuItem("Tools/Claude Game/Rebuild Scene")]
        public static void RebuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Debug.Log(Rebuild());
        }

        public static string Rebuild()
        {
            Report.Clear();
            foreach (string folder in new[] { "Textures", "Textures/Props", "Textures/Surfaces", "Textures/Monster", "Tiles", "Records", "Missions", "NavMesh" })
                Directory.CreateDirectory(Path.Combine(Directory.GetParent(Application.dataPath)!.FullName, Root + folder));
            AssetDatabase.Refresh();

            // 씬을 먼저 연다. 나중에 열면 그 사이 만든 에셋 참조가 정리되어 사라진다.
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            BuildTextures();
            Tiles tiles = BuildTiles();
            Records records = BuildRecords();
            AttachNewspaperScan(records.News);
            Missions missions = BuildMissions();

            BuildLevel(scene, tiles, records, missions);
            BakeNavMesh(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Report.AppendLine(ArtPolicyCheck.Report(scene));
            Report.Insert(0, "RealHyunzun_Claude 재구성 완료\n");
            return Report.ToString();
        }

        #region 타일

        private sealed class Tiles
        {
            public readonly Dictionary<Zone, Tile> Wall = new();
            public readonly Dictionary<Zone, Tile> Floor = new();
            public readonly Dictionary<Zone, Texture2D> WallTexture = new();
            public readonly Dictionary<Zone, Texture2D> FloorTexture = new();
        }

        private static Tiles BuildTiles()
        {
            var square = AssetDatabase.LoadAllAssetsAtPath("Assets/Hyunwoo/Raycasting2D/Tiles/WallSquare.png").OfType<Sprite>().FirstOrDefault();
            var t = new Tiles();
            var wallFiles = new Dictionary<Zone, string>
            {
                [Zone.Lobby] = "wall_lobby", [Zone.Ward] = "wall_ward", [Zone.Service] = "wall_service",
                [Zone.Machine] = "wall_machine", [Zone.Lab] = "wall_lab", [Zone.Control] = "wall_control", [Zone.North] = "wall_ward"
            };
            var floorFiles = new Dictionary<Zone, string>
            {
                [Zone.Lobby] = "floor_terrazzo", [Zone.Ward] = "floor_vinyl", [Zone.Service] = "floor_concrete",
                [Zone.Machine] = "floor_industrial", [Zone.Lab] = "floor_lab", [Zone.Control] = "floor_vinyl", [Zone.North] = "floor_vinyl"
            };
            foreach (Zone zone in System.Enum.GetValues(typeof(Zone)))
            {
                t.WallTexture[zone] = Surface(wallFiles[zone]);
                t.FloorTexture[zone] = Surface(floorFiles[zone]);
                t.Wall[zone] = MakeTile("Wall_" + zone, square, new Color(0.38f, 0.45f, 0.45f), Tile.ColliderType.Grid);
                t.Floor[zone] = MakeTile("Floor_" + zone, square, new Color(0.72f, 0.74f, 0.7f), Tile.ColliderType.None);
            }
            AssetDatabase.SaveAssets();
            return t;
        }

        internal static Texture2D Surface(string file) => AssetDatabase.LoadAssetAtPath<Texture2D>(SurfaceDir + file + ".png");

        internal static Tile MakeTile(string name, Sprite sprite, Color color, Tile.ColliderType collider)
        {
            string path = TileDir + name + ".asset";
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                AssetDatabase.CreateAsset(tile, path);
            }
            tile.sprite = sprite;
            tile.color = color;
            tile.colliderType = collider;
            EditorUtility.SetDirty(tile);
            return tile;
        }

        #endregion

        #region 씬 도구

        internal static GameObject Find(Scene scene, string path)
        {
            string[] parts = path.Split('/');
            GameObject root = scene.GetRootGameObjects().FirstOrDefault(g => g.name == parts[0]);
            if (root == null) return null;
            Transform current = root.transform;
            for (int i = 1; i < parts.Length && current != null; i++) current = current.Find(parts[i]);
            if (current == null) Report.AppendLine("못 찾음: " + path);
            return current != null ? current.gameObject : null;
        }

        internal static GameObject Go(string name, Transform parent, Vector2 position, float angle = 0f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(position.x, position.y, 0f);
            go.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            return go;
        }

        internal static void S(Object target, string path, object value)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(path);
            if (p == null)
            {
                Report.AppendLine($"속성 없음: {target.GetType().Name}.{path}");
                return;
            }
            switch (value)
            {
                case null: p.objectReferenceValue = null; break;
                case Object o: p.objectReferenceValue = o; break;
                case float f: p.floatValue = f; break;
                case int i when p.propertyType == SerializedPropertyType.Enum: p.enumValueIndex = i; break;
                case int i: p.intValue = i; break;
                case bool b: p.boolValue = b; break;
                case string s: p.stringValue = s; break;
                case Vector2 v: p.vector2Value = v; break;
                case Vector3 v3: p.vector3Value = v3; break;
                case Color c: p.colorValue = c; break;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void SArray(Object target, string path, IList<Object> values)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(path);
            if (p == null)
            {
                Report.AppendLine($"배열 없음: {target.GetType().Name}.{path}");
                return;
            }
            p.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static T Add<T>(GameObject go) where T : Component => go.GetComponent<T>() ?? go.AddComponent<T>();

        #endregion
    }
}
