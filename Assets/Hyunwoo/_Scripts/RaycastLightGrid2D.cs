using System.Collections.Generic;
using UnityEngine;

namespace Hyunwoo.Raycasting2D.Scripts
{
    internal sealed class RaycastLightGrid2D
    {
        private readonly Dictionary<Vector2Int, List<int>> _cells = new();
        private readonly List<List<int>> _cellLists = new();
        private readonly List<RaycastLight2D.Sample> _layout = new();
        private Vector2Int _lastCell;
        private List<int> _lastLights;

        internal void Prepare(List<RaycastLight2D.Sample> lights)
        {
            // 같은 위치와 반경이면 각 칸에 닿는 전등 번호도 같다. 밝기는 매 프레임의 lights에서 읽는다.
            if (_layout.Count == lights.Count)
            {
                int i = 0;
                while (i < lights.Count && lights[i].HasSameArea(_layout[i])) i++;
                if (i == lights.Count) return;
            }

            _layout.Clear();
            _layout.AddRange(lights);
            _cells.Clear();
            _lastLights = null;
        }

        internal List<int> LightsAt(Vector2 point)
        {
            Vector2Int cell = Vector2Int.FloorToInt(point);
            if (_lastLights != null && cell == _lastCell) return _lastLights;

            if (!_cells.TryGetValue(cell, out var nearby))
            {
                int index = _cells.Count;
                if (index == _cellLists.Count) _cellLists.Add(new List<int>());
                nearby = _cellLists[index];
                nearby.Clear();

                for (int i = 0; i < _layout.Count; i++)
                {
                    if (_layout[i].ReachesCell(cell)) nearby.Add(i);
                }
                _cells.Add(cell, nearby);
            }

            _lastCell = cell;
            _lastLights = nearby;
            return nearby;
        }
    }
}
