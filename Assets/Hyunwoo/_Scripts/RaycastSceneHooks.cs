using UnityEngine;

namespace Hyunwoo.Raycasting2D.Scripts
{
    // RaycastRenderer2D.SceneOverride: 넣어 두면 그 프레임의 바닥·벽·물체 대신 이것이 화면을 그린다.
    // 환풍구 안처럼 같은 맵 위의 다른 공간을 볼 때 쓴다. 비워 두면 렌더러는 예전과 같다.
    public interface IRaycastSceneOverride
    {
        void Render(RaycastRenderResources resources, RaycastView2D view, RaycastLighting2D lighting);
    }

    // RaycastRenderer2D.CeilingOverlay: 천장 픽셀마다 물어서, 그 자리에 다른 그림(천장의 환풍구 철망 따위)을 그린다.
    // 받은 색은 천장처럼 거리·장소 밝기로 어두워진다. 비워 두면 예전과 같다.
    public interface IRaycastCeilingOverlay
    {
        bool TryCeiling(Vector2 worldPoint, out Color32 color);
    }
}
