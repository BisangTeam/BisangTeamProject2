using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // RaycastBox2D의 나머지 설정은 그대로 두고 앞면 텍스처나 높이만 바꾼다.
    public static class BoxSkin
    {
        public static void SetFront(RaycastBox2D box, Texture2D front)
        {
            if (box == null) return;
            box.Configure(box.Size, box.Elevation, box.Height, box.FallbackColor, front,
                box.BackTexture == box.FrontTexture ? front : box.BackTexture,
                box.SideTexture == box.FrontTexture ? front : box.SideTexture, box.TopTexture, box.DrawTop);
        }

        public static void SetElevation(RaycastBox2D box, float elevation)
        {
            if (box == null) return;
            Texture2D front = box.FrontTexture;
            box.Configure(box.Size, elevation, box.Height, box.FallbackColor, front,
                box.BackTexture == front ? null : box.BackTexture,
                box.SideTexture == front ? null : box.SideTexture, box.TopTexture, box.DrawTop);
        }
    }

}
