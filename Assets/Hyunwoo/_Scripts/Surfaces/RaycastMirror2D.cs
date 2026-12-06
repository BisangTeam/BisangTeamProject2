using System.Collections.Generic;
using UnityEngine;

namespace Hyunwoo._Scripts.Surfaces
{
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class RaycastMirror2D : MonoBehaviour
    {
        [SerializeField] private bool clear;

        private static readonly Dictionary<Collider2D, RaycastMirror2D> ByCollider = new();

        private Collider2D _collider;

        private void OnEnable()
        {
            _collider = GetComponent<Collider2D>();
            if (_collider != null) ByCollider[_collider] = this;
        }

        private void OnDisable()
        {
            if (_collider != null && ByCollider.TryGetValue(_collider, out RaycastMirror2D owner) && owner == this)
                ByCollider.Remove(_collider);
        }

        public static bool SeeThrough(Collider2D collider, Vector2 direction)
        {
            if (!ByCollider.TryGetValue(collider, out RaycastMirror2D glass)) return false;
            return glass.clear || Vector2.Dot(direction, glass.transform.up) >= 0f;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.6f, 0.9f, 1f);
            Gizmos.DrawRay(transform.position, transform.up * 0.4f);
        }
    }
}
