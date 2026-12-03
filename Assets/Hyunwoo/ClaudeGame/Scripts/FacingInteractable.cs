using System.Collections.Generic;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 바라보고 F를 누르면 반응하는 물건. 고르는 일은 PlayerInteractor가 한다.
    public abstract class FacingInteractable : MonoBehaviour
    {
        private static readonly List<FacingInteractable> ActiveItems = new();
        public static IReadOnlyList<FacingInteractable> All => ActiveItems;

        [SerializeField] protected string prompt = "살펴보기";
        [SerializeField, Min(0.2f)] private float reach = 1.25f;
        [Tooltip("플레이어가 바라봐야 하는 지점 (로컬)")]
        [SerializeField] private Vector2 focusOffset;

        public float Reach => reach;
        public Vector2 FocusPoint => transform.TransformPoint(focusOffset);
        public virtual string Prompt => prompt;
        public virtual bool OpensDoor => false;
        public virtual bool CanInteract => isActiveAndEnabled;

        public abstract void Interact(PlayerInteractor interactor);

        protected virtual void OnEnable()
        {
            if (!ActiveItems.Contains(this)) ActiveItems.Add(this);
        }

        protected virtual void OnDisable() => ActiveItems.Remove(this);

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.75f, 0.3f);
            Gizmos.DrawWireSphere(FocusPoint, 0.06f);
            Gizmos.DrawWireSphere(FocusPoint, reach);
        }
    }
}
