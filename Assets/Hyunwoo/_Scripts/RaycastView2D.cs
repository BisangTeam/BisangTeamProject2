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

        private RaycastView2D(RaycastView2D source, Vector2 origin, Vector2 forward, Vector2 right)
        {
            this = source;
            Origin = origin;
            Forward = forward;
            Right = right;
        }

        // 거울 면(점, 법선)에 비춘 가상 카메라. 열마다의 광선이 원래 광선을 거울에 꺾은 방향과 같고,
        // 깊이도 거울까지 간 거리와 거울에서 꺾여 간 거리를 이은 값과 같다.
        public RaycastView2D Reflected(Vector2 planePoint, Vector2 planeNormal)
        {
            Vector2 n = planeNormal.normalized;
            Vector2 origin = Origin - 2f * Vector2.Dot(Origin - planePoint, n) * n;
            Vector2 forward = Forward - 2f * Vector2.Dot(Forward, n) * n;
            Vector2 right = Right - 2f * Vector2.Dot(Right, n) * n;
            return new RaycastView2D(this, origin, forward, right);
        }

        public Vector2 GetDirection(int column)
        {
            float screenX = ((column + 0.5f) / Width * 2f - 1f) * HalfPlaneWidth;   
            return (Forward + Right * screenX).normalized;
        }
    }
}
