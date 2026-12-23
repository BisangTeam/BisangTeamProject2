using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace Hyunwoo.ClaudeGame
{
    // 2구역 끝 전용 엘리베이터. 증축 관제실의 원격 개방 장치가 Call()을 부르면 B2에서 올라오기 시작한다.
    //  · 문 위 층 표시가 B2 → B1 → 1로 바뀌고, 승강로에서 모터 소리가 난다. 도착하면 종이 울리고 문(StoryGate)이 열린다.
    //  · 올라오는 동안이 첫 추격이 들어갈 자리다. 추격은 여기서 만들지 않는다. onCalled·onArrived에 이어 붙인다.
    //  · 안의 조작판(B2)은 3구역(지하 연구시설)을 지을 때 잇는다. 지금은 눌러도 반응하지 않는다.
    public sealed class ElevatorArrival : MonoBehaviour
    {
        [Tooltip("문 위 층 표시 (0 = B2, 1 = B1, 2 = 1층)")]
        [SerializeField] private ConsoleScreen indicator;
        [Tooltip("홀 벽의 호출 화면 (0 = 대기, 1 = 올라오는 중)")]
        [SerializeField] private ConsoleScreen callScreen;
        [SerializeField] private StoryGate door;
        [Tooltip("층 하나를 올라오는 데 걸리는 시간 (초)")]
        [SerializeField, Min(1f)] private float secondsPerFloor = 16f;
        [Tooltip("승강로 모터 소리 (반복)")]
        [SerializeField] private AudioSource motor;
        [Tooltip("올라오는 동안 켜지는 경광등")]
        [SerializeField] private GameObject[] alarmLights;
        [SerializeField] private UnityEvent onCalled = new();
        [SerializeField] private UnityEvent onArrived = new();

        public bool Called { get; private set; }
        public bool Arrived { get; private set; }

        private void Start()
        {
            if (indicator != null) indicator.Show(0);
            if (callScreen != null) callScreen.Show(0);
            SetAlarm(false);
            if (motor != null)
            {
                motor.clip = ProcAudio.Rumble;
                motor.loop = true;
                motor.playOnAwake = false;
            }
        }

        public void Call()
        {
            if (Called) return;
            Called = true;
            StartCoroutine(Rise());
        }

        private IEnumerator Rise()
        {
            if (callScreen != null) callScreen.Show(1);
            SetAlarm(true);
            onCalled.Invoke();
            yield return new WaitForSeconds(1.2f);
            if (motor != null)
            {
                motor.volume = 0f;
                motor.Play();
            }
            for (int floor = 1; floor <= 2; floor++)
            {
                float t = 0f;
                while (t < secondsPerFloor)
                {
                    t += Time.deltaTime;
                    // 가까워질수록 모터 소리가 커진다.
                    if (motor != null) motor.volume = Mathf.Lerp(0.25f, 0.7f, ((floor - 1) * secondsPerFloor + t) / (2f * secondsPerFloor));
                    yield return null;
                }
                if (indicator != null) indicator.Show(floor);
                if (AudioHub.Instance != null) AudioHub.Instance.PlayAt(ProcAudio.Beep, transform.position, 0.5f, 0.8f, 16f);
            }
            if (motor != null) motor.Stop();
            if (AudioHub.Instance != null) AudioHub.Instance.PlayAt(ProcAudio.Accept, transform.position, 0.8f, 0.7f, 20f);
            NoiseBus.Emit(transform.position, 8f);
            yield return new WaitForSeconds(0.8f);
            Arrived = true;
            SetAlarm(false);
            if (door != null) door.Unlock(true);
            onArrived.Invoke();
        }

        private void SetAlarm(bool on)
        {
            if (alarmLights == null) return;
            foreach (GameObject go in alarmLights)
                if (go != null) go.SetActive(on);
        }
    }
}
