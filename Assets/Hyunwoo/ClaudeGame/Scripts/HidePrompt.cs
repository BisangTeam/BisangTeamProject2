using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 사물함·책상 아래 숨는 구역(HidingSpot2D)에 들어오면 F 안내를 띄운다.
    [RequireComponent(typeof(HidingSpot2D))]
    public sealed class HidePrompt : MonoBehaviour
    {
        [SerializeField] private string prompt = "숨기";

        public string Text => "F  " + prompt;
    }
}
