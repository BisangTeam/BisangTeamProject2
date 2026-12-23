using System;
using Hyunwoo._Scripts.Gameplay;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 헤매는 플레이어에게 주는 혼잣말 (2026-12-07 사용자 요청). 목표 HUD가 아니라, 한 곳에서 오래 맴돌 때만 화면 아래에 한 줄 뜬다.
    //  · 정한 칸(areas) 안에 머문 시간을 더한다 (나갔다 들어와도 이어서 센다). seconds를 넘으면 한 번 띄운다.
    //  · 풀어야 할 것이 풀리면(문이 열림, 장치를 씀, 진행 표시가 올라옴) 그 뒤로는 띄우지 않는다.
    //  · repeatAfter가 0보다 크면, 그래도 못 풀고 그만큼 더 머물면 한 번 더 띄운다.
    //  · 쫓기는 중, 잡히는 장면, 기록을 읽는 동안, 환풍구 안, 화면이 어둡거나 연출로 붙잡혀 있는 동안에는 세지 않는다.
    public sealed class StuckHints : MonoBehaviour
    {
        [Serializable]
        public sealed class Hint
        {
            [Tooltip("알아보기 쉬운 이름 (어디서 뜨는지)")]
            public string name;
            [Tooltip("이 칸들(유니티 좌표) 안에 머문 시간을 센다")]
            public Rect[] areas = Array.Empty<Rect>();
            [Min(1f)] public float seconds = 30f;
            [TextArea] public string text;
            [Min(1f)] public float showSeconds = 5f;
            [Tooltip("이 문이 열리면(잠금이 풀리면) 더는 띄우지 않는다")]
            public StoryGate untilUnlocked;
            [Tooltip("이 장치를 쓰면 더는 띄우지 않는다")]
            public UseSpot untilUsed;
            [Tooltip("이 진행 표시가 올라오면 더는 띄우지 않는다")]
            public string untilFlag;
            [Tooltip("이 진행 표시가 있을 때만 센다 (비우면 늘)")]
            public string onlyAfterFlag;
            [Tooltip("0보다 크면, 띄운 뒤 그만큼 더 머물렀을 때 한 번 더 띄운다")]
            [Min(0f)] public float repeatAfter;
        }

        [SerializeField] private Rigidbody2D player;
        [SerializeField] private HospitalFlow flow;
        [SerializeField] private Hint[] hints = Array.Empty<Hint>();

        private float[] _time;
        private int[] _shown;
        private PlayerMove _move;

        public int Count => hints.Length;

        private void Awake()
        {
            _time = new float[hints.Length];
            _shown = new int[hints.Length];
            if (player != null) _move = player.GetComponent<PlayerMove>();
        }

        private void Update()
        {
            if (player == null || Time.timeScale <= 0f || OpsBriefing.Showing || VentCrawler.Inside) return;
            HudOverlay hud = HudOverlay.Instance;
            if (hud == null || hud.Suppressed || hud.FadeOpacity > 0.3f) return;
            // 연출로 붙잡아 둔 동안(엘리베이터가 내려가는 중 따위)은 세지 않는다
            if (_move != null && !_move.CanMove) return;
            if (flow != null && (flow.Capturing || (flow.Monster != null && flow.Monster.isActiveAndEnabled && flow.Monster.Hunting))) return;

            Vector2 at = player.position;
            for (int i = 0; i < hints.Length; i++)
            {
                Hint hint = hints[i];
                if (hint == null || Solved(hint) || !Inside(hint, at)) continue;
                if (!string.IsNullOrEmpty(hint.onlyAfterFlag) && !StoryFlags.Has(hint.onlyAfterFlag)) continue;
                int limit = hint.repeatAfter > 0f ? 2 : 1;
                if (_shown[i] >= limit) continue;

                _time[i] += Time.deltaTime;
                float need = _shown[i] == 0 ? hint.seconds : hint.repeatAfter;
                if (_time[i] < need) continue;
                _time[i] = 0f;
                _shown[i]++;
                hud.Toast(hint.text, hint.showSeconds);
                return;
            }
        }

        private static bool Solved(Hint hint)
        {
            if (hint.untilUnlocked != null && !hint.untilUnlocked.Locked) return true;
            if (hint.untilUsed != null && hint.untilUsed.Used) return true;
            return !string.IsNullOrEmpty(hint.untilFlag) && StoryFlags.Has(hint.untilFlag);
        }

        private static bool Inside(Hint hint, Vector2 at)
        {
            foreach (Rect r in hint.areas)
                if (r.Contains(at)) return true;
            return false;
        }

#if UNITY_EDITOR
        public void Configure(Rigidbody2D body, HospitalFlow hospital, Hint[] list)
        {
            player = body;
            flow = hospital;
            hints = list;
        }
#endif
    }
}
