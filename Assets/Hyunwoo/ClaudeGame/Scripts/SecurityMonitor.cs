using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 방재실 CCTV. 화면이 대부분 죽었지만, 움직임 감지 표시가 어느 구역에서 깜빡이는지는 볼 수 있다.
    public sealed class SecurityMonitor : FacingInteractable
    {
        [SerializeField] private StalkerAI stalker;
        [SerializeField] private ConsoleScreen screens;

        private bool _shownOn;

        public override string Prompt => "CCTV 움직임 감지 확인";

        private void Update()
        {
            bool on = StoryDirectorBase.Current != null && StoryDirectorBase.Current.PowerOn;
            if (on == _shownOn || screens == null) return;
            _shownOn = on;
            screens.Show(on ? 1 : 0);
        }

        public override void Interact(PlayerInteractor interactor)
        {
            HudOverlay hud = HudOverlay.Instance;
            if (hud == null) return;
            if (StoryDirectorBase.Current == null || !StoryDirectorBase.Current.PowerOn)
            {
                hud.Toast("화면이 모두 꺼져 있다.");
                return;
            }
            if (AudioHub.Instance != null) AudioHub.Instance.PlayAt(ProcAudio.KeyPress, transform.position, 0.5f, 0.7f);

            bool active = stalker != null && stalker.isActiveAndEnabled && stalker.Current != StalkerAI.Mode.Dormant;
            string where = active && AreaNames.Instance != null ? AreaNames.Instance.NameAt(stalker.transform.position) : null;
            if (string.IsNullOrEmpty(where))
            {
                hud.Toast("움직임 감지 — 없음. 화면 몇 개는 지직거리기만 한다.", 4f);
                return;
            }
            string mood = stalker.Current switch
            {
                StalkerAI.Mode.Chase => " · 빠르게 움직이는 중",
                StalkerAI.Mode.Investigate or StalkerAI.Mode.Search => " · 무언가를 찾는 듯하다",
                _ => string.Empty
            };
            hud.Toast($"움직임 감지 — {where}{mood}", 4.5f);
        }
    }
}
