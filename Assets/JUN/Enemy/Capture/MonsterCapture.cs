using System.Collections;
using Hyunwoo._Scripts.RenderObjects;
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

        [Header("짧은 비명 (선택)")]
        [SerializeField, Tooltip("켜면 얼굴이 덮칠 때 길게 포효하지 않고 짧고 크게 비명을 지른 뒤, 얼굴이 닿자마자 화면이 지지직거리며 끊긴다. " +
                                 "꺼 두면 예전과 같다. RealHyunzun_Main의 빌더가 켠다.")]
        private bool quickScare;
        [SerializeField, Tooltip("비우면 합성한 비명 (ProcAudio.CaptureShriek)")] private AudioClip shriekSound;
        [SerializeField, Tooltip("비우면 합성한 지지직 소리 (ProcAudio.TvStatic)")] private AudioClip staticSound;
        [SerializeField, Range(0f, 1f)] private float shriekVolume = 1f;
        [SerializeField, Range(0f, 1f)] private float staticVolume = .9f;
        [SerializeField, Min(.2f), Tooltip("화면이 지지직거린 뒤 검게 꺼지기까지 (초)")] private float staticSeconds = 1.15f;
        [SerializeField, Range(0f, 1f), Tooltip("화면이 지지직거리기 시작한 뒤에도 비명이 잡음에 묻혀 이 크기로 이어지다가, 화면이 꺼질 때까지 잦아든다. " +
                                               "녹음한 비명은 얼굴이 닿는 순간 뚝 끊으면 조각처럼 들린다. 0이면 그 순간 끊는다.")]
        private float shriekUnderStatic = .55f;

        [Header("덮친 방향 (선택)")]
        [SerializeField, Tooltip("켜면 잡힌 순간 괴물이 플레이어 앞쪽(frontAngle 안)에 있을 때 손 장면 없이 바로 얼굴이 덮친다. " +
                                 "뒤나 옆에서 잡혔을 때만 손에 붙들려 괴물 쪽으로 돌아선다 (늘 180°가 아니라 괴물이 있는 쪽으로). " +
                                 "꺼 두면 예전과 같다. JUN RealHyunzun_Main은 빌더 메뉴 '메인 홀·포스터 손보기'가 켠다.")]
        private bool faceFromFront;
        [SerializeField, Range(10f, 120f), Tooltip("플레이어가 보는 방향에서 이 각도 안에 괴물이 있으면 '앞에서 왔다'로 친다")]
        private float frontAngle = 60f;

        private AudioSource staticSource;
        private float turnBy = 180f;
        private float soundVolume = 1f;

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
            soundVolume = sound.volume;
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

            // 플레이어 앞(transform.up)에서 괴물까지의 각도. +면 왼쪽.
            Vector2 toMonster = (Vector2)transform.position - interactor.Body.position;
            Vector2 forward = Quaternion.Euler(0f, 0f, heading) * Vector2.up;
            float bearing = toMonster.sqrMagnitude > .0001f ? Vector2.SignedAngle(forward, toMonster) : 180f;
            turnBy = 180f;
            if (faceFromFront)
            {
                if (Mathf.Abs(bearing) <= frontAngle)
                {
                    // 앞에서 덮쳤다: 손 없이 바로 괴물 쪽을 정면으로 보고 얼굴 장면으로.
                    Face(heading + bearing);
                    StartFace();
                    return true;
                }
                turnBy = bearing;
            }
            Play(hand, gripSound);
            return true;
        }

        private void Face(float angle)
        {
            interactor.Body.rotation = angle;
            interactor.transform.rotation = Quaternion.Euler(0f, 0f, angle);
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
            if (hand.gameObject.activeSelf) UpdateGrab();
            else if (face.gameObject.activeSelf) UpdateFace();
            else if (screen.enabled && Time.unscaledTimeAsDouble >= snowStarts) UpdateStatic();
        }

        private void UpdateGrab()
        {
            float progress = hand.GetCurrentAnimatorStateInfo(0).normalizedTime;
            float turn = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.4f, .8f, progress));
            Face(heading + turnBy * turn);
            if (AudioHub.Instance) AudioHub.Instance.SetAmbience(1f - .94f * turn);
            if (progress < 1f) return;

            hand.gameObject.SetActive(false);
            StartFace();
        }

        private void StartFace()
        {
            if (AudioHub.Instance) AudioHub.Instance.SetAmbience(.06f);
            if (billboard) billboard.enabled = false;
            backdrop.enabled = true;
            AudioListener.pause = true;
            Play(face, quickScare ? Shriek : roarSound);
            if (quickScare) sound.volume = soundVolume * shriekVolume;
            var signal = FindFirstObjectByType<LeftViewSignal>();
            if (signal) signal.TrackFace(face);
        }

        private void UpdateFace()
        {
            const float impact = .47f;
            float progress = face.GetCurrentAnimatorStateInfo(0).normalizedTime;
            crt.SetFloat(Emergency, Mathf.Lerp(originalMonitor.GetFloat(Emergency), 1f, progress / impact));
            if (!quickScare && progress >= impact)
                lastBeat.Show(1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(impact, .94f, progress)));
            if (progress < 1f) return;

            face.gameObject.SetActive(false);
            backdrop.enabled = false;
            if (quickScare) StartStatic();
            else
            {
                snowStarts = double.PositiveInfinity;
                snow.SetFloat(SnowFrame, -1f);
            }
            screen.enabled = true;
            StartCoroutine(Respawn());
        }

        private void UpdateStatic()
        {
            double elapsed = Time.unscaledTimeAsDouble - snowStarts;
            snow.SetFloat(SnowFrame, (int)(elapsed * 24.0));
            if (!quickScare) return;

            float gone = Mathf.SmoothStep(0f, 1f, (float)(elapsed / staticSeconds));
            if (lastBeat) lastBeat.Show(1f - gone);
            if (sound.isPlaying) sound.volume = soundVolume * shriekVolume * shriekUnderStatic * (1f - gone);
        }

        private AudioClip Shriek => shriekSound ? shriekSound : ProcAudio.CaptureShriek;

        private void StartStatic()
        {
            if (shriekUnderStatic > 0f) sound.volume = soundVolume * shriekVolume * shriekUnderStatic;
            else
            {
                sound.Stop();
                sound.volume = soundVolume;
            }
            if (!staticSource)
            {
                var go = new GameObject("Capture Static");
                go.transform.SetParent(transform, false);
                staticSource = go.AddComponent<AudioSource>();
                staticSource.playOnAwake = false;
                staticSource.spatialBlend = 0f;
                staticSource.ignoreListenerPause = true;
            }
            staticSource.clip = staticSound ? staticSound : ProcAudio.TvStatic;
            staticSource.volume = staticVolume;
            staticSource.Play();
            snowStarts = Time.unscaledTimeAsDouble;
            snow.SetFloat(SnowFrame, 0f);
        }

        private IEnumerator Respawn()
        {
            if (quickScare)
            {
                yield return new WaitForSecondsRealtime(staticSeconds);
                yield return Fade(0f, 1f, .35f);
            }
            else
            {
                yield return new WaitForSecondsRealtime(.32f);
                snowStarts = Time.unscaledTimeAsDouble;
                yield return new WaitForSecondsRealtime(1f);
                yield return Fade(0f, 1f, .7f);
            }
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
            if (sound)
            {
                sound.Stop();
                sound.volume = soundVolume;
            }
            if (staticSource) staticSource.Stop();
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

