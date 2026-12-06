using UnityEngine;

namespace Jun.Enemies
{
    public class RetreatState : MonsterState
    {
        private float endTime;

        public RetreatState(MonsterFSM monster) : base(monster) { }

        public override void Enter()
        {
            monster.speed = 1.2f;
            endTime = Time.time + 25f;
            monster.NotifyGaveUp();
            monster.GoAwayFromPlayer();
        }

        public override void Update()
        {
            if (Time.time >= endTime)
            {
                monster.ChangeState(MonsterFSM.State.Wander);
                return;
            }

            if (monster.Arrived && !monster.Waiting) monster.GoAwayFromPlayer();
        }
    }
}
