using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;
using static Hyunwoo.ClaudeGame.EditorTools.ClaudeGameBuilder;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 방을 채우는 가구 묶음. 크기는 m, 위치는 설계 좌표, 앞(+up)이 face 쪽.
    // 큰 가구는 Block(충돌체 + NavMesh 구멍), 손에 잡히는 작은 물건은 충돌체 없이 얇은 상자나 늘 플레이어를 보는 그림으로 둔다.
    // 상자 수가 곧 그리는 비용이라 가구 하나는 되도록 상자 하나로 만들고, 앞면 그림으로 모양을 낸다.
    public static partial class IntroBuilder
    {
        private static readonly Color32 WoodC = new(120, 86, 56, 255);
        private static readonly Color32 WhiteC = new(206, 204, 196, 255);

        // 부모 기준 로컬 위치(m)에 세운 그림
        private static RaycastSprite2D Standee(Transform parent, string name, Texture2D tex, float lx, float ly, float heightM, float elevationM)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(lx / Mpu, ly / Mpu, 0f);
            var sprite = go.AddComponent<RaycastSprite2D>();
            S(sprite, "image", tex);
            S(sprite, "height", heightM / Mpu);
            S(sprite, "elevation", elevationM / Mpu);
            return sprite;
        }

        // 설계 좌표에 바로 세운 그림 (충돌체 없음)
        private static Transform Standing(Ctx c, string name, string tex, float x, float y, float heightM, float elevationM = 0f)
        {
            Transform g = Group(c, name, x, y, 0f);
            Standee(g, "Image", T(tex), 0f, 0f, heightM, elevationM);
            return g;
        }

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
            Standee(g, "Leaves", T(palm ? "plant_palm" : "plant_tall"), 0f, 0f, palm ? 1.3f : 1.7f, 0.36f);
            Solid(g, size, size);
            return g;
        }

        // 말라 죽은 화분
        private static Transform PlantDead(Ctx c, float x, float y)
        {
            Transform g = Group(c, "Dead Plant (말라 죽은 화분)", x, y, 0f);
            Box(g, "Box_Pot", 0f, 0f, 0.32f, 0.32f, 0f, 0.32f, new Color32(160, 86, 56, 255), T("pot"), T("pot"), T("pot"), T("soil"));
            Standee(g, "Leaves", T("plant_dead"), 0f, 0f, 0.8f, 0.26f);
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
                        Standee(g, "Mug", T("mug"), lx, -0.02f, 0.1f, top);
                        break;
                    case Thing.Lamp:
                        Standee(g, "Desk Lamp", T("desk_lamp"), lx, -0.18f, 0.42f, top);
                        break;
                    case Thing.Plant:
                        Box(g, "Box_SmallPot", lx, -0.15f, 0.13f, 0.13f, top, 0.11f, WhiteC, T("pot_white"), T("pot_white"), T("pot_white"), T("soil"));
                        Standee(g, "Small Plant", T("plant_small"), lx, -0.15f, 0.22f, top + 0.08f);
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
                        Standee(g, "Vase", T("vase"), lx, -0.15f, 0.32f, top);
                        break;
                    case Thing.Microscope:
                        Standee(g, "Microscope", T("microscope"), lx, -0.12f, 0.4f, top);
                        break;
                    case Thing.Glassware:
                        Standee(g, "Glassware", T("glassware"), lx, -0.12f, 0.24f, top);
                        break;
                    case Thing.Tubes:
                        Standee(g, "Tube Rack", T("tube_rack"), lx, -0.08f, 0.14f, top);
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

        private static void WetFloorSign(Ctx c, float x, float y) => Standing(c, "Wet Floor Sign (미끄럼 주의)", "wet_floor", x, y, 0.62f);

        private static Transform WaterCooler(Ctx c, float x, float y)
        {
            Transform g = Standing(c, "Water Cooler (정수기)", "water_cooler", x, y, 1.3f);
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

        private static Transform CoatRack(Ctx c, float x, float y)
        {
            Transform g = Standing(c, "Coat Rack (가운 걸이)", "coat_rack", x, y, 1.8f);
            Solid(g, 0.36f, 0.36f);
            return g;
        }

        // 산소통·가스통 몇 개를 벽에 세워 둔다
        private static Transform Cylinders(Ctx c, float x, float y, float face, bool oxygen, int count)
        {
            Transform g = Group(c, oxygen ? "Oxygen Tanks (산소통)" : "Gas Cylinders (가스통)", x, y, face);
            for (int i = 0; i < count; i++)
                Standee(g, "Cylinder " + i, T(oxygen ? "o2_tank" : "gas_cylinder"), (i - (count - 1) * 0.5f) * 0.24f, 0f, oxygen ? 1.25f : 1.45f, 0f);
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
            Transform g = Standing(c, "Height Scale (신장계)", "scale", x, y, 1.85f);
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

        #region 중앙 정원

        // 설계 좌표 from→to 직선을 따라 한 칸(2.1m)씩 유리창을 세운다. toGarden은 정원 쪽 방향(설계).
        // 창턱·창틀·문설주는 상자, 유리는 양면 장식(반투명)이다. 벽 레이어가 아니라 시선과 검사선이 지나간다.
        private static void GlassRun(Ctx c, string name, Vector2 from, Vector2 to, Vector2 toGarden)
        {
            Vector2 dir = (to - from).normalized;
            int count = Mathf.RoundToInt((to - from).magnitude);
            float angle = Mathf.Atan2(-dir.y, dir.x) * Mathf.Rad2Deg;
            Vector2 mid = (from + to) * 0.5f + toGarden.normalized * 0.035f;
            Transform run = Go(name, c.Props, P(mid.x, mid.y), angle).transform;
            Texture2D sill = T("sill_ward"), frame = T("window_frame"), glare = T("glass_glare"), post = T("glass_post");
            Color32 frameC = new(186, 184, 172, 255);
            // 창 위 띠는 한 줄로 길게 (민무늬라 늘여도 티가 안 난다)
            Box(run, "Box_Head", 0f, 0f, count * Mpu, 0.12f, 1.95f, Mpu - 1.95f, frameC, frame, frame, frame, frame);
            for (int i = 0; i < count; i++)
            {
                float along = (i + 0.5f - count * 0.5f) * Mpu;
                // 창턱은 칸마다 따로 (그림이 늘어지지 않게)
                Box(run, "Box_Sill " + (i + 1), along, 0f, Mpu, 0.14f, 0f, 0.7f, frameC, sill, sill, frame, frame);
                // 유리 반사는 세 칸에 한 번, 칸 안에서 조금씩 비켜서
                if (i % 3 == 1) GlassPlane(run, "Glass Glare " + (i + 1), along / Mpu + (i % 2 == 0 ? -0.12f : 0.14f), 0.5f, glare);
            }
            for (int i = 0; i <= count; i++) GlassPlane(run, "Glass Post " + i, (i - count * 0.5f), 0.05f, post);
            Solid(run, count * Mpu, 0.14f);
        }

        // 창턱 위에서 창 머리까지 서는 양면 평면 (창살, 유리 반사)
        private static void GlassPlane(Transform run, string name, float alongUnits, float widthUnits, Texture2D image)
        {
            var go = new GameObject(name);
            go.transform.SetParent(run, false);
            go.transform.localPosition = new Vector3(alongUnits, 0f, 0f);
            var decor = go.AddComponent<RaycastWallDecoration2D>();
            S(decor, "image", image);
            S(decor, "width", widthUnits);
            S(decor, "height", (1.95f - 0.7f) / Mpu);
            S(decor, "elevation", 0.7f / Mpu);
            S(decor, "twoSided", true);
        }

        #endregion
    }
}
