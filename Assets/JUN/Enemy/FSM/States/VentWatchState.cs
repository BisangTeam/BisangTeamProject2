using UnityEngine;

namespace Jun.Enemies
{
    public class VentWatchState : MonsterState
    {
        private float endTime;

        public VentWatchState(MonsterFSM monster) : base(monster) { }

        public override void Enter()
        {
            monster.speed = 1.6f;
            endTime = -1f;
            monster.GoTo(monster.target);
        }

        public override void Update()
        {
            if (monster.CanSeePlayer())
            {
                monster.StartChase(0f);
                return;
            }

            if (!monster.Arrived) return;

            if (endTime < 0f)
            {
                endTime = Time.time + 5f;
                monster.SetNoticing(true);
                monster.NotifyListening();
            }
            else if (Time.time >= endTime)
            {
                monster.ChangeState(MonsterFSM.State.Retreat);
            }
        }

        public override void Exit()
        {
            monster.SetNoticing(false);
        }
    }
}
