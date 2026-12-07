using System;
using System.Collections;
using Hyunwoo._Scripts.RenderObjects;
using Hyunwoo.ClaudeGame;
using Hyunwoo.Raycasting2D.Scripts;
using Hyunwoo.UI;
using Jun.Display;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Jun.Enemies
{
    [DefaultExecutionOrder(-10), RequireComponent(typeof(AudioSource))]
    public class MonsterCapture : MonoBehaviour
    {
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private LayerMask walls;
        [SerializeField] private Animator hand;
        [SerializeField] private Animator face;
        [SerializeField] private Image monitor;
        [SerializeField] private AudioClip gripSound;
        [SerializeField] private AudioClip shriekSound;
        [Header("얼굴 (2026-12-07 늘림)")]
        [Tooltip("얼굴이 달려드는 속도. 1이면 원래 빠르기(0.24초), 낮을수록 천천히 다가온다")]
        [SerializeField, Range(0.4f, 1f)] private float faceSpeed = 0.8f;
        [Tooltip("다 다가온 얼굴이 화면을 가득 채운 채 떨며 머무는 시간(초). 0이면 원래처럼 곧바로 지직거림으로 넘어간다")]
        [SerializeField, Min(0f)] private float faceHold = 0.55f;
        [Tooltip("머무는 동안 얼굴이 떨리는 폭(UI 픽셀)")]
        [SerializeField, Min(0f)] private float faceShake = 5f;

        public bool Capturing { get; private set; }
        public event Action Respawned;

        private MonsterFSM monster;
        private AudioSource sound;
        private AudioSource staticSource;
        private RawImage screen;
        private Image backdrop;
        private HeartbeatTrace trace;
        private RaycastSprite2D billboard;
        private EventSystem input;
        private Material originalMonitor, originalScreen, crt, snow;
        private Pose spawn;
        private bool touched, wasPaused, hudWasHidden, billboardWasOn;
        private float heading, turnBy, timeScale, staticStart, faceDoneAt = -1f, faceAnimSpeed = 1f;
        private RectTransform faceRect;
        private Vector2 faceHome;
        private Vector3 faceScale = Vector3.one;

        private void Awake()
        {
            monster = GetComponent<MonsterFSM>();
            sound = GetComponent<AudioSource>();
            sound.ignoreListenerPause = true;

            staticSource = new GameObject("Capture Static").AddComponent<AudioSource>();
            staticSource.transform.SetParent(transform, false);
            staticSource.playOnAwake = false;
            staticSource.spatialBlend = 0f;
            staticSource.ignoreListenerPause = true;
            staticSource.volume = 0.9f;

            screen = hand.GetComponentInParent<RawImage>(true);
            backdrop = face.GetComponentInParent<Image>(true);
            trace = monitor.GetComponentInParent<Canvas>().GetComponentInChildren<HeartbeatTrace>(true);
            billboard = GetComponentInChildren<RaycastSprite2D>(true);
            spawn = new Pose(interactor.transform.position, interactor.transform.rotation);
            originalScreen = screen.material;
            crt = new Material(monitor.material);
            snow = new Material(originalScreen);
        }

        private void Update()
        {
            if (Capturing) return;

            Vector2 player = interactor.Body.position;
            Vector2 enemy = transform.position;
            if (Vector2.Distance(player, enemy) > 0.42f)
            {
                touched = false;
                return;
            }

            if (touched || !CanCatch() || Physics2D.Linecast(player, enemy, walls)) return;
            Catch();
        }

        private bool CanCatch()
        {
            if (VentCrawler.Inside || interactor.Locked || interactor.Hiding.IsHidden || Time.timeScale <= 0f) return false;
            if (!interactor.Move.isActiveAndEnabled || !interactor.Move.CanMove) return false;
            if (!monster.isActiveAndEnabled) return true;
            return monster.CurrentState == MonsterFSM.State.Chase && !monster.Staring;
        }

        private void Catch()
        {
            Capturing = true;
            touched = true;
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

            Vector2 toMonster = (Vector2)transform.position - interactor.Body.position;
            Vector2 forward = Quaternion.Euler(0f, 0f, heading) * Vector2.up;
            float bearing = toMonster.sqrMagnitude > 0.0001f ? Vector2.SignedAngle(forward, toMonster) : 180f;

            if (Mathf.Abs(bearing) <= 60f)
            {
                Turn(heading + bearing);
                StartFace();
                return;
            }

            turnBy = bearing;
            Play(hand, gripSound);
        }

        private void LateUpdate()
        {
            if (!Capturing) return;
            if (hand.gameObject.activeSelf) UpdateGrab();
            else if (face.gameObject.activeSelf) UpdateFace();
            else if (screen.enabled) UpdateStatic();
        }

        private void UpdateGrab()
        {
            float progress = hand.GetCurrentAnimatorStateInfo(0).normalizedTime;
            float turn = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.4f, 0.8f, progress));
            Turn(heading + turnBy * turn);
            if (AudioHub.Instance) AudioHub.Instance.SetAmbience(1f - 0.94f * turn);
            if (progress < 1f) return;

            hand.gameObject.SetActive(false);
            StartFace();
        }

        private void StartFace()
        {
            if (AudioHub.Instance) AudioHub.Instance.SetAmbience(0.06f);
            if (billboard) billboard.enabled = false;
            backdrop.enabled = true;
            AudioListener.pause = true;
            Play(face, shriekSound);
            faceDoneAt = -1f;
            faceRect = face.transform as RectTransform;
            if (faceRect)
            {
                faceHome = faceRect.anchoredPosition;
                faceScale = faceRect.localScale;
            }
            faceAnimSpeed = face.speed;
            face.speed = faceAnimSpeed * faceSpeed;

            LeftViewSignal signal = FindFirstObjectByType<LeftViewSignal>();
            if (signal) signal.TrackFace(face);
        }

        private void UpdateFace()
        {
            float progress = face.GetCurrentAnimatorStateInfo(0).normalizedTime;
            crt.SetFloat("_EmergencyAmount", Mathf.Lerp(originalMonitor.GetFloat("_EmergencyAmount"), 1f, progress / 0.47f));
            if (progress < 1f) return;

            // 다 다가온 얼굴이 화면을 채운 채 잠깐 머문다. 떨면서 아주 조금 더 다가온다.
            if (faceDoneAt < 0f) faceDoneAt = Time.unscaledTime;
            float held = Time.unscaledTime - faceDoneAt;
            if (held < faceHold)
            {
                if (faceRect)
                {
                    float k = held / faceHold;
                    float shake = faceShake * (0.6f + 0.4f * k);
                    faceRect.anchoredPosition = faceHome + new Vector2(UnityEngine.Random.Range(-shake, shake), UnityEngine.Random.Range(-shake, shake));
                    faceRect.localScale = faceScale * (1f + 0.06f * k);
                }
                return;
            }
            RestoreFace();

            face.gameObject.SetActive(false);
            backdrop.enabled = false;
            sound.Stop();
            staticSource.clip = ProcAudio.TvStatic;
            staticSource.Play();
            staticStart = Time.unscaledTime;
            snow.SetFloat("_SnowFrame", 0f);
            screen.enabled = true;
            StartCoroutine(Respawn());
        }

        private void UpdateStatic()
        {
            float elapsed = Time.unscaledTime - staticStart;
            snow.SetFloat("_SnowFrame", (int)(elapsed * 24f));
            trace.Flatline(1f - Mathf.SmoothStep(0f, 1f, elapsed / 1.15f));
        }

        private IEnumerator Respawn()
        {
            yield return new WaitForSecondsRealtime(1.15f);
            yield return Fade(0f, 1f, 0.35f);
            MoveToCheckpoint();
            Respawned?.Invoke();
            RestoreEffects();
            yield return Fade(1f, 0f, 3f);
            ReleasePlayer();
        }

        private IEnumerator Fade(float from, float to, float seconds)
        {
            HudOverlay hud = HudOverlay.Instance;
            if (!hud) yield break;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                hud.SetFade(Mathf.SmoothStep(from, to, t / seconds));
                yield return null;
            }
            hud.SetFade(to);
        }

        private void RestoreFace()
        {
            if (faceRect)
            {
                faceRect.anchoredPosition = faceHome;
                faceRect.localScale = faceScale;
            }
            if (face) face.speed = faceAnimSpeed;
            faceDoneAt = -1f;
        }

        private void Turn(float angle)
        {
            interactor.Body.rotation = angle;
            interactor.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        private void Play(Animator animation, AudioClip clip)
        {
            animation.gameObject.SetActive(true);
            sound.clip = clip;
            sound.Play();
        }

        private void SetInput(bool allow)
        {
            if (input) input.enabled = allow;
            interactor.Locked = !allow;
            if (interactor.Move) interactor.Move.CanMove = allow;
            if (HudOverlay.Instance) HudOverlay.Instance.Suppressed = !allow || hudWasHidden;
        }

        private void MoveToCheckpoint()
        {
            IntroDirector director = StoryDirectorBase.Current as IntroDirector;
            Transform point = director ? director.Checkpoint : null;
            Pose pose = point ? new Pose(point.position, point.rotation) : spawn;

            Rigidbody2D body = interactor.Body;
            body.position = pose.position;
            body.rotation = pose.rotation.eulerAngles.z;
            body.transform.SetPositionAndRotation(pose.position, pose.rotation);
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
            Physics2D.SyncTransforms();
        }

        private void ReleasePlayer()
        {
            Capturing = false;
            Time.timeScale = timeScale;
            SetInput(true);
        }

        private void RestoreEffects()
        {
            AudioListener.pause = wasPaused;
            if (AudioHub.Instance) AudioHub.Instance.SetAmbience(1f);
            if (sound) sound.Stop();
            if (staticSource) staticSource.Stop();
            if (hand) hand.gameObject.SetActive(false);
            if (faceRect) RestoreFace();
            if (face) face.gameObject.SetActive(false);
            if (backdrop) backdrop.enabled = false;
            if (screen)
            {
                screen.enabled = false;
                screen.material = originalScreen;
            }
            if (monitor) monitor.material = originalMonitor;
            if (billboard) billboard.enabled = billboardWasOn;
            if (trace) trace.EndFlatline();
        }

        private void OnDisable()
        {
            if (Capturing)
            {
                StopAllCoroutines();
                if (HudOverlay.Instance) HudOverlay.Instance.SetFade(0f);
                RestoreEffects();
                ReleasePlayer();
            }
            touched = false;
        }

        private void OnDestroy()
        {
            if (crt) Destroy(crt);
            if (snow) Destroy(snow);
        }
    }
}
