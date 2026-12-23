using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

namespace Hyunwoo.ClaudeGame
{
    // 번호 자물쇠. 숫자 키로 입력하고, 자리가 다 차면 바로 맞춰 본다.
    public sealed class Keypad : FacingInteractable
    {
        [SerializeField] private string code = "0000";
        [SerializeField] private string title = "번호 입력";
        [SerializeField] private bool needsPower;
        [SerializeField] private string solvedFlag;
        [SerializeField] private UnityEvent onSolved = new();

        private PlayerInteractor _user;
        private string _entry = string.Empty;
        private bool _solved;
        private float _wrongUntil;

        public override bool CanInteract => base.CanInteract && !_solved && _user == null;

        public override void Interact(PlayerInteractor interactor)
        {
            if (_solved || _user != null) return;
            if (needsPower && (StoryDirectorBase.Current == null || !StoryDirectorBase.Current.PowerOn))
            {
                if (HudOverlay.Instance != null) HudOverlay.Instance.Toast("자판에 불이 들어오지 않는다.");
                return;
            }
            _user = interactor;
            _entry = string.Empty;
            interactor.Locked = true;
            if (interactor.Move != null) interactor.Move.CanMove = false;
            Refresh();
            if (AudioHub.Instance != null) AudioHub.Instance.Play2D(ProcAudio.KeyPress, 0.5f, 0.8f);
        }

        private void Update()
        {
            if (_user == null || Time.time < _wrongUntil) return;
            Keyboard keys = Keyboard.current;
            if (keys == null) return;

            if (keys.escapeKey.wasPressedThisFrame)
            {
                Close();
                return;
            }
            if (keys.backspaceKey.wasPressedThisFrame && _entry.Length > 0)
            {
                _entry = _entry.Substring(0, _entry.Length - 1);
                Refresh();
                return;
            }
            for (int digit = 0; digit <= 9; digit++)
            {
                // 키보드 위쪽 숫자는 1~9 다음에 0이 온다.
                Key top = digit == 0 ? Key.Digit0 : Key.Digit1 + (digit - 1);
                if (!keys[top].wasPressedThisFrame && !keys[Key.Numpad0 + digit].wasPressedThisFrame) continue;
                _entry += (char)('0' + digit);
                if (AudioHub.Instance != null) AudioHub.Instance.Play2D(ProcAudio.KeyPress, 0.45f, 0.95f + digit * 0.02f);
                Refresh();
                if (_entry.Length >= code.Length) Check();
                return;
            }
        }

        private void Check()
        {
            if (_entry == code)
            {
                _solved = true;
                if (AudioHub.Instance != null) AudioHub.Instance.Play2D(ProcAudio.Accept, 0.7f);
                StoryFlags.Raise(solvedFlag);
                Close();
                onSolved.Invoke();
                return;
            }
            if (AudioHub.Instance != null) AudioHub.Instance.Play2D(ProcAudio.Buzz, 0.6f);
            NoiseBus.Emit(transform.position, 1.5f);
            _wrongUntil = Time.time + 0.7f;
            Invoke(nameof(ClearEntry), 0.7f);
            if (HudOverlay.Instance != null) HudOverlay.Instance.ShowPanel(title, Display(_entry) + "\n\n틀렸다");
        }

        private void ClearEntry()
        {
            _entry = string.Empty;
            if (_user != null) Refresh();
        }

        private void Refresh()
        {
            if (HudOverlay.Instance != null)
                HudOverlay.Instance.ShowPanel(title, Display(_entry) + "\n\n숫자 키로 누른다  ·  Esc 그만두기");
        }

        private string Display(string entry)
        {
            var chars = new char[code.Length * 2 - 1];
            for (int i = 0; i < code.Length; i++)
            {
                chars[i * 2] = i < entry.Length ? entry[i] : '_';
                if (i < code.Length - 1) chars[i * 2 + 1] = ' ';
            }
            return new string(chars);
        }

        private void Close()
        {
            if (HudOverlay.Instance != null) HudOverlay.Instance.HidePanel();
            if (_user != null)
            {
                _user.Locked = false;
                if (_user.Move != null) _user.Move.CanMove = true;
            }
            _user = null;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (_user != null) Close();
        }
    }
}
