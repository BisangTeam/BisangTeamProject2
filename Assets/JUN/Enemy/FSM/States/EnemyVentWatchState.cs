using UnityEngine;

namespace Jun.Enemies
{
    public class EnemyVentWatchState : EnemyState
    {
        private bool lookingUp;
        private float endTime;

        public EnemyVentWatchState(MonsterFSM enemy, EnemyStateMachine stateMachine) : base(enemy, stateMachine)
        {
        }

        public override void Enter()
        {
            base.Enter();
            _enemy.speed = 1.6f;
            lookingUp = false;
            _enemy.GoTo(_enemy.target);
        }

        public override void Exit()
        {
            base.Exit();
            _enemy.SetNoticing(false);
        }

        public override void UpdateState()
        {
            base.UpdateState();
            if (ChaseIfSeen(0f)) return;
            if (!_enemy.Arrived) return;

            if (!lookingUp)
            {
                lookingUp = true;
                endTime = Time.time + 5f;
                _enemy.SetNoticing(true);
                _enemy.Listening?.Invoke();
            }
            else if (Time.time >= endTime)
            {
                _stateMachine.ChangeState(MonsterFSM.State.Retreat);
            }
        }
    }
}
