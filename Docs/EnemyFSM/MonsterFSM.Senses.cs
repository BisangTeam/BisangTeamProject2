using Hyunwoo.ClaudeGame;
using UnityEngine;

namespace Jun.Enemies
{
    // 07의 감각: 보기, 듣기, 환풍구에 들어가는 것 알아채기.
    // 여기서는 "알아챈다"까지만 하고, 무엇을 할지는 상태를 바꿔서 MonsterFSM.cs의 상태 함수에 맡긴다.
    public sealed partial class MonsterFSM
    {
        private Vector2 PlayerPosition => player.Body.position;
        private bool PlayerInLocker => player.Hiding != null && player.Hiding.IsHidden;
        private static bool PlayerInVent => VentCrawler.Inside;

        // 플레이어가 보이는가.
        //  · 깨어난 직후 봐주는 시간(calmUntil)에는 보지 않는다.
        //  · 사물함이나 환풍구 안의 플레이어는 보이지 않는다.
        //  · sightRange 안이고, 사이에 벽이 없어야 한다. 가구는 시야를 가리지 않는다.
        //  · 07은 사방을 본다 (시야각이 없다). 등 뒤도 본다.
        private bool CanSeePlayer()
        {
            if (Time.time < calmUntil) return false;
            if (PlayerInLocker || PlayerInVent) return false;

            Vector2 me = transform.position;
            if (Vector2.Distance(me, PlayerPosition) > sightRange) return false;
            return !physicsScene.Linecast(me, PlayerPosition, walls);
        }

        // 듣기. 발소리·문·밀리는 가구·물건 따위가 소리를 낼 때마다 NoiseBus가 부른다.
        // at은 소리 난 곳, radius는 그 소리가 들리는 반경이다. 벽 너머 소리도 들린다.
        private void OnNoise(Vector2 at, float radius)
        {
            if (!isActiveAndEnabled || Time.time < calmUntil) return;

            // 소리를 듣고 확인하러 가는 것은 배회·확인·수색 중일 때뿐이다.
            // 노려보기·추격 중에는 플레이어만 보고, 환풍구 앞·물러나기 중에는 소리를 무시한다.
            if (CurrentState != State.Wander && CurrentState != State.Investigate && CurrentState != State.Search) return;

            if (Vector2.Distance(transform.position, at) > radius * hearing) return;
            ChangeState(State.Investigate, at);
        }

        // 플레이어가 환풍구에 들어가는 순간 VentCrawler가 부른다.
        private void OnPlayerEnteredVent(VentMouth mouth)
        {
            // 쫓거나 노려보던 중이면 들어가는 것을 본 것이다. 07은 덕트로 따라가지 못하니 그 구멍 앞까지 온다.
            // 못 본 사이에 들어갔으면 아무것도 하지 않는다 (덕트 안의 플레이어는 보이지 않으니 하던 일을 계속한다).
            if (CurrentState == State.Chase || CurrentState == State.Notice)
                ChangeState(State.VentWatch, mouth.RoomPoint);
        }
    }
}
