using DG.Tweening;
using Hyunwoo.HumanBodySystem;
using Hyunwoo.Raycasting2D.Scripts;
using Hyunwoo.Save;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Hyunwoo.BloodPack
{
    public class MouseDragAndMove : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField, Min(0f)] private float insertBloodAmount = 50f;
        [SerializeField] private HeartModule heartModule;
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private RectTransform canvasRect;
        [SerializeField, Range(1f, 1.4f)] private float hoverScale = 1.1f;
        [SerializeField] private BloodPackLiquid liquid;

        private RectTransform _rect;
        private Heart _heart;
        private Vector2 _home;
        private Vector3 _normalScale;
        private bool _dragging;
        private bool _overOrgan;
        private Tween _scaleTween;
        private Tween _returnTween;

        private void Awake()
        {
            _rect = (RectTransform)transform;
            if (heartModule != null) _heart = heartModule.GetComponent<Heart>();
            if (canvasRect == null) canvasRect = _rect.parent as RectTransform;
            _home = _rect.anchoredPosition;
            _normalScale = _rect.localScale;
        }

        private void OnEnable()
        {
            if (liquid != null) liquid.ResetMotion(_rect.anchoredPosition);
        }

        private void LateUpdate()
        {
            if (liquid != null) liquid.FollowBag(_rect.anchoredPosition, Time.unscaledDeltaTime);
        }

        private AbstractViscera GetTarget(Vector2 position)
        {
            if (_heart == null || RaycastPaperView.IsReading || Time.timeScale <= 0f || insertBloodAmount <= 0f)
                return null;

            var organ = _heart.OrganAt(position)?.Organ;
            return organ != null && organ.BloodGauge < organ.Capacity ? organ : null;
        }

        public void OnBeginDrag(PointerEventData data)
        {
            _dragging = data.button == PointerEventData.InputButton.Left && Time.timeScale > 0f && !RaycastPaperView.IsReading;
            if (_dragging) _returnTween?.Kill();
        }

        public void OnDrag(PointerEventData data)
        {
            if (!_dragging) return;
            if (RectTransformUtility.ScreenPointToWorldPointInRectangle(canvasRect, data.position, data.pressEventCamera, out var point))
                _rect.position = point;
            bool overOrgan = GetTarget(data.position) != null;
            if (_overOrgan == overOrgan) return;
            _overOrgan = overOrgan;
            _scaleTween?.Kill();
            _scaleTween = _rect.DOScale(_normalScale * (_overOrgan ? hoverScale : 1f), 0.10f).SetEase(Ease.OutQuad);
        }

        public void OnEndDrag(PointerEventData data)
        {
            if (!_dragging) return;
            _dragging = _overOrgan = false;
            _scaleTween?.Kill();
            _rect.localScale = _normalScale;
            var organ = GetTarget(data.position);
            if (organ != null && (inventory == null || inventory.TryConsume("blood-pack")))
            {
                organ.InsertBlood(insertBloodAmount);
                _rect.anchoredPosition = _home;
                if (liquid != null) liquid.ResetMotion(_home);
                if (inventory == null) gameObject.SetActive(false);
                return;
            }
            _returnTween = _rect.DOAnchorPos(_home, 0.18f).SetEase(Ease.OutCubic).SetUpdate(true);
        }

        private void OnDisable()
        {
            _returnTween?.Kill();
            _scaleTween?.Kill();
            _dragging = _overOrgan = false;
            if (_rect == null) return;
            _rect.anchoredPosition = _home;
            _rect.localScale = _normalScale;
        }
    }
}
