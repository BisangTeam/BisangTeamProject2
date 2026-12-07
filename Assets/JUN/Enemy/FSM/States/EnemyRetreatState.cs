using UnityEngine;

namespace Jun.Enemies
{
    public class EnemyRetreatState : EnemyState
    {
        private float endTime;
        private float nextLookTime;

        public EnemyRetreatState(MonsterFSM enemy, EnemyStateMachine stateMachine) : base(enemy, stateMachine)
        {
        }

        public override void Enter()
        {
            base.Enter();
            _enemy.speed = 1.2f;
            endTime = Time.time + 25f;
            nextLookTime = Time.time + 1.5f;
            _enemy.GaveUp?.Invoke();
            _enemy.GoAwayFromPlayer();
        }

        public override void UpdateState()
        {
            base.UpdateState();

            if (Time.time >= endTime)
            {
                _stateMachine.ChangeState(MonsterFSM.State.Wander);
                return;
            }

            if (Time.time >= nextLookTime && _enemy.CanSeePlayer())
            {
                nextLookTime = Time.time + 0.3f;
                if (_enemy.CanReachPlayer())
                {
                    _enemy.StartChase(_enemy.noticeSeconds * 0.5f);
                    return;
                }
            }

            if (_enemy.Arrived && !_enemy.Holding)
                _enemy.GoAwayFromPlayer();
        }
    }
}
