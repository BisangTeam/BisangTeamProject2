using System.Collections.Generic;
using Hyunwoo._Scripts.Surfaces;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;

namespace Hyunwoo._Scripts.Gameplay
{
    [RequireComponent(typeof(BoxCollider2D), typeof(RaycastWallSurface2D))]
    public class RaycastDoor2D : MonoBehaviour
    {
        [SerializeField] private Vector2 slideOffset = new Vector2(1.05f, 0f);
        [SerializeField, Min(0.01f)] private float openSpeed = 1.5f;
        [SerializeField] private bool startOpen;
        [SerializeField] private bool canPeek;
        [SerializeField] private bool canToggle = true;
        
        private bool permanentlyLocked;
        public bool CanPeek => canPeek;
        public bool CanToggle => canToggle && !permanentlyLocked;
        public bool IsClosed => !IsMoving && _openAmount <= 0.0001f;

        public string InteractionPrompt
        {
            get
            {
                if (!isActiveAndEnabled) return null;
                if (CanToggle) return TargetOpen ? "F  문 닫기" : "F  문 열기";
                return CanPeek && IsClosed ? "F  길게 눌러 엿보기" : null;
            }
        }

        private static readonly List<RaycastDoor2D> ActiveDoors = new();
        private readonly RaycastHit2D[] _castHits = new RaycastHit2D[32];
        private readonly Collider2D[] _overlaps = new Collider2D[32];
        private BoxCollider2D _box;
        private Vector3 _closedPosition;
        private Vector3 _slide;
        private ContactFilter2D _actorFilter;
        private bool _initialized;
        private bool _targetOpen;
        private float _openAmount;

        public static IReadOnlyList<RaycastDoor2D> Active => ActiveDoors;
        public bool IsOpen => _openAmount >= 0.9999f;
        public bool TargetOpen => _targetOpen;
        public bool IsMoving => !Mathf.Approximately(_openAmount, _targetOpen ? 1f : 0f);
        public float OpenAmount => _openAmount;

        public Vector2 InteractionPosition
        {
            get
            {
                Initialize();
                Vector3 closedWorld = transform.parent != null
                    ? transform.parent.TransformPoint(_closedPosition)
                    : _closedPosition;
                return closedWorld + transform.TransformVector(_box.offset);
            }
        }

        private void OnEnable()
        {
            if (!ActiveDoors.Contains(this)) ActiveDoors.Add(this);
        }

        private void OnDisable()
        {
            ActiveDoors.Remove(this);
        }

        private void Awake()
        {
            Initialize();
        }

        private void Initialize()
        {
            if (_initialized) return;
            _initialized = true;
            _box = GetComponent<BoxCollider2D>();
            _closedPosition = transform.localPosition;
            _slide = transform.localRotation * new Vector3(slideOffset.x, slideOffset.y, 0f);
            _actorFilter = new ContactFilter2D { useTriggers = false, useLayerMask = false };
            _targetOpen = startOpen;
            _openAmount = startOpen ? 1f : 0f;
            transform.localPosition = _closedPosition + _slide * _openAmount;
        }

        private void Update()
        {
            Step(Time.deltaTime);
        }

        public void Toggle()
        {
            Initialize();

            if (!CanToggle)
                return;

            _targetOpen = !_targetOpen;
        }

        public void SetOpen(bool open)
        {
            Initialize();

            if (permanentlyLocked && open)
                return;

            _targetOpen = open;
        }
        
        public void CloseAndLock()
        {
            Initialize();
            permanentlyLocked = true;
            _targetOpen = false;
        }

        public void RestoreOpen(bool open)
        {
            SetOpen(open);
            _openAmount = open ? 1f : 0f;
            transform.localPosition = _closedPosition + _slide * _openAmount;
        }

        public void SetOpenAmount(float amount)
        {
            Initialize();
            _openAmount = Mathf.Clamp01(amount);
            transform.localPosition = _closedPosition + _slide * _openAmount;
        }

        public void Step(float deltaTime)
        {
            Initialize();
            if (deltaTime <= 0f || !IsMoving) return;

            float distance = Mathf.Max(slideOffset.magnitude, 0.0001f);
            float next = Mathf.MoveTowards(_openAmount, _targetOpen ? 1f : 0f,
                openSpeed * deltaTime / distance);
            Vector3 nextLocal = _closedPosition + _slide * next;
            Vector2 nextWorld = transform.parent != null
                ? transform.parent.TransformPoint(nextLocal)
                : nextLocal;
            Vector2 displacement = nextWorld - (Vector2)transform.position;

            if (!_targetOpen && ClosingHitsActor(displacement)) return;

            _openAmount = next;
            transform.localPosition = nextLocal;
        }

        private bool ClosingHitsActor(Vector2 displacement)
        {
            Physics2D.SyncTransforms();
            int count = _box.Overlap(_actorFilter, _overlaps);
            for (int i = 0; i < count; i++)
                if (IsActor(_overlaps[i])) return true;

            float distance = displacement.magnitude;
            if (distance <= 0.00001f) return false;
            count = _box.Cast(displacement / distance, _actorFilter, _castHits, distance + 0.01f);
            for (int i = 0; i < count; i++)
                if (IsActor(_castHits[i].collider)) return true;
            return false;
        }

        private bool IsActor(Collider2D other)
        {
            if (other == null || other.isTrigger || other.transform.IsChildOf(transform)) return false;
            Rigidbody2D body = other.attachedRigidbody;
            return body != null && body != _box.attachedRigidbody && body.bodyType != RigidbodyType2D.Static;
        }
    }
}
