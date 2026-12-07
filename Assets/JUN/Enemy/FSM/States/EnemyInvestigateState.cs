namespace Jun.Enemies
{
    public class EnemyInvestigateState : EnemyState
    {
        public EnemyInvestigateState(MonsterFSM enemy, EnemyStateMachine stateMachine) : base(enemy, stateMachine)
        {
        }

        public override void Enter()
        {
            base.Enter();
            _enemy.speed = 1.6f;
            _enemy.GoTo(_enemy.target);
        }

        public override void UpdateState()
        {
            base.UpdateState();
            if (ChaseIfSeen(_enemy.noticeSeconds)) return;

            if (_enemy.Arrived)
                _stateMachine.ChangeState(MonsterFSM.State.Search);
        }
    }
}
