using Hyunwoo.ClaudeGame;
using UnityEngine;

namespace Jun.Enemies
{
    public partial class MonsterFSM
    {
        internal Vector2 PlayerPosition => player.Body.position;
        private bool PlayerInLocker => player.Hiding != null && player.Hiding.IsHidden;

        internal float PlayerTopSpeed =>
            player.Move != null ? Mathf.Max(player.Move.MoveSpeed, player.Move.SprintSpeed) : 0f;

        internal bool CanSeePlayer()
        {
            if (PlayerInLocker || VentCrawler.Inside) return false;

            Vector2 me = transform.position;
            float distance = Vector2.Distance(me, PlayerPosition);
            // 깨어난 직후 봐주는 시간(몇 초)에도 바로 코앞에 선 플레이어는 본다. 연출로 세워 둔 동안(아주 긴 calm)은 그대로 못 본다.
            if (Time.time < calmUntil && (calmUntil - Time.time > 30f || distance > CloseSight)) return false;
            if (distance > 5.5f) return false;
            return !physicsScene.Linecast(me, PlayerPosition, walls);
        }

        private const float CloseSight = 2.2f;

        // 플레이어가 선 칸까지 바닥으로 걸어갈 수 있는지 (구역 밖이거나 막힌 곳이면 거짓). 길 찾기 한 번 값이라 자주 부르지 않는다.
        internal bool CanReachPlayer()
        {
            Vector3Int goal = Cell(PlayerPosition);
            if (!Walkable(goal)) return false;
            Flood(goal);
            return cameFrom.ContainsKey(goal);
        }

        private void OnNoise(Vector2 at, float radius)
        {
            if (!isActiveAndEnabled || Time.time < calmUntil) return;
            if (CurrentState != State.Wander && CurrentState != State.Investigate && CurrentState != State.Search) return;
            if (Vector2.Distance(transform.position, at) > radius) return;

            ChangeState(State.Investigate, at);
        }
    }
}
