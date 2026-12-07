using UnityEngine;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    public static partial class IntroBuilder
    {
        private static void AddSupportRoomDetails(Ctx c)
        {
            // JUN Main has a different staff-room layout to the initial intro plan.
            ShippingPallet(c, "Receiving pallet (후문 반입실)", 1.33f, 16.68f, FaceE);
            Hamper(c, 3.91f, 14.77f, FaceN);
            Drawers(c, 9.80f, 15.68f, FaceW, "Inspection supplies (반입 전실)");
            Bookcase(c, Case.Binders, 1.16f, 10.18f, FaceE, "Maintenance manuals (시설관리실)");
            DeskThings(c, 7.90f, 6.65f, FaceS, DeskTop, (Thing.Mug, 0.43f));

            Transform benchEnd = Group(c, "Clean staff towels (탈의실 벤치)", 14.88f, 7.0f, FaceS);
            Texture2D towel = T("towel_stack"), edge = T("towel_front");
            Box(benchEnd, "Folded towels", 0f, 0f, 0.37f, 0.26f, 0.47f, 0.11f,
                WhiteC, edge, edge, edge, towel);

            Bookcase(c, Case.Binders, 15.65f, 17.84f, FaceN, "Surveillance logs (관리실)");

            ShippingPallet(c, "Dispatch pallet (B2 승강장)", 105.7f, -25.73f, FaceS);
            ParcelStack(c, 98.48f, -37.25f, FaceS, "Archive cartons (연구 자료 보관실)");
            ServerRack(c, 113.72f, -35.62f, FaceW);
            Drawers(c, 115.70f, -45.78f, FaceS, "Observation instrument cabinet (실험 관찰실)");
            Cylinders(c, 124.64f, -18.69f, FaceW, false, 2);
        }

        // Two runners lift the slatted deck; the crate leaves one end of the pallet exposed.
        private static void ShippingPallet(Ctx c, string name, float x, float y, float face)
        {
            Transform pallet = Group(c, name, x, y, face);
            Texture2D wood = T("wood_light");
            for (int i = -1; i <= 1; i += 2)
                Box(pallet, "Runner", i * 0.36f, 0f, 0.13f, 0.76f, 0f, 0.10f, WoodC, wood, wood, wood, wood);
            for (int i = -2; i <= 2; i++)
                Box(pallet, "Deck slat", 0f, i * 0.16f, 1.02f, 0.13f, 0.10f, 0.035f, WoodC, wood, wood, wood, wood);

            Texture2D front = T("parcel_front"), side = T("parcel_side"), top = T("parcel_top");
            Box(pallet, "Sealed carton", -0.13f, 0f, 0.62f, 0.48f, 0.135f, 0.44f, TileC, front, side, side, top);
            Solid(pallet, 1.02f, 0.78f);
        }
    }
}
