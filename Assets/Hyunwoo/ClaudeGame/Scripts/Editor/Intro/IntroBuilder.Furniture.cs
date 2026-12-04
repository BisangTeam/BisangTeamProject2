using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 방을 채우는 가구 묶음. 크기는 m, 위치는 설계 좌표, 앞(+up)이 face 쪽.
    // 큰 가구는 Block(충돌체 + NavMesh 구멍), 손에 잡히는 작은 물건은 충돌체 없이 작은 상자나 저폴리 메시(MeshProp)로 둔다.
    // 그림 방침(실사 로우폴리, AGENTS.md): 머그잔·꽃병 같은 작은 물건도 늘 플레이어를 보는 빌보드(RaycastSprite2D)로 세우지 않는다.
    // 빌보드를 세우던 Standee·Standing 도우미는 2026-12-04에 지웠다. 다시 만들지 않는다.
    // 상자 수가 곧 그리는 비용이라 가구 하나는 되도록 상자 하나로 만들고, 앞면 그림으로 모양을 낸다.
    public static partial class IntroBuilder
    {
        private static readonly Color32 WoodC = new(120, 86, 56, 255);
        private static readonly Color32 WhiteC = new(206, 204, 196, 255);

        #region 책장·선반

        private enum Case
        {
            Dark, // 짙은 나무 책장
            Light, // 밝은 나무 책장 (액자·화분)
            Low, // 낮은 책장
            Glass, // 유리문 진열장
            Archive, // 기록 상자 철제 랙
            Binders, // 사무용 바인더 선반
            Medical, // 흰 철제 소모품 선반
            Reagents, // 시약병 선반
            Jars // 표본 병 선반
        }

        private static Transform Bookcase(Ctx c, Case kind, float x, float y, float face, string name = null)
        {
            (string front, string side, float w, float d, float h, string label) = kind switch
            {
                Case.Dark => ("bookcase_dark", "wood_dark", 1.1f, 0.36f, 1.85f, "Bookcase (책장)"),
                Case.Light => ("bookcase_light", "wood_light", 1.1f, 0.34f, 1.65f, "Bookcase (책장)"),
                Case.Low => ("bookcase_low", "wood_light", 1.2f, 0.34f, 0.75f, "Low Bookcase (낮은 책장)"),
                Case.Glass => ("cabinet_glass", "wood_dark", 0.85f, 0.4f, 1.85f, "Glass Cabinet (진열장)"),
                Case.Archive => ("rack_archive", null, 1.1f, 0.45f, 1.85f, "Archive Rack (기록 상자 랙)"),
                Case.Binders => ("shelf_binders", null, 1.0f, 0.38f, 1.5f, "Binder Shelf (서류 선반)"),
                Case.Medical => ("shelf_medical", null, 1.0f, 0.4f, 1.5f, "Supply Shelf (소모품 선반)"),
                Case.Reagents => ("shelf_reagents", null, 1.0f, 0.38f, 1.5f, "Reagent Shelf (시약 선반)"),
                _ => ("shelf_jars", null, 1.0f, 0.38f, 1.5f, "Specimen Shelf (표본 선반)")
            };
            Texture2D sideTex = side != null ? T(side) : PropTex("locker_side");
            Texture2D top = side != null ? T(side) : PropTex("metal_top");
            return Block(c, name ?? label, x, y, face, w, d, h, T(front), sideTex, top);
        }

        // 벽에 단 선반 (1.3m 높이, 책 몇 권). 충돌체 없음. (x, y)는 벽에서 0.1m 떨어진 자리.
        private static void WallShelf(Ctx c, float x, float y, float face)
        {
            Transform g = Group(c, "Wall Shelf (벽 선반)", x, y, face);
            Box(g, "Box_Shelf", 0f, 0f, 0.9f, 0.2f, 1.3f, 0.3f, WoodC, T("wall_shelf_books"), T("wood_light"), T("wood_light"), T("wood_light"));
        }

        #endregion

        #region 화분

        // 키 큰 화분: 고무나무 또는 야자
        private static Transform PlantTall(Ctx c, float x, float y, bool palm, bool grayPot = false)
        {
            Transform g = Group(c, palm ? "Palm Plant (야자 화분)" : "Rubber Plant (고무나무 화분)", x, y, 0f);
            Texture2D pot = T(grayPot ? "pot_gray" : "pot_white");
            float size = palm ? 0.46f : 0.4f;
            Box(g, "Box_Pot", 0f, 0f, size, size, 0f, 0.42f, WhiteC, pot, pot, pot, T("soil"));
            int seed = 4600 + Mathf.RoundToInt(x * 7f + y * 13f);
            if (palm) PotLeaves(g, "Leaves", LowPolyPlant.Kind.Bush, false, 0.38f, 1.05f, 0.4f, seed);
            else PotLeaves(g, "Leaves", LowPolyPlant.Kind.YoungTree, false, 0.32f, 1.35f, 0.4f, seed);
            Solid(g, size, size);
            return g;
        }

        // 말라 죽은 화분
        private static Transform PlantDead(Ctx c, float x, float y)
        {
            Transform g = Group(c, "Dead Plant (말라 죽은 화분)", x, y, 0f);
            Box(g, "Box_Pot", 0f, 0f, 0.32f, 0.32f, 0f, 0.32f, new Color32(160, 86, 56, 255), T("pot"), T("pot"), T("pot"), T("soil"));
            PotLeaves(g, "Leaves", LowPolyPlant.Kind.Bush, true, 0.2f, 0.45f, 0.3f, 4690 + Mathf.RoundToInt(x * 7f + y * 13f));
            Solid(g, 0.34f, 0.34f);
            return g;
        }

        #endregion

        #region 책상 위 물건

        private enum Thing
        {
            Papers, // 서류 묶음
            Binders, // 세운 바인더 몇 권
            Mug, // 머그잔
            Lamp, // 탁상 스탠드
            Plant, // 작은 화분
            Pc, // 켜진 모니터와 자판
            PcOff, // 꺼진 모니터와 자판
            Phone, // 전화기
            Vase, // 시든 꽃
            Microscope, // 현미경
            Glassware, // 비커·플라스크
            Tubes, // 시험관 꽂이
            Sharps, // 주삿바늘 통
            Books // 눕혀 쌓은 책
        }

        // 책상·작업대 위에 물건을 늘어놓는다. 위치(lx)는 책상 가운데 기준 m, 앞(의자 쪽)이 +. 물건은 뒤쪽 절반에 둔다.
        private static void DeskThings(Ctx c, float x, float y, float face, float top, params (Thing thing, float lx)[] things)
        {
            Transform g = Group(c, "Desk Things (책상 위 물건)", x, y, face);
            Texture2D dark = PropTex("metal_dark");
            Texture2D paperTop = PropTex("paper_sheet") ?? T("paper_stack");
            foreach (var (thing, lx) in things)
            {
                switch (thing)
                {
                    case Thing.Papers:
                        Box(g, "Box_Papers", lx, -0.08f, 0.3f, 0.22f, top, 0.05f, PaperC, T("paper_stack"), T("paper_stack"), T("paper_stack"), paperTop);
                        break;
                    case Thing.Binders:
                        Box(g, "Box_Binders", lx, -0.18f, 0.22f, 0.26f, top, 0.3f, DarkC, T("paper_stack"), T("paper_stack"), T("shelf_binders"),
                            PropTex("metal_dark"));
                        break;
                    case Thing.Books:
                        Box(g, "Box_Books", lx, -0.12f, 0.26f, 0.2f, top, 0.12f, WoodC, T("paper_stack"), T("paper_stack"), T("paper_stack"),
                            T("wood_dark"));
                        break;
                    case Thing.Mug:
                        // 도기 머그잔: 원기둥 메시(위는 식은 커피)와 옆 손잡이
                        MeshProp(Child(g, "Mug", lx, -0.02f), "mesh_mug", LowPolyProp.Kind.Cylinder, new Vector3(0.085f, 0f, 0.1f), top, 1f, 8,
                            new Vector2(1f, 1f));
                        Box(g, "Box_MugHandle", lx + 0.05f, -0.02f, 0.022f, 0.012f, top + 0.025f, 0.05f, WhiteC, T("scope_body"), T("scope_body"),
                            T("scope_body"), T("scope_body"));
                        break;
                    case Thing.Lamp:
                        // 받침과 대는 상자, 갓은 원뿔대 메시
                        Box(g, "Box_LampBase", lx, -0.18f, 0.15f, 0.15f, top, 0.03f, DarkC, dark, dark, dark, dark);
                        Box(g, "Box_LampArm", lx, -0.2f, 0.025f, 0.025f, top + 0.03f, 0.3f, DarkC, dark, dark, dark, dark);
                        MeshProp(Child(g, "Desk Lamp Shade", lx, -0.16f), "mesh_desk_lamp", LowPolyProp.Kind.Shade,
                            new Vector3(0.22f, 0.08f, 0.13f), top + 0.25f, 1.6f, 8);
                        break;
                    case Thing.Plant:
                        Box(g, "Box_SmallPot", lx, -0.15f, 0.13f, 0.13f, top, 0.11f, WhiteC, T("pot_white"), T("pot_white"), T("pot_white"), T("soil"));
                        PotLeaves(g, "Small Plant", LowPolyPlant.Kind.Bush, false, 0.1f, 0.2f, top + 0.1f, 4700 + Mathf.RoundToInt((x + lx) * 7f + y * 13f),
                            lx, -0.15f);
                        break;
                    case Thing.Pc:
                    case Thing.PcOff:
                        Monitor(g, lx, -0.17f, top, PropTex(thing == Thing.Pc ? "console_on" : "console_off"));
                        Box(g, "Box_Keyboard", lx, 0.06f, 0.42f, 0.14f, top, 0.025f, DarkC, dark, dark, dark, dark);
                        break;
                    case Thing.Phone:
                        Box(g, "Box_Phone", lx, -0.1f, 0.2f, 0.18f, top, 0.07f, DarkC, T("phone_desk"), dark, dark, dark);
                        break;
                    case Thing.Vase:
                        // 유리 꽃병(어깨와 목이 있는 원기둥 메시)에 시든 꽃 (마른 잎 저폴리 식물)
                        MeshProp(Child(g, "Vase", lx, -0.15f), "mesh_vase", LowPolyProp.Kind.Cylinder, new Vector3(0.12f, 0f, 0.24f), top, 1f, 8,
                            new Vector2(0.62f, 0.42f));
                        PotLeaves(g, "Dried Flowers", LowPolyPlant.Kind.Bush, true, 0.1f, 0.18f, top + 0.21f,
                            4720 + Mathf.RoundToInt((x + lx) * 7f + y * 13f), lx, -0.15f);
                        break;
                    case Thing.Microscope:
                        // 현미경: 크림색 법랑 받침·기둥·머리, 검은 재물대와 접안경, 쇠 대물렌즈 (상자 여섯)
                        Texture2D enamel = T("scope_body"), black = T("scope_dark"), chrome = T("scope_chrome");
                        Box(g, "Box_ScopeBase", lx, -0.12f, 0.16f, 0.2f, top, 0.035f, WhiteC, enamel, enamel, enamel, enamel);
                        Box(g, "Box_ScopeArm", lx, -0.2f, 0.05f, 0.05f, top + 0.035f, 0.27f, WhiteC, enamel, enamel, enamel, enamel);
                        Box(g, "Box_ScopeStage", lx, -0.11f, 0.12f, 0.11f, top + 0.12f, 0.012f, DarkC, black, black, black, black);
                        Box(g, "Box_ScopeObjective", lx, -0.11f, 0.025f, 0.025f, top + 0.18f, 0.06f, MetalC, chrome, chrome, chrome, chrome);
                        Box(g, "Box_ScopeHead", lx, -0.15f, 0.06f, 0.09f, top + 0.24f, 0.07f, WhiteC, enamel, enamel, enamel, enamel);
                        Box(g, "Box_ScopeEyepiece", lx, -0.12f, 0.03f, 0.03f, top + 0.31f, 0.07f, DarkC, black, black, black, black);
                        break;
                    case Thing.Glassware:
                        // 비커, 삼각 플라스크, 갈색 시약병 (유리 원기둥 메시)
                        MeshProp(Child(g, "Beaker", lx - 0.08f, -0.1f), "mesh_beaker", LowPolyProp.Kind.Cylinder, new Vector3(0.08f, 0f, 0.1f), top, 1f, 8,
                            new Vector2(1f, 1f));
                        MeshProp(Child(g, "Flask", lx + 0.03f, -0.14f), "mesh_flask", LowPolyProp.Kind.Cylinder, new Vector3(0.1f, 0f, 0.17f), top, 1f, 8,
                            new Vector2(0.42f, 0.28f));
                        MeshProp(Child(g, "Reagent Bottle", lx + 0.12f, -0.1f), "mesh_bottle_brown", LowPolyProp.Kind.Cylinder,
                            new Vector3(0.06f, 0f, 0.13f), top, 1f, 7, new Vector2(0.7f, 0.42f));
                        break;
                    case Thing.Tubes:
                        // 시험관 꽂이: 흰 플라스틱 받침 상자와 시험관 줄 (투명 바탕 그림을 얇은 상자에)
                        Texture2D rack = T("rack_white"), tubes = T("rack_tubes");
                        Box(g, "Box_TubeRack", lx, -0.08f, 0.2f, 0.07f, top, 0.055f, WhiteC, rack, rack, rack, T("rack_white_top"));
                        Box(g, "Box_Tubes", lx, -0.08f, 0.19f, 0.014f, top + 0.005f, 0.11f, WhiteC, tubes, tubes, tubes);
                        break;
                    case Thing.Sharps:
                        Box(g, "Box_Sharps", lx, -0.15f, 0.18f, 0.14f, top, 0.24f, new Color32(214, 182, 54, 255), T("sharps"), T("sharps"), T("sharps"),
                            PropTex("metal_dark"));
                        break;
                }
            }
        }

        #endregion

        #region 병원 집기

        private static Transform Bin(Ctx c, float x, float y, float face, bool medical)
        {
            Texture2D look = T(medical ? "bin_med" : "bin_gray");
            return Block(c, medical ? "Medical Waste Bin (의료폐기물 통)" : "Trash Bin (쓰레기통)", x, y, face, 0.36f, 0.36f, medical ? 0.62f : 0.5f,
                look, look, PropTex("metal_dark"), carve: false);
        }

        // 접어 세운 노란 판 두 장 (폭 0.3 m, 키 0.62 m, 발을 벌린 너비 0.26 m)
        private static void WetFloorSign(Ctx c, float x, float y)
        {
            // 앞판이 복도를 따라 (서쪽에서 오는 사람 쪽) 보이게 돌린다.
            Transform g = Group(c, "Wet Floor Sign (미끄럼 주의)", x, y, 78f);
            MeshProp(g.gameObject, "mesh_wet_floor", LowPolyProp.Kind.AFrame, new Vector3(0.3f, 0.26f, 0.62f), 0f);
        }

        // 흰 몸통 상자 위에 파란 물통 (원기둥)
        private static Transform WaterCooler(Ctx c, float x, float y)
        {
            Transform g = Group(c, "Water Cooler (정수기)", x, y, 0f);
            Texture2D side = T("water_cooler_side");
            Box(g, "Box_Body", 0f, 0f, 0.32f, 0.32f, 0f, 0.95f, WhiteC, T("water_cooler_front"), side, side, T("water_cooler_top"));
            MeshProp(Child(g, "Bottle", 0f, 0f), "mesh_cooler_bottle", LowPolyProp.Kind.Cylinder, new Vector3(0.27f, 0f, 0.44f), 0.95f,
                sides: 10, shoulder: new Vector2(0.72f, 0.3f));
            Solid(g, 0.36f, 0.36f);
            return g;
        }

        private static Transform CrashCart(Ctx c, float x, float y, float face) =>
            Block(c, "Crash Cart (응급 카트)", x, y, face, 0.62f, 0.5f, 0.98f, T("crash_cart"), PropTex("metal_dark"), PropTex("metal_top"));

        // 세 폭 접이식 칸막이
        private static Transform FoldingScreen(Ctx c, float x, float y, float face)
        {
            Transform g = Group(c, "Folding Screen (칸막이)", x, y, face);
            Texture2D cloth = T("screen_cloth"), frame = T("window_frame");
            for (int i = -1; i <= 1; i++)
            {
                RaycastBox2D panel = Box(g, "Box_Panel" + (i + 1), i * 0.52f, i == 0 ? 0f : -0.12f, 0.54f, 0.03f, 0.08f, 1.62f, WhiteC, cloth, cloth, frame,
                    frame);
                panel.transform.localRotation = Quaternion.Euler(0f, 0f, -i * 25f);
            }
            Solid(g, 1.5f, 0.3f, 0f, -0.06f);
            Carve(g.gameObject, 1.5f, 0.4f);
            return g;
        }

        // 철제 스탠드 옷걸이: 십자 받침, 기둥, 갈고리. 흰 가운 한 벌이 걸려 있다.
        private static Transform CoatRack(Ctx c, float x, float y)
        {
            Transform g = Group(c, "Coat Rack (가운 걸이)", x, y, 30f);
            Texture2D dark = PropTex("metal_dark");
            Box(g, "Box_FootA", 0f, 0f, 0.5f, 0.05f, 0f, 0.04f, DarkC, dark, dark, dark, dark);
            Box(g, "Box_FootB", 0f, 0f, 0.05f, 0.5f, 0f, 0.04f, DarkC, dark, dark, dark, dark);
            Box(g, "Box_Pole", 0f, 0f, 0.04f, 0.04f, 0.04f, 1.74f, DarkC, dark, dark, dark, dark);
            Box(g, "Box_HooksA", 0f, 0f, 0.32f, 0.025f, 1.66f, 0.025f, DarkC, dark, dark, dark, dark);
            Box(g, "Box_HooksB", 0f, 0f, 0.025f, 0.32f, 1.62f, 0.025f, DarkC, dark, dark, dark, dark);
            Texture2D gownSide = T("gown_side");
            // 가운: 아래 몸판이 넓고 어깨는 좁다
            Box(g, "Box_Gown", 0.04f, 0.15f, 0.46f, 0.1f, 0.6f, 0.78f, WhiteC, T("gown_front"), T("gown_front"), gownSide, gownSide);
            Box(g, "Box_GownShoulders", 0.04f, 0.15f, 0.34f, 0.12f, 1.38f, 0.24f, WhiteC, T("gown_side"), T("gown_side"), gownSide, gownSide);
            Solid(g, 0.36f, 0.36f);
            return g;
        }

        // 산소통·가스통 몇 개를 벽에 세워 둔다 (원기둥 메시)
        private static Transform Cylinders(Ctx c, float x, float y, float face, bool oxygen, int count)
        {
            Transform g = Group(c, oxygen ? "Oxygen Tanks (산소통)" : "Gas Cylinders (가스통)", x, y, face);
            for (int i = 0; i < count; i++)
            {
                GameObject tank = Child(g, "Cylinder " + i, (i - (count - 1) * 0.5f) * 0.24f, 0f);
                tank.transform.localRotation = Quaternion.Euler(0f, 0f, i * 67f);
                MeshProp(tank, oxygen ? "mesh_o2_tank" : "mesh_gas_tank", LowPolyProp.Kind.Cylinder,
                    new Vector3(oxygen ? 0.18f : 0.22f, 0f, oxygen ? 1.25f : 1.45f), 0f, sides: 8, shoulder: new Vector2(0.8f, 0.28f));
            }
            Solid(g, 0.26f * count, 0.26f);
            return g;
        }

        private static Transform Hamper(Ctx c, float x, float y, float face) =>
            Block(c, "Laundry Hamper (세탁물 수거함)", x, y, face, 0.55f, 0.45f, 0.85f, T("hamper"), T("hamper"), T("hamper"), carve: false);

        private static Transform Drawers(Ctx c, float x, float y, float face, string name = "Drawer Unit (서랍장)") =>
            Block(c, name, x, y, face, 0.6f, 0.45f, 0.8f, T("drawers_white"), PropTex("locker_side"), PropTex("metal_top"));

        private static Transform Wardrobe(Ctx c, float x, float y, float face) =>
            Block(c, "Wardrobe (옷장)", x, y, face, 0.9f, 0.55f, 1.95f, T("wardrobe"), T("wood_light"), T("wood_light"));

        private static Transform HeightScale(Ctx c, float x, float y)
        {
            // 발판, 뒤쪽 눈금 기둥, 저울 머리, 머리 재는 막대. 모두 상자.
            Transform g = Group(c, "Height Scale (신장계)", x, y, 0f);
            Texture2D plate = T("scale_plate"), column = T("scale_column"), dark = PropTex("metal_dark");
            Box(g, "Box_Plate", 0f, 0.02f, 0.36f, 0.4f, 0f, 0.07f, WhiteC, plate, plate, plate, plate);
            Box(g, "Box_Column", 0f, -0.16f, 0.06f, 0.05f, 0.07f, 1.78f, WhiteC, column, column, column, dark);
            Box(g, "Box_Head", 0f, -0.1f, 0.2f, 0.09f, 0.98f, 0.14f, WhiteC, T("scale_head"), plate, plate, plate);
            Box(g, "Box_Slider", 0f, -0.04f, 0.04f, 0.22f, 1.58f, 0.025f, WhiteC, dark, dark, dark, dark);
            Solid(g, 0.4f, 0.4f);
            return g;
        }

        private static Transform MagazineRack(Ctx c, float x, float y, float face) =>
            Block(c, "Magazine Rack (잡지꽂이)", x, y, face, 0.6f, 0.3f, 0.45f, T("magazine_rack"), T("wood_dark"), T("wood_dark"), carve: false);

        // 낮은 탁자 (소파 앞, 정원 벤치 옆)
        private static Transform LowTable(Ctx c, float x, float y, float face, float w = 0.9f, float l = 0.5f) =>
            Block(c, "Low Table", x, y, face, w, l, 0.42f, PropTex("desk_side"), PropTex("desk_side"), PropTex("desk_top"));

        #endregion

        #region 실험실 집기

        private static Transform FumeHood(Ctx c, float x, float y, float face) =>
            Block(c, "Fume Hood (흄후드)", x, y, face, 1.2f, 0.75f, 2.0f, T("fume_hood"), PropTex("machine_side"), PropTex("metal_top"));

        private static Transform Freezer(Ctx c, float x, float y, float face) =>
            Block(c, "Deep Freezer (초저온 냉동고)", x, y, face, 0.8f, 0.75f, 1.9f, T("freezer"), T("cooler_side"), T("cooler_top"));

        private static Transform ServerRack(Ctx c, float x, float y, float face) =>
            Block(c, "Server Rack (서버 랙)", x, y, face, 0.75f, 0.9f, 1.95f, T("server_rack"), PropTex("metal_dark"), PropTex("metal_dark"));

        // 두 층으로 쌓은 사육장
        private static Transform CageRack(Ctx c, float x, float y, float face)
        {
            Transform g = Group(c, "Cage Rack (사육장)", x, y, face);
            Texture2D cage = T("cage"), dark = PropTex("metal_dark");
            Box(g, "Box_Lower", 0f, 0f, 1.0f, 0.5f, 0f, 0.8f, DarkC, cage, dark, dark, dark);
            Box(g, "Box_Upper", 0f, 0f, 1.0f, 0.5f, 0.8f, 0.8f, DarkC, cage, dark, dark, PropTex("metal_top"));
            Solid(g, 1.0f, 0.5f);
            Carve(g.gameObject, 1.0f, 0.5f);
            return g;
        }

        // 실험대: 서랍 달린 긴 대 (위 0.9m)
        private static Transform LabBench(Ctx c, float x, float y, float face, float w, string name = "Lab Bench (실험대)") =>
            Block(c, name, x, y, face, w, 0.65f, 0.9f, PropTex("desk_drawers"), PropTex("desk_side"), PropTex("metal_top"));

        #endregion
    }
}
