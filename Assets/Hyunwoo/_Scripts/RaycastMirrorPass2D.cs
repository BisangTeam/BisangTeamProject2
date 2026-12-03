using System.Collections.Generic;
using UnityEngine;

namespace Hyunwoo.Raycasting2D.Scripts
{
    // 거울 유리(RaycastMirror2D)에 비친 장면.
    //  1) 벽 패스가 거울 앞면에 닿은 열을 기록한다 (TryRecord). 그 열의 유리 자리는 거울 깊이로 막아 둔다.
    //     그래서 뒤에 그리는 상자·스프라이트는 거울 앞에 있는 것만 보이고, 거울 너머(유리 뒤)의 물체는 가려진다.
    //  2) 같은 면에 있는 거울 열을 묶어, 그 면에 비춘 가상 카메라로 보조 버퍼에 바닥·벽·상자·스프라이트를 그린다.
    //     벽은 거울 위의 점에서 꺾인 방향으로 다시 쏘고, 상자·스프라이트는 거울 면 앞쪽에 있는 것만 남긴다.
    //  3) 유리 자리에 보조 버퍼를 거울 색으로 덮어 옮긴다 (Composite).
    public sealed class RaycastMirrorPass2D
    {
        public readonly struct Group
        {
            public readonly RaycastMirror2D Mirror;
            public readonly Vector2 Point;
            public readonly Vector2 Normal;
            public readonly int First;
            public readonly int End;

            public Group(RaycastMirror2D mirror, Vector2 point, Vector2 normal, int first, int end)
            {
                Mirror = mirror;
                Point = point;
                Normal = normal;
                First = first;
                End = end;
            }
        }

        private struct Column
        {
            public bool Used;
            public int Group;
            public Vector2 Point;
            public float Depth;
            public int First;
            public int End;
        }

        private Column[] _columns = new Column[0];
        private readonly List<Group> _groups = new();
        private readonly List<(RaycastMirror2D mirror, Vector2 point, Vector2 normal, int first, int end)> _building = new();

        public RaycastRenderResources Target { get; }
        public IReadOnlyList<Group> Groups => _groups;
        public bool HasColumns => _groups.Count > 0;

        public RaycastMirrorPass2D(RaycastRenderResources main)
        {
            Target = new RaycastRenderResources(main);
        }

        public void BeginFrame(RaycastView2D view)
        {
            if (_columns.Length != view.Width) _columns = new Column[view.Width];
            else System.Array.Clear(_columns, 0, _columns.Length);
            _groups.Clear();
            _building.Clear();
        }

        // 벽 패스에서 부른다. 거울 앞면이면 자리를 잡고 true.
        public bool TryRecord(int x, RaycastHit2D hit, Vector2 direction, RaycastView2D view, RaycastRenderResources resources)
        {
            if (!RaycastMirror2D.TryGet(hit.collider, out RaycastMirror2D mirror)) return false;
            Vector2 normal = mirror.Normal;
            if (Vector2.Dot(direction, normal) >= 0f) return false;

            DrawStruct draw = DrawStruct.CalculateDrawStruct(hit, view);
            for (int y = draw.First; y < draw.End; y++)
            {
                int index = y * view.Width + x;
                resources.Pixels[index] = new Color32(0, 0, 0, 255);
                resources.Depths[index] = draw.Depth;
                resources.Sprites[index] = null;
            }

            int group = FindGroup(mirror, hit.point, normal);
            var entry = _building[group];
            entry.first = Mathf.Min(entry.first, x);
            entry.end = Mathf.Max(entry.end, x + 1);
            _building[group] = entry;
            _columns[x] = new Column
            {
                Used = true, Group = group, Point = hit.point, Depth = draw.Depth, First = draw.First, End = draw.End
            };
            return true;
        }

        // 같은 직선 위의 거울(유리 벽 여러 조각)은 한 번에 그린다.
        private int FindGroup(RaycastMirror2D mirror, Vector2 point, Vector2 normal)
        {
            for (int i = 0; i < _building.Count; i++)
            {
                var g = _building[i];
                if (Vector2.Dot(g.normal, normal) > 0.9995f && Mathf.Abs(Vector2.Dot(point - g.point, g.normal)) < 0.004f) return i;
            }
            _building.Add((mirror, point, normal, int.MaxValue, int.MinValue));
            return _building.Count - 1;
        }

        // 벽 패스가 끝난 뒤 부른다. 이번 프레임에 그릴 거울 묶음을 확정하고 보조 버퍼 크기를 맞춘다.
        public void EndRecording(RaycastView2D view)
        {
            _groups.Clear();
            foreach (var g in _building) _groups.Add(new Group(g.mirror, g.point, g.normal, g.first, g.end));
            if (_groups.Count > 0) Target.ResizeOffscreen(view.Width, view.Height);
        }

        public Vector2 StartOf(int x) => _columns[x].Point;
        public bool Belongs(int x, int group) => _columns[x].Used && _columns[x].Group == group;

        // 보조 버퍼의 비친 장면을 유리 자리에 옮긴다. 깊이는 거울 깊이 그대로 두어 거울 앞 물체만 그 위에 그려진다.
        public void Composite(int groupIndex, RaycastRenderResources main, int width)
        {
            Group group = _groups[groupIndex];
            Color tint = group.Mirror != null ? group.Mirror.Tint : Color.white;
            Color glass = group.Mirror != null ? group.Mirror.GlassColor : Color.black;
            float tr = tint.r, tg = tint.g, tb = tint.b;
            float gr = glass.r * 255f, gg = glass.g * 255f, gb = glass.b * 255f;
            for (int x = group.First; x < group.End; x++)
            {
                if (!Belongs(x, groupIndex)) continue;
                Column column = _columns[x];
                for (int y = column.First; y < column.End; y++)
                {
                    int index = y * width + x;
                    Color32 c = Target.Pixels[index];
                    main.Pixels[index] = new Color32(
                        (byte)Mathf.Min(255f, c.r * tr + gr),
                        (byte)Mathf.Min(255f, c.g * tg + gg),
                        (byte)Mathf.Min(255f, c.b * tb + gb), 255);
                }
            }
        }
    }
}
