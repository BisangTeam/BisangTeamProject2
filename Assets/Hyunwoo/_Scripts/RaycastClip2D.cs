using UnityEngine;

namespace Hyunwoo.Raycasting2D.Scripts
{
    // 거울에 비친 장면을 그릴 때 쓰는 자르는 면과 화면 열 범위.
    // 가상 카메라(거울 뒤)와 거울 사이에 있는 물체는 비치면 안 되므로, 면의 앞쪽(Normal 쪽)에 있는 점만 남긴다.
    // 기본값(default)은 아무것도 자르지 않고 화면 전체를 그린다.
    public readonly struct RaycastClip2D
    {
        public readonly bool Active;
        public readonly Vector2 Point;
        public readonly Vector2 Normal;
        public readonly int FirstColumn;
        private readonly int _endColumn;
        public readonly bool Mirrored;

        public RaycastClip2D(Vector2 point, Vector2 normal, int firstColumn, int endColumn, bool mirrored)
        {
            Active = true;
            Point = point;
            Normal = normal.normalized;
            FirstColumn = Mathf.Max(0, firstColumn);
            _endColumn = endColumn;
            Mirrored = mirrored;
        }

        public bool Keeps(Vector2 worldPoint) => !Active || Vector2.Dot(worldPoint - Point, Normal) > 0f;

        public int EndColumn(int width) => Active ? Mathf.Min(width, _endColumn) : width;
    }
}
