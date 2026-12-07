using UnityEngine;

namespace Jun.Enemies
{
    public class RetreatState : MonsterState
    {
        private float endTime;
        private float blindUntil;
        private float nextLook;

        public RetreatState(MonsterFSM monster) : base(monster) { }

        public override void Enter()
        {
            monster.speed = 1.2f;
            endTime = Time.time + 25f;
            // 물러나기 시작한 직후 잠깐만 못 본 척한다. 그 뒤로는 눈앞에 보이고 걸어갈 수 있는 플레이어를 다시 쫓는다
            // (예전에는 25초 동안 아무것도 보지 않아서, 환풍구에서 내려온 플레이어 옆을 그냥 지나갔다).
            blindUntil = Time.time + 1.5f;
            nextLook = 0f;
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

            if (Time.time >= blindUntil && Time.time >= nextLook && monster.CanSeePlayer())
            {
                nextLook = Time.time + 0.3f;
                if (monster.CanReachPlayer())
                {
                    monster.StartChase(monster.noticeSeconds * 0.5f);
                    return;
                }
            }

            if (monster.Arrived && !monster.Waiting) monster.GoAwayFromPlayer();
        }
    }
}
