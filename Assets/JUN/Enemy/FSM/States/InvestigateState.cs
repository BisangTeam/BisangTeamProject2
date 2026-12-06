namespace Jun.Enemies
{
    public class InvestigateState : MonsterState
    {
        public InvestigateState(MonsterFSM monster) : base(monster) { }

        public override void Enter()
        {
            monster.speed = 1.6f;
            monster.GoTo(monster.target);
        }

        public override void Update()
        {
            if (monster.CanSeePlayer())
            {
                monster.StartChase(monster.noticeSeconds);
                return;
            }

            if (monster.Arrived) monster.ChangeState(MonsterFSM.State.Search);
        }
    }
}
