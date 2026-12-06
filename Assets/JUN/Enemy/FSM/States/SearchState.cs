using UnityEngine;

namespace Jun.Enemies
{
    public class SearchState : MonsterState
    {
        private float endTime;

        public SearchState(MonsterFSM monster) : base(monster) { }

        public override void Enter()
        {
            monster.speed = 1.3f;
            endTime = Time.time + monster.searchSeconds;
            monster.Wait(Random.Range(0.6f, 1.2f));
            monster.NotifyListening();
            monster.GoSomewhereNear(monster.target, 4f);
        }

        public override void Update()
        {
            if (monster.CanSeePlayer())
            {
                monster.StartChase(0f);
                return;
            }

            if (Time.time >= endTime)
            {
                monster.ChangeState(MonsterFSM.State.Retreat);
                return;
            }

            if (monster.Arrived && !monster.Waiting)
            {
                monster.Wait(Random.Range(0.8f, 1.8f));
                monster.GoSomewhereNear(monster.target, 4f);
            }
        }
    }
}
