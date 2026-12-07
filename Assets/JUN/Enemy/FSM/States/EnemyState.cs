namespace Jun.Enemies
{
    public abstract class EnemyState
    {
        protected MonsterFSM _enemy;
        protected EnemyStateMachine _stateMachine;

        public EnemyState(MonsterFSM enemy, EnemyStateMachine stateMachine)
        {
            _enemy = enemy;
            _stateMachine = stateMachine;
        }

        public virtual void Enter()
        {
            _enemy.StopMoving();
        }

        public virtual void Exit()
        {
        }

        public virtual void UpdateState()
        {
        }

        protected bool ChaseIfSeen(float stare)
        {
            if (!_enemy.CanSeePlayer()) return false;
            _enemy.StartChase(stare);
            return true;
        }
    }
}
