using UnityEngine;

namespace Hyunwoo.Raycasting2D.Scripts
{
    // RaycastMesh2D(삼각형 메시)를 그린다. 벽·바닥·상자를 그린 뒤, 빌보드를 그리기 전에 부른다.
    // 정점을 화면에 투영해 삼각형을 칠하고, 깊이 버퍼(Depths)로 벽·상자와 가린다. 깊이는 벽과 같은 '앞쪽 거리'다.
    // 밝기: 위에서 오는 빛과 눈 쪽 빛으로 면의 기울기를 나누고, 빌보드처럼 장소 밝기(RaycastLight2D)와 거리 어둠을 곱한다.
    public sealed class RaycastMeshRenderer2D
    {
        private const float Near = 0.04f;

        private struct Vertex
        {
            public float Depth, Side, Height;
            public Vector2 UV;
            public float Brightness;
            public Vector2 Screen;

            public void Project(RaycastView2D view)
            {
                float scale = view.PixelLength / Depth;
                Screen.x = view.Width * 0.5f + Side * scale;
                Screen.y = view.Horizon + (Height - view.EyeHeight) * scale;
            }
        }

        private Vertex[] _vertices = System.Array.Empty<Vertex>();
        private readonly Vertex[] _triangle = new Vertex[3];
        private readonly Vertex[] _clipped = new Vertex[4];

        public void Draw(RaycastRenderResources resources, RaycastView2D view, RaycastLighting2D lighting)
        {
            var meshes = RaycastMesh2D.Active;
            for (int i = 0; i < meshes.Count; i++)
            {
                RaycastMesh2D mesh = meshes[i];
                if (mesh == null || !mesh.ShouldDraw) continue;
                DrawMesh(mesh, resources, view, lighting);
            }
        }

        private void DrawMesh(RaycastMesh2D mesh, RaycastRenderResources resources, RaycastView2D view,
            RaycastLighting2D lighting)
        {
            Vector3 center = mesh.BoundsCenter;
            float radius = mesh.BoundsRadius;
            Vector2 offset = new Vector2(center.x, center.y) - view.Origin;
            float centerDepth = Vector2.Dot(offset, view.Forward);
            if (centerDepth + radius <= Near || offset.magnitude - radius > view.MaxDistance) return;
            if (Occluded(offset, centerDepth, radius, mesh.MinZ, mesh.MaxZ, resources, view)) return;

            Texture2D texture = mesh.Texture;
            Color32[] pixels = resources.GetTexturePixels(texture);
            if (pixels == null) return;
            int texW = texture.width, texH = texture.height;

            int count = mesh.VertexCount;
            if (_vertices.Length < count) _vertices = new Vertex[count];

            Vector3[] vertices = mesh.Vertices;
            Vector3[] normals = mesh.Normals;
            float[] tint = mesh.Tint;
            var eye = new Vector3(view.Origin.x, view.Origin.y, view.EyeHeight);
            float place = 1f;
            Vector2 lastPlace = new Vector2(float.MaxValue, 0f);

            for (int i = 0; i < count; i++)
            {
                Vector3 p = vertices[i];
                Vector2 position = new Vector2(p.x, p.y);
                Vector2 offsetFromEye = position - view.Origin;
                ref Vertex vertex = ref _vertices[i];
                vertex.Depth = Vector2.Dot(offsetFromEye, view.Forward);
                vertex.Side = Vector2.Dot(offsetFromEye, view.Right);
                vertex.Height = p.z;
                vertex.UV = mesh.Uv[i];
                if (vertex.Depth > Near) vertex.Project(view);

                // 빛: 위에서 오는 빛 + 눈 쪽에서 오는 빛
                Vector3 n = normals[i];
                Vector3 toEye = eye - p;
                float length = toEye.magnitude;
                float facing = length > 0.0001f ? Vector3.Dot(n, toEye) / length : 1f;
                float diffuse = 0.42f * Mathf.Max(0f, n.z) + 0.58f * Mathf.Max(0f, facing);
                // 정면을 보는 면이 빌보드와 비슷한 밝기(1 언저리)가 되게 맞추고, 옆·아래를 향한 면만 어둡게 한다.
                float shade = (0.5f + 0.75f * diffuse) * tint[i];
                // 장소 밝기는 몸 전체가 비슷하니 가까운 정점끼리 나눠 쓴다.
                if ((position - lastPlace).sqrMagnitude > 0.04f)
                {
                    place = lighting.PlaceBrightness(position);
                    lastPlace = position;
                }
                vertex.Brightness = shade * place * lighting.DistanceShade(Mathf.Max(0f, vertex.Depth));
            }

            int[] triangles = mesh.Triangles;
            RaycastSprite2D pick = mesh.PickAs;

            for (int t = 0; t + 2 < triangles.Length; t += 3)
            {
                int a = triangles[t], b = triangles[t + 1], c = triangles[t + 2];
                Vertex first = _vertices[a], second = _vertices[b], third = _vertices[c];
                if (first.Depth <= Near && second.Depth <= Near && third.Depth <= Near) continue;

                // 뒷면은 건너뛴다 (실루엣 언저리는 남긴다)
                Vector3 n = normals[a] + normals[b] + normals[c];
                Vector3 mid = (vertices[a] + vertices[b] + vertices[c]) * (1f / 3f);
                Vector3 view3 = mid - eye;
                if (Vector3.Dot(n, view3) > 0.3f * n.magnitude * view3.magnitude) continue;

                if (first.Depth > Near && second.Depth > Near && third.Depth > Near)
                {
                    DrawTriangle(resources, view, first, second, third, pixels, texW, texH, pick);
                    continue;
                }

                // 눈앞 평면에 걸친 삼각형은 보이는 부분만 남긴다. 결과는 삼각형 또는 사각형이다.
                _triangle[0] = first;
                _triangle[1] = second;
                _triangle[2] = third;
                int visible = ClipNearPlane(view);
                for (int k = 1; k + 1 < visible; k++)
                    DrawTriangle(resources, view, _clipped[0], _clipped[k], _clipped[k + 1], pixels, texW, texH, pick);
            }
        }

        // 메시가 화면에 걸칠 수 있는 열(위아래 전부)이 모두 메시의 가장 가까운 점보다 가까운 것(벽·천장·바닥·상자)으로 칠해져 있으면
        // 통째로 가려진 것이다. 벽 너머의 메시를 정점 계산과 삼각형 칠하기 없이 건너뛴다. 하늘(깊이 비움)이나 유리 너머는 그대로 그린다.
        // 메시의 높이 범위(MinZ~MaxZ)를 알면 그 높이가 화면에 걸칠 수 있는 줄만 본다 (2026-12-04, 중정 풀 93포기가
        // 유리 벽 뒤에 가려졌을 때 화면 전체 줄을 훑느라 프레임을 먹던 것).
        private static bool Occluded(Vector2 offset, float centerDepth, float radius, float minZ, float maxZ,
            RaycastRenderResources resources, RaycastView2D view)
        {
            float nearDepth = centerDepth - radius;
            if (nearDepth <= Near * 4f) return false;
            float side = Vector2.Dot(offset, view.Right);
            float half = view.Width * 0.5f;
            float left = half + Mathf.Min((side - radius) / nearDepth, (side - radius) / (centerDepth + radius)) * view.PixelLength;
            float right = half + Mathf.Max((side + radius) / nearDepth, (side + radius) / (centerDepth + radius)) * view.PixelLength;
            int first = Mathf.Max(0, Mathf.FloorToInt(left) - 1), end = Mathf.Min(view.Width, Mathf.CeilToInt(right) + 2);
            if (first >= end) return false;
            int bottom = 0, top = view.Height;
            if (!float.IsInfinity(minZ) && !float.IsInfinity(maxZ))
            {
                float low = minZ - view.EyeHeight, high = maxZ - view.EyeHeight;
                float scaleNear = view.PixelLength / nearDepth, scaleFar = view.PixelLength / (centerDepth + radius);
                bottom = Mathf.Clamp(Mathf.FloorToInt(view.Horizon + Mathf.Min(low * scaleNear, low * scaleFar)) - 1, 0, view.Height);
                top = Mathf.Clamp(Mathf.CeilToInt(view.Horizon + Mathf.Max(high * scaleNear, high * scaleFar)) + 1, 0, view.Height);
                if (bottom >= top) return true;
            }
            return resources.IsAreaHidden(first, end, bottom, top, nearDepth);
        }

        private int ClipNearPlane(RaycastView2D view)
        {
            int count = 0;
            for (int i = 0; i < 3; i++)
            {
                Vertex from = _triangle[i], to = _triangle[(i + 1) % 3];
                bool fromVisible = from.Depth > Near;
                if (fromVisible) _clipped[count++] = from;
                if (fromVisible == (to.Depth > Near)) continue;

                float t = (Near - from.Depth) / (to.Depth - from.Depth);
                var edge = new Vertex
                {
                    Depth = Near,
                    Side = Mathf.Lerp(from.Side, to.Side, t),
                    Height = Mathf.Lerp(from.Height, to.Height, t),
                    UV = Vector2.Lerp(from.UV, to.UV, t),
                    Brightness = Mathf.Lerp(from.Brightness, to.Brightness, t)
                };
                edge.Project(view);
                _clipped[count++] = edge;
            }
            return count;
        }

        // 화면 삼각형 하나. 원근에 맞게 u, v를 거리로 나눠 보간하고, 깊이 버퍼보다 가까운 픽셀만 칠한다.
        private static void DrawTriangle(RaycastRenderResources resources, RaycastView2D view,
            Vertex a, Vertex b, Vertex c, Color32[] pixels, int texW, int texH, RaycastSprite2D pick)
        {
            float x0 = a.Screen.x, y0 = a.Screen.y;
            float x1 = b.Screen.x, y1 = b.Screen.y;
            float x2 = c.Screen.x, y2 = c.Screen.y;
            float area = (x1 - x0) * (y2 - y0) - (x2 - x0) * (y1 - y0);
            if (Mathf.Abs(area) < 0.0001f) return;

            int minX = Mathf.Max(0, Mathf.CeilToInt(Mathf.Min(x0, Mathf.Min(x1, x2)) - 0.5f));
            int maxX = Mathf.Min(view.Width - 1, Mathf.FloorToInt(Mathf.Max(x0, Mathf.Max(x1, x2)) - 0.5f));
            int minY = Mathf.Max(0, Mathf.CeilToInt(Mathf.Min(y0, Mathf.Min(y1, y2)) - 0.5f));
            int maxY = Mathf.Min(view.Height - 1, Mathf.FloorToInt(Mathf.Max(y0, Mathf.Max(y1, y2)) - 0.5f));
            if (minX > maxX || minY > maxY) return;

            float inv = 1f / area;
            float w0 = 1f / a.Depth, w1 = 1f / b.Depth, w2 = 1f / c.Depth;
            float uw0 = a.UV.x * w0, uw1 = b.UV.x * w1, uw2 = c.UV.x * w2;
            float vw0 = a.UV.y * w0, vw1 = b.UV.y * w1, vw2 = c.UV.y * w2;

            // 무게 e1, e2의 가로 한 픽셀당 변화량 (e0 = 1 - e1 - e2)
            float e1dx = (y2 - y0) * inv;
            float e2dx = -(y1 - y0) * inv;

            Color32[] target = resources.Pixels;
            float[] depths = resources.Depths;
            RaycastSprite2D[] sprites = resources.Sprites;
            int width = view.Width;
            const float edge = -0.0001f;

            for (int y = minY; y <= maxY; y++)
            {
                float py = y + 0.5f - y0;
                float px = minX + 0.5f - x0;
                float e1 = ((px) * (y2 - y0) - (x2 - x0) * (py)) * inv;
                float e2 = ((x1 - x0) * (py) - (px) * (y1 - y0)) * inv;
                int row = y * width;
                for (int x = minX; x <= maxX; x++, e1 += e1dx, e2 += e2dx)
                {
                    float e0 = 1f - e1 - e2;
                    if (e0 < edge || e1 < edge || e2 < edge) continue;
                    float w = e0 * w0 + e1 * w1 + e2 * w2;
                    if (w <= 0f) continue;
                    float depth = 1f / w;
                    int index = row + x;
                    if (depth >= depths[index]) continue;

                    float u = (e0 * uw0 + e1 * uw1 + e2 * uw2) * depth;
                    float v = (e0 * vw0 + e1 * vw1 + e2 * vw2) * depth;
                    int tx = Mathf.Clamp((int)(u * texW), 0, texW - 1);
                    int ty = Mathf.Clamp((int)(v * texH), 0, texH - 1);
                    Color32 color = pixels[ty * texW + tx];
                    if (color.a < 24) continue;

                    float brightness = Mathf.Clamp01(e0 * a.Brightness + e1 * b.Brightness + e2 * c.Brightness);
                    target[index] = RaycastLighting2D.Shade(color, brightness);
                    depths[index] = depth;
                    sprites[index] = brightness > 0f ? pick : null;
                }
            }
        }
    }
}
