using System.Collections.Generic;
using Hyunwoo.HumanBodySystem;
using Jun.Enemies;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

namespace Hyunwoo.ClaudeGame
{
    // 환풍구 안에서 쓰는 뇌의 지도. 덕트에 들어가면 평소 미니맵(석민의 TileMiniMap) 자리에 대신 그린다.
    //  · 뇌에 피가 많을수록 넓게 보인다 (평소 미니맵과 같은 MineMap.ViewSize). 피가 없으면 BrainModule이 미니맵째 끈다.
    //  · 아래층 방 벽은 흐리게, 덕트는 밝게, 철망은 노랗게, 방으로 내려가는 구멍은 초록 점, 내다보기만 하는 철창은 주황 점으로.
    //  · 귀: 07이 걷거나 으르렁대면 그 자리에서 붉은 고리가 퍼진다. 귀에 피가 적으면 들리는 거리가 줄고 자리가 흐트러진다.
    //  · 덕트 밖(2026-12-06): 귀와 뇌에 피가 일정 이상이면 평소 뇌 지도(BrainMap) 위에도 같은 고리가 뜬다.
    //    대신 가까운 소리(outsideRange 안)만, 그리고 뇌 지도의 둥근 범위 안에서만 보인다.
    public sealed class VentMap : MonoBehaviour
    {
        [SerializeField] private VentNetwork network;
        [SerializeField] private Transform player;
        [SerializeField] private MineMap zoom;
        [Tooltip("덕트에 있는 동안 숨기는 평소 미니맵")]
        [SerializeField] private Graphic normalMap;
        [SerializeField] private Tilemap walls;

        [Header("귀로 듣는 07")]
        [SerializeField] private EarModule ear;
        [SerializeField] private TemporaryMonsterAI monster;
        [Tooltip("귀에 피가 넉넉할 때 07의 걸음이 들리는 거리 (유닛)")]
        [SerializeField, Min(1f)] private float hearRange = 9f;
        [Tooltip("귀의 피가 이만큼 이상이면 다 들린다")]
        [SerializeField, Min(1f)] private float fullEarBlood = 40f;

        [Header("덕트 밖에서 듣는 07 (평소 뇌 지도 위)")]
        [Tooltip("비워 두면 씬에서 찾는다")]
        [SerializeField] private BrainModule brain;
        [Tooltip("귀의 피가 이만큼 이상이어야 덕트 밖에서도 들린 자리가 지도에 뜬다")]
        [SerializeField, Min(0f)] private float outsideEarBlood = 25f;
        [Tooltip("뇌의 피가 이만큼 이상이어야 덕트 밖에서도 들린 자리가 지도에 뜬다")]
        [SerializeField, Min(0f)] private float outsideBrainBlood = 25f;
        [Tooltip("덕트 밖에서 07의 걸음이 지도에 뜨는 거리 (유닛). 뛰거나 으르렁대면 1.5배까지")]
        [SerializeField, Min(0.5f)] private float outsideRange = 4f;

        private sealed class Ping
        {
            public RawImage Ring;
            public RawImage Dot;
            public Vector2 Position;
            public float Born;
            public float Strength;
        }

        private const int PixelsPerCell = 4;
        private const float Lifetime = 1.6f;
        private static readonly Color32 RoomColor = new(24, 30, 32, 245);
        private static readonly Color32 WallColor = new(97, 113, 114, 245);
        private static readonly Color32 DuctColor = new(185, 199, 196, 235);
        private static readonly Color32 GrateColor = new(226, 205, 130, 240);
        private static readonly Color32 MouthColor = new(105, 255, 157, 255);
        private static readonly Color32 BarsColor = new(255, 150, 92, 255);

        private readonly List<Ping> _pings = new();
        private RectTransform _pingLayer;
        private BrainMap _brainMap;
        private RawImage _map, _arrow;
        private Texture2D _floorPlan, _ringTexture, _arrowTexture;
        private Vector2 _mapOrigin;
        private Vector2 _lastMonster;
        private float _stepDue;
        private bool _wasInside;

        private void Start()
        {
            if (monster != null) monster.StateChanged += OnMonsterState;
            if (brain == null) brain = FindFirstObjectByType<BrainModule>(FindObjectsInactive.Include);
            _brainMap = normalMap as BrainMap;
            if (_brainMap == null && transform.parent != null) _brainMap = transform.parent.GetComponentInChildren<BrainMap>(true);
        }

        private void OnDisable()
        {
            if (normalMap != null && _wasInside) normalMap.enabled = true;
            if (_map != null) _map.gameObject.SetActive(false);
            HidePings();
            _wasInside = false;
        }

        private void HidePings()
        {
            foreach (Ping ping in _pings) ping.Ring.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (monster != null) monster.StateChanged -= OnMonsterState;
            if (_floorPlan != null) Destroy(_floorPlan);
            if (_ringTexture != null) Destroy(_ringTexture);
            if (_arrowTexture != null) Destroy(_arrowTexture);
            if (_map != null) Destroy(_map.gameObject);
        }

        private void LateUpdate()
        {
            bool inside = VentCrawler.Inside && network != null && network.Ready && player != null;
            if (inside != _wasInside)
            {
                if (inside && _map == null) MakeMap();
                if (normalMap != null) normalMap.enabled = !inside;
                if (_map != null) _map.gameObject.SetActive(inside);
                HidePings();
                _wasInside = inside;
            }
            if (player == null) return;
            ListenForSteps();

            if (!inside)
            {
                // 평소 뇌 지도 위: 축척은 BrainMap의 한 칸(1유닛) 크기를 따른다.
                if (_brainMap == null) HidePings();
                else UpdatePings(_brainMap.CellSize, true);
                return;
            }

            Rect rect = _map.rectTransform.rect;
            if (rect.width <= 0 || rect.height <= 0) return;
            float reach = Mathf.Clamp(zoom != null ? zoom.ViewSize * 2f : 4f, 1.5f, 12f) + 0.5f;
            float scale = Mathf.Min(rect.width, rect.height) / (2f * reach);
            Vector2 me = player.position;
            Vector2 window = rect.size / scale;
            Vector2 textureSize = new Vector2(_floorPlan.width, _floorPlan.height) * (network.CellSize / PixelsPerCell);
            _map.uvRect = new Rect((me - window * 0.5f - _mapOrigin) / textureSize, window / textureSize);
            _arrow.rectTransform.localRotation = player.rotation;
            _arrow.rectTransform.sizeDelta = Vector2.one * Mathf.Max(6f, scale * 0.9f);
            UpdatePings(scale, false);
        }

        private void UpdatePings(float scale, bool onBrainMap)
        {
            Vector2 me = player.position;
            foreach (Ping ping in _pings)
            {
                if (!ping.Ring.gameObject.activeSelf) continue;
                float age = Time.time - ping.Born;
                if (age >= Lifetime)
                {
                    ping.Ring.gameObject.SetActive(false);
                    continue;
                }
                Vector2 offset = (ping.Position - me) * scale;
                float fade = 1f;
                if (onBrainMap && !_brainMap.TryMapOffset(ping.Position, out offset, out fade))
                {
                    // 뇌 지도의 둥근 범위 밖이면 그리지 않는다 (들리기는 했어도 자리를 떠올리지 못한다).
                    ping.Ring.enabled = ping.Dot.enabled = false;
                    continue;
                }
                ping.Ring.enabled = true;
                ping.Ring.rectTransform.anchoredPosition = offset;
                ping.Ring.rectTransform.sizeDelta = Vector2.one * ((0.3f + age * 1.5f) * scale);
                var color = new Color(1f, 0.28f, 0.24f, ping.Strength * fade * (1f - age / Lifetime));
                ping.Ring.color = color;
                ping.Dot.color = color;
                ping.Dot.rectTransform.sizeDelta = Vector2.one * (0.24f * scale);
                ping.Dot.enabled = age < 0.4f;
            }
        }

        // 07의 걸음. 걷는 동안 걸음마다 한 번씩 들린다.
        private void ListenForSteps()
        {
            if (monster == null || !monster.isActiveAndEnabled)
            {
                _stepDue = 0f;
                return;
            }
            Vector2 at = monster.transform.position;
            float moved = (at - _lastMonster).magnitude;
            _lastMonster = at;
            if (moved > 1f || Time.deltaTime <= 0f) return;
            float speed = moved / Time.deltaTime;
            if (speed < 0.15f) return;
            _stepDue += Time.deltaTime;
            float interval = monster.Hunting ? 0.3f : 0.62f;
            if (_stepDue < interval) return;
            _stepDue = 0f;
            Hear(at, monster.Hunting ? 1.2f : 0.8f);
        }

        private void OnMonsterState(TemporaryMonsterAI.State before, TemporaryMonsterAI.State after)
        {
            if (monster == null) return;
            // 으르렁거림·포효는 더 멀리서도 들린다.
            if (after is TemporaryMonsterAI.State.Chase or TemporaryMonsterAI.State.Notice or TemporaryMonsterAI.State.Search)
                Hear(monster.transform.position, 1.8f);
        }

        private void Hear(Vector2 at, float loudness)
        {
            if (player == null) return;
            float earShare = ear != null ? Mathf.Clamp01(ear.BloodGauge / fullEarBlood) : 1f;
            if (earShare <= 0.02f) return;
            float range = hearRange * earShare * loudness;
            if (!_wasInside)
            {
                // 덕트 밖: 귀와 뇌가 둘 다 깨어 있어야 하고, 가까운 소리만 지도에 떠오른다.
                if (_brainMap == null || !_brainMap.isActiveAndEnabled) return;
                if (ear != null && ear.BloodGauge < outsideEarBlood) return;
                if (brain != null && brain.BloodGauge < outsideBrainBlood) return;
                range = Mathf.Min(range, outsideRange * Mathf.Min(loudness / 0.8f, 1.5f));
            }
            if (Vector2.Distance(at, player.position) > range) return;
            // 귀가 흐릴수록 들린 자리가 어긋난다.
            Vector2 blur = Random.insideUnitCircle * (1f - earShare) * 1.6f;
            if (_wasInside && _map == null) return;
            if (_pingLayer == null) MakePingLayer();
            Ping ping = _pings.Find(item => !item.Ring.gameObject.activeSelf);
            if (ping == null)
            {
                ping = new Ping { Ring = MakeImage("Heard sound", _pingLayer, _ringTexture) };
                ping.Dot = MakeImage("Origin", ping.Ring.transform, Texture2D.whiteTexture);
                _pings.Add(ping);
            }
            ping.Position = at + blur;
            ping.Born = Time.time;
            ping.Strength = Mathf.Lerp(0.35f, 1f, earShare);
            ping.Ring.gameObject.SetActive(true);
        }

        // 들린 자리 고리를 얹는 판. 덕트 지도와 평소 뇌 지도가 같은 자리(MiniMap)에 있어 둘 다 이 판 하나로 덮는다.
        private void MakePingLayer()
        {
            if (_ringTexture == null) _ringTexture = MakeMarker(true);
            _pingLayer = new GameObject("Heard sounds", typeof(RectTransform)).GetComponent<RectTransform>();
            _pingLayer.gameObject.layer = gameObject.layer;
            _pingLayer.SetParent(transform, false);
            _pingLayer.anchorMin = Vector2.zero;
            _pingLayer.anchorMax = Vector2.one;
            _pingLayer.sizeDelta = Vector2.zero;
            _pingLayer.gameObject.AddComponent<RectMask2D>();
            _pingLayer.SetAsLastSibling();
        }

        private void MakeMap()
        {
            _floorPlan = MakeFloorPlan();
            if (_ringTexture == null) _ringTexture = MakeMarker(true);
            _arrowTexture = MakeMarker(false);
            _map = MakeImage("Vent floor plan", transform, _floorPlan);
            _map.rectTransform.anchorMin = Vector2.zero;
            _map.rectTransform.anchorMax = Vector2.one;
            _map.rectTransform.sizeDelta = Vector2.zero;
            _map.gameObject.AddComponent<RectMask2D>();
            _arrow = MakeImage("Player", _map.transform, _arrowTexture);
            _arrow.color = new Color32(22, 62, 45, 255);
            if (_pingLayer != null) _pingLayer.SetAsLastSibling();
        }

        private Texture2D MakeFloorPlan()
        {
            int padding = Mathf.CeilToInt(13f / network.CellSize);
            _mapOrigin = network.Origin - Vector2.one * (padding * network.CellSize);
            int width = (network.Width + padding * 2) * PixelsPerCell;
            int height = (network.Height + padding * 2) * PixelsPerCell;
            var pixels = new Color32[width * height];
            var wallCells = new HashSet<Vector2Int>();
            if (walls != null)
                foreach (Vector3Int tile in walls.cellBounds.allPositionsWithin)
                    if (tile.z == 0 && walls.HasTile(tile)) wallCells.Add((Vector2Int)tile);
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                Vector2 world = _mapOrigin + new Vector2(x + 0.5f, y + 0.5f) * (network.CellSize / PixelsPerCell);
                pixels[y * width + x] = wallCells.Contains(Vector2Int.FloorToInt(world)) ? WallColor : RoomColor;
            }
            for (int y = 0; y < network.Height; y++)
            for (int x = 0; x < network.Width; x++)
            {
                var cell = new Vector2Int(x, y);
                VentNetwork.Cell kind = network.At(cell);
                if (kind == VentNetwork.Cell.Solid) continue;
                Color32 color = kind == VentNetwork.Cell.Grate ? GrateColor : DuctColor;
                int start = ((y + padding) * width + x + padding) * PixelsPerCell;
                for (int py = 0; py < PixelsPerCell; py++)
                for (int px = 0; px < PixelsPerCell; px++)
                    pixels[start + py * width + px] = color;
                if (kind != VentNetwork.Cell.Mouth) continue;
                VentMouth mouth = network.MouthAt(cell);
                Color32 marker = mouth != null && mouth.Barred ? BarsColor : MouthColor;
                for (int py = 1; py <= 2; py++)
                for (int px = 1; px <= 2; px++)
                    pixels[start + py * width + px] = marker;
            }
            return MakeTexture(width, height, pixels);
        }

        private static Texture2D MakeMarker(bool ring)
        {
            const int size = 32;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var point = new Vector2(x + 0.5f, y + 0.5f) / size * 2f - Vector2.one;
                bool visible = ring ? point.sqrMagnitude >= 0.67f && point.sqrMagnitude <= 1f :
                    point.y > -0.6f && Mathf.Abs(point.x) < (1f - point.y) * 0.34f;
                if (visible) pixels[y * size + x] = Color.white;
            }
            return MakeTexture(size, size, pixels);
        }

        private static Texture2D MakeTexture(int width, int height, Color32[] pixels)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static RawImage MakeImage(string name, Transform parent, Texture texture)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            image.gameObject.layer = parent.gameObject.layer;
            image.transform.SetParent(parent, false);
            image.texture = texture;
            image.raycastTarget = false;
            return image;
        }
    }
}
