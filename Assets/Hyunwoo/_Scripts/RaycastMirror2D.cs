using System.Collections.Generic;
using UnityEngine;

namespace Hyunwoo.Raycasting2D.Scripts
{
    // 한쪽에서만 비치는 거울 유리. 벽 층(wallMask)의 얇은 BoxCollider2D에 붙인다.
    // 앞면(transform.up 쪽)에서 보면 그 쪽 장면이 비치고, 뒤에서 보면 맑은 유리처럼 그대로 비쳐 보인다.
    // 이 컴포넌트가 씬에 하나도 없으면 렌더러는 예전과 똑같이 그린다 (RaycastMirrorPass2D).
    // clear를 켜면 양쪽 어디서 봐도 비치지 않는 맑은 유리다 (관찰창). 벽 층 충돌체라 지나가지는 못한다.
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class RaycastMirror2D : MonoBehaviour
    {
        [Tooltip("비친 장면에 곱하는 색. 어두울수록 짙은 색 유리처럼 보인다.")]
        [SerializeField] private Color tint = new(0.6f, 0.66f, 0.68f, 1f);
        [Tooltip("비친 장면 위에 얹는 유리 자체의 색 (0이면 순수한 반사)")]
        [SerializeField] private Color glassColor = new(0.05f, 0.07f, 0.08f, 1f);
        [Tooltip("양쪽 모두 맑은 유리 (관찰창). 끄면 앞면에서는 거울이다")]
        [SerializeField] private bool clear;

        private static readonly List<RaycastMirror2D> ActiveMirrors = new();
        private static readonly Dictionary<Collider2D, RaycastMirror2D> ByCollider = new();

        private Collider2D _collider;

        public static IReadOnlyList<RaycastMirror2D> Active => ActiveMirrors;
        public Vector2 Normal => transform.up;
        public Color Tint => tint;
        public Color GlassColor => glassColor;
        public bool Clear => clear;

        private void OnEnable()
        {
            _collider = GetComponent<Collider2D>();
            if (!ActiveMirrors.Contains(this)) ActiveMirrors.Add(this);
            if (_collider != null) ByCollider[_collider] = this;
        }

        private void OnDisable()
        {
            ActiveMirrors.Remove(this);
            if (_collider != null && ByCollider.TryGetValue(_collider, out RaycastMirror2D owner) && owner == this)
                ByCollider.Remove(_collider);
        }

        public static bool TryGet(Collider2D collider, out RaycastMirror2D mirror)
        {
            mirror = null;
            return collider != null && ByCollider.TryGetValue(collider, out mirror) && mirror != null && mirror.isActiveAndEnabled;
        }

        // 뒤에서 들어오는 광선은 유리를 그냥 지나간다.
        public static bool SeeThrough(Collider2D collider, Vector2 direction) =>
            TryGet(collider, out RaycastMirror2D mirror) && (mirror.clear || Vector2.Dot(direction, mirror.Normal) >= 0f);

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.6f, 0.9f, 1f);
            Gizmos.DrawRay(transform.position, transform.up * 0.4f);
        }
    }
}
