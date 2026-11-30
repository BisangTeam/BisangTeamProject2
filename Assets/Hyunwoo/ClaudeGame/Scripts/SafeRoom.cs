using UnityEngine;
using UnityEngine.AI;

namespace Hyunwoo.ClaudeGame
{
    // 방재실. 발전기가 도는 동안에는 자석 잠금이 문을 붙잡아 07이 들어오지 못한다.
    // 안에 들어오면 다시 시작할 자리가 여기로 바뀐다.
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class SafeRoom : MonoBehaviour
    {
        [SerializeField] private Generator generator;
        [SerializeField] private StalkerAI stalker;
        [SerializeField] private Transform checkpoint;
        [Tooltip("문간에 세워 07의 길을 막는 장애물")]
        [SerializeField] private NavMeshObstacle doorBlock;
        [SerializeField] private string firstEnterMessage = "방재실 문의 자석 잠금이 붙는다. 불이 들어와 있는 동안은 여기가 가장 안전하다.";

        private bool _inside;
        private bool _toldOnce;

        public bool PlayerInside => _inside;
        private bool Sealed => generator != null && generator.Running;

        private void Reset() => GetComponent<BoxCollider2D>().isTrigger = true;

        private void Update()
        {
            bool sealedNow = Sealed;
            if (doorBlock != null && doorBlock.enabled != sealedNow) doorBlock.enabled = sealedNow;
            if (stalker != null) stalker.PlayerSheltered = _inside && sealedNow;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponentInParent<PlayerInteractor>() == null) return;
            _inside = true;
            if (!Sealed) return;
            if (StoryDirectorBase.Current != null) StoryDirectorBase.Current.SetCheckpoint(checkpoint);
            if (_toldOnce || HudOverlay.Instance == null) return;
            _toldOnce = true;
            HudOverlay.Instance.Toast(firstEnterMessage, 5f);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.GetComponentInParent<PlayerInteractor>() == null) return;
            _inside = false;
        }
    }
}
