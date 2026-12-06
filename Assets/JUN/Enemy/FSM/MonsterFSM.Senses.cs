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
            if (Time.time < calmUntil) return false;
            if (PlayerInLocker || VentCrawler.Inside) return false;

            Vector2 me = transform.position;
            if (Vector2.Distance(me, PlayerPosition) > 5.5f) return false;
            return !physicsScene.Linecast(me, PlayerPosition, walls);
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
