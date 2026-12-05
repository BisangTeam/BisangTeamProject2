using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Seonho._01.Scripts.StereophonicSound
{
    [RequireComponent(typeof(AudioSource), typeof(AudioLowPassFilter))]
    public class LoudPos : MonoBehaviour
    {
        [field: SerializeField, Range(0f, 1f)]
        public float EarBlood { get; set; }

        [Header("소리가 지나가는 벽 타일맵과 두 위치")]
        [SerializeField] private Tilemap _wallTilemap;
        [SerializeField] private Transform _player;
        [SerializeField] private Transform _soundSource;
        [SerializeField] private Transform _listener;
        [SerializeField, Min(0)] private int _padding = 15;

        [Header("거리와 경로에 따른 음량")]
        [SerializeField] private float _audioMinDistance;
        [SerializeField] private float _audioMaxDistance;
        [SerializeField] private float _cornerVolume;

        [Header("귀 혈액")]
        [SerializeField, Range(10f, 22000f)] private float _emptyEarCutoff = 500f;
        [SerializeField, Range(10f, 22000f)] private float _fullEarCutoff = 18000f;
        [SerializeField, Range(0f, 1f)] private float _emptyEarVolume = 0.2f;
        [SerializeField, Min(0.01f)] private float _hearingResponseTime = 0.15f;

        // 같은 비용일 때의 우선순위도 원래 타일맵 탐색과 같다.
        private static readonly Vector3Int[] Directions =
        {
            Vector3Int.right, Vector3Int.left, Vector3Int.up, Vector3Int.down,
            new(1, 1, 0), new(-1, 1, 0), new(1, -1, 0), new(-1, -1, 0)
        };

        private readonly List<Vector3Int> _open = new();
        private readonly Dictionary<Vector3Int, float> _cost = new();
        private readonly Dictionary<Vector3Int, Vector3Int> _previous = new();
        private readonly List<Vector3> _route = new();
        private Tilemap _lastMap;
        private Vector3Int _startCell, _endCell;
        private bool _needsPath = true, _foundPath;
        private float _middleDistance;
        private AudioSource _audio;
        private AudioLowPassFilter _filter;
        private float _currentEarBlood;

        private void Awake()
        {
            _audio = GetComponent<AudioSource>();
            _filter = GetComponent<AudioLowPassFilter>();
            _audio.spatialBlend = 1f;
            _currentEarBlood = Mathf.Clamp01(EarBlood);
            ApplyHearing(0f);
        }

        private void OnEnable()
        {
            _needsPath = true;
            Tilemap.tilemapTileChanged += OnTilesChanged;
        }

        private void OnDisable()
        {
            Tilemap.tilemapTileChanged -= OnTilesChanged;
        }

        private void OnTilesChanged(Tilemap map, Tilemap.SyncTile[] changes)
        {
            if (map == _wallTilemap) _needsPath = true;
        }

        private void Update()
        {
            float blend = 1f - Mathf.Exp(-Time.deltaTime / _hearingResponseTime);
            _currentEarBlood = Mathf.Lerp(_currentEarBlood, Mathf.Clamp01(EarBlood), blend);
            ApplyHearing(PathVolume());
        }

        private void ApplyHearing(float pathVolume)
        {
            float cutoff = _emptyEarCutoff * Mathf.Pow(_fullEarCutoff / _emptyEarCutoff, _currentEarBlood);
            if (!Mathf.Approximately(_filter.cutoffFrequency, cutoff)) _filter.cutoffFrequency = cutoff;
            _audio.volume = pathVolume * Mathf.Lerp(_emptyEarVolume, 1f, _currentEarBlood);
        }

        private float PathVolume()
        {
            if (_soundSource == null || _player == null || _wallTilemap == null) return 0f;

            Vector3 source = _soundSource.position;
            Vector3 player = _player.position;
            float directDistance = Vector3.Distance(source, player);
            if (directDistance >= _audioMaxDistance) return 0f;

            Vector3Int start = _wallTilemap.WorldToCell(source);
            Vector3Int end = _wallTilemap.WorldToCell(player);
            end.z = start.z;
            if (_needsPath || _lastMap != _wallTilemap || start != _startCell || end != _endCell)
            {
                _lastMap = _wallTilemap;
                _startCell = start;
                _endCell = end;
                _foundPath = FindRoute(start, end);
                _needsPath = false;
            }

            if (!_foundPath) return 0f;

            // 칸이 같아도 두 물체는 움직인다. 양 끝은 항상 실제 위치에서 잰다.
            float distance = directDistance;
            if (_route.Count > 0)
            {
                distance = Vector3.Distance(source, _route[0]) + _middleDistance
                    + Vector3.Distance(_route[_route.Count - 1], player);
            }
            if (distance >= _audioMaxDistance) return 0f;
            if (distance < _audioMinDistance) return 1f;
            float distanceVolume = 1f - Mathf.InverseLerp(_audioMinDistance, _audioMaxDistance, distance);
            return Mathf.Clamp01(distanceVolume - (_route.Count + 1) * _cornerVolume);
        }

        private bool FindRoute(Vector3Int start, Vector3Int end)
        {
            _route.Clear();
            if (_wallTilemap.HasTile(start) || _wallTilemap.HasTile(end)) return false;
            Vector3Int min = Vector3Int.Min(start, end) - new Vector3Int(_padding, _padding, 0);
            Vector3Int max = Vector3Int.Max(start, end) + new Vector3Int(_padding, _padding, 0);

            _open.Clear();
            _cost.Clear();
            _previous.Clear();
            _open.Add(start);
            _cost[start] = 0f;
            while (_open.Count > 0)
            {
                Vector3Int current = TakeClosest(end);
                if (current == end)
                {
                    CacheRoute(start, end);
                    return true;
                }

                foreach (Vector3Int direction in Directions)
                {
                    Vector3Int next = current + direction;
                    if (next.x < min.x || next.y < min.y || next.x > max.x || next.y > max.y) continue;
                    if (_wallTilemap.HasTile(next)) continue;
                    bool diagonal = direction.x != 0 && direction.y != 0;
                    if (diagonal && (_wallTilemap.HasTile(current + Vector3Int.right * direction.x)
                        || _wallTilemap.HasTile(current + Vector3Int.up * direction.y))) continue;

                    float cost = _cost[current] + (diagonal ? 1.4142f : 1f);
                    if (_cost.TryGetValue(next, out float oldCost) && oldCost <= cost) continue;
                    _cost[next] = cost;
                    _previous[next] = current;
                    if (!_open.Contains(next)) _open.Add(next);
                }
            }
            return false;
        }

        private Vector3Int TakeClosest(Vector3Int end)
        {
            int best = 0;
            float bestScore = float.PositiveInfinity;
            for (int i = 0; i < _open.Count; i++)
            {
                Vector3Int cell = _open[i];
                int dx = Mathf.Abs(cell.x - end.x);
                int dy = Mathf.Abs(cell.y - end.y);
                float estimate = Mathf.Max(dx, dy) + 0.4142f * Mathf.Min(dx, dy);
                float score = _cost[cell] + estimate;
                if (score >= bestScore) continue;
                best = i;
                bestScore = score;
            }
            Vector3Int result = _open[best];
            _open.RemoveAt(best);
            return result;
        }

        private void CacheRoute(Vector3Int start, Vector3Int end)
        {
            for (Vector3Int cell = end; cell != start; cell = _previous[cell])
                _route.Add(_wallTilemap.GetCellCenterWorld(cell));
            _route.Reverse();
            _middleDistance = 0f;
            for (int i = 1; i < _route.Count; i++)
                _middleDistance += Vector3.Distance(_route[i - 1], _route[i]);
        }

        private void LateUpdate()
        {
            if (_listener != null && _player != null && _listener != _player)
                _listener.SetPositionAndRotation(_player.position, _player.rotation);
        }
    }
}
