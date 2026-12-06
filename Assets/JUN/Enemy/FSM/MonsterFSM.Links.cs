using System;
using Hyunwoo.ClaudeGame;
using UnityEngine;

namespace Jun.Enemies
{
    public partial class MonsterFSM
    {
        public event Action Listening;
        public event Action GaveUp;

        public Func<Vector2, bool> AllowPoint { get; set; }

        public bool Hunting => CurrentState == State.Chase;
        public bool Staring => CurrentState == State.Chase && Time.time < stareUntil;

        public float DistanceToPlayer => player != null && player.Body != null
            ? Vector2.Distance(transform.position, player.Body.position)
            : float.PositiveInfinity;

        internal void NotifyListening() => Listening?.Invoke();
        internal void NotifyGaveUp() => GaveUp?.Invoke();

        public void Place(Vector2 position, float calmSeconds)
        {
            transform.position = new Vector3(position.x, position.y, transform.position.z);
            calmUntil = Time.time + calmSeconds;
            ChangeState(State.Wander, position);
        }

        public void Hold(float seconds) => Wait(seconds);

        public void Hunt(float staredown)
        {
            calmUntil = 0f;
            StartChase(Mathf.Max(0f, staredown));
        }

        public void ApplyPressure(ChasePressure p)
        {
            if (p == null) return;
            chaseSpeed = p.chaseFloor;
            outpace = p.outpace;
            chaseRamp = p.chaseRamp;
            noticeSeconds = p.noticeSeconds;
            trackSeconds = p.trackSeconds;
            searchSeconds = p.searchSeconds;
        }
    }
}
