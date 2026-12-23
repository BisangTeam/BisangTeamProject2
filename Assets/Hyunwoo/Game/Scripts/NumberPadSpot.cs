using UnityEngine;
using UnityEngine.Events;

namespace Hyunwoo.ClaudeGame
{
    // 바라보고 F를 누르면 번호 입력 창(NumberPad)이 열리는 장치. 출입 통제반, 금고, 비밀번호 자물쇠 같은 것.
    // 번호는 0~9 숫자로 적는다. 앞자리 0도 그대로 맞춰 본다 (014). 창이 열린 동안은 걸을 수 없다.
    public sealed class NumberPadSpot : FacingInteractable
    {
        [Tooltip("맞는 번호. 0~9 숫자, 앞자리 0 포함")]
        [SerializeField] private string code = "014";
        [Tooltip("창 위에 뜨는 이름")]
        [SerializeField] private string title = "번호 입력";
        [SerializeField] private bool oneShot = true;
        [Tooltip("맞히면 올릴 진행 표시")]
        [SerializeField] private string solvedFlag;
        [SerializeField] private UnityEvent onSolved = new();

        private PlayerInteractor _user;
        private bool _solved;

        public bool Solved => _solved;
        public string Code => code;

        public override bool CanInteract => base.CanInteract && !(oneShot && _solved) && _user == null &&
                                            NumberPad.Instance != null && !NumberPad.Instance.IsOpen;

        public override void Interact(PlayerInteractor interactor)
        {
            if (!CanInteract) return;
            _user = interactor;
            interactor.Locked = true;
            if (interactor.Move != null) interactor.Move.CanMove = false;
            if (AudioHub.Instance != null) AudioHub.Instance.PlayAt(ProcAudio.KeyPress, transform.position, 0.5f, 0.8f);
            NumberPad.Instance.Open(title, code.Length, entry => entry == code, OnSolved, Release);
        }

        private void Release()
        {
            if (_user == null) return;
            _user.Locked = false;
            if (_user.Move != null) _user.Move.CanMove = true;
            _user = null;
        }

        internal void OnSolved()
        {
            _solved = true;
            StoryFlags.Raise(solvedFlag);
            NoiseBus.Emit(transform.position, 3f);
            onSolved.Invoke();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (_user != null && NumberPad.Instance != null && NumberPad.Instance.IsOpen) NumberPad.Instance.Close();
            Release();
        }
    }
}
