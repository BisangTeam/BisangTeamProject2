using Hyunwoo.BloodPack;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 몸 패널에서 나는 소리: 혈관을 꽂고 뺄 때, 주사기로 피를 넣고 뺄 때, 꽂힌 장기의 피가 바닥날 때.
    // 팀원 스크립트(institution, BloodSyringe)는 건드리지 않고 상태가 바뀌는 것만 지켜본다.
    public sealed class BodySounds : MonoBehaviour
    {
        [SerializeField] private institution[] sockets;
        [SerializeField] private BloodSyringe syringe;

        [Header("저혈액 경고")]
        [Tooltip("꽂혀 있는 장기의 피가 이 비율 아래로 내려가면 경고음")]
        [SerializeField, Range(0f, 1f)] private float lowBlood = 0.15f;
        [Tooltip("경고음 사이 최소 간격(초)")]
        [SerializeField, Min(2f)] private float warnEvery = 9f;

        [Header("크기")]
        [SerializeField, Range(0f, 1f)] private float vesselVolume = 0.7f;
        [SerializeField, Range(0f, 1f)] private float gulpVolume = 0.6f;
        [SerializeField, Range(0f, 1f)] private float warnVolume = 0.55f;

        private bool[] _connected;
        private bool[] _low;
        private float _syringeBlood;
        private float _nextGulp;
        private float _nextWarn;
        private float _quietUntil;

        private void Start()
        {
            sockets ??= new institution[0];
            _connected = new bool[sockets.Length];
            _low = new bool[sockets.Length];
            for (int i = 0; i < sockets.Length; i++) _connected[i] = sockets[i] != null && sockets[i].Connected;
            _syringeBlood = syringe != null ? syringe.BloodGauge : 0f;
            // 장면이 처음 세팅되는 동안 나는 변화는 소리 없이 넘긴다.
            _quietUntil = Time.time + 1f;
        }

        private void Update()
        {
            SoundBank bank = SoundBank.Active;
            AudioHub hub = AudioHub.Instance;
            bool quiet = Time.time < _quietUntil || hub == null || bank == null;

            for (int i = 0; i < sockets.Length; i++)
            {
                institution socket = sockets[i];
                if (socket == null) continue;
                bool connected = socket.Connected;
                if (connected != _connected[i])
                {
                    _connected[i] = connected;
                    if (!quiet) hub.Play2D(connected ? bank.VesselOn : bank.VesselOff, vesselVolume, Random.Range(0.97f, 1.03f));
                }
                CheckLow(i, socket, connected, quiet, bank, hub);
            }

            if (syringe != null)
            {
                float blood = syringe.BloodGauge;
                float change = blood - _syringeBlood;
                _syringeBlood = blood;
                // 넣을 때는 꿀꺽, 뽑을 때는 조금 낮게.
                if (!quiet && Mathf.Abs(change) > 0.05f && Time.time >= _nextGulp)
                {
                    _nextGulp = Time.time + 1.4f;
                    hub.Play2D(bank.Gulp, gulpVolume, change < 0f ? Random.Range(0.98f, 1.04f) : Random.Range(0.8f, 0.86f));
                }
            }
        }

        private void CheckLow(int i, institution socket, bool connected, bool quiet, SoundBank bank, AudioHub hub)
        {
            bool low = connected && socket.Organ != null && socket.Organ.BloodGaugeRatio < lowBlood;
            bool justLow = low && !_low[i];
            _low[i] = low;
            if (quiet || !low || Time.timeScale <= 0f) return;
            // 막 떨어졌을 때 한 번, 계속 모자라면 간격을 두고 다시.
            if (!justLow && Time.time < _nextWarn) return;
            if (Time.time < _nextWarn - warnEvery * 0.6f) return;
            _nextWarn = Time.time + warnEvery;
            hub.Play2D(bank.BloodWarning, warnVolume);
        }
    }
}
