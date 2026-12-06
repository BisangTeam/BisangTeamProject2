using System.Collections.Generic;
using Hyunwoo._Scripts.Lighting;
using Hyunwoo._Scripts.RenderObjects;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 레이캐스트 화면에만 그려지는 소품 상자·벽 장식·빌보드·조명을 씬 창에서도 위에서 본 그림으로 보여 준다.
    // 그림은 대상 오브젝트 밑에 숨긴 SpriteRenderer로 만들고 씬 파일에는 저장하지 않는다. 플레이하는 동안에는 지운다.
    // 대상에 붙어 있으므로 씬에서 옮기거나 돌리면 그림도 따라가고, 컴포넌트의 크기·텍스처를 바꾸면 곧 다시 그린다.
    // 게임 카메라는 Default 레이어를 그리지 않아서 게임 화면에는 나오지 않는다.
    //
    // 그림 규칙
    // - 상자(RaycastBox2D): 윗면 텍스처(없으면 앞면, 그것도 없으면 대체 색)를 상자 바닥 크기대로 깐다. 높은 상자가 위에 온다.
    // - 벽 장식: 벽에서 방 쪽으로 눕힌 그림. 그림 위쪽이 벽에 닿고, 폭은 실제 폭, 깊이는 실제 높이(최대 0.45).
    // - 빌보드(RaycastSprite2D): 늘 똑바로 선 그림. 너무 작으면 0.25 크기까지 키워 보여 준다.
    // - 저폴리 식물(LowPolyPlant): 몸이 들어가는 바닥 상자만큼 잎 그림을 깐다.
    // - 그림 없는 조명: 작은 노란 점.
    [InitializeOnLoad]
    internal static class ScenePreviewSprites
    {
        private const string MenuPath = "Tools/Claude Game/씬 창에 소품 그림 보기";
        private const string PrefKey = "ClaudeGame.ScenePreviewSprites";
        internal const string Prefix = "~preview";
        private const string UnlitMaterial = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";
        private const float DecorDepthMax = 0.45f;
        private const float BillboardMin = 0.25f;
        private const float LightDot = 0.16f;

        // 미리보기를 만드는 씬. 다른 팀원 씬에는 손대지 않는다.
        private static readonly string[] Scenes = { "Assets/Hyunwoo/Scene2/RealHyunzun_Main.unity" };

        private static readonly Dictionary<Texture2D, Sprite> Sprites = new();
        private static readonly Dictionary<Texture2D, Sprite> LeafSprites = new();
        private static readonly List<GameObject> Live = new();
        private static Sprite _white, _dot;
        private static Material _material;
        private static bool _dirty = true;
        private static double _nextRefresh;

        private static bool Enabled => EditorPrefs.GetBool(PrefKey, true);

        static ScenePreviewSprites()
        {
            EditorApplication.hierarchyChanged += MarkDirty;
            EditorSceneManager.sceneOpened += (_, _) => MarkDirty();
            ObjectChangeEvents.changesPublished += OnChanges;
            EditorApplication.playModeStateChanged += OnPlayMode;
            EditorApplication.update += Tick;
            Selection.selectionChanged += RedirectSelection;
            AssemblyReloadEvents.beforeAssemblyReload += RemoveAll;
            EditorApplication.delayCall += () => Menu.SetChecked(MenuPath, Enabled);
        }

        [MenuItem(MenuPath, priority = 30)]
        private static void Toggle()
        {
            EditorPrefs.SetBool(PrefKey, !Enabled);
            Menu.SetChecked(MenuPath, Enabled);
            if (Enabled) MarkDirty();
            else RemoveAll();
        }

        private static void MarkDirty() => _dirty = true;

        private static void OnChanges(ref ObjectChangeEventStream stream) => _dirty = true;

        private static void OnPlayMode(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingEditMode) RemoveAll();
            else if (change == PlayModeStateChange.EnteredEditMode) MarkDirty();
        }

        private static void Tick()
        {
            if (!_dirty || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (EditorApplication.timeSinceStartup < _nextRefresh) return;
            _dirty = false;
            _nextRefresh = EditorApplication.timeSinceStartup + 0.25;
            Refresh();
        }

        internal static void Refresh()
        {
            var keep = new HashSet<GameObject>();
            if (Enabled)
            {
                for (int i = 0; i < SceneManager.sceneCount; i++)
                {
                    Scene scene = SceneManager.GetSceneAt(i);
                    if (!scene.isLoaded || System.Array.IndexOf(Scenes, scene.path) < 0) continue;
                    foreach (GameObject root in scene.GetRootGameObjects())
                    {
                        foreach (RaycastBox2D box in root.GetComponentsInChildren<RaycastBox2D>()) Keep(keep, BoxPreview(box));
                        foreach (RaycastWallDecoration2D decor in root.GetComponentsInChildren<RaycastWallDecoration2D>()) Keep(keep, DecorPreview(decor));
                        foreach (RaycastSprite2D sprite in root.GetComponentsInChildren<RaycastSprite2D>()) Keep(keep, BillboardPreview(sprite));
                        foreach (LowPolyPlant plant in root.GetComponentsInChildren<LowPolyPlant>()) Keep(keep, PlantPreview(plant));
                        foreach (LowPolyProp prop in root.GetComponentsInChildren<LowPolyProp>()) Keep(keep, PropPreview(prop));
                        foreach (RaycastLight2D light in root.GetComponentsInChildren<RaycastLight2D>())
                            if (light.GetComponent<RaycastSprite2D>() == null) Keep(keep, LightPreview(light));
                    }
                }
            }

            // 대상이 없어졌거나 꺼진 미리보기를 치운다.
            foreach (GameObject go in Live)
                if (go != null && !keep.Contains(go)) Object.DestroyImmediate(go);
            Live.Clear();
            Live.AddRange(keep);
        }

        private static void Keep(HashSet<GameObject> keep, SpriteRenderer preview)
        {
            if (preview != null) keep.Add(preview.gameObject);
        }

        internal static void RemoveAll()
        {
            foreach (GameObject go in Live)
                if (go != null) Object.DestroyImmediate(go);
            Live.Clear();
            foreach (Sprite sprite in Sprites.Values)
                if (sprite != null) Object.DestroyImmediate(sprite);
            Sprites.Clear();
            foreach (Sprite sprite in LeafSprites.Values)
                if (sprite != null) Object.DestroyImmediate(sprite);
            LeafSprites.Clear();
            _dirty = true;
        }

        #region 종류별 그림

        private static SpriteRenderer BoxPreview(RaycastBox2D box)
        {
            Texture2D image = box.DrawTop && box.TopTexture != null ? box.TopTexture : box.FrontTexture;
            if (image == null) image = box.TopTexture;
            SpriteRenderer r = Ensure(box, "box");
            r.sprite = SpriteFor(image);
            r.color = image != null ? Color.white : (Color)box.FallbackColor;
            Transform t = box.transform;
            Place(r, t.position, t.eulerAngles.z, box.Size, 10 + Mathf.RoundToInt((box.Elevation + box.Height) * 200f));
            return r;
        }

        private static SpriteRenderer DecorPreview(RaycastWallDecoration2D decor)
        {
            if (decor.Image == null) return null;
            SpriteRenderer r = Ensure(decor, "decor");
            r.sprite = SpriteFor(decor.Image);
            r.color = Color.white;
            Transform t = decor.transform;
            float depth = Mathf.Min(decor.Height, DecorDepthMax);
            // 그림 위쪽이 벽(-up)을 보게 반 바퀴 돌린다. 방에서 벽을 바라보는 사람의 오른쪽이 그림의 오른쪽이 된다.
            Place(r, (Vector2)t.position + (Vector2)t.up * (depth * 0.5f), t.eulerAngles.z + 180f, new Vector2(decor.Width, depth), 900);
            return r;
        }

        private static SpriteRenderer BillboardPreview(RaycastSprite2D sprite)
        {
            if (sprite.Image == null) return null;
            SpriteRenderer r = Ensure(sprite, "sprite");
            r.sprite = SpriteFor(sprite.Image);
            r.color = Color.white;
            Texture2D image = sprite.Image;
            var size = new Vector2(sprite.Height * image.width / Mathf.Max(1, image.height), sprite.Height);
            float largest = Mathf.Max(size.x, size.y);
            if (largest < BillboardMin) size *= BillboardMin / Mathf.Max(largest, 0.0001f);
            Place(r, sprite.transform.position, 0f, size, 950);
            return r;
        }

        // 저폴리 식물: 몸이 들어가는 바닥 상자만큼 잎 그림(아틀라스 왼쪽 위 칸, 풀은 그림 전체)을 깐다.
        private static SpriteRenderer PlantPreview(LowPolyPlant plant)
        {
            var mesh = plant.GetComponent<RaycastMesh2D>();
            Texture2D image = mesh != null ? mesh.Texture : null;
            SpriteRenderer r = Ensure(plant, "plant");
            bool grass = plant.Shape == LowPolyPlant.Kind.Grass;
            r.sprite = image == null ? White() : grass ? SpriteFor(image) : LeafSprite(image);
            r.color = image != null ? Color.white : new Color(0.3f, 0.45f, 0.25f);
            Transform t = plant.transform;
            Vector3 scale = t.lossyScale;
            var size = new Vector2(plant.Radius.x * 2f * Mathf.Abs(scale.x), plant.Radius.y * 2f * Mathf.Abs(scale.y));
            float largest = Mathf.Max(size.x, size.y);
            if (largest < BillboardMin) size *= BillboardMin / Mathf.Max(largest, 0.0001f);
            Place(r, t.position, t.eulerAngles.z, size, 10 + Mathf.RoundToInt(plant.Height * 200f));
            return r;
        }

        // 저폴리 소품(형광등, 통, 표지판): 바닥 넓이만큼 앞 그림 칸(아틀라스 왼쪽 위)을 깐다.
        private static SpriteRenderer PropPreview(LowPolyProp prop)
        {
            var mesh = prop.GetComponent<RaycastMesh2D>();
            Texture2D image = mesh != null ? mesh.Texture : null;
            SpriteRenderer r = Ensure(prop, "prop");
            r.sprite = image == null ? White() : LeafSprite(image);
            r.color = image != null ? Color.white : new Color(0.7f, 0.7f, 0.66f);
            Transform t = prop.transform;
            Vector3 scale = t.lossyScale;
            float depth = prop.Shape == LowPolyProp.Kind.Cylinder || prop.Shape == LowPolyProp.Kind.Shade ? prop.Size.x : prop.Size.y;
            var size = new Vector2(prop.Size.x * Mathf.Abs(scale.x), depth * Mathf.Abs(scale.y)) / 2.1f;
            float largest = Mathf.Max(size.x, size.y);
            if (largest < BillboardMin) size *= BillboardMin / Mathf.Max(largest, 0.0001f);
            Place(r, t.position, t.eulerAngles.z, size, 10 + Mathf.RoundToInt(prop.Elevation * 100f));
            return r;
        }

        private static Sprite LeafSprite(Texture2D atlas)
        {
            if (LeafSprites.TryGetValue(atlas, out Sprite sprite) && sprite != null) return sprite;
            int half = atlas.width / 2;
            sprite = Sprite.Create(atlas, new Rect(0f, atlas.height - half, half, half), new Vector2(0.5f, 0.5f), half, 0, SpriteMeshType.FullRect);
            sprite.name = atlas.name + " leaves (scene preview)";
            sprite.hideFlags = HideFlags.HideAndDontSave;
            LeafSprites[atlas] = sprite;
            return sprite;
        }

        private static SpriteRenderer LightPreview(RaycastLight2D light)
        {
            SpriteRenderer r = Ensure(light, "light");
            r.sprite = Dot();
            r.color = new Color(1f, 0.86f, 0.42f, 0.95f);
            Place(r, light.transform.position, 0f, new Vector2(LightDot, LightDot), 960);
            return r;
        }

        #endregion

        #region 도구

        private static SpriteRenderer Ensure(Component owner, string kind)
        {
            string name = Prefix + " " + kind;
            Transform found = owner.transform.Find(name);
            GameObject go;
            if (found != null) go = found.gameObject;
            else
            {
                go = new GameObject(name) { hideFlags = HideFlags.HideInHierarchy | HideFlags.DontSave | HideFlags.NotEditable };
                go.tag = "EditorOnly";
                go.transform.SetParent(owner.transform, false);
                go.AddComponent<SpriteRenderer>().hideFlags = HideFlags.DontSave | HideFlags.NotEditable;
            }
            go.layer = 0;
            var r = go.GetComponent<SpriteRenderer>();
            Material material = Material();
            if (material != null && r.sharedMaterial != material) r.sharedMaterial = material;
            return r;
        }

        // 레이캐스트 그림은 대상의 위치와 방향만 쓰고 Transform 크기는 쓰지 않는다. 미리보기도 월드 크기를 직접 맞춘다.
        private static void Place(SpriteRenderer r, Vector2 center, float angle, Vector2 size, int order)
        {
            Transform t = r.transform;
            t.SetPositionAndRotation(new Vector3(center.x, center.y, t.parent.position.z - 0.01f), Quaternion.Euler(0f, 0f, angle));
            Vector2 spriteSize = r.sprite != null ? (Vector2)r.sprite.bounds.size : Vector2.one;
            Vector3 parentScale = t.parent.lossyScale;
            t.localScale = new Vector3(
                size.x / Mathf.Max(spriteSize.x, 0.0001f) / Mathf.Max(Mathf.Abs(parentScale.x), 0.0001f),
                size.y / Mathf.Max(spriteSize.y, 0.0001f) / Mathf.Max(Mathf.Abs(parentScale.y), 0.0001f),
                1f);
            r.sortingOrder = Mathf.Clamp(order, -32000, 32000);
        }

        private static Sprite SpriteFor(Texture2D texture)
        {
            if (texture == null) return White();
            if (Sprites.TryGetValue(texture, out Sprite sprite) && sprite != null) return sprite;
            sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f),
                Mathf.Max(texture.width, texture.height), 0, SpriteMeshType.FullRect);
            sprite.name = texture.name + " (scene preview)";
            sprite.hideFlags = HideFlags.HideAndDontSave;
            Sprites[texture] = sprite;
            return sprite;
        }

        private static Sprite White()
        {
            if (_white != null) return _white;
            var texture = new Texture2D(4, 4) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Point };
            var pixels = new Color32[16];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, 255);
            texture.SetPixels32(pixels);
            texture.Apply();
            _white = Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f, 0, SpriteMeshType.FullRect);
            _white.hideFlags = HideFlags.HideAndDontSave;
            return _white;
        }

        private static Sprite Dot()
        {
            if (_dot != null) return _dot;
            const int n = 32;
            var texture = new Texture2D(n, n) { hideFlags = HideFlags.HideAndDontSave };
            var pixels = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = new Vector2(x + 0.5f - n * 0.5f, y + 0.5f - n * 0.5f).magnitude / (n * 0.5f);
                byte a = (byte)(Mathf.Clamp01((1f - d) * 6f) * 255f);
                pixels[y * n + x] = new Color32(255, 255, 255, a);
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            _dot = Sprite.Create(texture, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n, 0, SpriteMeshType.FullRect);
            _dot.hideFlags = HideFlags.HideAndDontSave;
            return _dot;
        }

        private static Material Material()
        {
            if (_material == null) _material = AssetDatabase.LoadAssetAtPath<Material>(UnlitMaterial);
            return _material;
        }

        // 숨긴 그림이 눌려 선택되면 그 그림의 주인(소품 전체가 있으면 소품 전체)을 대신 고른다.
        private static void RedirectSelection()
        {
            Object[] selected = Selection.objects;
            bool changed = false;
            for (int i = 0; i < selected.Length; i++)
            {
                if (selected[i] is not GameObject go || !go.name.StartsWith(Prefix) || go.transform.parent == null) continue;
                Transform owner = go.transform.parent;
                PlacedObject placed = owner.GetComponentInParent<PlacedObject>(true);
                selected[i] = placed != null ? placed.gameObject : owner.gameObject;
                changed = true;
            }
            if (changed) Selection.objects = selected;
        }

        #endregion
    }
}
