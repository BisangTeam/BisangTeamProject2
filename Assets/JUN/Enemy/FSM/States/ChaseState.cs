using UnityEngine;

namespace Jun.Enemies
{
    public class ChaseState : MonsterState
    {
        private float lastSeenTime;
        private float unreachableSince;
        private float nextRepath;

        public ChaseState(MonsterFSM monster) : base(monster) { }

        public override void Enter()
        {
            lastSeenTime = monster.stareUntil;
            unreachableSince = -1f;
            nextRepath = 0f;
        }

        public override void Update()
        {
            bool staring = monster.Staring;
            monster.SetNoticing(staring);
            if (staring) return;

            if (monster.CanSeePlayer()) lastSeenTime = Time.time;
            bool knowsWhere = Time.time - lastSeenTime < monster.trackSeconds;
            if (knowsWhere) monster.target = monster.PlayerPosition;

            monster.speed = Speed();

            if (Time.time >= nextRepath)
            {
                nextRepath = Time.time + 0.25f;
                if (monster.GoTo(monster.target)) unreachableSince = -1f;
                else if (unreachableSince < 0f) unreachableSince = Time.time;
                else if (Time.time - unreachableSince > 6f)
                {
                    monster.ChangeState(MonsterFSM.State.Retreat);
                    return;
                }
            }

            if (!knowsWhere && monster.Arrived) monster.ChangeState(MonsterFSM.State.Search);
        }

        public override void Exit()
        {
            monster.SetNoticing(false);
        }

        private float Speed()
        {
            float top = Mathf.Max(monster.chaseSpeed, monster.PlayerTopSpeed * monster.outpace);
            float ramp = monster.chaseRamp > 0f ? Mathf.Clamp01((Time.time - monster.stareUntil) / monster.chaseRamp) : 1f;
            return Mathf.Lerp(1.3f, top, ramp);
        }
    }
}
