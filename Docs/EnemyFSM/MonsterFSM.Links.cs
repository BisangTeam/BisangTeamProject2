using System;
using Hyunwoo.ClaudeGame;
using UnityEngine;

namespace Jun.Enemies
{
    // 다른 코드가 07에게 시키거나 물어보는 것. 07 혼자 움직일 때는 여기가 없어도 된다.
    //   HospitalFlow    : 언제 어디서 깨우고 치울지, 구역 제한, 구역별 난이도, 연출 추격, 추격 음악
    //   UndergroundFlow : 엘리베이터에서 잠깐 세우기
    //   MonsterCapture  : 쫓는 중에 닿으면 잡는다 (CurrentState == Chase)
    //   MonsterSounds·MonsterPresence·HeartbeatAudio·PlayerSounds·VentMap : 상태와 거리를 보고 소리·연출을 낸다
    public sealed partial class MonsterFSM
    {
        #region 물어보는 것

        // 쫓거나 노려보는 중인가 (추격 음악, 구역 밖으로 치울지 정할 때)
        public bool Hunting => CurrentState == State.Chase || CurrentState == State.Notice;

        public float DistanceToPlayer => player != null && player.Body != null
            ? Vector2.Distance(transform.position, player.Body.position)
            : float.PositiveInfinity;

        // 구역 제한. HospitalFlow가 넣어 준다. 07은 이것이 true를 돌려주는 칸으로만 다닌다. 비어 있으면 어디든 간다.
        public Func<Vector2, bool> AllowPoint { get; set; }

        #endregion

        #region 듣는 일 (소리·연출이 쓴다)

        public event Action<State, State> StateChanged; // 상태가 바뀔 때 (이전 상태, 새 상태)
        public event Action Listening;                  // 멈춰 서서 귀를 기울이거나 냄새를 맡을 때
        public event Action GaveUp;                     // 포기하고 물러날 때

        #endregion

        #region 시키는 것

        // 07을 position에 옮겨 놓고 배회부터 시작한다. calmSeconds 동안은 플레이어를 보지도 소리를 듣지도 않는다.
        // HospitalFlow가 깨울 때, 잡힌 뒤 다시 놓을 때 부른다.
        public void Place(Vector2 position, float calmSeconds)
        {
            transform.position = new Vector3(position.x, position.y, transform.position.z);
            calmUntil = Time.time + calmSeconds;
            ChangeState(State.Wander, position);
        }

        // seconds 동안 걷지 않고 그 자리에 선다. 그동안에도 보고 듣고, 상태가 바뀌면 풀린다.
        public void Hold(float seconds) => Wait(seconds);

        // 연출 추격: staredown초 동안 노려본 뒤 곧장 쫓는다. 봐주는 시간도 지운다.
        // HospitalFlow.BeginScriptedChase가 부른다 (엘리베이터, 지하 마지막 추격).
        public void Hunt(float staredown)
        {
            calmUntil = 0f;
            if (staredown > 0f)
            {
                ChangeState(State.Notice, PlayerPosition);
                deadline = Time.time + staredown; // 노려보는 시간을 staredown으로 바꾼다
            }
            else ChangeState(State.Chase, PlayerPosition);
        }

        // 구역마다 쫓는 세기를 바꾼다. HospitalFlow가 EventTuning의 '07 추격 난이도'를 넣어 준다.
        public void ApplyPressure(ChasePressure p)
        {
            if (p == null) return;
            chaseSpeed = p.chaseFloor;
            outpace = p.outpace;
            chaseRamp = p.chaseRamp;
            noticeSeconds = p.noticeSeconds;
            trackSeconds = p.trackSeconds;
            searchSeconds = p.searchSeconds;
            // p.lurkChance(플레이어 근처를 맴돌 확률)는 이 FSM에 없는 행동이라 쓰지 않는다.
        }

        #endregion
    }
}
