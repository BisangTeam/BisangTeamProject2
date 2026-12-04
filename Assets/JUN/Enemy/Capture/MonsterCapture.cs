using System.Collections;
using Hyunwoo.ClaudeGame;
using Hyunwoo.Raycasting2D.Scripts;
using Jun.Display;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Jun.Enemies
{
    [DefaultExecutionOrder(-10), RequireComponent(typeof(AudioSource))]
    public sealed class MonsterCapture : MonoBehaviour
    {
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private LayerMask walls;
        [SerializeField, Min(.05f)] private float reach = .42f;
        [SerializeField] private Animator hand, face;
        [SerializeField] private Image monitor;
        [SerializeField] private AudioClip gripSound, roarSound;

        private static readonly int Emergency = Shader.PropertyToID("_EmergencyAmount");
        private static readonly int SnowFrame = Shader.PropertyToID("_SnowFrame");
        private RawImage screen;
        private Image backdrop;
        private CaptureHeartbeatTrace lastBeat;
        private TemporaryMonsterAI movement;
        private AudioSource sound;
        private RaycastSprite2D billboard;
        private EventSystem input;
        private Material originalMonitor, originalScreen, crt, snow;
        private Pose spawn;
        private bool captured, playedForContact, wasPaused, hudWasHidden, billboardWasOn;
        private float heading, timeScale;
        private double snowStarts;

        // 선택 사항. 잡힌 장면이 도는 중인지, 그리고 화면이 검고 플레이어를 체크포인트로 옮긴 직후를 다른 스크립트가 알 수 있게 한다.
        // RealHyunzun_Main의 HospitalFlow가 이때 괴물을 멀리 옮긴다.
        public bool Capturing => captured;
        public event System.Action Respawned;

        private void Awake()
        {
            movement = GetComponent<TemporaryMonsterAI>();
            screen = hand.GetComponentInParent<RawImage>(true);
            backdrop = face.GetComponentInParent<Image>(true);
            lastBeat = monitor.GetComponentInParent<Canvas>().GetComponentInChildren<CaptureHeartbeatTrace>(true);
            billboard = GetComponentInChildren<RaycastSprite2D>(true);
            sound = GetComponent<AudioSource>();
            sound.ignoreListenerPause = true;
            spawn = new Pose(interactor.transform.position, interactor.transform.rotation);
            originalScreen = screen.material;
            crt = new Material(monitor.material);
            snow = new Material(originalScreen);
        }

        private void Update()
        {
            if (captured) return;
            Vector2 player = interactor.Body.position, enemy = transform.position;
            if ((player - enemy).sqrMagnitude > reach * reach) playedForContact = false;
            else if (!playedForContact && (!movement || !movement.isActiveAndEnabled ||
                movement.CurrentState == TemporaryMonsterAI.State.Chase) && !Physics2D.Linecast(player, enemy, walls))
                TryCapture();
        }

        public bool TryCapture()
        {
            if (VentCrawler.Inside) return false;
            if (!isActiveAndEnabled || captured || playedForContact || !interactor.Move.isActiveAndEnabled ||
                !interactor.Move.CanMove || interactor.Locked || interactor.Hiding.IsHidden || Time.timeScale <= 0f) return false;

            captured = playedForContact = true;
            heading = interactor.Body.rotation;
            timeScale = Time.timeScale;
            wasPaused = AudioListener.pause;
            input = EventSystem.current;
            hudWasHidden = HudOverlay.Instance && HudOverlay.Instance.Suppressed;
            billboardWasOn = billboard && billboard.enabled;
            SetInput(false);
            Time.timeScale = 0f;
            originalMonitor = monitor.material;
            crt.CopyPropertiesFromMaterial(originalMonitor);
            monitor.material = crt;
            screen.material = snow;
            Play(hand, gripSound);
            return true;
        }

        private void SetInput(bool allow)
        {
            if (input) input.enabled = allow;
            if (interactor)
            {
                interactor.Locked = !allow;
                if (interactor.Move) interactor.Move.CanMove = allow;
            }
            if (HudOverlay.Instance) HudOverlay.Instance.Suppressed = !allow || hudWasHidden;
        }

        private void Play(Animator animation, AudioClip clip)
        {
            animation.gameObject.SetActive(true);
            sound.clip = clip;
            sound.Play();
        }

        private void LateUpdate()
        {
            if (!captured) return;
            if (hand.gameObject.activeSelf)
            {
                float progress = hand.GetCurrentAnimatorStateInfo(0).normalizedTime;
                float turn = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.4f, .8f, progress));
                float angle = heading + 180f * turn;
                interactor.Body.rotation = angle;
                interactor.transform.rotation = Quaternion.Euler(0, 0, angle);
                if (AudioHub.Instance) AudioHub.Instance.SetAmbience(1f - .94f * turn);
                if (progress < 1f) return;
                hand.gameObject.SetActive(false);
                if (billboard) billboard.enabled = false;
                backdrop.enabled = true;
                AudioListener.pause = true;
                Play(face, roarSound);
                var signal = FindFirstObjectByType<LeftViewSignal>();
                if (signal) signal.TrackFace(face);
            }
            else if (face.gameObject.activeSelf)
            {
                const float impact = .47f;
                float progress = face.GetCurrentAnimatorStateInfo(0).normalizedTime;
                crt.SetFloat(Emergency, Mathf.Lerp(originalMonitor.GetFloat(Emergency), 1f, progress / impact));
                if (progress >= impact)
                    lastBeat.Show(1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(impact, .94f, progress)));
                if (progress < 1f) return;
                face.gameObject.SetActive(false);
                backdrop.enabled = false;
                snowStarts = double.PositiveInfinity;
                snow.SetFloat(SnowFrame, -1f);
                screen.enabled = true;
                StartCoroutine(Respawn());
            }
            else if (screen.enabled && Time.unscaledTimeAsDouble >= snowStarts)
            {
                snow.SetFloat(SnowFrame, (int)((Time.unscaledTimeAsDouble - snowStarts) * 24.0));
            }
        }

        private IEnumerator Respawn()
        {
            yield return new WaitForSecondsRealtime(.32f);
            snowStarts = Time.unscaledTimeAsDouble;
            yield return new WaitForSecondsRealtime(1f);
            yield return Fade(0f, 1f, .7f);
            MoveToCheckpoint();
            Respawned?.Invoke();
            RestoreEffects();
            yield return Fade(1f, 0f, 3f);
            ReleasePlayer();
        }

        private static IEnumerator Fade(float from, float to, float seconds)
        {
            var hud = HudOverlay.Instance;
            if (!hud) yield break;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                hud.SetFade(Mathf.SmoothStep(from, to, t / seconds));
                yield return null;
            }
            hud.SetFade(to);
        }

        private void MoveToCheckpoint()
        {
            var director = StoryDirectorBase.Current as IntroDirector;
            var point = director ? director.Checkpoint : null;
            var pose = point ? new Pose(point.position, point.rotation) : spawn;
            var body = interactor.Body;
            body.position = pose.position;
            body.rotation = pose.rotation.eulerAngles.z;
            body.transform.SetPositionAndRotation(pose.position, pose.rotation);
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
            Physics2D.SyncTransforms();
        }

        private void ReleasePlayer()
        {
            captured = false;
            Time.timeScale = timeScale;
            SetInput(true);
        }

        private void RestoreEffects()
        {
            AudioListener.pause = wasPaused;
            if (AudioHub.Instance) AudioHub.Instance.SetAmbience(1f);
            if (sound) sound.Stop();
            if (hand) hand.gameObject.SetActive(false);
            if (face) face.gameObject.SetActive(false);
            if (backdrop) backdrop.enabled = false;
            if (screen)
            {
                screen.enabled = false;
                screen.material = originalScreen;
            }
            if (monitor) monitor.material = originalMonitor;
            if (billboard) billboard.enabled = billboardWasOn;
            if (lastBeat) lastBeat.Restore();
        }

        private void OnDisable()
        {
            if (captured)
            {
                StopAllCoroutines();
                if (HudOverlay.Instance) HudOverlay.Instance.SetFade(0f);
                RestoreEffects();
                ReleasePlayer();
            }
            playedForContact = false;
        }

        private void OnDestroy()
        {
            if (crt) Destroy(crt);
            if (snow) Destroy(snow);
        }
    }
}

