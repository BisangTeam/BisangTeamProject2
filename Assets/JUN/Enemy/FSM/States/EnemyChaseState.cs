using UnityEngine;

namespace Jun.Enemies
{
    public class EnemyChaseState : EnemyState
    {
        private float lastSeenTime;
        private float lastPathTime;
        private float nextPathTime;

        public EnemyChaseState(MonsterFSM enemy, EnemyStateMachine stateMachine) : base(enemy, stateMachine)
        {
        }

        public override void Enter()
        {
            base.Enter();
            lastSeenTime = _enemy.stareUntil;
            lastPathTime = _enemy.stareUntil;
            nextPathTime = 0f;
        }

        public override void Exit()
        {
            base.Exit();
            _enemy.SetNoticing(false);
        }

        public override void UpdateState()
        {
            base.UpdateState();

            bool staring = _enemy.Staring;
            _enemy.SetNoticing(staring);
            if (staring) return;

            if (_enemy.CanSeePlayer()) lastSeenTime = Time.time;
            bool knowsWhere = Time.time - lastSeenTime < _enemy.trackSeconds;
            if (knowsWhere) _enemy.target = _enemy.PlayerPosition;

            float top = Mathf.Max(_enemy.chaseSpeed, _enemy.PlayerTopSpeed * _enemy.outpace);
            float ramp = Mathf.Clamp01((Time.time - _enemy.stareUntil) / _enemy.chaseRamp);
            _enemy.speed = Mathf.Lerp(1.3f, top, ramp);

            if (Time.time >= nextPathTime)
            {
                nextPathTime = Time.time + 0.25f;
                if (_enemy.GoTo(_enemy.target)) lastPathTime = Time.time;
                else if (Time.time - lastPathTime > 6f)
                {
                    _stateMachine.ChangeState(MonsterFSM.State.Retreat);
                    return;
                }
            }

            if (!knowsWhere && _enemy.Arrived)
                _stateMachine.ChangeState(MonsterFSM.State.Search);
        }
    }
}
