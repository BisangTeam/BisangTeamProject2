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
        
        private AbstractViscera[] _organs;

        private void Awake()
        {
            HeartModule heart = GetComponentInChildren<HeartModule>();
            _organs = GetComponentsInChildren<AbstractViscera>();
            foreach (AbstractViscera organ in _organs)
                organ.SetHeart(heart);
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
