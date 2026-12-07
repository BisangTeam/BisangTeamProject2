using Hyunwoo.ClaudeGame;
using UnityEngine;

namespace Jun.Enemies
{
    [DefaultExecutionOrder(20)]
    public class EnemyVisual : MonoBehaviour
    {
        private Animator animator;
        private Transform viewer;
        private Vector2 lastPosition;
        private Vector2 heading;
        private int direction = -1;

        private void Awake()
        {
            animator = GetComponent<Animator>();
            heading = transform.up;
        }

        private void OnEnable()
        {
            lastPosition = transform.position;
        }

        private void Start()
        {
            PlayerInteractor player = FindFirstObjectByType<PlayerInteractor>();
            if (player != null) viewer = player.transform;
        }

        private void Update()
        {
            Vector2 position = transform.position;
            Vector2 step = position - lastPosition;
            lastPosition = position;
            if (step.sqrMagnitude > 0.0001f) heading = step;
            if (viewer == null || !animator.isActiveAndEnabled) return;

            Vector2 toViewer = (Vector2)viewer.position - position;
            if (toViewer.sqrMagnitude >= 0.0001f)
            {
                float angle = Vector2.SignedAngle(toViewer, heading);
                if (direction < 0 || Mathf.Abs(Mathf.DeltaAngle(45f * direction, angle)) > 25f)
                    direction = (Mathf.RoundToInt(angle / 45f) + 8) % 8;
            }

            if (direction >= 0) animator.SetFloat("ViewDirection", direction);
        }

        public void SetWalking(bool walking) => animator.SetBool("Walking", walking);
        public void SetNoticing(bool noticing) => animator.SetBool("Noticing", noticing);
    }
}
