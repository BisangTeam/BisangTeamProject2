using System;
using System.Collections;
using Hyunwoo._Scripts.RenderCore;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 사물함에 숨고 나오는 몸동작. HidingController2D가 사물함일 때 부른다.
    //   들어갈 때: 사물함 앞으로 다가서며 문을 연다 → 돌아서며 뒷걸음으로 들어간다 → 문을 당겨 닫는다.
    //   나올 때: 문을 밀어 연다 → 한 걸음 나온다 → 문은 등 뒤에서 저절로 닫힌다.
    // 안에서는 문 안쪽 면만 보인다. 밖이 보이는 틈은 없고, 07의 위치는 소리로만 짐작한다.
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class CabinetHideMotion : MonoBehaviour
    {
        [SerializeField] private RaycastRenderer2D view;

        [Header("사물함 안쪽 그림")]
        [SerializeField] private Texture2D doorInside;
        [SerializeField] private Texture2D wallInside;

        [Header("안에서 보이는 화면")]
        [Tooltip("문 안쪽 면에서 눈까지 거리 (월드 단위). 시야각과 함께 문 폭이 화면을 꽉 채우도록 맞춘다.")]
        [SerializeField, Range(0.05f, 0.2f)] private float eyeToDoor = 0.13f;
        [SerializeField, Range(30f, 110f)] private float insideFieldOfView = 76f;
        [SerializeField, Range(30f, 170f)] private float openDegrees = 100f;
        [Tooltip("문 앞에 다가서는 자리. 문 앞면에서 이만큼 떨어진 곳 (월드 단위). 열린 문에 걸리지 않게 문 폭보다 조금 멀게.")]
        [SerializeField, Min(0.1f)] private float approachGap = 0.25f;

        [Header("들어갈 때 (초)")]
        [SerializeField, Min(0.05f)] private float approachTime = 0.3f;
        [SerializeField, Min(0.05f)] private float turnInTime = 0.46f;
        [SerializeField, Min(0.05f)] private float pullShutTime = 0.34f;

        [Header("나올 때 (초)")]
        [SerializeField, Min(0.05f)] private float pushOpenTime = 0.32f;
        [SerializeField, Min(0.05f)] private float stepOutTime = 0.42f;
        [Tooltip("나온 뒤 문이 저절로 닫히기 시작할 때까지")]
        [SerializeField, Min(0f)] private float closeBehindDelay = 0.35f;

        [Header("소리")]
        [SerializeField, Range(0f, 1f)] private float volume = 0.6f;

        private Rigidbody2D _body;

        private void Awake() => _body = GetComponent<Rigidbody2D>();

        public bool Handles(HidingSpot2D spot) => LockerDoorRig.CanRig(spot);

        private LockerDoorRig Rig(HidingSpot2D spot) => LockerDoorRig.For(spot, doorInside, wallInside, openDegrees);

        public IEnumerator Enter(HidingSpot2D spot, float faceOut, Action sealedIn)
        {
            LockerDoorRig rig = Rig(spot);
            if (rig == null) yield break;
            rig.Engage();

            Vector2 start = _body.position;
            float startAngle = _body.rotation;
            Vector2 approach = rig.DoorPoint + rig.Up * approachGap;
            Vector2 inside = rig.EyePoint(eyeToDoor);
            float faceIn = startAngle + Mathf.DeltaAngle(startAngle, faceOut + 180f);
            // 경첩 쪽(열린 문이 있는 쪽)으로 돌아선다. 돌아서는 동안 열린 문 안쪽이 눈앞을 스친다.
            Vector2 facingIn = -rig.Up;
            Vector2 leftOfFacing = new(-facingIn.y, facingIn.x);
            float turn = Vector2.Dot(leftOfFacing, rig.HingeSide) >= 0f ? 180f : -180f;
            float openFrom = rig.Open;
            float fovFrom = view != null ? view.FieldOfView : insideFieldOfView;

            float a = approachTime, b = turnInTime, c = pullShutTime;
            float total = a + b + c;
            bool opened = false, sealedCalled = false;

            for (float t = 0f; t < total; t += Time.deltaTime)
            {
                if (!opened && t >= 0.04f)
                {
                    opened = true;
                    Sound(ProcAudio.KeyPress, rig.DoorPoint, 0.45f, 1.25f);
                    Sound(ProcAudio.Creak, rig.DoorPoint, 0.32f, 1.4f);
                }

                Vector2 position;
                float angle;
                if (t < a)
                {
                    float k = Smooth(t / a);
                    position = Vector2.Lerp(start, approach, k);
                    angle = Mathf.Lerp(startAngle, faceIn, k);
                }
                else
                {
                    float k = Mathf.Clamp01((t - a) / b);
                    // 몸을 먼저 돌리고, 등이 사물함을 향할 즈음 뒷걸음으로 들어선다.
                    angle = faceIn + turn * Smooth(k);
                    position = Vector2.Lerp(approach, inside, Smooth(Mathf.Clamp01((k - 0.2f) / 0.8f)));
                }

                // 문: 다가서며 열고(끝이 느리게), 다 들어선 뒤 당겨 닫는다(끝이 빠르게).
                float shut = Mathf.Clamp01((t - a - b) / c);
                float door = t < a + b
                    ? Mathf.Lerp(openFrom, 1f, EaseOut(Mathf.Clamp01((t - 0.04f) / (a + 0.1f))))
                    : 1f - shut * shut;
                rig.SetOpen(door);
                SetFov(Mathf.Lerp(fovFrom, insideFieldOfView, Smooth(Mathf.Clamp01((t - a) / (b + c)))));
                Pose(position, angle);

                // 문틈이 좁아지면 밖에서는 더 보이지 않는다.
                if (!sealedCalled && shut > 0.6f)
                {
                    sealedCalled = true;
                    sealedIn?.Invoke();
                }
                yield return null;
            }

            rig.SetOpen(0f);
            SetFov(insideFieldOfView);
            Pose(inside, faceOut);
            Sound(ProcAudio.Clunk, rig.DoorPoint, 0.6f, 0.82f);
            Sound(ProcAudio.Knock, rig.DoorPoint, 0.22f, 1.35f);
            if (!sealedCalled) sealedIn?.Invoke();
        }

        public IEnumerator Exit(HidingSpot2D spot, float faceOut)
        {
            LockerDoorRig rig = Rig(spot);
            if (rig == null) yield break;
            rig.Engage();

            Vector2 start = _body.position;
            float startAngle = _body.rotation;
            float straight = startAngle + Mathf.DeltaAngle(startAngle, faceOut);
            Vector2 outside = spot.ExitPoint.position;
            float fovFrom = view != null ? view.FieldOfView : insideFieldOfView;
            float fovTo = view != null ? view.DefaultFieldOfView : insideFieldOfView;

            float d = pushOpenTime, e = stepOutTime;
            float stepAt = d * 0.6f;
            float total = stepAt + e;
            bool creaked = false;
            Sound(ProcAudio.KeyPress, rig.DoorPoint, 0.45f, 1.1f);

            for (float t = 0f; t < total; t += Time.deltaTime)
            {
                if (!creaked && t >= 0.05f)
                {
                    creaked = true;
                    Sound(ProcAudio.Creak, rig.DoorPoint, 0.3f, 1.25f);
                }

                rig.SetOpen(EaseOut(Mathf.Clamp01((t - 0.04f) / d)));
                float k = Smooth(Mathf.Clamp01((t - stepAt) / e));
                Pose(Vector2.Lerp(start, outside, k), Mathf.Lerp(startAngle, straight, Smooth(Mathf.Clamp01(t / 0.22f))));
                SetFov(Mathf.Lerp(fovFrom, fovTo, Smooth(Mathf.Clamp01((t - d * 0.5f) / (total - d * 0.5f)))));
                yield return null;
            }

            Pose(outside, faceOut);
            rig.SetOpen(1f);
            rig.CloseAfter(closeBehindDelay, 0.55f, () => Sound(ProcAudio.Clunk, rig.DoorPoint, 0.4f, 0.9f));
        }

        // 연출이 끼어들어 바로 꺼낼 때
        public void Abort(HidingSpot2D spot)
        {
            if (spot == null || spot.transform.parent == null) return;
            var rig = spot.transform.parent.GetComponent<LockerDoorRig>();
            if (rig != null) rig.Snap();
        }

        private void Pose(Vector2 position, float angle)
        {
            _body.position = position;
            _body.rotation = angle;
            _body.linearVelocity = Vector2.zero;
            _body.angularVelocity = 0f;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, angle));
        }

        private void SetFov(float fov)
        {
            if (view != null) view.SetHideView(fov, 0f);
        }

        private void Sound(AudioClip clip, Vector2 at, float level, float pitch)
        {
            if (AudioHub.Instance == null || clip == null) return;
            AudioHub.Instance.PlayAt(clip, at, level * volume, pitch * UnityEngine.Random.Range(0.97f, 1.03f), 8f);
        }

        private static float Smooth(float k) => k * k * (3f - 2f * k);
        private static float EaseOut(float k) => 1f - (1f - k) * (1f - k);
    }
}
