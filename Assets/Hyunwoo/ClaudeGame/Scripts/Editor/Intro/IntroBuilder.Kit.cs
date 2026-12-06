using System.Collections.Generic;
using System.Reflection;
using Hyunwoo._Scripts.Lighting;
using Hyunwoo._Scripts.RenderObjects;
using Hyunwoo.Raycasting2D.Scripts;
using Seonho._09.SO.Scripts;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 방을 꾸밀 때 쓰는 도구. 좌표는 모두 설계 좌표(Y 아래쪽)로 받는다.
    public static partial class IntroBuilder
    {
        private static readonly Vector2 Sheet = new(0.21f, 0.3f);
        private const float DeskTop = 0.755f;

        private static readonly Color32 MetalC = new(107, 114, 118, 255);
        private static readonly Color32 DarkC = new(52, 58, 60, 255);
        private static readonly Color32 PaperC = new(217, 211, 191, 255);
        private static readonly Color32 TileC = new(184, 174, 148, 255);

        #region 텍스처

        internal static Texture2D T(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + name + ".png");
        private static Texture2D PropTex(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>(PropDir + name + ".png");
        private static Texture2D TeamWall(string file) => AssetDatabase.LoadAssetAtPath<Texture2D>(PropsTex + file + ".png");
        private static Texture2D Decor2(string file) => AssetDatabase.LoadAssetAtPath<Texture2D>(TexRoot + "Decor/" + file + ".png");

        // 원선호가 디스코드 '선호-만든거'에 올린 그림을 벽 장식 크기로 잘라 줄인 것 (원본은 Assets/Seonho/04.Sprite/Tile/Decoration).
        private static Texture2D SeonhoArt(string file) => AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + "Seonho/" + file + ".png");

        #endregion

        #region 소품

        private static GameObject Prop(Ctx c, RaycastPropKind kind, float x, float y, float face, string name = null,
            Vector2? size = null, float elevation = 0f, Texture2D custom = null, bool collider = true, Transform parent = null)
        {
            GameObject go = Go(name ?? kind.ToString(), parent != null ? parent : c.Props, P(x, y), face);
            var builder = go.AddComponent<RaycastPropBuilder2D>();
            builder.Setup(kind, size ?? Sheet, elevation, custom, collider, false);
            S(builder, "metersPerUnit", Mpu);
            builder.Build();
            return go;
        }

        // 여러 상자를 묶은 소품의 뿌리
        private static Transform Group(Ctx c, string name, float x, float y, float face, Transform parent = null) =>
            Go(name, parent != null ? parent : c.Props, P(x, y), face).transform;

        // 단위 m. 앞 = +up
        private static RaycastBox2D Box(Transform parent, string name, float cx, float cy, float w, float l, float bottom, float h,
            Color32 color, Texture2D front, Texture2D back = null, Texture2D side = null, Texture2D top = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(cx / Mpu, cy / Mpu, 0f);
            var box = go.AddComponent<RaycastBox2D>();
            box.Configure(new Vector2(w, l) / Mpu, bottom / Mpu, h / Mpu, color, front, back, side, top, top != null);
            return box;
        }

        private static void Solid(Transform owner, float w, float l, float cx = 0f, float cy = 0f)
        {
            var col = owner.gameObject.AddComponent<BoxCollider2D>();
            col.size = new Vector2(w, l) / Mpu;
            col.offset = new Vector2(cx, cy) / Mpu;
        }

        // 바퀴 달린 평판 운반 카트. 짐을 실을 수 있다.
        private static Transform Cart(Ctx c, float x, float y, float face, string name, bool load)
        {
            Transform g = Group(c, name, x, y, face);
            Texture2D dark = PropTex("metal_dark"), top = PropTex("metal_top");
            Box(g, "Box_Deck", 0f, 0f, 0.62f, 1.0f, 0.2f, 0.05f, MetalC, dark, dark, dark, top);
            Box(g, "Box_Handle", 0f, -0.48f, 0.58f, 0.035f, 0.25f, 0.78f, DarkC, dark, dark, dark, top);
            for (int i = 0; i < 4; i++)
                Box(g, "Box_Wheel" + i, i % 2 == 0 ? -0.24f : 0.24f, i < 2 ? -0.38f : 0.38f, 0.05f, 0.11f, 0f, 0.14f, DarkC, dark, dark, dark, null);
            if (load)
            {
                Box(g, "Box_Load", 0.02f, 0.1f, 0.5f, 0.56f, 0.25f, 0.42f, TileC, T("crate_wood"), T("crate_wood"), T("crate_wood"), T("carton_top"));
                Box(g, "Box_Load2", -0.04f, 0.12f, 0.38f, 0.4f, 0.67f, 0.26f, TileC, T("carton"), T("carton"), T("carton"), T("carton_top"));
            }
            Solid(g, 0.62f, 1.04f);
            return g;
        }

        // 글자 없는 상자. big이면 나무 운반 상자(팔레트 짐), 아니면 종이상자 두 개를 쌓는다.
        private static Transform CrateBox(Ctx c, float x, float y, float face, string name, bool big)
        {
            Transform g = Group(c, name, x, y, face);
            if (big)
            {
                Texture2D wood = T("crate_wood");
                Box(g, "Box_Crate", 0f, 0f, 1.2f, 0.9f, 0f, 0.92f, TileC, wood, wood, wood, T("carton_top"));
                Solid(g, 1.22f, 0.92f);
                return g;
            }
            Box(g, "Box_Carton", 0f, 0f, 0.52f, 0.46f, 0f, 0.42f, TileC, T("carton"), T("carton"), T("carton"), T("carton_top"));
            var top = Box(g, "Box_Carton2", 0.06f, -0.02f, 0.4f, 0.36f, 0.42f, 0.32f, TileC, T("carton"), T("carton"), T("carton"), T("carton_top"));
            top.transform.localRotation = Quaternion.Euler(0f, 0f, 11f);
            Solid(g, 0.54f, 0.5f);
            return g;
        }

        // 테라코타 화분과 잎 (잎은 늘 플레이어를 보는 그림)
        private static Transform Plant(Ctx c, float x, float y)
        {
            Transform g = Group(c, "Potted Plant (화분)", x, y, 0f);
            Box(g, "Box_Pot", 0f, 0f, 0.34f, 0.34f, 0f, 0.36f, new Color32(160, 86, 56, 255), T("pot"), T("pot"), T("pot"), T("soil"));
            PotLeaves(g, "Leaves", LowPolyPlant.Kind.Bush, false, 0.3f, 0.7f, 0.34f, 4650 + Mathf.RoundToInt(x * 7f + y * 13f));
            Solid(g, 0.36f, 0.36f);
            return g;
        }

        // 상표 없는 자판기
        private static Transform Vending(Ctx c, float x, float y, float face)
        {
            Transform g = Group(c, "Vending Machine", x, y, face);
            Texture2D side = PropTex("vending_side");
            Box(g, "Box_Body", 0f, 0f, 0.92f, 0.8f, 0f, 1.85f, new Color32(150, 40, 34, 255), T("vending_plain"), side, side, PropTex("metal_dark"));
            Solid(g, 0.92f, 0.8f);
            return g;
        }

        // 세워 둔 철제 비품함. 쓰러진 모양은 standing=false
        private static Transform SupplyCabinet(Ctx c, float x, float y, float face, bool standing, string name)
        {
            Transform g = Group(c, name, x, y, face);
            Texture2D side = T("cabinet_supply_side");
            if (standing)
                Box(g, "Box_Cabinet", 0f, 0f, 0.5f, 0.4f, 0f, 1.25f, MetalC, T("cabinet_supply"), side, side, PropTex("metal_top"));
            else
                Box(g, "Box_Cabinet", 0f, 0f, 0.5f, 1.25f, 0f, 0.4f, MetalC, side, side, side, T("cabinet_supply_dented"));
            if (standing) Solid(g, 0.5f, 0.4f);
            else Solid(g, 0.5f, 1.25f);
            return g;
        }

        // 바퀴 의자. 충돌체 없이 둔다 (밀고 지나가도 된다는 느낌).
        private static Transform Chair(Ctx c, float x, float y, float face)
        {
            Transform g = Group(c, "Office Chair", x, y, face);
            Texture2D dark = PropTex("metal_dark");
            Box(g, "Box_Base", 0f, 0f, 0.5f, 0.5f, 0f, 0.05f, DarkC, dark, dark, dark, dark);
            Box(g, "Box_Post", 0f, 0f, 0.05f, 0.05f, 0.05f, 0.4f, DarkC, dark, dark, dark, dark);
            Box(g, "Box_Seat", 0f, 0f, 0.46f, 0.44f, 0.45f, 0.07f, DarkC, PropTex("chair_seat"), PropTex("chair_seat"), PropTex("chair_seat"), PropTex("chair_seat"));
            Box(g, "Box_Back", 0f, -0.22f, 0.44f, 0.05f, 0.55f, 0.48f, DarkC, PropTex("chair_back"), dark, dark, dark);
            return g;
        }

        private static GameObject Locker(Ctx c, float x, float y, float face, bool hide, string name = "Locker")
        {
            GameObject locker = Prop(c, RaycastPropKind.Locker, x, y, face, name);
            if (!hide) return locker;
            locker.name = name + " (숨는 곳)";
            AddHidingSpot(locker.transform, HidingSpotType.Cabinet, 0f, 0.42f, 0.32f, 35f);
            return locker;
        }

        // 책상 밑에 숨기는 2026-12-04에 뺐다. 대신 방마다 사물함을 둔다 (IntroBuilder.RoomLockers.cs).

        private static void AddHidingSpot(Transform owner, HidingSpotType type, float enterForward, float exitForward, float zoneSize, float fov)
        {
            Vector2 forward = owner.up;
            GameObject zone = Go("Hide Zone", owner, (Vector2)owner.position + forward * (exitForward - 0.05f), owner.eulerAngles.z);
            var box = zone.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(zoneSize, zoneSize);
            var spot = zone.AddComponent<HidingSpot2D>();
            GameObject enter = Go("Enter", zone.transform, (Vector2)owner.position + forward * enterForward, owner.eulerAngles.z);
            GameObject exit = Go("Exit", zone.transform, (Vector2)owner.position + forward * exitForward, owner.eulerAngles.z);
            S(spot, "type", (int)type);
            S(spot, "enterPoint", enter.transform);
            S(spot, "exitPoint", exit.transform);
            S(spot, "hiddenFieldOfView", fov);
            S(zone.AddComponent<HidePrompt>(), "prompt", type == HidingSpotType.Cabinet ? "사물함에 숨기" : "책상 밑에 숨기");
        }

        private static GameObject FloorDecal(Ctx c, Texture2D texture, float x, float y, float angle, float w, float l, Transform parent = null) =>
            Prop(c, RaycastPropKind.FloorDecal, x, y, angle, "Decal " + (texture != null ? texture.name : "?"), new Vector2(w, l), 0f, texture, false, parent);

        private static RecordPickup Paper(Ctx c, DocumentWritingDataSO record, float x, float y, float elevation, string texture,
            Vector2 size, float angle = 0f)
        {
            Texture2D look = PropTex(texture);
            if (look == null) look = T(texture);
            GameObject go = Prop(c, RaycastPropKind.Paper, x, y, angle, "Record " + record.name, size, elevation, look, false, c.Paper);
            var pickup = go.AddComponent<RecordPickup>();
            S(pickup, "record", record);
            S(pickup, "reader", c.Reader);
            S(pickup, "prompt", "읽기");
            return pickup;
        }

        // 평평하게 놓인 혈액팩. 집으면 사라지고 오른쪽 패널의 혈액팩이 하나 는다.
        private static void BloodPack(Ctx c, float x, float y, float elevation, float angle)
        {
            GameObject look = Prop(c, RaycastPropKind.Paper, x, y, angle, "Blood Pack (혈액팩)", new Vector2(0.24f, 0.34f), elevation,
                T("item_bloodpack"), false, c.Items);
            var supply = look.AddComponent<SupplyPickup>();
            S(supply, "inventory", c.Inventory);
            S(supply, "prompt", "혈액팩 챙기기");
            S(supply, "takenMessage", "");
            S(supply, "reach", 1.3f);
            SArray(supply, "hideWhenTaken", new List<Object> { look });
        }

        #endregion

        #region 벽 장식

        // 설계 벽 칸 (wx, wy)의 face 쪽 면에 붙인다. face는 장식이 바라보는 방향(N/S/E/W, 설계 기준).
        // along은 면을 따라 옮기는 거리: N/S 면이면 +x, E/W 면이면 +y(설계 아래쪽).
        private static GameObject Decor(Ctx c, Texture2D tex, int wx, int wy, char face, float along, float elevation,
            float width, float height, Transform parent = null, string name = null)
        {
            if (tex == null)
            {
                Report.AppendLine($"장식 텍스처 없음: {name} ({wx},{wy})");
                return null;
            }
            Vector2Int n = face switch { 'N' => Vector2Int.up, 'S' => Vector2Int.down, 'E' => Vector2Int.right, _ => Vector2Int.left };
            Vector2Int u = Cell(wx, wy);
            if (!IsWall(c.Grid, u.x, u.y)) Report.AppendLine($"벽이 아닌 칸에 장식: {tex.name} ({wx},{wy})");
            if (!IsFloor(c.Grid, u.x + n.x, u.y + n.y)) Report.AppendLine($"바닥을 보지 않는 장식: {tex.name} ({wx},{wy}) {face}");
            Vector2 normal = n;
            Vector2 tangent = new(Mathf.Abs(normal.y), Mathf.Abs(normal.x));
            float unityAlong = face is 'E' or 'W' ? -along : along;
            Vector2 position = new Vector2(u.x + 0.5f, u.y + 0.5f) + normal * 0.512f + tangent * unityAlong;
            float angle = Mathf.Atan2(normal.y, normal.x) * Mathf.Rad2Deg - 90f;
            GameObject go = Go(name ?? tex.name, parent != null ? parent : c.Decor, position, angle);
            var decor = go.AddComponent<RaycastWallDecoration2D>();
            S(decor, "image", tex);
            S(decor, "width", width);
            S(decor, "height", height);
            S(decor, "elevation", elevation);
            S(decor, "twoSided", false);
            return go;
        }

        // 그림 비율대로 붙인다. 높이만 정하면 너비는 텍스처 비율을 따른다 (글자가 눌리거나 늘어나지 않게).
        private static GameObject DecorFit(Ctx c, Texture2D tex, int wx, int wy, char face, float along, float elevation,
            float height, string name = null)
        {
            float width = tex != null && tex.height > 0 ? height * tex.width / tex.height : height;
            return Decor(c, tex, wx, wy, face, along, elevation, width, height, null, name);
        }

        #endregion

        #region 빛·트리거·지점

        private static GameObject Lamp(Transform group, float x, float y, float brightness, float radius, bool flicker,
            bool sprite = true, float speed = 4f, string name = "Lamp")
        {
            GameObject go = Go(name, group, P(x, y));
            var light = go.AddComponent<RaycastLight2D>();
            S(light, "brightness", brightness);
            S(light, "radius", radius);
            S(light, "flicker", flicker);
            S(light, "flickerSpeed", speed);
            if (!sprite) return go;
            // 천장에 붙인 형광등 상자 (예전에는 늘 정면을 보는 등 그림 한 장이었다)
            CeilingFixture(go, false);
            return go;
        }

        private static Transform Point(Transform parent, string name, float x, float y, float angle = 0f) =>
            Go(name, parent, P(x, y), angle).transform;

        // 플레이어가 처음 밟을 때 한 번. w, h는 유니티 단위 (설계와 같다).
        private static StoryCue Cue(Ctx c, string name, float x, float y, float w, float h, UnityAction action = null,
            CueSound sound = CueSound.None, Vector2? soundAt = null, float volume = 0.8f, Transform parent = null)
        {
            GameObject go = Go(name, parent != null ? parent : c.Triggers, P(x, y));
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(w, h);
            var cue = go.AddComponent<StoryCue>();
            S(cue, "sound", (int)sound);
            Vector2 at = soundAt ?? new Vector2(x, y);
            S(cue, "soundAt", Point(go.transform, "Sound", at.x, at.y));
            S(cue, "volume", volume);
            if (action != null) OnUse(cue, "onTriggered", action);
            return cue;
        }

        private static void OnUse(Object target, string eventField, UnityAction action)
        {
            FieldInfo field = target.GetType().GetField(eventField, BindingFlags.NonPublic | BindingFlags.Instance);
            var unityEvent = (UnityEvent)field!.GetValue(target);
            UnityEventTools.AddPersistentListener(unityEvent, action);
            EditorUtility.SetDirty(target);
        }

        private static void OnUseInt(Object target, string eventField, UnityAction<int> action, int argument)
        {
            FieldInfo field = target.GetType().GetField(eventField, BindingFlags.NonPublic | BindingFlags.Instance);
            var unityEvent = (UnityEvent)field!.GetValue(target);
            UnityEventTools.AddIntPersistentListener(unityEvent, action, argument);
            EditorUtility.SetDirty(target);
        }

        private static void OnUseBool(Object target, string eventField, UnityAction<bool> action, bool argument)
        {
            FieldInfo field = target.GetType().GetField(eventField, BindingFlags.NonPublic | BindingFlags.Instance);
            var unityEvent = (UnityEvent)field!.GetValue(target);
            UnityEventTools.AddBoolPersistentListener(unityEvent, action, argument);
            EditorUtility.SetDirty(target);
        }

        private static void Strings(Object target, string path, params string[] values)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(path);
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).stringValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        #endregion

        // 복도 벽 포스터: 손잡이 위 높이(바닥에서 약 1m)에 붙인다
        private static void WallPoster(Ctx c, string tex, int wx, int wy, char face, float height = 0.38f, float elevation = 0.46f) =>
            DecorFit(c, T(tex), wx, wy, face, 0f, elevation, height, "Poster " + tex);

        // 병동 복도 벽 손잡이 (바닥에서 0.8m)
        private static void Handrails(Ctx c, char face, params Vector2Int[] cells)
        {
            foreach (Vector2Int w in cells) Decor(c, T("handrail"), w.x, w.y, face, 0f, 0.38f, 1.0f, 0.035f, null, "Handrail (손잡이)");
        }

        private static void Tv(Ctx c, int wx, int wy, char face) => Decor(c, T("tv_off"), wx, wy, face, 0f, 0.62f, 0.36f, 0.225f, null, "TV (꺼짐)");
    }
}
