using UnityEngine;

namespace Jun.Enemies
{
    public class EnemyWanderState : EnemyState
    {
        public EnemyWanderState(MonsterFSM enemy, EnemyStateMachine stateMachine) : base(enemy, stateMachine)
        {
        }

        public override void Enter()
        {
            base.Enter();
            _enemy.speed = 0.9f;
            _enemy.GoSomewhereFar();
        }

        public override void UpdateState()
        {
            base.UpdateState();
            if (ChaseIfSeen(_enemy.noticeSeconds)) return;

            if (_enemy.Arrived && !_enemy.Holding)
            {
                if (Random.value < 0.45f)
                {
                    _enemy.Hold(Random.Range(1.5f, 3.5f));
                    _enemy.Listening?.Invoke();
                }
                _enemy.GoSomewhereFar();
            }
        }
    }
}
