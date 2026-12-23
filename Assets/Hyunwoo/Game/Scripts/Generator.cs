using System;
using System.Collections;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 방재실 옆 비상 발전기. 경유를 붓고 시동을 걸면 본관 비상 회로가 산다.
    // 연료는 시간이 지나면 줄고, 바닥나면 멈춘다. 멈추면 감독이 불을 끄고 07이 사냥을 시작한다.
    public sealed class Generator : FacingInteractable
    {
        [SerializeField] private KeyRing keyRing;
        [SerializeField] private string fuelItem = "fuel";
        [SerializeField, Range(0f, 100f)] private float fuel;
        [SerializeField, Range(5f, 100f)] private float perCan = 35f;
        [Tooltip("가득 찬 탱크가 비기까지 걸리는 시간 (초)")]
        [SerializeField, Min(30f)] private float secondsForFullTank = 720f;
        [SerializeField, Range(0f, 50f)] private float lowWarning = 18f;
        [SerializeField] private ConsoleScreen gauge;
        [SerializeField] private AudioSource engine;

        private bool _busy;
        private bool _warned;
        private float _nextCough;
        private int _shownGauge = -1;

        public float Fuel => fuel;
        public bool Running { get; private set; }
        public bool EverStarted { get; private set; }
        public event Action<bool> RunningChanged;

        private bool CanPour => keyRing != null && keyRing.Has(fuelItem) && fuel <= 100f - perCan * 0.5f;

        public override string Prompt
        {
            get
            {
                if (CanPour) return $"경유 붓기  ({Mathf.RoundToInt(fuel)}%)";
                if (!Running && fuel > 0.5f) return "발전기 시동";
                if (!Running) return "연료 탱크가 비었다";
                return $"연료 {Mathf.RoundToInt(fuel)}%";
            }
        }

        public override bool CanInteract => base.CanInteract && !_busy;

        private void Start() => UpdateGauge();

        public override void Interact(PlayerInteractor interactor)
        {
            if (_busy) return;
            if (CanPour) StartCoroutine(Pour(interactor));
            else if (!Running && fuel > 0.5f) StartCoroutine(Crank(interactor));
            else if (!Running && HudOverlay.Instance != null) HudOverlay.Instance.Toast("탱크가 비었다. 경유가 필요하다.");
        }

        private IEnumerator Pour(PlayerInteractor interactor)
        {
            _busy = true;
            keyRing.Take(fuelItem);
            interactor.HoldStill(1.6f);
            if (AudioHub.Instance != null) AudioHub.Instance.PlayAt(ProcAudio.FuelPour, transform.position, 0.9f);
            NoiseBus.Emit(transform.position, 2f);
            for (float t = 0f; t < 1.5f; t += Time.deltaTime)
            {
                fuel = Mathf.Min(100f, fuel + perCan * Time.deltaTime / 1.5f);
                UpdateGauge();
                yield return null;
            }
            _warned = fuel <= lowWarning;
            _busy = false;
            if (!Running && HudOverlay.Instance != null)
                HudOverlay.Instance.Toast(EverStarted ? "다시 시동을 걸 수 있다." : "이제 시동을 걸 수 있다.");
        }

        private IEnumerator Crank(PlayerInteractor interactor)
        {
            _busy = true;
            interactor.HoldStill(2.4f);
            if (AudioHub.Instance != null) AudioHub.Instance.PlayAt(ProcAudio.GeneratorStart, transform.position, 1f, 1f, 30f);
            NoiseBus.Emit(transform.position, 7f);
            yield return new WaitForSeconds(2.3f);
            SetRunning(true);
            _busy = false;
        }

        private void Update()
        {
            if (!Running) return;
            // 기록물을 읽는 동안에는 감독이 시간을 멈추므로 연료도 그대로 남는다.
            fuel -= 100f / secondsForFullTank * Time.deltaTime;
            UpdateGauge();

            if (!_warned && fuel <= lowWarning)
            {
                _warned = true;
                if (HudOverlay.Instance != null) HudOverlay.Instance.Toast("발전기 소리가 고르지 않다. 연료가 얼마 남지 않았다.", 4f);
            }
            // 연료가 바닥나 갈 때 엔진이 헛기침한다.
            if (fuel <= lowWarning && Time.time >= _nextCough)
            {
                _nextCough = Time.time + UnityEngine.Random.Range(6f, 14f);
                if (engine != null) StartCoroutine(Cough());
            }

            if (fuel > 0f) return;
            fuel = 0f;
            SetRunning(false);
            if (AudioHub.Instance != null) AudioHub.Instance.PlayAt(ProcAudio.PowerDown, transform.position, 1f, 0.8f, 40f);
        }

        private IEnumerator Cough()
        {
            float volume = engine.volume;
            engine.volume = volume * 0.25f;
            engine.pitch = 0.82f;
            yield return new WaitForSeconds(0.35f);
            engine.volume = volume;
            engine.pitch = 1f;
        }

        private void SetRunning(bool running)
        {
            if (Running == running) return;
            Running = running;
            if (running) EverStarted = true;
            if (engine != null)
            {
                if (running) engine.Play();
                else engine.Stop();
            }
            UpdateGauge();
            RunningChanged?.Invoke(running);
        }

        private void UpdateGauge()
        {
            if (gauge == null) return;
            int state = !Running ? 0 : fuel > 75f ? 4 : fuel > 50f ? 3 : fuel > lowWarning ? 2 : 1;
            if (state == _shownGauge) return;
            _shownGauge = state;
            gauge.Show(state);
        }
    }
}
