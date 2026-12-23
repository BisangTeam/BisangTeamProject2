using UnityEngine;
using UnityEngine.AI;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Hyunwoo.Raycasting2D.Scripts
{
    public enum RaycastPropKind
    {
        Locker,
        Desk,
        FileCabinet,
        Shelf,
        WaitingChairs,
        Counter,
        Machine,
        Console,
        Breaker,
        Crate,
        IVStand,
        Gurney,
        Curtain,
        FloorDecal,
        Paper,
        Pipe,
        Generator,
        Drum,
        JerryCan,
        MorgueBank,
        Tray,
        OperatingTable,
        Sink,
        Wheelchair,
        Vending,
        ValveWheel,
        WallSafe,
        BodyBag,
        CctvDesk,
        Bench,
        Stretcher,
        BigCrate
    }

    // RaycastBedBuilder2D와 같은 방식으로 병원 소품을 RaycastBox2D 여러 개로 조립한다.
    // 단위는 m, 머리 쪽(뒤) = -up, 앞 = +up. 인스펙터 ⋮ 메뉴 → "소품 박스 만들기".
    // 텍스처는 Assets/Hyunwoo/ClaudeGame/Textures/Props/ 에서 이름으로 찾는다.
    public class RaycastPropBuilder2D : MonoBehaviour
    {
        public const string TextureFolder = "Assets/Hyunwoo/ClaudeGame/Textures/Props/";

        [SerializeField] private RaycastPropKind kind;
        [Tooltip("벽 높이 1이 몇 m인지. 침대와 같은 2.7")]
        [SerializeField, Min(0.5f)] private float metersPerUnit = 2.7f;
        [Tooltip("종이·바닥 얼룩·커튼 크기 (m)")]
        [SerializeField] private Vector2 size = new(0.21f, 0.3f);
        [Tooltip("종이를 올려 둘 높이 (m)")]
        [SerializeField, Min(0f)] private float elevation;
        [Tooltip("종이·얼룩·차단기 번호판처럼 바꿔 끼우는 텍스처")]
        [SerializeField] private Texture2D custom;
        [SerializeField] private bool addCollider = true;
        [SerializeField] private bool carveNavMesh = true;

        private Color32 _metal = new(107, 114, 118, 255);
        private Color32 _dark = new(52, 58, 60, 255);
        private Color32 _paper = new(217, 211, 191, 255);
        private Color32 _tile = new(184, 174, 148, 255);

        public RaycastPropKind Kind => kind;

        public void Setup(RaycastPropKind newKind, Vector2 newSize, float newElevation, Texture2D newCustom,
            bool collider, bool carve)
        {
            kind = newKind;
            size = newSize;
            elevation = newElevation;
            custom = newCustom;
            addCollider = collider;
            carveNavMesh = carve;
        }

        [ContextMenu("소품 박스 만들기")]
        public void Build()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Transform child = transform.GetChild(i);
                if (!child.name.StartsWith("Box_")) continue;
                if (Application.isPlaying) Destroy(child.gameObject);
                else DestroyImmediate(child.gameObject);
            }

            Vector2 footprint = kind switch
            {
                RaycastPropKind.Locker => BuildLocker(),
                RaycastPropKind.Desk => BuildDesk(),
                RaycastPropKind.FileCabinet => BuildCabinet(),
                RaycastPropKind.Shelf => BuildShelf(),
                RaycastPropKind.WaitingChairs => BuildChairs(),
                RaycastPropKind.Counter => BuildCounter(),
                RaycastPropKind.Machine => BuildMachine(),
                RaycastPropKind.Console => BuildConsole(),
                RaycastPropKind.Breaker => BuildBreaker(),
                RaycastPropKind.Crate => BuildCrate(),
                RaycastPropKind.IVStand => BuildIVStand(),
                RaycastPropKind.Gurney => BuildGurney(),
                RaycastPropKind.Curtain => BuildCurtain(),
                RaycastPropKind.FloorDecal => BuildFlat(0.002f, 0.003f),
                RaycastPropKind.Paper => BuildFlat(elevation, 0.004f),
                RaycastPropKind.Pipe => BuildPipe(),
                RaycastPropKind.Generator => BuildGenerator(),
                RaycastPropKind.Drum => BuildDrum(),
                RaycastPropKind.JerryCan => BuildJerryCan(),
                RaycastPropKind.MorgueBank => BuildMorgueBank(),
                RaycastPropKind.Tray => BuildTray(),
                RaycastPropKind.OperatingTable => BuildOperatingTable(),
                RaycastPropKind.Sink => BuildSink(),
                RaycastPropKind.Wheelchair => BuildWheelchair(),
                RaycastPropKind.Vending => BuildVending(),
                RaycastPropKind.ValveWheel => BuildValveWheel(),
                RaycastPropKind.WallSafe => BuildWallSafe(),
                RaycastPropKind.BodyBag => BuildBodyBag(),
                RaycastPropKind.CctvDesk => BuildCctvDesk(),
                RaycastPropKind.Bench => BuildBench(),
                RaycastPropKind.Stretcher => BuildStretcher(),
                RaycastPropKind.BigCrate => BuildBigCrate(),
                _ => Vector2.zero
            };

            var col = GetComponent<BoxCollider2D>();
            bool solid = addCollider && footprint != Vector2.zero;
            if (solid)
            {
                if (col == null) col = gameObject.AddComponent<BoxCollider2D>();
                col.offset = Vector2.zero;
                col.size = footprint / metersPerUnit;
            }
            else if (col != null && !col.isTrigger)
            {
                if (Application.isPlaying) Destroy(col);
                else DestroyImmediate(col);
            }

            var obstacle = GetComponent<NavMeshObstacle>();
            if (solid && carveNavMesh)
            {
                if (obstacle == null) obstacle = gameObject.AddComponent<NavMeshObstacle>();
                obstacle.shape = NavMeshObstacleShape.Box;
                obstacle.center = Vector3.zero;
                obstacle.size = new Vector3(footprint.x / metersPerUnit, footprint.y / metersPerUnit, 1f);
                obstacle.carving = true;
                obstacle.carveOnlyStationary = true;
            }
            else if (obstacle != null)
            {
                if (Application.isPlaying) Destroy(obstacle);
                else DestroyImmediate(obstacle);
            }
        }

        #region 종류별 조립

        private Vector2 BuildLocker()
        {
            Part("Box_Body", 0f, 0f, 0.42f, 0.48f, 0.06f, 1.79f, _metal, T("locker_front"), T("locker_side"), T("locker_side"), T("metal_top"));
            Part("Box_Kick", 0f, -0.01f, 0.4f, 0.44f, 0f, 0.06f, _dark, T("metal_dark"), T("metal_dark"), T("metal_dark"), T("metal_dark"));
            return new Vector2(0.44f, 0.5f);
        }

        private Vector2 BuildDesk()
        {
            Part("Box_Top", 0f, 0f, 1.2f, 0.62f, 0.72f, 0.035f, _tile, T("desk_edge"), T("desk_edge"), T("desk_edge"), T("desk_top"));
            Part("Box_Drawers", 0.38f, 0f, 0.42f, 0.56f, 0f, 0.72f, _metal, T("desk_drawers"), T("desk_side"), T("desk_side"), T("desk_side"));
            Part("Box_Leg", -0.57f, 0f, 0.04f, 0.56f, 0f, 0.72f, _metal, T("desk_side"), T("desk_side"), T("desk_side"), T("desk_side"));
            Part("Box_Back", -0.15f, -0.27f, 0.8f, 0.03f, 0.25f, 0.47f, _metal, T("desk_side"), T("desk_side"), T("desk_side"), T("desk_side"));
            return new Vector2(1.2f, 0.62f);
        }

        private Vector2 BuildCabinet()
        {
            Part("Box_Body", 0f, 0f, 0.46f, 0.62f, 0f, 1.32f, _metal, T("cabinet_front"), T("locker_side"), T("locker_side"), T("metal_top"));
            return new Vector2(0.48f, 0.64f);
        }

        private Vector2 BuildShelf()
        {
            Part("Box_Body", 0f, 0f, 1.0f, 0.36f, 0f, 1.95f, _dark, T("shelf_front"), T("shelf_side"), T("shelf_side"), T("metal_dark"));
            return new Vector2(1.02f, 0.38f);
        }

        private Vector2 BuildChairs()
        {
            for (int i = -1; i <= 1; i++)
            {
                float x = i * 0.54f;
                Part("Box_Seat" + (i + 1), x, 0.02f, 0.5f, 0.46f, 0.42f, 0.07f, _metal, T("chair_seat"), T("chair_seat"), T("chair_seat"), T("chair_seat"));
                Part("Box_Rest" + (i + 1), x, -0.24f, 0.5f, 0.05f, 0.49f, 0.44f, _metal, T("chair_back"), T("metal_dark"), T("metal_dark"), T("metal_dark"));
            }
            Part("Box_Beam", 0f, -0.05f, 1.62f, 0.08f, 0.3f, 0.06f, _dark, T("metal_dark"), T("metal_dark"), T("metal_dark"), T("metal_dark"));
            Part("Box_LegL", -0.72f, -0.05f, 0.05f, 0.42f, 0f, 0.3f, _dark, T("metal_dark"), T("metal_dark"), T("metal_dark"), T("metal_dark"));
            Part("Box_LegR", 0.72f, -0.05f, 0.05f, 0.42f, 0f, 0.3f, _dark, T("metal_dark"), T("metal_dark"), T("metal_dark"), T("metal_dark"));
            return new Vector2(1.62f, 0.56f);
        }

        private Vector2 BuildCounter()
        {
            Part("Box_Front", 0f, 0.3f, 2.6f, 0.08f, 0f, 1.08f, _tile, T("counter_front"), T("counter_side"), T("counter_side"), T("desk_top"));
            Part("Box_Top", 0f, 0.05f, 2.7f, 0.62f, 1.08f, 0.04f, _tile, T("desk_edge"), T("desk_edge"), T("desk_edge"), T("desk_top"));
            Part("Box_Inner", 0f, -0.12f, 2.5f, 0.46f, 0.72f, 0.035f, _tile, T("desk_edge"), T("desk_edge"), T("desk_edge"), T("desk_top"));
            Part("Box_SideL", -1.28f, -0.05f, 0.06f, 0.62f, 0f, 1.08f, _tile, T("counter_side"), T("counter_side"), T("counter_side"), T("desk_top"));
            Part("Box_SideR", 1.28f, -0.05f, 0.06f, 0.62f, 0f, 1.08f, _tile, T("counter_side"), T("counter_side"), T("counter_side"), T("desk_top"));
            return new Vector2(2.7f, 0.75f);
        }

        private Vector2 BuildMachine()
        {
            Part("Box_Plinth", 0f, 0f, 2.9f, 0.96f, 0f, 0.08f, _dark, T("metal_dark"), T("metal_dark"), T("metal_dark"), T("metal_dark"));
            Part("Box_Main", 0f, 0f, 1.4f, 0.8f, 0.08f, 2.0f, _metal, T("machine_locked"), T("machine_side"), T("machine_side"), T("metal_dark"));
            Part("Box_CabL", -1.06f, -0.06f, 0.66f, 0.7f, 0.08f, 1.72f, _metal, T("machine_cabinet"), T("machine_side"), T("machine_side"), T("metal_dark"));
            Part("Box_CabR", 1.06f, -0.06f, 0.66f, 0.7f, 0.08f, 1.72f, _metal, T("machine_cabinet"), T("machine_side"), T("machine_side"), T("metal_dark"));
            Part("Box_PipeL", -0.45f, -0.32f, 0.14f, 0.14f, 2.08f, 0.62f, _dark, T("pipe"), T("pipe"), T("pipe"), T("metal_dark"));
            Part("Box_PipeR", 0.48f, -0.3f, 0.1f, 0.1f, 2.08f, 0.62f, _dark, T("pipe"), T("pipe"), T("pipe"), T("metal_dark"));
            return new Vector2(2.9f, 0.96f);
        }

        private Vector2 BuildConsole()
        {
            Part("Box_Base", 0f, -0.04f, 2.0f, 0.72f, 0f, 0.86f, _metal, T("console_base"), T("console_side"), T("console_side"), T("console_top"));
            Part("Box_Screen", 0f, -0.3f, 2.0f, 0.16f, 0.86f, 0.62f, _dark, T("console_off"), T("console_side"), T("console_side"), T("metal_dark"));
            return new Vector2(2.0f, 0.8f);
        }

        private Vector2 BuildBreaker()
        {
            Texture2D face = custom != null ? custom : T("breaker_1");
            Part("Box_Body", 0f, 0f, 0.34f, 0.12f, 0.95f, 0.56f, _metal, face, T("metal_dark"), T("metal_dark"), T("metal_dark"));
            Part("Box_Lever", 0f, 0.09f, 0.07f, 0.06f, 1.3f, 0.13f, new Color32(150, 40, 34, 255), T("lever"), T("lever"), T("lever"), T("lever"));
            return Vector2.zero;
        }

        private Vector2 BuildCrate()
        {
            Part("Box_Crate", 0f, 0f, 0.52f, 0.46f, 0f, 0.42f, _tile, T("crate"), T("crate"), T("crate_side"), T("crate_top"));
            Part("Box_Crate2", 0.06f, -0.02f, 0.4f, 0.36f, 0.42f, 0.32f, _tile, T("crate"), T("crate"), T("crate_side"), T("crate_top"), 11f);
            return new Vector2(0.54f, 0.5f);
        }

        private Vector2 BuildIVStand()
        {
            Part("Box_BaseX", 0f, 0f, 0.5f, 0.05f, 0f, 0.04f, _dark, T("metal_dark"), T("metal_dark"), T("metal_dark"), T("metal_dark"));
            Part("Box_BaseY", 0f, 0f, 0.05f, 0.5f, 0f, 0.04f, _dark, T("metal_dark"), T("metal_dark"), T("metal_dark"), T("metal_dark"));
            Part("Box_Pole", 0f, 0f, 0.03f, 0.03f, 0.04f, 1.8f, _metal, T("metal_top"), T("metal_top"), T("metal_top"), T("metal_top"));
            Part("Box_Bar", 0f, 0f, 0.32f, 0.025f, 1.8f, 0.025f, _metal, T("metal_top"), T("metal_top"), T("metal_top"), T("metal_top"));
            Part("Box_Bag", 0.11f, 0f, 0.13f, 0.05f, 1.46f, 0.3f, _metal, T("iv_bag"), T("iv_bag"), T("iv_bag"), T("clear"));
            return new Vector2(0.3f, 0.3f);
        }

        private Vector2 BuildGurney()
        {
            Part("Box_Frame", 0f, 0f, 0.66f, 1.95f, 0.58f, 0.05f, _dark, T("metal_dark"), T("metal_dark"), T("metal_dark"), T("metal_dark"));
            Part("Box_Pad", 0f, 0f, 0.62f, 1.85f, 0.63f, 0.07f, _paper, T("sheet_side"), T("sheet_side"), T("sheet_side"), T("sheet_top"));
            Part("Box_Body", 0f, 0.08f, 0.46f, 1.45f, 0.7f, 0.15f, _paper, T("sheet_side"), T("sheet_side"), T("sheet_side"), T("sheet_top"));
            Part("Box_Head", 0f, -0.72f, 0.26f, 0.26f, 0.7f, 0.19f, _paper, T("sheet_side"), T("sheet_side"), T("sheet_side"), T("sheet_top"));
            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 == 0 ? -0.28f : 0.28f;
                float y = i < 2 ? -0.85f : 0.85f;
                Part("Box_Leg" + i, x, y, 0.04f, 0.04f, 0f, 0.58f, _metal, T("metal_top"), T("metal_top"), T("metal_top"), T("metal_top"));
            }
            return new Vector2(0.7f, 2.0f);
        }

        private Vector2 BuildCurtain()
        {
            float length = Mathf.Max(0.2f, size.x);
            Part("Box_Curtain", 0f, 0f, length, 0.025f, 0.14f, 1.92f, new Color32(169, 194, 180, 255), T("curtain"), T("curtain"), T("curtain"), T("clear"));
            Part("Box_Rail", 0f, 0f, length + 0.04f, 0.03f, 2.08f, 0.025f, _metal, T("metal_top"), T("metal_top"), T("metal_top"), T("metal_top"));
            return Vector2.zero;
        }

        private Vector2 BuildFlat(float bottom, float thickness)
        {
            Texture2D clear = T("clear");
            Part("Box_Flat", 0f, 0f, size.x, size.y, bottom, thickness, _paper, clear, clear, clear, custom);
            return Vector2.zero;
        }

        private Vector2 BuildPipe()
        {
            Part("Box_Pipe", 0f, 0f, 0.16f, 0.16f, 0f, 2.7f, _dark, T("pipe"), T("pipe"), T("pipe"), T("metal_dark"));
            return new Vector2(0.18f, 0.18f);
        }

        // 비상 발전기: 받침 위에 엔진, 옆에 라디에이터, 앞에 계기판, 천장으로 배기관
        private Vector2 BuildGenerator()
        {
            Color32 green = new(78, 96, 72, 255);
            Part("Box_Skid", 0f, 0f, 2.0f, 0.96f, 0f, 0.12f, _dark, T("metal_dark"), T("metal_dark"), T("metal_dark"), T("metal_dark"));
            Part("Box_Engine", -0.25f, -0.04f, 1.25f, 0.78f, 0.12f, 0.92f, green, T("gen_engine"), T("gen_engine"), T("gen_engine_end"), T("gen_top"));
            Part("Box_Radiator", 0.72f, -0.04f, 0.42f, 0.84f, 0.12f, 1.08f, green, T("gen_radiator"), T("gen_engine_end"), T("gen_radiator_side"), T("gen_top"));
            Part("Box_Panel", -0.3f, 0.4f, 0.56f, 0.1f, 0.62f, 0.46f, _dark, T("gen_panel_0"), T("metal_dark"), T("metal_dark"), T("metal_dark"));
            Part("Box_Tank", -0.25f, -0.38f, 1.1f, 0.18f, 0.12f, 0.5f, _metal, T("gen_tank"), T("gen_tank"), T("metal_dark"), T("metal_top"));
            Part("Box_Exhaust", -0.55f, -0.28f, 0.12f, 0.12f, 1.04f, 1.66f, _dark, T("pipe"), T("pipe"), T("pipe"), T("metal_dark"));
            return new Vector2(2.0f, 0.96f);
        }

        private Vector2 BuildDrum()
        {
            Part("Box_Drum", 0f, 0f, 0.58f, 0.58f, 0f, 0.88f, _metal, T("drum_side"), T("drum_side"), T("drum_side"), T("drum_top"));
            Part("Box_Pump", 0.1f, 0f, 0.07f, 0.07f, 0.88f, 0.42f, _dark, T("metal_dark"), T("metal_dark"), T("metal_dark"), T("metal_dark"));
            Part("Box_Handle", 0.1f, 0f, 0.26f, 0.05f, 1.26f, 0.04f, new Color32(150, 40, 34, 255), T("lever"), T("lever"), T("lever"), T("lever"));
            return new Vector2(0.6f, 0.6f);
        }

        private Vector2 BuildJerryCan()
        {
            Part("Box_Can", 0f, 0f, 0.36f, 0.17f, 0f, 0.46f, new Color32(150, 40, 34, 255), T("can_front"), T("can_front"), T("can_side"), T("can_top"));
            Part("Box_Spout", -0.11f, 0f, 0.06f, 0.06f, 0.46f, 0.05f, _dark, T("metal_dark"), T("metal_dark"), T("metal_dark"), T("metal_dark"));
            return Vector2.zero;
        }

        // 영안실 냉장고: 벽에 붙은 스테인리스 문 여섯 칸. 서랍은 Tray로 따로 만든다.
        private Vector2 BuildMorgueBank()
        {
            Part("Box_Body", 0f, 0f, 2.4f, 0.8f, 0f, 1.95f, _metal, T("morgue_front"), T("morgue_side"), T("morgue_side"), T("metal_top"));
            Part("Box_Base", 0f, 0.02f, 2.36f, 0.78f, 0f, 0.1f, _dark, T("metal_dark"), T("metal_dark"), T("metal_dark"), T("metal_dark"));
            return new Vector2(2.4f, 0.8f);
        }

        // 냉장고 서랍 받침과 시신 가방. 앞(+up)이 문 쪽이다.
        private Vector2 BuildTray()
        {
            // custom = 번호가 적힌 문짝, size.x <= 0 이면 빈 서랍
            float bottom = elevation;
            Texture2D door = custom != null ? custom : T("morgue_door_1");
            Part("Box_Tray", 0f, 0f, 0.6f, 1.9f, bottom, 0.04f, _metal, T("metal_top"), T("metal_top"), T("metal_top"), T("metal_top"));
            Part("Box_Face", 0f, 0.93f, 0.66f, 0.05f, Mathf.Max(0f, bottom - 0.12f), 0.78f, _metal, door, door, T("metal_top"), T("metal_top"));
            if (size.x > 0f)
                Part("Box_Bag", 0f, -0.05f, 0.46f, 1.6f, bottom + 0.04f, 0.2f, new Color32(26, 28, 30, 255), T("bag_side"), T("bag_side"), T("bag_side"), T("bag_top"));
            return Vector2.zero;
        }

        private Vector2 BuildOperatingTable()
        {
            Part("Box_Foot", 0f, 0.1f, 0.62f, 0.9f, 0f, 0.06f, _dark, T("metal_dark"), T("metal_dark"), T("metal_dark"), T("metal_dark"));
            Part("Box_Column", 0f, 0.1f, 0.22f, 0.32f, 0.06f, 0.74f, _metal, T("optable_base"), T("optable_base"), T("optable_base"), T("metal_top"));
            Part("Box_Top", 0f, 0f, 0.56f, 2.0f, 0.8f, 0.1f, new Color32(64, 92, 92, 255), T("optable_side"), T("optable_side"), T("optable_side"), T("optable_pad"));
            Part("Box_Strap", 0f, 0.35f, 0.6f, 0.08f, 0.9f, 0.02f, _dark, T("metal_dark"), T("metal_dark"), T("metal_dark"), T("strap"));
            Part("Box_Strap2", 0f, -0.45f, 0.6f, 0.08f, 0.9f, 0.02f, _dark, T("metal_dark"), T("metal_dark"), T("metal_dark"), T("strap"));
            return new Vector2(0.6f, 2.0f);
        }

        private Vector2 BuildSink()
        {
            Part("Box_Basin", 0f, 0f, 0.56f, 0.44f, 0.72f, 0.2f, _paper, T("sink_front"), T("sink_front"), T("sink_front"), T("sink_top"));
            Part("Box_Pedestal", 0f, -0.08f, 0.18f, 0.2f, 0f, 0.72f, _paper, T("sink_front"), T("sink_front"), T("sink_front"), T("sink_front"));
            Part("Box_Tap", 0f, -0.18f, 0.05f, 0.1f, 0.92f, 0.12f, _metal, T("metal_top"), T("metal_top"), T("metal_top"), T("metal_top"));
            Texture2D glass = custom != null ? custom : T("mirror");
            Part("Box_Mirror", 0f, -0.215f, 0.5f, 0.01f, 1.15f, 0.6f, _metal, glass, glass, T("metal_top"), T("metal_top"));
            return new Vector2(0.56f, 0.44f);
        }

        private Vector2 BuildWheelchair()
        {
            Part("Box_Seat", 0f, 0f, 0.46f, 0.44f, 0.46f, 0.05f, _dark, T("chair_seat"), T("chair_seat"), T("chair_seat"), T("chair_seat"));
            Part("Box_Back", 0f, -0.22f, 0.46f, 0.04f, 0.5f, 0.46f, _dark, T("chair_back"), T("chair_back"), T("metal_dark"), T("metal_dark"));
            Part("Box_WheelL", -0.27f, -0.05f, 0.04f, 0.6f, 0.04f, 0.6f, _dark, T("wheel"), T("wheel"), T("wheel"), T("metal_dark"));
            Part("Box_WheelR", 0.27f, -0.05f, 0.04f, 0.6f, 0.04f, 0.6f, _dark, T("wheel"), T("wheel"), T("wheel"), T("metal_dark"));
            Part("Box_Foot", 0f, 0.28f, 0.36f, 0.12f, 0.1f, 0.03f, _metal, T("metal_top"), T("metal_top"), T("metal_top"), T("metal_top"));
            return new Vector2(0.62f, 0.7f);
        }

        private Vector2 BuildVending()
        {
            Part("Box_Body", 0f, 0f, 0.92f, 0.8f, 0f, 1.85f, new Color32(150, 40, 34, 255), T("vending_front"), T("vending_side"), T("vending_side"), T("metal_dark"));
            return new Vector2(0.92f, 0.8f);
        }

        // 벽을 타고 내려온 배관에 달린 밸브 손잡이
        private Vector2 BuildValveWheel()
        {
            Part("Box_Pipe", 0f, -0.12f, 0.14f, 0.14f, 0f, 2.7f, _dark, T("pipe"), T("pipe"), T("pipe"), T("metal_dark"));
            Part("Box_Body", 0f, -0.04f, 0.22f, 0.16f, 0.92f, 0.22f, _dark, T("metal_dark"), T("metal_dark"), T("metal_dark"), T("metal_dark"));
            Part("Box_Wheel", 0f, 0.07f, 0.46f, 0.04f, 0.8f, 0.46f, new Color32(150, 40, 34, 255), T("valve_0"), T("valve_0"), T("lever"), T("lever"));
            return new Vector2(0.2f, 0.2f);
        }

        private Vector2 BuildWallSafe()
        {
            // 문짝(Box_Door)을 치우면 몸통 앞면의 어두운 속이 보인다.
            Part("Box_Safe", 0f, 0f, 0.52f, 0.36f, 0.82f, 0.56f, _dark, T("safe_inside"), T("safe_side"), T("safe_side"), T("safe_side"));
            Part("Box_Door", 0f, 0.185f, 0.46f, 0.03f, 0.85f, 0.5f, _dark, T("safe_front"), T("safe_side"), T("safe_side"), T("safe_side"));
            return Vector2.zero;
        }

        private Vector2 BuildBodyBag()
        {
            Part("Box_Bag", 0f, 0f, 0.52f, 1.78f, elevation, 0.22f, new Color32(26, 28, 30, 255), T("bag_side"), T("bag_side"), T("bag_side"), T("bag_top"));
            return Vector2.zero;
        }

        private Vector2 BuildCctvDesk()
        {
            Part("Box_Top", 0f, 0f, 2.2f, 0.7f, 0.72f, 0.04f, _tile, T("desk_edge"), T("desk_edge"), T("desk_edge"), T("desk_top"));
            Part("Box_Under", 0f, -0.05f, 2.1f, 0.6f, 0f, 0.72f, _metal, T("desk_drawers"), T("desk_side"), T("desk_side"), T("desk_side"));
            Part("Box_Screens", 0f, -0.18f, 2.0f, 0.3f, 0.76f, 0.5f, _dark, T("cctv_off"), T("metal_dark"), T("metal_dark"), T("metal_dark"));
            Part("Box_Keys", 0.3f, 0.12f, 0.48f, 0.18f, 0.76f, 0.03f, _dark, T("metal_dark"), T("metal_dark"), T("metal_dark"), T("keyboard"));
            return new Vector2(2.2f, 0.7f);
        }

        private Vector2 BuildBench()
        {
            Part("Box_Seat", 0f, 0f, 1.6f, 0.42f, 0.42f, 0.05f, _tile, T("bench_seat"), T("bench_seat"), T("bench_seat"), T("bench_seat"));
            Part("Box_LegL", -0.7f, 0f, 0.05f, 0.38f, 0f, 0.42f, _dark, T("metal_dark"), T("metal_dark"), T("metal_dark"), T("metal_dark"));
            Part("Box_LegR", 0.7f, 0f, 0.05f, 0.38f, 0f, 0.42f, _dark, T("metal_dark"), T("metal_dark"), T("metal_dark"), T("metal_dark"));
            return new Vector2(1.6f, 0.44f);
        }

        // 몸만 빠져나간 들것. 끈이 풀려 있다.
        private Vector2 BuildStretcher()
        {
            Part("Box_Frame", 0f, 0f, 0.62f, 1.95f, 0.58f, 0.05f, _dark, T("metal_dark"), T("metal_dark"), T("metal_dark"), T("metal_dark"));
            Part("Box_Pad", 0f, 0f, 0.58f, 1.85f, 0.63f, 0.06f, _paper, T("sheet_side"), T("sheet_side"), T("sheet_side"), T("stretcher_top"));
            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 == 0 ? -0.26f : 0.26f;
                float y = i < 2 ? -0.85f : 0.85f;
                Part("Box_Leg" + i, x, y, 0.04f, 0.04f, 0f, 0.58f, _metal, T("metal_top"), T("metal_top"), T("metal_top"), T("metal_top"));
            }
            return new Vector2(0.66f, 2.0f);
        }

        private Vector2 BuildBigCrate()
        {
            Texture2D face = custom != null ? custom : T("crate");
            Part("Box_Crate", 0f, 0f, 1.2f, 0.9f, 0f, 0.92f, _tile, face, T("crate"), T("crate_side"), T("crate_top"));
            return new Vector2(1.22f, 0.92f);
        }

        #endregion

        private void Part(string partName, float cx, float cy, float w, float l, float bottom, float h, Color32 color,
            Texture2D front, Texture2D back, Texture2D side, Texture2D top, float angle = 0f)
        {
            var go = new GameObject(partName);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(cx / metersPerUnit, cy / metersPerUnit, 0f);
            go.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            var box = go.AddComponent<RaycastBox2D>();
            box.Configure(new Vector2(w, l) / metersPerUnit, bottom / metersPerUnit, h / metersPerUnit, color,
                front, back, side, top, top != null);
        }

        private static Texture2D T(string fileName)
        {
#if UNITY_EDITOR
            return AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + fileName + ".png");
#else
            return null;
#endif
        }
    }
}
