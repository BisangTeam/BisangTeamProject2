using UnityEngine;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    public static partial class IntroBuilder
    {
        private static void AddWardRoomDetails(Ctx c)
        {
            // JUN 병동 101~104호. 기록물이나 혈액팩이 없는 협탁을 골라 72 cm 상판 위에 놓는다.
            WardMealTray(c, 3.13f, -7.28f, FaceE);
            Transform water = Group(c, "Bedside Water (102호 물병과 잔)", 6.87f, -15.78f, FaceW);
            MeshProp(Child(water, "Water Bottle", -0.07f, 0f), "mesh_bottle_clear",
                LowPolyProp.Kind.Cylinder, new Vector3(0.095f, 0f, 0.24f), 0.72f, sides: 8, shoulder: new Vector2(0.74f, 0.4f));
            MeshProp(Child(water, "Drinking Cup", 0.09f, 0f), "mesh_mug",
                LowPolyProp.Kind.Cylinder, new Vector3(0.08f, 0f, 0.095f), 0.72f, sides: 8);
            Transform linen = Group(c, "Spare Linen (103호 여분의 담요)", 7.13f, -8.56f, FaceE);
            Texture2D cloth = T("blanket_stack");
            Box(linen, "Folded Blanket", 0f, 0f, 0.35f, 0.26f, 0.72f, 0.13f, WhiteC, cloth, cloth, cloth, cloth);
            WardMealTray(c, 10.87f, -15.78f, FaceW);

            OpenShelf(c, "Linen Rack (비품실 수건 선반)", 2.34f, -15.84f, FaceS, 0.84f,
                "blanket_stack", "towel_stack", "towel_stack");
            WaterCooler(c, 16.09f, -13.86f).name = "Water Cooler (환자 휴게실)";
            OpenShelf(c, "Therapy Linen (재활치료실 온찜질포 선반)", 22.34f, -15.86f, FaceS, 0.7f,
                "blanket_stack", "towel_stack");
            Bookcase(c, Case.Low, 19.60f, -5.13f, FaceN, "Chart Sorting Shelf (의무기록실 분류 선반)");
            DeskThings(c, 19.60f, -5.13f, FaceN, 0.75f, (Thing.Binders, -0.22f), (Thing.Papers, 0.25f));

            Block(c, "Telephone Stand (원장실 전화대)", 14.81f, -7.10f, FaceW, 0.9f, 0.50f, 0.76f,
                PropTex("desk_drawers"), PropTex("desk_side"), PropTex("desk_top"));
            DeskThings(c, 14.81f, -7.10f, FaceW, 0.76f, (Thing.Lamp, -0.24f), (Thing.Phone, 0.15f));
            OpenShelf(c, "Dressing Linen (간호 준비실 처치포 선반)", 17.14f, -1.35f, FaceE, 0.78f,
                "scrub_stack", "towel_stack", "towel_stack");
            FoldingScreen(c, 22.84f, -2.52f, FaceW).name = "Privacy Screen (특별병실 접이식 가림막)";

            LowTable(c, 4.23f, -2.80f, FaceE, 0.75f).name = "Flower Table (면회실 꽃 탁자)";
            DeskThings(c, 4.23f, -2.80f, FaceE, 0.42f, (Thing.Vase, -0.20f), (Thing.Books, 0.10f));
            MagazineRack(c, 3.25f, 4.83f, FaceN).name = "Magazine Rack (보호자 대기실 잡지꽂이)";
            WaterCooler(c, 2.74f, 4.82f).name = "Water Cooler (보호자 대기실)";
            Bookcase(c, Case.Binders, 17.34f, 4.85f, FaceN, "Intake Files (병동 입구 접수대 서류장)");

            // 중정 동쪽 유리 안쪽의 빈 가장자리. 디딤돌은 x=13.0 쪽으로 지나간다.
            Transform tap = Group(c, "Garden Standpipe (실내 정원 관수용 수도)", 13.82f, -1.63f, FaceW);
            Texture2D metal = T("steel_brushed"), grate = T("rubber_dark");
            Box(tap, "Drain", 0f, 0.13f, 0.37f, 0.46f, 0f, 0.045f, DarkC, grate, grate, grate, grate);
            Box(tap, "Water Pipe", 0f, -0.04f, 0.065f, 0.065f, 0f, 0.81f, MetalC, metal, metal, metal, metal);
            Box(tap, "Spout", 0f, 0.04f, 0.045f, 0.20f, 0.70f, 0.045f, MetalC, metal, metal, metal, metal);
            Box(tap, "Spout End", 0f, 0.12f, 0.045f, 0.045f, 0.65f, 0.055f, MetalC, metal, metal, metal, metal);
            Box(tap, "Tap Handle", 0f, -0.04f, 0.17f, 0.035f, 0.81f, 0.035f, MetalC, metal, metal, metal, metal);

            // 좁은 통로에서는 운반대 대신 벽에 얕은 차트 홀더를 단다.
            WardChartPocket(c, "Transfer Chart Pocket (환자 이송 통로 차트함)", 24.035f, -4.55f, FaceE);
            WardChartPocket(c, "Staff Chart Pocket (직원 전용 복도 인계함)", 22.60f, -9.035f, FaceN);
        }

        private static void WardChartPocket(Ctx c, string name, float x, float y, float face)
        {
            Texture2D steel = T("steel_brushed"), paper = T("paper_stack");
            Transform holder = Group(c, name, x, y, face);
            Box(holder, "Backing", 0f, 0f, 0.37f, 0.05f, 0.98f, 0.40f, MetalC, steel, steel, steel, steel);
            Box(holder, "Folder", 0f, 0.038f, 0.29f, 0.035f, 1.02f, 0.32f, PaperC, paper, paper, paper, paper);
            Box(holder, "Pocket Lip", 0f, 0.064f, 0.35f, 0.025f, 0.99f, 0.18f, MetalC, steel, steel, steel, steel);
        }

        private static void WardMealTray(Ctx c, float x, float y, float face)
        {
            Transform g = Group(c, "Meal Tray (환자용 식판)", x, y, face);
            Texture2D steel = T("steel_brushed");
            Box(g, "Tray", 0f, 0f, 0.36f, 0.25f, 0.72f, 0.028f, MetalC, steel, steel, steel, T("dish_top"));
            MeshProp(Child(g, "Covered Dish", -0.06f, 0f), "mesh_desk_lamp", LowPolyProp.Kind.Shade,
                new Vector3(0.16f, 0.09f, 0.055f), 0.748f, sides: 8);
            MeshProp(Child(g, "Cup", 0.10f, -0.02f), "mesh_mug", LowPolyProp.Kind.Cylinder,
                new Vector3(0.075f, 0f, 0.085f), 0.748f, sides: 8);
        }
    }
}
