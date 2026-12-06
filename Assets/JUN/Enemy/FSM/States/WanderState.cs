using UnityEngine;

namespace Jun.Enemies
{
    public class WanderState : MonsterState
    {
        public WanderState(MonsterFSM monster) : base(monster) { }

        public override void Enter()
        {
            monster.speed = 0.9f;
            monster.GoSomewhereFar();
        }

        public override void Update()
        {
            if (monster.CanSeePlayer())
            {
                monster.StartChase(monster.noticeSeconds);
                return;
            }

            if (monster.Arrived && !monster.Waiting)
            {
                if (Random.value < 0.45f)
                {
                    monster.Wait(Random.Range(1.5f, 3.5f));
                    monster.NotifyListening();
                }
                monster.GoSomewhereFar();
            }
        }
    }
}
