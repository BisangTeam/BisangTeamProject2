using System.Collections;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 아무도 누르지 않았는데 혼자 출력을 시작하는 프린터. 1회 구역 트리거(StoryCue)의 onTriggered에 Print()를 걸어 둔다.
    // 램프가 켜지고 롤러가 돌면서 배출구 안에 숨어 있던 종이가 한 줄씩 끊겨 나온다. 다 나오면 종이는 트레이에 남고,
    // 그때부터 F로 읽을 수 있다 (같은 오브젝트의 RecordPickup을 켠다). 처음 읽으면 다시 읽기 목록에도 들어간다.
    // 한 번만 출력한다. 출력하는 동안 07이 들을 수 있는 소리를 낸다.
    public sealed class SelfPrinter : MonoBehaviour
    {
        [Header("본체")]
        [Tooltip("프린터 앞면 상자. 출력하는 동안 앞면 그림을 '작동 중' 그림으로 바꾼다")]
        [SerializeField] private RaycastBox2D body;
        [SerializeField] private Texture2D idleFront;
        [SerializeField] private Texture2D busyFront;
        [Tooltip("출력하는 동안 켜는 작은 빛")]
        [SerializeField] private GameObject lamp;

        [Header("종이")]
        [Tooltip("배출구에서 나오는 얇은 종이 상자. 처음에는 꺼 둔다")]
        [SerializeField] private RaycastBox2D paper;
        [Tooltip("다 나온 종이를 읽게 해 주는 기록물. 출력이 끝나야 켜진다")]
        [SerializeField] private RecordPickup record;
        [Tooltip("종이가 배출구에서 다 나왔을 때의 길이 (유닛)")]
        [SerializeField, Min(0.01f)] private float paperLength = 0.14f;

        [Header("시간과 소리")]
        [Tooltip("램프가 켜지고 종이가 나오기 시작할 때까지(초)")]
        [SerializeField, Min(0f)] private float warmUpSeconds = 1.4f;
        [Tooltip("종이가 끝까지 나오는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.5f)] private float printSeconds = 6f;
        [Tooltip("롤러 소리. 비우면 합성한 소리를 쓴다")]
        [SerializeField] private AudioClip rollerSound;
        [SerializeField, Range(0f, 1.5f)] private float rollerVolume = 0.6f;
        [Tooltip("출력하는 동안 07이 듣는 반경 (유닛)")]
        [SerializeField, Min(0f)] private float noise = 3f;

        private AudioSource _roller;
        private Vector3 _paperStart;
        private bool _started;

        public bool Printed { get; private set; }

        private void Awake()
        {
            _roller = gameObject.AddComponent<AudioSource>();
            _roller.playOnAwake = false;
            _roller.loop = true;
            _roller.spatialBlend = 1f;
            _roller.rolloffMode = AudioRolloffMode.Linear;
            _roller.minDistance = 1f;
            _roller.maxDistance = 11f;
            _roller.dopplerLevel = 0f;
            if (lamp != null) lamp.SetActive(false);
            if (record != null) record.enabled = false;
            if (paper != null)
            {
                _paperStart = paper.transform.localPosition;
                paper.gameObject.SetActive(false);
            }
        }

        // 트리거에서 부른다. 두 번째부터는 아무 일도 없다.
        public void Print()
        {
            if (_started || !isActiveAndEnabled) return;
            _started = true;
            StartCoroutine(PrintRoutine());
        }

        private IEnumerator PrintRoutine()
        {
            Vector2 at = transform.position;
            // 대기 상태에서 깨어난다: 딸깍, 램프, 모터가 한 번 헛돈다.
            Play(ProcAudio.Clunk, 0.4f, 1.7f);
            SetBusy(true);
            yield return new WaitForSeconds(0.25f);
            _roller.clip = rollerSound != null ? rollerSound : ProcAudio.PrinterRun;
            _roller.volume = rollerVolume * 0.6f;
            _roller.pitch = 0.8f;
            _roller.Play();
            NoiseBus.Emit(at, noise);
            yield return new WaitForSeconds(Mathf.Max(0f, warmUpSeconds - 0.25f));

            // 종이가 한 줄씩 끊겨 나온다.
            _roller.volume = rollerVolume;
            _roller.pitch = 1f;
            if (paper != null) paper.gameObject.SetActive(true);
            float t = 0f, nextNoise = 0f;
            while (t < printSeconds)
            {
                t += Time.deltaTime;
                float lines = Mathf.Floor(t / printSeconds * 28f) / 28f;
                float wobble = Mathf.Sin(t * 37f) * 0.08f / 28f;
                SetPaper(Mathf.Clamp01(lines + wobble) * 0.92f);
                if (t >= nextNoise)
                {
                    nextNoise = t + 1.2f;
                    NoiseBus.Emit(at, noise);
                }
                yield return null;
            }

            // 마지막에 종이가 툭 밀려 나와 트레이에 눕는다.
            _roller.Stop();
            Play(ProcAudio.DrawerSlide, 0.35f, 1.8f);
            for (float e = 0f; e < 0.18f; e += Time.deltaTime)
            {
                SetPaper(Mathf.Lerp(0.92f, 1f, e / 0.18f));
                yield return null;
            }
            SetPaper(1f);
            yield return new WaitForSeconds(0.35f);
            Play(ProcAudio.Clunk, 0.25f, 1.9f);
            SetBusy(false);
            Printed = true;
            if (record != null) record.enabled = true;
        }

        // 0이면 배출구 안, 1이면 다 나온 종이. 종이 폭은 그대로 두고 밖으로 나온 길이만 보인다.
        private void SetPaper(float amount)
        {
            if (paper == null) return;
            float length = Mathf.Max(0.002f, paperLength * amount);
            Vector2 size = paper.Size;
            paper.Configure(new Vector2(size.x, length), paper.Elevation, paper.Height, paper.FallbackColor, paper.FrontTexture, paper.BackTexture,
                paper.SideTexture, paper.TopTexture, paper.DrawTop);
            // 종이 상자의 뒤끝은 배출구에 붙어 있다. +up 쪽(프린터 앞)으로 자란다.
            paper.transform.localPosition = _paperStart + paper.transform.localRotation * new Vector3(0f, (length - paperLength) * 0.5f, 0f);
        }

        private void SetBusy(bool busy)
        {
            if (lamp != null) lamp.SetActive(busy);
            Texture2D look = busy ? busyFront : idleFront;
            if (body == null || look == null) return;
            body.Configure(body.Size, body.Elevation, body.Height, body.FallbackColor, look, body.BackTexture, body.SideTexture, body.TopTexture,
                body.DrawTop);
        }

        private void Play(AudioClip clip, float volume, float pitch)
        {
            if (AudioHub.Instance != null) AudioHub.Instance.PlayAt(clip, transform.position, volume, pitch, 10f);
        }
    }
}
