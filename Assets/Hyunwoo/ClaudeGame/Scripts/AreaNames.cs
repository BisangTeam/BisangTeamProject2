using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 맵의 칸 영역에 붙인 이름. 방재실 CCTV와 처음 들어간 구역의 이름표가 쓴다.
    public sealed class AreaNames : MonoBehaviour
    {
        [Serializable]
        public struct Area
        {
            public string name;
            public RectInt cells;
        }

        [SerializeField] private List<Area> areas = new();
        [SerializeField] private Transform player;

        private readonly HashSet<string> _visited = new();
        private string _current;

        public static AreaNames Instance { get; private set; }

        private void Awake() => Instance = this;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public string NameAt(Vector2 position)
        {
            var cell = new Vector2Int(Mathf.FloorToInt(position.x), Mathf.FloorToInt(position.y));
            foreach (Area area in areas)
                if (area.cells.Contains(cell)) return area.name;
            return null;
        }

        private void Update()
        {
            if (player == null || HudOverlay.Instance == null || Time.timeScale <= 0f) return;
            // 환풍구 안에서는 아래층 방 이름을 띄우지 않는다 (VentCrawler가 처음 한 번 '환풍구'를 띄운다).
            if (VentCrawler.Inside) return;
            string here = NameAt(player.position);
            if (here == _current) return;
            _current = here;
            if (string.IsNullOrEmpty(here) || !_visited.Add(here)) return;
            HudOverlay.Instance.AreaTitle(here);
            // 새 구역을 찾으면 지도를 펼치는 소리
            if (AudioHub.Instance != null && SoundBank.Active != null) AudioHub.Instance.Play2D(SoundBank.Active.MapUnfold, 0.5f);
        }
    }
}
