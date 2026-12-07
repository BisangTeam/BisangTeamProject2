using System.Collections;
using Hyunwoo._Scripts.Gameplay;
using Jun.Display;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 큰 충격(철창, 관리실 환풍구, 엘리베이터)에 몸이 반응하는 것. 글자는 띄우지 않는다.
    //  · Jolt: 왼쪽 화면(JUN의 LeftViewSignal)의 추적 띠가 굴러가고 줄이 흔들렸다 가라앉는다.
    //  · Ring: 귀가 멍해진 뒤 남는 높은 이명. 리스너 필터를 건너뛰어 먹먹함 속에서도 또렷하다.
    //  · Muffle: 바깥소리를 잠깐 막았다가 천천히 연다 (리스너에 따로 단 저역 통과 필터).
    //  · Hush: 방 울림을 줄여 큰 소리 앞을 비운다. 끝나면 Unhush로 되돌린다.
    //  · Flinch: 가까이 있으면 몸이 반 걸음 뒤로 밀리고 잠깐 발이 굳는다.
    [DefaultExecutionOrder(60)]
    public sealed class ScareFx : MonoBehaviour
    {
        private static ScareFx _instance;
        private static AudioClip _ringClip;

        private LeftViewSignal _signal;
        private AudioSource _ring;
        private AudioLowPassFilter _filter;
        private float _jolt, _joltDecay = 1.2f;
        private Coroutine _muffling, _hushing;

        private static ScareFx Instance
        {
            get
            {
                if (_instance != null) return _instance;
                var go = new GameObject("Scare Fx (runtime)");
                _instance = go.AddComponent<ScareFx>();
                return _instance;
            }
        }

        private void Awake()
        {
            _signal = FindFirstObjectByType<LeftViewSignal>(FindObjectsInactive.Include);
            _ring = gameObject.AddComponent<AudioSource>();
            _ring.playOnAwake = false;
            _ring.spatialBlend = 0f;
            _ring.bypassListenerEffects = true;
            _ring.bypassReverbZones = true;
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
            if (_ownFilter && _filter != null) Destroy(_filter);
        }

        // MonsterPresence가 Update에서 넣은 값 위에 덮는다. LeftViewSignal은 순서 100의 LateUpdate에서 읽는다.
        private void LateUpdate()
        {
            if (_filter != null && _cutoff < 21999f)
                _filter.cutoffFrequency = Mathf.Min(_filter.cutoffFrequency, _cutoff);
            if (_jolt <= 0f || _signal == null) return;
            _signal.Interference = Mathf.Max(_signal.Interference, Mathf.Clamp01(_jolt));
            _jolt = Mathf.MoveTowards(_jolt, 0f, Time.unscaledDeltaTime * _joltDecay);
        }

        public static void Jolt(float strength, float settleSeconds = 0.8f)
        {
            ScareFx fx = Instance;
            if (fx._signal != null) fx._signal.Roll();
            fx._jolt = Mathf.Max(fx._jolt, strength);
            fx._joltDecay = Mathf.Max(0.05f, strength / Mathf.Max(0.05f, settleSeconds));
        }

        public static void Ring(float volume, float seconds)
        {
            ScareFx fx = Instance;
            _ringClip ??= MakeRing();
            fx.StartCoroutine(fx.RingRoutine(volume, seconds));
        }

        private IEnumerator RingRoutine(float volume, float seconds)
        {
            _ring.Stop();
            _ring.clip = _ringClip;
            _ring.loop = true;
            _ring.volume = 0f;
            _ring.Play();
            // 쾅 직후에는 귀가 막혀 아무것도 안 들리다가, 반 박자 뒤에 이명이 차오른다.
            for (float t = 0f; t < 0.18f; t += Time.unscaledDeltaTime)
            {
                _ring.volume = volume * t / 0.18f;
                yield return null;
            }
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                _ring.volume = volume * Mathf.Pow(1f - t / seconds, 1.6f);
                yield return null;
            }
            _ring.Stop();
        }

        // 리스너에는 AudioHub의 귀 필터가 이미 있다 (한 오브젝트에 저역 통과 필터는 하나뿐).
        // AudioHub가 Update에서 넣은 값보다 더 막혀 있어야 할 때만 LateUpdate에서 덮는다.
        public static void Muffle(float cutoff, float recoverSeconds)
        {
            ScareFx fx = Instance;
            if (fx._filter == null)
            {
                AudioListener ear = null;
                foreach (AudioListener candidate in FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
                    if (candidate.isActiveAndEnabled)
                    {
                        ear = candidate;
                        break;
                    }
                if (ear == null) return;
                if (!ear.TryGetComponent(out fx._filter))
                {
                    fx._filter = ear.gameObject.AddComponent<AudioLowPassFilter>();
                    fx._ownFilter = true;
                }
            }
            if (fx._muffling != null) fx.StopCoroutine(fx._muffling);
            fx._muffling = fx.StartCoroutine(fx.MuffleRoutine(cutoff, recoverSeconds));
        }

        private bool _ownFilter;
        private float _cutoff = 22000f;

        private IEnumerator MuffleRoutine(float cutoff, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                // 처음엔 오래 막혀 있다가 끝에서 빨리 열린다.
                float open = Mathf.Pow(t / seconds, 2.2f);
                _cutoff = Mathf.Lerp(cutoff, 22000f, open);
                yield return null;
            }
            _cutoff = 22000f;
            if (_ownFilter && _filter != null) _filter.cutoffFrequency = 22000f;
            _muffling = null;
        }

        public static void Hush(float scale, float seconds)
        {
            ScareFx fx = Instance;
            if (fx._hushing != null) fx.StopCoroutine(fx._hushing);
            fx._hushing = fx.StartCoroutine(fx.AmbienceTo(scale, seconds));
        }

        public static void Unhush(float seconds) => Hush(1f, seconds);

        private float _ambience = 1f;

        private IEnumerator AmbienceTo(float target, float seconds)
        {
            AudioHub hub = AudioHub.Instance;
            if (hub == null) yield break;
            float start = _ambience;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                _ambience = Mathf.Lerp(start, target, t / seconds);
                hub.SetAmbience(_ambience);
                yield return null;
            }
            _ambience = target;
            hub.SetAmbience(target);
            _hushing = null;
        }

        // 몸이 from에서 멀어지는 쪽으로 밀린다. 이미 멀면 아무 일도 없다.
        public static void Flinch(Rigidbody2D body, PlayerMove move, Vector2 from, float reach, float meters, float freezeSeconds)
        {
            if (body == null) return;
            Vector2 away = body.position - from;
            if (away.sqrMagnitude > reach * reach) return;
            away = away.sqrMagnitude > 0.0001f ? away.normalized : -(Vector2)body.transform.up;
            Instance.StartCoroutine(Instance.FlinchRoutine(body, move, away * (meters / 2.1f), freezeSeconds));
        }

        private IEnumerator FlinchRoutine(Rigidbody2D body, PlayerMove move, Vector2 push, float freeze)
        {
            bool could = move == null || move.CanMove;
            if (move != null) move.CanMove = false;
            Vector2 start = body.position;
            const float step = 0.14f;
            for (float t = 0f; t < step; t += Time.deltaTime)
            {
                float k = 1f - Mathf.Pow(1f - t / step, 3f);
                // 벽에 박히지 않게 물리로 옮긴다.
                body.MovePosition(start + push * k);
                yield return new WaitForFixedUpdate();
            }
            yield return new WaitForSeconds(Mathf.Max(0f, freeze - step));
            if (move != null && could) move.CanMove = true;
        }

        // 3.9 kHz 근처 두 음이 천천히 맥놀이하는 이명 (3초, 반복 재생).
        private static AudioClip MakeRing()
        {
            const int rate = 44100;
            int length = rate * 3;
            var data = new float[length];
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / rate;
                float tone = Mathf.Sin(2f * Mathf.PI * 3870f * t) * 0.6f + Mathf.Sin(2f * Mathf.PI * 3874f * t) * 0.4f;
                tone += Mathf.Sin(2f * Mathf.PI * 7741f * t) * 0.06f;
                data[i] = tone * 0.5f;
            }
            AudioClip clip = AudioClip.Create("Tinnitus", length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
