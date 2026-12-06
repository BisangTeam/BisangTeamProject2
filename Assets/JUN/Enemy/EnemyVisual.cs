using Hyunwoo.ClaudeGame;
using UnityEngine;

namespace Jun.Enemies
{
    // Read the position after the movement script, before the Animator samples its clips.
    [DefaultExecutionOrder(20)]
    public sealed class EnemyVisual : MonoBehaviour
    {
        private static readonly int Walking = Animator.StringToHash("Walking");
        private static readonly int Noticing = Animator.StringToHash("Noticing");
        private static readonly int ViewDirection = Animator.StringToHash("ViewDirection");
        private Animator animator;
        private Transform viewer;
        private Vector2 lastPosition;
        private Vector2 heading;
        private int sector = -1;

        private void Awake()
        {
            animator = GetComponent<Animator>();
            heading = transform.up;
        }

        private void OnEnable() => lastPosition = transform.position;

        private void Start()
        {
            var player = FindFirstObjectByType<PlayerInteractor>();
            if (player) viewer = player.transform;
        }

        private void Update()
        {
            Vector2 position = transform.position;
            Vector2 step = position - lastPosition;
            lastPosition = position;
            if (step.sqrMagnitude > 0.00000001f) heading = step;
            if (!viewer || !animator.isActiveAndEnabled) return;

            Vector2 toViewer = (Vector2)viewer.position - position;
            if (toViewer.sqrMagnitude >= 0.000001f)
            {
                float angle = Vector2.SignedAngle(toViewer, heading);
                if (sector < 0 || Mathf.Abs(Mathf.DeltaAngle(45f * sector, angle)) > 25f)
                    sector = (Mathf.RoundToInt(angle / 45f) + 8) % 8;
            }

            // The Animator can reset its parameters while the creature keeps facing the same way.
            if (sector >= 0) animator.SetFloat(ViewDirection, sector);
        }

        public void SetWalking(bool walking) => animator.SetBool(Walking, walking);
        public void SetNoticing(bool noticing) => animator.SetBool(Noticing, noticing);
    }
}
