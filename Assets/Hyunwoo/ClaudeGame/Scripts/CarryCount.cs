using Hyunwoo._Scripts.Save;
using Hyunwoo.BloodPack;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hyunwoo.ClaudeGame
{
    // 오른쪽 패널 혈액팩이 몇 개인지 보여 준다. 숫자는 쓰지 않는다: 두 개 이상이면 끌어 쓰는 혈액팩(MouseDragAndMove) 옆에
    // 같은 그림 한 장을 살짝 겹쳐 둔다. 겹친 그림은 눌리지 않는다. 앞의 팩을 쓰면 하나만 남으므로 겹친 그림이 사라진다.
    [RequireComponent(typeof(TextMeshProUGUI))]
    public sealed class CarryCount : MonoBehaviour
    {
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private string itemId = "blood-pack";
        [Tooltip("겹쳐 보일 그림의 원본 (끌어 쓰는 혈액팩). 비우면 같은 부모 아래의 혈액팩을 찾는다")]
        [SerializeField] private RectTransform stackOf;
        [Tooltip("두 번째 그림을 원본 크기의 이만큼 옮겨 둔다 (-0.4면 왼쪽으로 원본 폭의 40%)")]
        [SerializeField] private Vector2 stackShift = new(-0.42f, 0.06f);

        private TextMeshProUGUI _text;
        private RectTransform _stack;
        private Vector2 _home;
        private int _shown = -1;

        private void Awake()
        {
            _text = GetComponent<TextMeshProUGUI>();
            _text.raycastTarget = false;
            _text.enabled = false;
            if (stackOf == null && transform.parent != null)
            {
                var pack = transform.parent.GetComponentInChildren<MouseDragAndMove>(true);
                if (pack != null) stackOf = (RectTransform)pack.transform;
            }
            if (stackOf != null) _home = stackOf.anchoredPosition;
        }

        private void LateUpdate()
        {
            _text.enabled = false;
            if (inventory == null) return;
            int count = inventory.Count(itemId);
            if (count == _shown) return;
            _shown = count;
            bool stacked = count >= 2 && stackOf != null;
            if (stacked && _stack == null) _stack = MakeStack();
            if (_stack != null) _stack.gameObject.SetActive(stacked);
        }

        // 원본을 그대로 복제하고 그림만 남긴다. 원본 바로 뒤에 그려지게 형제 순서를 앞에 둔다.
        private RectTransform MakeStack()
        {
            bool wasActive = stackOf.gameObject.activeSelf;
            stackOf.gameObject.SetActive(false);
            GameObject copy = Instantiate(stackOf.gameObject, stackOf.parent);
            stackOf.gameObject.SetActive(wasActive);
            copy.name = stackOf.name + " (겹친 그림)";
            foreach (MonoBehaviour behaviour in copy.GetComponentsInChildren<MonoBehaviour>(true))
                if (behaviour is not Graphic && behaviour is not Mask && behaviour is not RectMask2D) DestroyImmediate(behaviour);
            foreach (Graphic graphic in copy.GetComponentsInChildren<Graphic>(true)) graphic.raycastTarget = false;
            var rect = (RectTransform)copy.transform;
            rect.SetSiblingIndex(stackOf.GetSiblingIndex());
            Bounds bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(stackOf);
            Vector2 size = Vector2.Scale(bounds.size, stackOf.localScale);
            rect.anchoredPosition = _home + Vector2.Scale(size, stackShift);
            rect.localScale = stackOf.localScale;
            rect.localRotation = stackOf.localRotation;
            return rect;
        }
    }
}
