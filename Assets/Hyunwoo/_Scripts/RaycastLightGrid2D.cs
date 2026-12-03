using System.Collections.Generic;
using UnityEngine;

namespace Hyunwoo.Raycasting2D.Scripts
{
    internal sealed class RaycastLightGrid2D
    {
        private readonly Dictionary<Vector2Int, List<RaycastLight2D.Sample>> _cells = new();
        private readonly List<List<RaycastLight2D.Sample>> _cellLists = new();
        private Vector2Int _lastCell;
        private List<RaycastLight2D.Sample> _lastLights;

        internal void BeginFrame()
        {
            // 깜빡임과 움직임은 이번 프레임 값으로 반영하고, 목록의 메모리는 재사용한다.
            _cells.Clear();
            _lastLights = null;
        }

        internal List<RaycastLight2D.Sample> LightsAt(Vector2 point, List<RaycastLight2D.Sample> lights)
        {
            Vector2Int cell = Vector2Int.FloorToInt(point);
            if (_lastLights != null && cell == _lastCell) return _lastLights;

            if (!_cells.TryGetValue(cell, out var nearby))
            {
                int index = _cells.Count;
                if (index == _cellLists.Count) _cellLists.Add(new List<RaycastLight2D.Sample>());
                nearby = _cellLists[index];
                nearby.Clear();

                foreach (var light in lights)
                {
                    if (light.ReachesCell(cell)) nearby.Add(light);
                }
                _cells.Add(cell, nearby);
            }

            _lastCell = cell;
            _lastLights = nearby;
            return nearby;
        }
    }
}
