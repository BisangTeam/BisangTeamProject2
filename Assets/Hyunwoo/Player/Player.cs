using Hyunwoo._Scripts.Gameplay;
using Hyunwoo.CoreLib;
using Hyunwoo.HumanBodySystem;
using UnityEngine;
using Hyunwoo.Raycasting2D.Scripts;

namespace Hyunwoo.Player
{
    public class Player : MonoBehaviour
    {
        [SerializeField] private PlayerInputSO playerInput;
        [SerializeField] private PlayerMove raycastPlayer2D;
        // 기관마다 1초에 빠지는 피 = 기준 소모량 × 비율. 눈을 100으로 볼 때 뇌 100, 귀 75.
        // 손·다리는 기준 소모량 그대로 두고, 쉬는지 쓰는지에 따라 HandModule·LegModule이 0.5 / 1 / 1.5배를 곱한다.
        [Header("혈액 소모 (2026-12-07 밸런스)")]
        [SerializeField, Min(0f), InspectorName("기준 소모량 (눈, 1초당)")]
        private float baseDrainPerSecond = 5f;
        [SerializeField, Range(0f, 2f), InspectorName("뇌 소모 비율")]
        private float brainDrainRatio = 1f;
        [SerializeField, Range(0f, 2f), InspectorName("귀 소모 비율")]
        private float earDrainRatio = 0.75f;

        private AbstractViscera[] _organs;

        private void Awake()
        {
            HeartModule heart = GetComponentInChildren<HeartModule>();
            _organs = GetComponentsInChildren<AbstractViscera>();
            foreach (AbstractViscera organ in _organs)
            {
                organ.SetHeart(heart);
                organ.SetDrainPerSecond(baseDrainPerSecond * DrainRatio(organ));
            }
            playerInput.SetEnable();
        }

        private float DrainRatio(AbstractViscera organ) => organ switch
        {
            EarModule => earDrainRatio,
            BrainModule => brainDrainRatio,
            _ => 1f
        };

        private void Update()
        {
            raycastPlayer2D.MoveDir = playerInput.MoveDir;
            raycastPlayer2D.TurnDir = playerInput.TurnDir.x;
            raycastPlayer2D.SprintHeld = playerInput.SprintHeld;
            
            foreach (AbstractViscera organ in _organs)
                organ.ApplyAbility();
        }
    
        private void OnDestroy()
        {
            playerInput.SetDisable();
        }
    }
}
