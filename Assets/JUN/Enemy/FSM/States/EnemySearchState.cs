using UnityEngine;

namespace Jun.Enemies
{
    public class EnemySearchState : EnemyState
    {
        private float endTime;

        public EnemySearchState(MonsterFSM enemy, EnemyStateMachine stateMachine) : base(enemy, stateMachine)
        {
        }

        public override void Enter()
        {
            base.Enter();
            _enemy.speed = 1.3f;
            endTime = Time.time + _enemy.searchSeconds;
            _enemy.Hold(Random.Range(0.6f, 1.2f));
            _enemy.Listening?.Invoke();
            _enemy.GoSomewhereNear(_enemy.target, 4f);
        }

        public override void UpdateState()
        {
            base.UpdateState();
            if (ChaseIfSeen(0f)) return;

            if (Time.time >= endTime)
            {
                _stateMachine.ChangeState(MonsterFSM.State.Retreat);
                return;
            }

            if (_enemy.Arrived && !_enemy.Holding)
            {
                _enemy.Hold(Random.Range(0.8f, 1.8f));
                _enemy.GoSomewhereNear(_enemy.target, 4f);
            }
        }
    }
}
