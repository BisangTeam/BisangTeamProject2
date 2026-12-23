using Hyunwoo._Scripts.Lighting;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 설비 화면. 상태에 맞는 앞면 텍스처로 바꾸고 주변을 살짝 밝힌다.
    public sealed class ConsoleScreen : MonoBehaviour
    {
        [SerializeField] private RaycastBox2D screen;
        [SerializeField] private Texture2D[] states;
        [SerializeField] private RaycastLight2D glow;

        public void Show(int state)
        {
            if (states == null || state < 0 || state >= states.Length) return;
            BoxSkin.SetFront(screen, states[state]);
            if (glow != null) glow.gameObject.SetActive(state > 0);
        }
    }
}
