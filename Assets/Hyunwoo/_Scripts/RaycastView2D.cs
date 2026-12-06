using UnityEngine;

namespace Hyunwoo.Raycasting2D.Scripts
{
    public readonly struct RaycastView2D
    {
        public readonly int Width;
        public readonly int Height;
        public readonly Vector2 Origin;
        public readonly Vector2 Forward;
        public readonly Vector2 Right;
        public readonly float HalfPlaneWidth;
        public readonly float PixelLength;
        public readonly float WallHeight;
        public readonly float EyeHeight;
        public readonly float MaxDistance;
        public readonly float Horizon;

        public RaycastView2D(Transform player, int width, int height, float fieldOfView,
            float wallHeight, float maxDistance, float heightOffset = 0f)
        {
            Width = width;
            Height = height;
            Origin = player.position;
            Forward = player.up;
            Right = player.right;
            HalfPlaneWidth = Mathf.Tan(fieldOfView * 0.5f * Mathf.Deg2Rad);
            PixelLength = width / (2f * HalfPlaneWidth);
            WallHeight = wallHeight;
            EyeHeight = Mathf.Clamp(wallHeight * 0.5f + heightOffset, wallHeight * 0.01f, wallHeight * 0.99f);
            MaxDistance = maxDistance;
            Horizon = height * 0.5f;
        }

        // 같은 자리·방향에서 벽 높이와 눈높이만 바꾼 카메라 (환풍구 안처럼 낮은 공간에서 기어갈 때).
        public RaycastView2D WithHeights(float wallHeight, float eyeHeight) => new(this, wallHeight, eyeHeight);

        private RaycastView2D(RaycastView2D source, float wallHeight, float eyeHeight)
        {
            this = source;
            WallHeight = wallHeight;
            EyeHeight = eyeHeight;
        }

        public Vector2 GetDirection(int column)
        {
            float screenX = ((column + 0.5f) / Width * 2f - 1f) * HalfPlaneWidth;   
            return (Forward + Right * screenX).normalized;
        }
    }
}
