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
        [SerializeField, Range(0f, 1f), InspectorName("눈 대비 귀·뇌 혈액 소모 비율")]
        private float earAndBrainDrainRatio = 0.8f;
        
        private AbstractViscera[] _organs;

        private void Awake()
        {
            HeartModule heart = GetComponentInChildren<HeartModule>();
            EyeModule eye = GetComponentInChildren<EyeModule>();
            if (heart != null && eye != null)
                heart.ConfigureSupply(eye.NaturalDrainPerSecond);

            _organs = GetComponentsInChildren<AbstractViscera>();
            foreach (AbstractViscera organ in _organs)
            {
                organ.SetHeart(heart);
                if (eye != null && (organ is EarModule || organ is BrainModule))
                    organ.SetDrainRelativeTo(eye, earAndBrainDrainRatio);
            }
            playerInput.SetEnable();
        }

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
