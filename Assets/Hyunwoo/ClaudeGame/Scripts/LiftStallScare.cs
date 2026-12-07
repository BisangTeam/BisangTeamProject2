using System.Collections;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 2구역 엘리베이터가 B2로 내려가기 시작한 직후 (UndergroundFlow.DescendRoutine이 부른다. 없으면 예전 그대로).
    // 문을 두드리던 소리가 멎고 칸이 내려가기 시작해 살았다고 믿는 순간이다.
    //  1. 1층 승강장 문(이제 머리 위)에 무언가 몸을 던진다. 쾅. 칸이 덜컥 서고 불이 나간다. 모터 소리도 끊긴다.
    //  2. 깜깜하다. 아무 소리도 없다가 머리 위 철판을 손바닥으로 더듬고, 숨을 쉬고, 두 번 두드린다.
    //  3. 철판이 우그러지는 소리와 함께 칸이 떨어지듯 다시 내려간다. 그다음은 예전처럼 검은 화면으로 B2에 닿는다.
    // 위에서 나는 소리라 좌우가 없다. 그래서 2D로 낸다. 맵 안의 07은 보이지 않는다.
    // 화면 밖 연출(ScreenBreak): 심장 소리, 어둠 속에 떠오르는 얼굴, 화면 위쪽을 넘어 늘어지는 손가락,
    // 비상등이 번쩍한 순간 바로 앞에 선 머리 없는 몸, 철판이 우그러질 때 깨지는 화면과 튀어나오는 얼굴.
    public sealed class LiftStallScare : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float rideBefore = 1.4f;
        [SerializeField, Min(0f)] private float darkSilence = 1.1f;
        [SerializeField, Range(0.5f, 1f)] private float darkness = 0.95f;

        public IEnumerator Play(Vector2 shaftDoor, AudioSource rumble, HudOverlay hud)
        {
            AudioHub hub = AudioHub.Instance;
            if (hub == null) yield break;
            yield return new WaitForSeconds(rideBefore);

            // 1. 쾅. 칸이 선다.
            hub.Play2D(ProcAudio.Slam, 1f, 0.6f);
            hub.PlayAt(ProcAudio.ShutterSlam, shaftDoor, 0.9f, 0.7f, 24f);
            if (rumble != null && rumble.clip == ProcAudio.Rumble) rumble.Stop();
            hub.Play2D(ProcAudio.Clunk, 0.9f, 0.48f);
            ScareFx.Jolt(1f, 1.1f);
            ScareFx.Muffle(700f, 1.3f);
            ScareFx.Hush(0f, 0.1f);
            ScreenBreak.Shudder(0.2f);
            ScreenBreak.Heart(116f, 0.5f, 0.6f);
            yield return new WaitForSeconds(0.08f);
            hub.Play2D(ProcAudio.LightPop, 0.5f, 0.78f);
            if (hud != null)
            {
                hud.SetFade(darkness);
                yield return new WaitForSeconds(0.11f);
                hud.SetFade(darkness * 0.55f);
                yield return new WaitForSeconds(0.06f);
                hud.SetFade(darkness);
            }

            // 2. 깜깜한 채 아무 소리도 없다. 어둠 속에 얼굴이 조금씩 떠오른다. 그러다 머리 위.
            ScreenBreak.Lurk(true);
            yield return new WaitForSeconds(darkSilence);
            hub.Play2D(ProcAudio.Creak, 0.4f, 0.6f);
            yield return new WaitForSeconds(0.85f);
            hub.Play2D(ProcAudio.DuctHand, 0.55f, 0.74f);
            // 천장을 더듬던 손가락이 화면 위쪽 가장자리를 넘어 늘어진다.
            ScreenBreak.Creep(ScreenBreak.Edge.Top, 0.3f, 0.22f, 1.6f, 0);
            yield return new WaitForSeconds(0.95f);
            hub.Play2D(ProcAudio.MonsterBreath, 0.42f, 0.82f);
            yield return new WaitForSeconds(0.75f);
            hub.Play2D(ProcAudio.DuctHand, 0.7f, 0.6f);
            ScreenBreak.Creep(ScreenBreak.Edge.Top, 0.68f, 0.3f, 0.3f, 2);
            yield return new WaitForSeconds(0.4f);
            // 비상등이 한 번 번쩍한다. 칸 안, 바로 앞에 머리 없는 몸이 서 있다.
            hub.Play2D(ProcAudio.Buzz, 0.5f, 1.2f);
            if (hud != null) hud.SetFade(darkness * 0.35f);
            ScreenBreak.Standing(0.1f);
            yield return new WaitForSeconds(0.1f);
            if (hud != null) hud.SetFade(darkness);
            hub.Play2D(ProcAudio.LightPop, 0.35f, 1.1f);
            ScreenBreak.Heart(160f, 0.85f, 0.3f);
            yield return new WaitForSeconds(0.35f);
            hub.Play2D(ProcAudio.Knock, 0.85f, 0.68f);
            yield return new WaitForSeconds(0.3f);
            hub.Play2D(ProcAudio.Knock, 0.9f, 0.64f);
            yield return new WaitForSeconds(0.95f);

            // 3. 철판이 우그러진다. 화면이 깨지며 얼굴이 튀어나오고, 칸이 떨어지듯 내려간다.
            ScreenBreak.Withdraw(0.05f);
            ScreenBreak.Lurk(false);
            float takeover = ScreenBreak.Burst(new Vector2(0.5f, 0.66f), true);
            ScreenBreak.Heart(172f, 1f, 0.1f);
            hub.Play2D(ProcAudio.ShutterSlam, 0.95f, 0.52f);
            hub.Play2D(ProcAudio.Clunk, 0.85f, 0.4f);
            ScareFx.Jolt(0.8f, 0.9f);
            Vector2 car = hub.Listener != null ? (Vector2)hub.Listener.position : shaftDoor;
            hub.LoopAt(ProcAudio.Rumble, car, 0.6f, 2.6f, 10f);
            hub.PlayAt(ProcAudio.EngineAway, car, 0.6f, 0.85f, 10f);
            yield return new WaitForSeconds(Mathf.Max(0.35f, takeover));
            ScareFx.Unhush(4f);
            ScreenBreak.Calm(2.5f, 5f);
        }
    }
}
