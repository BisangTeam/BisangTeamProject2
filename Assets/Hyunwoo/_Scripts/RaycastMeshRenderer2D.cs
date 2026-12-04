using UnityEngine;

namespace Hyunwoo.Raycasting2D.Scripts
{
    // RaycastMesh2D(삼각형 메시)를 그린다. 벽·바닥·상자를 그린 뒤, 빌보드를 그리기 전에 부른다.
    // 정점을 화면에 투영해 삼각형을 칠하고, 깊이 버퍼(Depths)로 벽·상자와 가린다. 깊이는 벽과 같은 '앞쪽 거리'다.
    // 밝기: 위에서 오는 빛과 눈 쪽 빛으로 면의 기울기를 나누고, 빌보드처럼 장소 밝기(RaycastLight2D)와 거리 어둠을 곱한다.
    public sealed class RaycastMeshRenderer2D
    {
        private const float Near = 0.04f;

        private struct Vert
        {
            public float D, S, Z, U, V, B;
        }

        private float[] _x = System.Array.Empty<float>();
        private float[] _y = System.Array.Empty<float>();
        private float[] _d = System.Array.Empty<float>();
        private float[] _s = System.Array.Empty<float>();
        private float[] _b = System.Array.Empty<float>();
        private readonly Vert[] _poly = new Vert[4];
        private readonly Vert[] _clipped = new Vert[5];

        public void Draw(RaycastRenderResources resources, RaycastView2D view, RaycastLighting2D lighting) =>
            Draw(resources, view, lighting, default);

        public void Draw(RaycastRenderResources resources, RaycastView2D view, RaycastLighting2D lighting, RaycastClip2D clip)
        {
            var meshes = RaycastMesh2D.Active;
            for (int i = 0; i < meshes.Count; i++)
            {
                RaycastMesh2D mesh = meshes[i];
                if (mesh == null || !mesh.ShouldDraw) continue;
                DrawMesh(mesh, resources, view, lighting, clip);
            }
        }

        private void DrawMesh(RaycastMesh2D mesh, RaycastRenderResources resources, RaycastView2D view,
            RaycastLighting2D lighting, RaycastClip2D clip)
        {
            Vector3 center = mesh.BoundsCenter;
            float radius = mesh.BoundsRadius;
            Vector2 offset = new Vector2(center.x, center.y) - view.Origin;
            float centerDepth = Vector2.Dot(offset, view.Forward);
            if (centerDepth + radius <= Near || offset.magnitude - radius > view.MaxDistance) return;
            if (!clip.Keeps(center)) return;
            if (!clip.Active && Occluded(offset, centerDepth, radius, mesh.MinZ, mesh.MaxZ, resources, view)) return;

            Texture2D texture = mesh.Texture;
            Color32[] pixels = resources.GetTexturePixels(texture);
            if (pixels == null) return;
            int texW = texture.width, texH = texture.height;

            int count = mesh.VertexCount;
            if (_x.Length < count)
            {
                _x = new float[count];
                _y = new float[count];
                _d = new float[count];
                _s = new float[count];
                _b = new float[count];
            }

            Vector3[] vertices = mesh.Vertices;
            Vector3[] normals = mesh.Normals;
            float[] tint = mesh.Tint;
            var eye = new Vector3(view.Origin.x, view.Origin.y, view.EyeHeight);
            Vector2 forward = view.Forward, right = view.Right, origin = view.Origin;
            float half = view.Width * 0.5f, pixelLength = view.PixelLength, horizon = view.Horizon, eyeHeight = view.EyeHeight;
            float place = 1f;
            Vector2 lastPlace = new Vector2(float.MaxValue, 0f);

            for (int i = 0; i < count; i++)
            {
                Vector3 p = vertices[i];
                float rx = p.x - origin.x, ry = p.y - origin.y;
                float d = rx * forward.x + ry * forward.y;
                float s = rx * right.x + ry * right.y;
                _d[i] = d;
                _s[i] = s;
                if (d > Near)
                {
                    float scale = pixelLength / d;
                    _x[i] = half + s * scale;
                    _y[i] = horizon + (p.z - eyeHeight) * scale;
                }

                // 빛: 위에서 오는 빛 + 눈 쪽에서 오는 빛
                Vector3 n = normals[i];
                Vector3 toEye = eye - p;
                float length = toEye.magnitude;
                float facing = length > 0.0001f ? (n.x * toEye.x + n.y * toEye.y + n.z * toEye.z) / length : 1f;
                float diffuse = 0.42f * Mathf.Max(0f, n.z) + 0.58f * Mathf.Max(0f, facing);
                // 정면을 보는 면이 빌보드와 비슷한 밝기(1 언저리)가 되게 맞추고, 옆·아래를 향한 면만 어둡게 한다.
                float shade = (0.5f + 0.75f * diffuse) * tint[i];
                // 장소 밝기는 몸 전체가 비슷하니 가까운 정점끼리 나눠 쓴다.
                if ((p.x - lastPlace.x) * (p.x - lastPlace.x) + (p.y - lastPlace.y) * (p.y - lastPlace.y) > 0.04f)
                {
                    place = lighting.PlaceBrightness(new Vector2(p.x, p.y));
                    lastPlace = new Vector2(p.x, p.y);
                }
                _b[i] = shade * place * lighting.DistanceShade(Mathf.Max(0f, d));
            }

            int[] triangles = mesh.Triangles;
            Vector2[] uv = mesh.Uv;
            RaycastSprite2D pick = mesh.PickAs;
            int firstColumn = Mathf.Max(0, clip.FirstColumn), endColumn = clip.EndColumn(view.Width);

            for (int t = 0; t + 2 < triangles.Length; t += 3)
            {
                int a = triangles[t], b = triangles[t + 1], c = triangles[t + 2];
                float da = _d[a], db = _d[b], dc = _d[c];
                if (da <= Near && db <= Near && dc <= Near) continue;

                // 뒷면은 건너뛴다 (실루엣 언저리는 남긴다)
                Vector3 n = normals[a] + normals[b] + normals[c];
                Vector3 mid = (vertices[a] + vertices[b] + vertices[c]) * (1f / 3f);
                Vector3 view3 = mid - eye;
                if (n.x * view3.x + n.y * view3.y + n.z * view3.z > 0.3f * n.magnitude * view3.magnitude) continue;

                if (da > Near && db > Near && dc > Near)
                {
                    Raster(resources, view, firstColumn, endColumn,
                        _x[a], _y[a], da, uv[a].x, uv[a].y, _b[a],
                        _x[b], _y[b], db, uv[b].x, uv[b].y, _b[b],
                        _x[c], _y[c], dc, uv[c].x, uv[c].y, _b[c],
                        pixels, texW, texH, pick);
                    continue;
                }

                // 눈앞 평면에 걸친 삼각형은 잘라서 그린다 (붙잡힐 때처럼 바짝 다가왔을 때).
                _poly[0] = Make(vertices[a], da, _s[a], uv[a], _b[a]);
                _poly[1] = Make(vertices[b], db, _s[b], uv[b], _b[b]);
                _poly[2] = Make(vertices[c], dc, _s[c], uv[c], _b[c]);
                int clippedCount = ClipNear(_poly, 3, _clipped);
                for (int k = 1; k + 1 < clippedCount; k++)
                {
                    Vert v0 = _clipped[0], v1 = _clipped[k], v2 = _clipped[k + 1];
                    Project(v0, view, out float x0, out float y0);
                    Project(v1, view, out float x1, out float y1);
                    Project(v2, view, out float x2, out float y2);
                    Raster(resources, view, firstColumn, endColumn,
                        x0, y0, v0.D, v0.U, v0.V, v0.B,
                        x1, y1, v1.D, v1.U, v1.V, v1.B,
                        x2, y2, v2.D, v2.U, v2.V, v2.B,
                        pixels, texW, texH, pick);
                }
            }
        }

        // 메시가 화면에 걸칠 수 있는 열(위아래 전부)이 모두 메시의 가장 가까운 점보다 가까운 것(벽·천장·바닥·상자)으로 칠해져 있으면
        // 통째로 가려진 것이다. 벽 너머의 메시를 정점 계산과 삼각형 칠하기 없이 건너뛴다. 하늘(깊이 비움)이나 유리 너머는 그대로 그린다.
        // 거울 패스는 버퍼가 일부 열만 채워져 있어서 쓰지 않는다 (호출하는 쪽에서 clip.Active면 건너뛴다).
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
            float[] depths = resources.Depths;
            int width = view.Width;
            // 눈높이 줄을 먼저 본다. 보이는 메시는 대개 여기서 바로 끝난다.
            int horizonY = Mathf.Clamp(Mathf.FloorToInt(view.Horizon), 0, view.Height - 1);
            if (horizonY >= bottom && horizonY < top)
            {
                int horizonRow = horizonY * width;
                for (int x = first; x < end; x++)
                    if (depths[horizonRow + x] > nearDepth) return false;
            }
            for (int y = bottom; y < top; y++)
            {
                int row = y * width;
                for (int x = first; x < end; x++)
                    if (depths[row + x] > nearDepth) return false;
            }
            return true;
        }

        private static Vert Make(Vector3 p, float d, float s, Vector2 uv, float b) =>
            new() { D = d, S = s, Z = p.z, U = uv.x, V = uv.y, B = b };

        private static void Project(Vert v, RaycastView2D view, out float x, out float y)
        {
            float scale = view.PixelLength / v.D;
            x = view.Width * 0.5f + v.S * scale;
            y = view.Horizon + (v.Z - view.EyeHeight) * scale;
        }

        private static int ClipNear(Vert[] input, int count, Vert[] output)
        {
            int n = 0;
            for (int i = 0; i < count; i++)
            {
                Vert cur = input[i], next = input[(i + 1) % count];
                bool curIn = cur.D > Near, nextIn = next.D > Near;
                if (curIn) output[n++] = cur;
                if (curIn == nextIn) continue;
                float t = (Near - cur.D) / (next.D - cur.D);
                output[n++] = new Vert
                {
                    D = Near,
                    S = Mathf.Lerp(cur.S, next.S, t),
                    Z = Mathf.Lerp(cur.Z, next.Z, t),
                    U = Mathf.Lerp(cur.U, next.U, t),
                    V = Mathf.Lerp(cur.V, next.V, t),
                    B = Mathf.Lerp(cur.B, next.B, t)
                };
            }
            return n;
        }

        // 화면 삼각형 하나. 원근에 맞게 u, v를 거리로 나눠 보간하고, 깊이 버퍼보다 가까운 픽셀만 칠한다.
        private static void Raster(RaycastRenderResources resources, RaycastView2D view, int firstColumn, int endColumn,
            float x0, float y0, float d0, float u0, float v0, float b0,
            float x1, float y1, float d1, float u1, float v1, float b1,
            float x2, float y2, float d2, float u2, float v2, float b2,
            Color32[] pixels, int texW, int texH, RaycastSprite2D pick)
        {
            float area = (x1 - x0) * (y2 - y0) - (x2 - x0) * (y1 - y0);
            if (Mathf.Abs(area) < 0.0001f) return;

            int minX = Mathf.Max(firstColumn, Mathf.CeilToInt(Mathf.Min(x0, Mathf.Min(x1, x2)) - 0.5f));
            int maxX = Mathf.Min(endColumn - 1, Mathf.FloorToInt(Mathf.Max(x0, Mathf.Max(x1, x2)) - 0.5f));
            int minY = Mathf.Max(0, Mathf.CeilToInt(Mathf.Min(y0, Mathf.Min(y1, y2)) - 0.5f));
            int maxY = Mathf.Min(view.Height - 1, Mathf.FloorToInt(Mathf.Max(y0, Mathf.Max(y1, y2)) - 0.5f));
            if (minX > maxX || minY > maxY) return;

            float inv = 1f / area;
            float w0 = 1f / d0, w1 = 1f / d1, w2 = 1f / d2;
            float uw0 = u0 * w0, uw1 = u1 * w1, uw2 = u2 * w2;
            float vw0 = v0 * w0, vw1 = v1 * w1, vw2 = v2 * w2;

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
                    int tx = (int)(u * texW);
                    int ty = (int)(v * texH);
                    if (tx < 0) tx = 0; else if (tx >= texW) tx = texW - 1;
                    if (ty < 0) ty = 0; else if (ty >= texH) ty = texH - 1;
                    Color32 color = pixels[ty * texW + tx];
                    if (color.a < 24) continue;

                    float brightness = e0 * b0 + e1 * b1 + e2 * b2;
                    if (brightness < 0f) brightness = 0f; else if (brightness > 1f) brightness = 1f;
                    target[index] = RaycastLighting2D.Shade(color, brightness);
                    depths[index] = depth;
                    sprites[index] = brightness > 0f ? pick : null;
                }
            }
        }
    }
}
