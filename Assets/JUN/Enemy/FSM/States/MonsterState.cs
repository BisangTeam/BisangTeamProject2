namespace Jun.Enemies
{
    public abstract class MonsterState
    {
        protected readonly MonsterFSM monster;

        protected MonsterState(MonsterFSM monster)
        {
            this.monster = monster;
        }

        public abstract void Enter();
        public abstract void Update();
        public virtual void Exit() { }
    }
}
