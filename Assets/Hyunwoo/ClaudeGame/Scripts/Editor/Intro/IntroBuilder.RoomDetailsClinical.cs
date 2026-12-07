using UnityEngine;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    public static partial class IntroBuilder
    {
        // 설계 좌표의 벽 안쪽에서 방을 바라본다. 얇은 집기는 벽에 고정해 통로·환풍구와 07의 이동선을 비운다.
        private static void AddClinicalRoomDetails(Ctx c)
        {
            ClinicalFilePocket(c, "Archive Return Files (기밀문서 반납함)", 39.985f, -14.55f, FaceW);
            ClinicalFilePocket(c, "Outgoing Files (책임자실 결재 서류함)", 43.65f, -15.985f, FaceS);
            ClinicalPanel(c, "Relay Cabinet (제어실 배선함)", 26.015f, -13.43f, FaceE, "relay_box", 0.66f, 0.80f);
            ClinicalRail(c, "Isolation Wall Guard (격리실 충격 보호대)", 33.65f, -13.985f, FaceS, 1.55f, 0.65f, 0.24f);
            ClinicalShelf(c, "Shroud Shelf (안치실 수의 보관 선반)", 40.42f, -9.985f, FaceS, "towel_stack");
            ClinicalPanel(c, "Furnace Service Housing (화장로 전원함)", 46.985f, -6.67f, FaceW, "relay_box", 0.58f, 0.72f);
            ClinicalShelf(c, "Sterile Drapes (특수 처치실 멸균포)", 28.45f, -4.015f, FaceN, "scrub_stack");
            ClinicalPanel(c, "Exam Cabinet (특수검사실 유리 비품장)", 27.015f, 1.02f, FaceE, "cabinet_glass", 0.66f, 0.71f);
            ClinicalFilePocket(c, "Drug Order Slips (약품 보관실 출고 전표함)", 36.985f, -7.55f, FaceW);
            ClinicalPanel(c, "Bedhead Services (중환자실 침상 배관)", 34.5f, 1.985f, FaceN, "headwall", 1.08f, 0.33f);
            ClinicalFilePocket(c, "Transfer Chart Pocket (환자 인계실 차트함)", 44.5f, -2.985f, FaceS);
            ClinicalShelf(c, "Restroom Towel Shelf (화장실 수건 선반)", 26.015f, 4.45f, FaceE, "towel_stack");
            ClinicalPanel(c, "Injection Cabinet (주사실 소모품장)", 38.015f, 3.45f, FaceE, "cabinet_glass", 0.73f, 0.73f);

            ClinicalAprons(c, "X-ray Aprons (촬영실 방호 앞치마)", 40.38f, 6.015f, FaceS);
            ClinicalShelf(c, "ER Blanket Shelf (응급실 보온 담요)", 39.8f, 14.015f, FaceS, "blanket_stack");
            ClinicalPanel(c, "CT Image Viewer (CT 검사실 판독 화면)", 46.985f, 16.8f, FaceW, "monitor_ct", 0.72f, 0.56f);
            ClinicalSampleShelf(c, 49.56f, 15.015f);
            ClinicalAprons(c, "Surgical Gown Rail (제3수술실 가운)", 46.28f, 3.015f, FaceS, true);
            ClinicalShelf(c, "OR Drapes (제2수술실 멸균포 선반)", 46.1f, 6.015f, FaceS, "scrub_stack");
            ClinicalPanel(c, "OR Instrument Cabinet (제1수술실 수술기구장)", 45.015f, 10.04f, FaceE, "cabinet_glass", 0.84f, 0.68f);

            ClinicalPanel(c, "Service Intercom (엘리베이터 전실 인터폰)", 46.015f, -12.04f, FaceE, "phone_wall_idle", 0.28f, 0.40f);
            ClinicalRail(c, "Stretcher Bumper (승강기 들것 보호대)", 48.985f, -15.2f, FaceW, 1.8f, 0.51f, 0.16f);
            ClinicalRail(c, "Transport Bumper (제한구역 이송 보호대)", 48.015f, -3.47f, FaceE, 2.8f, 0.62f, 0.19f);
        }

        private static void ClinicalPanel(Ctx c, string name, float x, float y, float facing, string front, float width, float height)
        {
            Transform g = Group(c, name, x, y, facing);
            Texture2D metal = T("cabinet_white_side");
            Box(g, "Enclosure", 0f, 0.055f, width, 0.11f, 1.07f, height, WhiteC, T(front), metal, metal, metal);
        }

        private static void ClinicalFilePocket(Ctx c, string name, float x, float y, float facing)
        {
            Transform g = Group(c, name, x, y, facing);
            Texture2D rim = T("alu_frame"), dark = PropTex("metal_dark"), card = PropTex("paper_folder");
            Box(g, "Backing", 0f, 0.02f, 0.68f, 0.04f, 0.97f, 0.45f, MetalC, rim, rim, dark, rim);
            for (int i = 0; i < 2; i++)
            {
                float offset = (i - 0.5f) * 0.31f;
                Box(g, "Folder", offset, 0.069f, 0.25f, 0.045f, 1.03f + i * 0.03f, 0.34f, PaperC, card, card, card, card);
                Box(g, "Pocket", offset, 0.11f, 0.29f, 0.075f, 0.99f, 0.16f, MetalC, dark, dark, dark, rim);
            }
        }

        private static Transform ClinicalShelfBase(Ctx c, string name, float x, float y, float facing)
        {
            Transform g = Group(c, name, x, y, facing);
            Texture2D metal = T("alu_frame");
            Box(g, "Shelf", 0f, 0.154f, 0.92f, 0.30f, 1.12f, 0.045f, MetalC, metal, metal, metal, PropTex("metal_top"));
            for (int i = -1; i <= 1; i += 2)
                Box(g, "Bracket", i * 0.32f, 0.07f, 0.045f, 0.14f, 0.97f, 0.15f, MetalC, metal, metal, metal, metal);
            return g;
        }

        private static void ClinicalShelf(Ctx c, string name, float x, float y, float facing, string fabric)
        {
            Transform g = ClinicalShelfBase(c, name, x, y, facing);
            Texture2D cloth = T(fabric);
            Box(g, "Folded Bundle", -0.175f, 0.16f, 0.46f, 0.26f, 1.165f, 0.19f, WhiteC, cloth, cloth, cloth, cloth);
            Box(g, "Folded Bundle", 0.23f, 0.15f, 0.27f, 0.23f, 1.165f, 0.10f, WhiteC, cloth, cloth, cloth, cloth);
        }

        private static void ClinicalSampleShelf(Ctx c, float x, float y)
        {
            Transform g = ClinicalShelfBase(c, "Specimen Shelf (채혈실 검체 보관 선반)", x, y, FaceS);
            Texture2D carton = T("carton");
            Box(g, "Specimen Carton", -0.21f, 0.15f, 0.33f, 0.23f, 1.165f, 0.22f, PaperC, carton, carton, carton, T("carton_top"));
            for (int i = 0; i < 3; i++)
                MeshProp(Child(g, "Specimen Jar", 0.06f + 0.11f * i, 0.16f), "mesh_bottle_brown", LowPolyProp.Kind.Cylinder,
                    new Vector3(0.085f, 0f, 0.14f), 1.165f, sides: 8, shoulder: new Vector2(0.8f, 0.65f));
        }

        private static void ClinicalAprons(Ctx c, string name, float x, float y, float facing, bool gowns = false)
        {
            Transform g = Group(c, name, x, y, facing);
            Texture2D rail = T("alu_frame"), outer = gowns ? T("gown_front") : PropTex("optable_pad");
            Texture2D edge = gowns ? T("gown_side") : T("rubber_dark");
            Box(g, "Rail", 0f, 0.06f, 1.28f, 0.08f, 1.69f, 0.075f, MetalC, rail, rail, rail, rail);
            for (int i = 0; i < 2; i++)
            {
                float center = (i - 0.5f) * 0.58f;
                float sag = i * 0.035f;
                Box(g, "Hook", center, 0.105f, 0.025f, 0.10f, 1.64f - sag, 0.08f + sag, MetalC, rail, rail, rail, rail);
                Box(g, "Hanger", center, 0.12f, 0.43f, 0.038f, 1.62f - sag, 0.025f, MetalC, rail, rail, rail, rail);
                for (int side = -1; side <= 1; side += 2)
                {
                    Box(g, "Shoulder Strap", center + side * 0.12f, 0.15f, 0.075f, 0.055f, 1.42f - sag, 0.23f, WhiteC, outer, outer, edge, edge);
                    if (gowns)
                        Box(g, "Loose Sleeve", center + side * 0.208f, 0.119f, 0.10f, 0.07f, 1.08f - sag, 0.44f, WhiteC, edge, edge, edge, edge);
                }
                Box(g, "Bib", center, 0.15f, 0.31f, 0.061f, 1.26f - sag, 0.18f, WhiteC, outer, outer, edge, edge);
                Box(g, "Waist", center, 0.154f, 0.36f, 0.067f, 1.04f - sag, 0.22f, WhiteC, outer, outer, edge, edge);
                Box(g, "Skirt", center, 0.16f, 0.44f, 0.08f, 0.63f - sag, 0.41f, WhiteC, outer, outer, edge, edge);
                Box(g, "Hanging Fold", center - 0.095f, 0.176f, 0.115f, 0.09f, 0.59f - sag, 0.45f, WhiteC, outer, outer, edge, edge);
                if (!gowns)
                    Box(g, "Waist Belt", center, 0.196f, 0.36f, 0.023f, 1.055f - sag, 0.055f, DarkC, edge, edge, edge, edge);
            }
        }

        private static void ClinicalRail(Ctx c, string name, float x, float y, float facing, float width, float height, float thickness)
        {
            Transform g = Group(c, name, x, y, facing);
            Texture2D backing = T("alu_frame"), pad = PropTex("optable_pad");
            Box(g, "Mount", 0f, 0.026f, width, 0.05f, height, thickness, MetalC, backing, backing, backing, backing);
            Box(g, "Rubber Buffer", 0f, 0.065f, width - 0.08f, 0.055f, height + 0.02f, thickness - 0.04f, DarkC, pad, pad, pad, pad);
        }
    }
}
