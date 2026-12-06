using Hyunwoo._Scripts.Save;
using TMPro;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 오른쪽 패널 혈액팩 옆의 작은 숫자 ("2/3"). 들고 있는 개수와 최대치를 보여 준다. 하나도 없으면 숨는다.
    // 끌어서 쓰는 혈액팩(MouseDragAndMove)과 따로 서 있어서, 팩을 끌고 가도 숫자는 제자리에 남는다.
    [RequireComponent(typeof(TextMeshProUGUI))]
    public sealed class CarryCount : MonoBehaviour
    {
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private string itemId = "blood-pack";

        private TextMeshProUGUI _text;
        private int _shown = -1, _shownMax = -1;

        private void Awake()
        {
            _text = GetComponent<TextMeshProUGUI>();
            _text.raycastTarget = false;
        }

        private void LateUpdate()
        {
            if (inventory == null) return;
            int count = inventory.Count(itemId), max = inventory.Max(itemId);
            if (count == _shown && max == _shownMax) return;
            _shown = count;
            _shownMax = max;
            _text.enabled = count > 0;
            _text.text = max > 0 ? count + "/" + max : count.ToString();
        }
    }
}
