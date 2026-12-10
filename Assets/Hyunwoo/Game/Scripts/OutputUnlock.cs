using Hyunwoo._Scripts.Gameplay;
using Hyunwoo._Scripts.RenderCore;
using Hyunwoo.HumanBodySystem;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 출력 제한 해제 이후의 몸. 장기 모듈이 매 프레임 정한 값 위에 배율을 얹는다.
    // 렌더러가 그리기 전에 적용하려고 실행 순서를 앞당긴다.
    [DefaultExecutionOrder(-50)]
    public sealed class OutputUnlock : MonoBehaviour
    {
        [SerializeField] private PlayerMove move;
        [SerializeField] private RaycastRenderer2D view;
        [SerializeField] private HeartModule heart;
        [SerializeField, Min(1f)] private float speedScale = 1.2f;
        [SerializeField, Range(0.2f, 1f)] private float darknessScale = 0.72f;
        [SerializeField, Min(0f)] private float extraBloodPerBeat = 6f;

        private float _speedSet = float.NaN;
        private float _sprintSet = float.NaN;
        private float _shadowSet = float.NaN;

        public bool Released { get; private set; }

        public void Release()
        {
            if (Released) return;
            Released = true;
            if (heart != null) heart.Beat += Pump;
        }

        private void OnDestroy()
        {
            if (heart != null) heart.Beat -= Pump;
        }

        private void Pump() => heart.DistributeBlood(extraBloodPerBeat);

        private void LateUpdate()
        {
            if (!Released) return;
            // 모듈이 새 값을 넣은 프레임에만 곱해서 값이 계속 불어나지 않게 한다.
            if (move != null)
            {
                if (!Mathf.Approximately(move.MoveSpeed, _speedSet)) _speedSet = move.MoveSpeed = move.MoveSpeed * speedScale;
                if (!Mathf.Approximately(move.SprintSpeed, _sprintSet)) _sprintSet = move.SprintSpeed = move.SprintSpeed * speedScale;
            }
            if (view != null && !Mathf.Approximately(view.ShadowStrength, _shadowSet))
                _shadowSet = view.ShadowStrength = view.ShadowStrength * darknessScale;
        }
    }
}
