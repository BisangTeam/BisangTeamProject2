using Hyunwoo._Scripts.Lighting;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;

namespace Hyunwoo._Scripts.RenderCore
{
    public interface IRaycastSceneOverride
    {
        void Render(RaycastRenderResources resources, RaycastView2D view, RaycastLighting2D lighting);
    }

    public interface IRaycastCeilingOverlay
    {
        bool TryCeiling(Vector2 worldPoint, out Color32 color);
    }
}
