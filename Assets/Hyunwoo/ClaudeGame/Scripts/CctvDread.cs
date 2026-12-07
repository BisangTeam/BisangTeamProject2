using System.Collections;
using Hyunwoo._Scripts.Gameplay;
using Hyunwoo._Scripts.Lighting;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 관리실 CCTV가 끊긴 뒤 (IntroDirector.UnlockEvent 끝에서 부른다. 이 컴포넌트가 없으면 예전 그대로 끝난다).
    // 플레이어가 방금 기어 온 덕트(탈의실 → 복도 위 → 관리실 북쪽 벽 구멍) 안에서 무언가가 관리실 쪽으로 온다.
    //  1. NO SIGNAL. 방 울림이 줄고, 덕트 속에서 기는 소리가 복도 위에서 관리실 벽 쪽으로 한 칸씩 다가온다.
    //  2. 소리가 멎는다. 아무 소리도 없다.
    //  3. 꺼졌던 CAM 04가 삑 하고 다시 들어온다. 화면은 복도가 아니라 이 관리실이다. 바닥 높이, 환풍구 구멍 안에서 찍은 그림.
    //     뜯겨 간 카메라가 지금 등 뒤 구멍 속에 있다. 화면은 손에 든 것처럼 조금씩 흔들린다.
    //     기다리는 동안 심장이 빨라지고, 얼굴이 한 번 스치고, 긴 손가락이 화면 왼쪽 가장자리를 넘어온다 (ScreenBreak).
    //  4. 플레이어가 구멍을 돌아보는 순간 안쪽에서 덮개를 쾅 닫는다. 화면 전체가 유리처럼 깨지고 그 틈으로 얼굴이 튀어나온다.
    //     방 불이 나갔다 들어오고, 모니터는 다시 끊기고, 화면에는 금과 피 묻은 손가락 자국이 남는다.
    //     돌아보지 않으면 구멍에서 똑똑 두드린다. 그래도 안 보면 결국 닫는다.
    //  5. 긁는 소리가 덕트 속으로 멀어진다. 맵 안의 07은 끝까지 나오지 않는다. 화면을 뚫고 나오는 얼굴은 JUN의 Monster3 그림이다.
    public sealed class CctvDread : MonoBehaviour
    {
        [Header("모니터")]
        [SerializeField] private RaycastBox2D monitor;
        [SerializeField] private GameObject monitorGlow;
        [Tooltip("환풍구 구멍 안에서 찍은 관리실 (두 장을 번갈아 보여 손에 든 것처럼 흔든다)")]
        [SerializeField] private Texture2D[] ventFeed;
        [SerializeField] private Texture2D staticFeed;
        [SerializeField] private Texture2D noSignalFeed;

        [Header("덕트")]
        [SerializeField] private VentMouth mouth;
        [Tooltip("기는 소리가 지나가는 덕트 속 점들 (복도 위에서 관리실 벽 쪽으로)")]
        [SerializeField] private Vector2[] ductPath;
        [SerializeField] private RaycastLight2D[] roomLamps;

        [Header("플레이어")]
        [SerializeField] private Transform player;
        [SerializeField] private Rigidbody2D playerBody;
        [SerializeField] private PlayerMove playerMove;

        [Header("시간 (초)")]
        [SerializeField, Min(0f)] private float afterSignalLoss = 1.6f;
        [SerializeField, Min(0.1f)] private float crawlStep = 0.8f;
        [SerializeField, Min(0f)] private float deadSilence = 1.5f;
        [SerializeField, Min(1f)] private float knockAfter = 6f;
        [SerializeField, Min(2f)] private float giveUpAfter = 13f;

        private Coroutine _handheld;

        // 카메라를 뜯기 직전. 방 울림을 비워 쾅이 더 크게 들리게 한다.
        public void Hush() => ScareFx.Hush(0f, 0.12f);

        // 카메라가 뜯기는 순간 (소리는 IntroDirector가 낸다). 화면 전체가 잠깐 멈추고 가로로 찢어진다.
        public void Struck()
        {
            ScareFx.Jolt(0.75f, 0.7f);
            ScareFx.Hush(0.35f, 0.6f);
            ScreenBreak.Shudder(0.22f);
            ScreenBreak.Heart(96f, 0.45f, 0.3f);
        }

        public IEnumerator Aftermath()
        {
            yield return new WaitForSeconds(afterSignalLoss);
            if (VentCrawler.Inside) yield break;

            // 1. 덕트 속을 기어 온다. 한 걸음마다 조금 더 크고 가깝다.
            for (int i = 0; ductPath != null && i < ductPath.Length; i++)
            {
                float near = ductPath.Length > 1 ? (float)i / (ductPath.Length - 1) : 1f;
                AudioHub.Instance?.PlayAt(ProcAudio.VentCrawl, ductPath[i], Mathf.Lerp(0.22f, 0.5f, near), Random.Range(0.86f, 0.96f), 9f);
                if (i % 2 == 1) AudioHub.Instance?.PlayAt(ProcAudio.Knock, ductPath[i], Mathf.Lerp(0.12f, 0.3f, near), 0.62f, 8f);
                yield return new WaitForSeconds(crawlStep * Random.Range(0.85f, 1.2f));
            }
            Vector2 hole = mouth != null ? mouth.RoomPoint : (Vector2)transform.position;
            AudioHub.Instance?.PlayAt(ProcAudio.Creak, hole, 0.32f, 0.7f, 7f);

            // 2. 아무 소리도 없다. 심장 소리만 남는다.
            ScareFx.Hush(0f, 0.25f);
            ScreenBreak.Heart(72f, 0.3f, 1.5f);
            yield return new WaitForSeconds(deadSilence);
            if (VentCrawler.Inside)
            {
                ScareFx.Unhush(3f);
                ScreenBreak.Calm(0f, 2f);
                yield break;
            }

            // 3. 화면이 다시 들어온다. 이 방이다.
            if (monitorGlow != null) monitorGlow.SetActive(true);
            if (monitor != null) AudioHub.Instance?.PlayAt(ProcAudio.MonitorBeep, monitor.transform.position, 0.75f, 0.92f, 8f);
            if (ventFeed != null && ventFeed.Length > 0) _handheld = StartCoroutine(Handheld());

            // 4. 돌아보기를 기다린다. 기다릴수록 심장이 빨라지고, 그사이 무언가가 화면 가장자리를 넘어 들어온다.
            bool knocked = false, flashed = false, crept = false;
            for (float t = 0f; t < giveUpAfter; t += Time.deltaTime)
            {
                if (player == null || VentCrawler.Inside) break;
                Vector2 toHole = hole - (Vector2)player.position;
                if (toHole.sqrMagnitude > 7f * 7f) break;
                float facing = Vector2.Dot(player.up, toHole.normalized);
                if (t > 0.7f && facing > 0.8f) break;
                float dread = t / giveUpAfter;
                ScreenBreak.Heart(Mathf.Lerp(76f, 132f, dread), Mathf.Lerp(0.35f, 0.8f, dread), 0.5f);
                // 얼굴이 한 번 스친다. 봤는지 못 봤는지 모를 만큼.
                if (!flashed && t > 2.4f)
                {
                    flashed = true;
                    ScreenBreak.Subliminal(2, 0.55f);
                }
                // 왼쪽 가장자리 너머에서 긴 손가락이 천천히 넘어온다. 등 뒤 구멍에서는 철판을 긁는다.
                if (!crept && t > 3.2f)
                {
                    crept = true;
                    ScreenBreak.Creep(ScreenBreak.Edge.Left, 0.3f, 0.3f, 3.5f, 0);
                    AudioHub.Instance?.PlayAt(ProcAudio.DuctHand, hole, 0.32f, 0.62f, 7f);
                }
                if (!knocked && t > knockAfter)
                {
                    knocked = true;
                    AudioHub.Instance?.PlayAt(ProcAudio.Knock, hole, 0.42f, 0.86f, 7f);
                    // 두드리는 소리와 함께 아래쪽 가장자리를 다른 손이 움켜쥔다.
                    ScreenBreak.Creep(ScreenBreak.Edge.Bottom, 0.2f, 0.27f, 0.09f, 2);
                    yield return new WaitForSeconds(0.34f);
                    AudioHub.Instance?.PlayAt(ProcAudio.Knock, hole, 0.34f, 0.8f, 7f);
                }
                yield return null;
            }
            if (VentCrawler.Inside)
            {
                StopHandheld();
                SetFeed(noSignalFeed);
                ScareFx.Unhush(3f);
                ScreenBreak.Withdraw(0.3f);
                ScreenBreak.Calm(0f, 2f);
                yield break;
            }

            // 쾅. 안에서 덮개를 닫는다. 화면이 깨지고 그 틈으로 얼굴이 튀어나온다.
            StopHandheld();
            AudioHub hub = AudioHub.Instance;
            if (hub != null)
            {
                hub.PlayAt(ProcAudio.Slam, hole, 1f, 0.78f, 22f);
                hub.PlayAt(ProcAudio.DuctPop, hole, 1f, 0.72f, 18f);
                hub.PlayAt(ProcAudio.ShutterSlam, hole, 0.75f, 1.15f, 18f);
            }
            if (mouth != null) mouth.SetOpen(false);
            SetFeed(staticFeed);
            ScreenBreak.Withdraw(0.05f);
            float takeover = ScreenBreak.Burst(ScreenBreak.ViewCenter, true);
            ScreenBreak.Heart(156f, 0.95f, 0.15f);
            ScareFx.Jolt(1f, 0.9f);
            ScareFx.Muffle(650f, 1.5f);
            ScareFx.Ring(0.07f, 1.8f);
            ScareFx.Flinch(playerBody, playerMove, hole, 3.2f, 0.22f, 0.5f);
            // 깨지는 화면에 방이 밝은 채로 남게, 불은 화면을 뜬 다음에 나간다.
            yield return null;
            yield return null;
            SetLamps(false);
            if (roomLamps != null && roomLamps.Length > 0 && hub != null) hub.PlayAt(ProcAudio.LightPop, roomLamps[0].transform.position, 0.55f, 0.9f);
            yield return new WaitForSeconds(Mathf.Max(0.42f, takeover));
            SetFeed(noSignalFeed);
            if (monitorGlow != null) monitorGlow.SetActive(false);
            // 불이 떨면서 돌아온다.
            float[] flick = { 0.07f, 0.16f, 0.05f, 0.3f };
            for (int i = 0; i < flick.Length; i++)
            {
                SetLamps(i % 2 == 0);
                yield return new WaitForSeconds(flick[i]);
            }
            SetLamps(true);
            ScreenBreak.Heart(118f, 0.6f, 3f);

            // 5. 덮개 뒤에서 긁고, 덕트 속으로 멀어진다.
            yield return new WaitForSeconds(0.9f);
            hub?.PlayAt(ProcAudio.DuctHand, hole, 0.5f, 0.66f, 8f);
            yield return new WaitForSeconds(1.1f);
            for (int i = ductPath != null ? ductPath.Length - 1 : -1; i >= 0; i--)
            {
                float near = ductPath.Length > 1 ? (float)i / (ductPath.Length - 1) : 1f;
                hub?.PlayAt(ProcAudio.VentCrawl, ductPath[i], Mathf.Lerp(0.1f, 0.34f, near), 1.05f, 9f);
                yield return new WaitForSeconds(0.45f);
            }
            ScareFx.Unhush(5f);
            ScreenBreak.Calm(1.5f, 5f);
        }

        private IEnumerator Handheld()
        {
            int frame = 0;
            while (true)
            {
                SetFeed(ventFeed[frame % ventFeed.Length]);
                frame++;
                yield return new WaitForSeconds(Random.Range(0.28f, 0.62f));
            }
        }

        private void StopHandheld()
        {
            if (_handheld == null) return;
            StopCoroutine(_handheld);
            _handheld = null;
        }

        private void SetFeed(Texture2D feed)
        {
            if (monitor != null && feed != null) BoxSkin.SetFront(monitor, feed);
        }

        private void SetLamps(bool on)
        {
            if (roomLamps == null) return;
            foreach (RaycastLight2D lamp in roomLamps)
                if (lamp != null) lamp.enabled = on;
        }

        public void Configure(RaycastBox2D screen, GameObject glow, Texture2D[] vent, Texture2D noise, Texture2D lost,
            VentMouth hole, Vector2[] path, RaycastLight2D[] lamps, Rigidbody2D body, PlayerMove move)
        {
            monitor = screen;
            monitorGlow = glow;
            ventFeed = vent;
            staticFeed = noise;
            noSignalFeed = lost;
            mouth = hole;
            ductPath = path;
            roomLamps = lamps;
            playerBody = body;
            player = body != null ? body.transform : null;
            playerMove = move;
        }
    }
}
