using System;
using System.Collections;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 숨는 사물함의 문을 경첩에 달린 얇은 판(RaycastBox2D)으로 바꿔 그린다.
    // 평소 사물함은 통짜 상자 하나라서 문이 열리지 않고, 안에 들어가면 앞면 틈으로 밖이 보인다.
    // 누군가 숨거나 나오는 동안만 켠다: 몸통 앞면은 비우고 안쪽은 어두운 벽으로, 문은 따로 돌린다.
    // 다 닫히면 원래 상자로 되돌린다. 플레이 중에만 만들어지고 씬에는 저장되지 않는다.
    public sealed class LockerDoorRig : MonoBehaviour
    {
        // 문짝 두께 (월드 단위, 약 1.7cm)
        public const float Thickness = 0.008f;
        private const string DoorName = "Door (runtime)";

        private static Texture2D _clear;

        private RaycastBox2D _body;
        private Transform _hinge;
        private RaycastBox2D _door;
        private Texture2D _front, _back, _side, _top;
        private Color32 _color;
        private bool _showTop;
        private Texture2D _wallInside;
        private float _openDegrees = 100f;
        private float _open;
        private bool _rigged;
        private Coroutine _closing;

        public Vector2 Center => _body.transform.position;
        // 사물함이 바라보는 쪽 (문 바깥)
        public Vector2 Up => _body.transform.up;
        // 경첩이 달린 쪽. 바깥 손잡이(locker_front의 오른쪽)의 반대편이다.
        public Vector2 HingeSide => _body.transform.right;
        public float HalfDepth => _body.Size.y * 0.5f;
        public Vector2 DoorPoint => Center + Up * HalfDepth;
        public float Open => _open;

        public Vector2 EyePoint(float eyeToDoor) => Center + Up * (HalfDepth - Thickness - eyeToDoor);

        public static bool CanRig(HidingSpot2D spot) =>
            spot != null && spot.Type == HidingSpotType.Cabinet && spot.transform.parent != null &&
            FindBody(spot.transform.parent) != null;

        public static LockerDoorRig For(HidingSpot2D spot, Texture2D doorInside, Texture2D wallInside, float openDegrees)
        {
            if (!CanRig(spot)) return null;
            Transform root = spot.transform.parent;
            var rig = root.GetComponent<LockerDoorRig>();
            if (rig == null) rig = root.gameObject.AddComponent<LockerDoorRig>();
            rig.Build(FindBody(root), doorInside, wallInside, openDegrees);
            return rig;
        }

        // 소품 빌더가 만든 Box_Body. 없으면 눈높이보다 큰 상자 중 가장 큰 것.
        private static RaycastBox2D FindBody(Transform root)
        {
            RaycastBox2D best = null;
            float bestVolume = 0f;
            foreach (RaycastBox2D box in root.GetComponentsInChildren<RaycastBox2D>(true))
            {
                if (box.name == DoorName) continue;
                if (box.name == "Box_Body") return box;
                float volume = box.Size.x * box.Size.y * box.Height;
                if (box.Height < 0.5f || volume <= bestVolume) continue;
                best = box;
                bestVolume = volume;
            }
            return best;
        }

        private void Build(RaycastBox2D body, Texture2D doorInside, Texture2D wallInside, float openDegrees)
        {
            _openDegrees = openDegrees;
            _wallInside = wallInside;
            if (_body != null) return;

            _body = body;
            _front = body.FrontTexture;
            _back = body.BackTexture;
            _side = body.SideTexture;
            _top = body.TopTexture;
            _color = body.FallbackColor;
            _showTop = body.DrawTop;

            float hx = body.Size.x * 0.5f;
            float hy = body.Size.y * 0.5f;
            _hinge = new GameObject("Door Hinge (runtime)").transform;
            _hinge.SetParent(body.transform, false);
            _hinge.localPosition = new Vector3(hx, hy, 0f);

            var door = new GameObject(DoorName);
            door.SetActive(false);
            door.transform.SetParent(_hinge, false);
            door.transform.localPosition = new Vector3(-hx, -Thickness * 0.5f, 0f);
            _door = door.AddComponent<RaycastBox2D>();
            // 바깥은 원래 사물함 앞면, 안쪽(-up 면)은 문 안쪽 그림. 옆면은 문 가장자리.
            _door.Configure(new Vector2(hx * 2f, Thickness), body.Elevation, body.Height, _color,
                _front, doorInside != null ? doorInside : _front, _side, _top, false);
        }

        // 문을 따로 그리기 시작한다. 닫히는 중이었으면 그 자리에서 멈춘다.
        public void Engage()
        {
            if (_closing != null)
            {
                StopCoroutine(_closing);
                _closing = null;
            }
            SetRigged(true);
        }

        public void SetOpen(float amount)
        {
            _open = Mathf.Clamp01(amount);
            if (_hinge != null) _hinge.localRotation = Quaternion.Euler(0f, 0f, -_openDegrees * _open);
        }

        // 나온 뒤 문이 저절로 스르르 닫힌다. 다 닫히면 원래 상자로 돌아간다.
        public void CloseAfter(float delay, float duration, Action closed)
        {
            if (_closing != null) StopCoroutine(_closing);
            _closing = StartCoroutine(CloseRoutine(delay, duration, closed));
        }

        private IEnumerator CloseRoutine(float delay, float duration, Action closed)
        {
            yield return new WaitForSeconds(delay);
            float from = _open;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = t / duration;
                SetOpen(Mathf.Lerp(from, 0f, k * k));
                yield return null;
            }
            SetOpen(0f);
            _closing = null;
            closed?.Invoke();
            SetRigged(false);
        }

        // 연출이 끼어들면 문을 바로 닫고 원래대로 돌린다.
        public void Snap()
        {
            if (_closing != null)
            {
                StopCoroutine(_closing);
                _closing = null;
            }
            SetOpen(0f);
            SetRigged(false);
        }

        private void SetRigged(bool on)
        {
            if (_body == null || _door == null || _rigged == on) return;
            _rigged = on;
            if (on)
            {
                Texture2D wall = _wallInside != null ? _wallInside : _side;
                _body.Configure(_body.Size, _body.Elevation, _body.Height, _color, Clear, wall, wall, _top, _showTop);
            }
            else
            {
                _body.Configure(_body.Size, _body.Elevation, _body.Height, _color, _front, _back, _side, _top, _showTop);
            }
            _door.gameObject.SetActive(on);
        }

        private void OnDisable()
        {
            _closing = null;
            if (_body != null) Snap();
        }

        private static Texture2D Clear
        {
            get
            {
                if (_clear != null) return _clear;
                _clear = new Texture2D(1, 1, TextureFormat.RGBA32, false) { name = "Locker Open Front", filterMode = FilterMode.Point };
                _clear.SetPixels32(new[] { new Color32(0, 0, 0, 0) });
                _clear.Apply();
                return _clear;
            }
        }
    }
}
