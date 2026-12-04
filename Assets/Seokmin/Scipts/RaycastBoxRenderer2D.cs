using UnityEngine;

namespace Hyunwoo.Raycasting2D.Scripts
{
    // RaycastBox2DYsm들을 그린다. 벽을 그린 뒤, 스프라이트를 그리기 전에 호출한다.
    // 열마다 레이를 박스의 로컬 좌표로 옮겨 사각형과의 교차(진입 tn, 이탈 tf)를 구하고
    //   1) 앞면 (tn)  2) 윗면 (바닥 캐스팅과 같은 공식, 높이만 박스 윗면)  3) 뒷면 (tf, 뚫린 틈으로 보이는 곳)
    // 을 그린다. 깊이 버퍼(Depths)로 가림을 판단하므로 박스끼리 정렬할 필요가 없다.
    public sealed class RaycastBoxRenderer2D
    {
        public void Draw(RaycastRenderResources resources, RaycastView2D view, RaycastLighting2D lighting) =>
            Draw(resources, view, lighting, default);

        // clip: 거울에 비친 장면을 그릴 때 거울 면 앞쪽만 남기고 일부 열만 그린다 (Hyunwoo RaycastMirrorPass2D). 기본값이면 예전과 같다.
        public void Draw(RaycastRenderResources resources, RaycastView2D view, RaycastLighting2D lighting, RaycastClip2D clip)
        {
            // 벽·빌보드와 같은 눈높이(심장 박동 흔들림 포함)를 쓴다.
            float eye = view.EyeHeight;

            foreach (RaycastBox2D box in RaycastBox2D.Active)
            {
                if (box == null || !box.isActiveAndEnabled) continue;
                DrawBox(box, resources, view, lighting, eye, clip);
            }
        }

        private static void DrawBox(RaycastBox2D box, RaycastRenderResources resources, RaycastView2D view,
            RaycastLighting2D lighting, float eye, RaycastClip2D clip)
        {
            Transform t = box.transform;
            Vector2 center = t.position;
            if (!clip.Keeps(center)) return;
            float hx = Mathf.Max(0.001f, box.Size.x * 0.5f);
            float hy = Mathf.Max(0.001f, box.Size.y * 0.5f);
            float radius = Mathf.Sqrt(hx * hx + hy * hy);

            Vector2 offset = center - view.Origin;
            float centerDepth = Vector2.Dot(offset, view.Forward);
            if (centerDepth + radius <= 0.01f || offset.magnitude - radius > view.MaxDistance) return;
            Vector2 axisX = ((Vector2)t.right).normalized;
            Vector2 axisY = ((Vector2)t.up).normalized;

            // 화면에서 박스가 차지할 수 있는 열 범위만 검사한다.
            int firstX = 0, endX = view.Width;
            float nearDepth = centerDepth - radius;
            if (nearDepth > 0.01f)
            {
                float side = Vector2.Dot(offset, view.Right);
                float farDepth = centerDepth + radius;
                float minSide = side - radius, maxSide = side + radius;
                float minX = view.Width * 0.5f + view.PixelLength * (minSide < 0f ? minSide / nearDepth : minSide / farDepth);
                float maxX = view.Width * 0.5f + view.PixelLength * (maxSide > 0f ? maxSide / nearDepth : maxSide / farDepth);
                firstX = Mathf.Clamp(Mathf.FloorToInt(minX) - 1, 0, view.Width);
                endX = Mathf.Clamp(Mathf.CeilToInt(maxX) + 1, 0, view.Width);
            }
            firstX = Mathf.Max(firstX, clip.FirstColumn);
            endX = Mathf.Min(endX, clip.EndColumn(view.Width));
            if (firstX >= endX) return;
            // 벽 뒤에 통째로 가려진 상자는 건너뛴다 (그림은 같고 계산만 준다, Hyunwoo 2026-12-04).
            if (nearDepth > 0.05f && Occluded(box, eye, nearDepth, centerDepth + radius, firstX, endX, resources, view)) return;

            var faces = new BoxFaces(box, resources);

            // 레이 시작점을 박스 로컬 좌표로
            float originX = Vector2.Dot(-offset, axisX);
            float originY = Vector2.Dot(-offset, axisY);

            for (int x = firstX; x < endX; x++)
            {
                // Forward 성분이 1인 레이 → 교차 거리 t가 곧 수직 깊이 (어안 보정 자동)
                float screenX = ((x + 0.5f) / view.Width * 2f - 1f) * view.HalfPlaneWidth;
                Vector2 ray = view.Forward + view.Right * screenX;
                float dirX = Vector2.Dot(ray, axisX);
                float dirY = Vector2.Dot(ray, axisY);

                float invX = 1f / (Mathf.Abs(dirX) < 1e-6f ? 1e-6f : dirX);
                float invY = 1f / (Mathf.Abs(dirY) < 1e-6f ? 1e-6f : dirY);
                float tx1 = (-hx - originX) * invX, tx2 = (hx - originX) * invX;
                float ty1 = (-hy - originY) * invY, ty2 = (hy - originY) * invY;
                float txNear = Mathf.Min(tx1, tx2), txFar = Mathf.Max(tx1, tx2);
                float tyNear = Mathf.Min(ty1, ty2), tyFar = Mathf.Max(ty1, ty2);
                float tn = Mathf.Max(txNear, tyNear);
                float tf = Mathf.Min(txFar, tyFar);
                if (tf <= Mathf.Max(tn, 0.01f) || tn > view.MaxDistance) continue;

                bool nearIsX = txNear > tyNear;
                bool farIsX = txFar < tyFar;

                // 1) 앞면
                if (tn > 0.01f)
                    DrawFace(x, tn, nearIsX, true, dirX, dirY, originX, originY, hx, hy, axisX, axisY,
                        box, faces, resources, view, lighting, eye, center);

                // 2) 윗면
                DrawTop(x, ray, tn, tf, originX, originY, dirX, dirY, hx, hy, box, faces, resources, view, lighting, eye, center, axisX, axisY);

                // 3) 뒷면 (앞면이 뚫린 곳으로만 보임 → 깊이 테스트가 알아서 처리)
                DrawFace(x, tf, farIsX, false, dirX, dirY, originX, originY, hx, hy, axisX, axisY,
                    box, faces, resources, view, lighting, eye, center);
            }
        }

        // 상자가 화면에 걸칠 수 있는 칸(열 범위 × 위아래 줄 범위)이 모두 상자의 가장 가까운 점보다 가까운 것으로
        // 이미 칠해져 있으면 보이지 않는다. 한 칸이라도 더 멀면(또는 비어 있으면) 그린다.
        private static bool Occluded(RaycastBox2D box, float eye, float nearDepth, float farDepth, int firstX, int endX,
            RaycastRenderResources resources, RaycastView2D view)
        {
            float low = box.Elevation - eye, high = box.Elevation + box.Height - eye;
            float scaleNear = view.PixelLength / nearDepth, scaleFar = view.PixelLength / Mathf.Max(nearDepth, farDepth);
            float bottom = view.Horizon + Mathf.Min(low * scaleNear, low * scaleFar);
            float top = view.Horizon + Mathf.Max(high * scaleNear, high * scaleFar);
            int first = Mathf.Clamp(Mathf.FloorToInt(bottom) - 1, 0, view.Height);
            int end = Mathf.Clamp(Mathf.CeilToInt(top) + 1, 0, view.Height);
            if (first >= end) return true;
            float[] depths = resources.Depths;
            int width = view.Width;
            // 눈높이 줄(대개 여기서 보이는 것이 걸린다)부터 본다
            int horizon = Mathf.FloorToInt(view.Horizon);
            if (horizon >= first && horizon < end)
                for (int x = firstX; x < endX; x++)
                    if (depths[horizon * width + x] > nearDepth) return false;
            for (int y = first; y < end; y++)
            {
                int row = y * width;
                for (int x = firstX; x < endX; x++)
                    if (depths[row + x] > nearDepth) return false;
            }
            return true;
        }

        private static void DrawFace(int x, float depth, bool isXFace, bool isNear, float dirX, float dirY,
            float originX, float originY, float hx, float hy, Vector2 axisX, Vector2 axisY,
            RaycastBox2D box, BoxFaces faces, RaycastRenderResources resources, RaycastView2D view,
            RaycastLighting2D lighting, float eye, Vector2 center)
        {
            float hitX = originX + dirX * depth;
            float hitY = originY + dirY * depth;

            // 이 면의 바깥쪽 법선 부호 (진입면은 레이 반대쪽, 이탈면은 레이 쪽)
            float sign = isXFace ? (dirX > 0f ? 1f : -1f) : (dirY > 0f ? 1f : -1f);
            if (isNear) sign = -sign;

            // 바깥에서 봤을 때 왼쪽 → 오른쪽으로 u가 커지게
            float u;
            Texture2D texture;
            Color32[] pixels;
            if (isXFace)
            {
                u = sign > 0f ? (hitY + hy) / (2f * hy) : (hy - hitY) / (2f * hy);
                texture = faces.Side; pixels = faces.SidePixels;
            }
            else
            {
                u = sign > 0f ? (hx - hitX) / (2f * hx) : (hitX + hx) / (2f * hx);
                texture = sign > 0f ? faces.Front : faces.Back;
                pixels = sign > 0f ? faces.FrontPixels : faces.BackPixels;
            }

            Vector2 normal = (isXFace ? axisX : axisY) * sign;
            // 벽처럼 주변 조명(RaycastLight2D)과 장소의 기본 밝기를 곱한다.
            Vector2 worldHit = center + axisX * hitX + axisY * hitY;
            float brightness = lighting.WallShade(normal, depth) * lighting.PlaceBrightness(worldHit);

            float scale = view.PixelLength / depth;
            float bottom = view.Horizon + (box.Elevation - eye) * scale;
            float top = view.Horizon + (box.Elevation + box.Height - eye) * scale;
            int first = Mathf.Clamp(Mathf.CeilToInt(bottom - 0.5f), 0, view.Height);
            int end = Mathf.Clamp(Mathf.CeilToInt(top - 0.5f), 0, view.Height);
            if (first >= end) return;

            int textureX = pixels != null ? Mathf.Clamp((int)(u * texture.width), 0, texture.width - 1) : 0;

            for (int y = first; y < end; y++)
            {
                int index = y * view.Width + x;
                if (depth >= resources.Depths[index]) continue;

                Color32 color = box.FallbackColor;
                if (pixels != null)
                {
                    int textureY = Mathf.Clamp((int)((y + 0.5f - bottom) / (top - bottom) * texture.height), 0, texture.height - 1);
                    color = pixels[textureY * texture.width + textureX];
                }
                DrawPixel(resources, index, color, brightness, depth);
            }
        }

        private static void DrawTop(int x, Vector2 ray, float tn, float tf, float originX, float originY,
            float dirX, float dirY, float hx, float hy, RaycastBox2D box, BoxFaces faces,
            RaycastRenderResources resources, RaycastView2D view, RaycastLighting2D lighting, float eye,
            Vector2 center, Vector2 axisX, Vector2 axisY)
        {
            if (!box.DrawTop) return;
            float topZ = box.Elevation + box.Height;
            float drop = eye - topZ;                       // 눈보다 낮아야 윗면이 보인다
            if (drop <= 0f) return;

            // 가까운 모서리는 화면 아래, 먼 모서리는 지평선 쪽
            float nearDepth = Mathf.Max(tn, 0.01f);
            int first = Mathf.Clamp(Mathf.CeilToInt(view.Horizon - drop * view.PixelLength / nearDepth - 0.5f), 0, view.Height);
            int end = Mathf.Clamp(Mathf.CeilToInt(view.Horizon - drop * view.PixelLength / tf - 0.5f), 0, view.Height);

            Texture2D texture = faces.Top;
            Color32[] pixels = faces.TopPixels;

            for (int y = first; y < end; y++)
            {
                float fromHorizon = view.Horizon - (y + 0.5f);
                if (fromHorizon <= 0f) continue;
                float depth = drop * view.PixelLength / fromHorizon;   // 바닥 캐스팅과 같은 공식

                int index = y * view.Width + x;
                if (depth >= resources.Depths[index]) continue;

                float localX = originX + dirX * depth;
                float localY = originY + dirY * depth;
                float u = (localX + hx) / (2f * hx);
                float v = (localY + hy) / (2f * hy);
                if (u < 0f || u > 1f || v < 0f || v > 1f) continue;

                Color32 color = box.FallbackColor;
                if (pixels != null)
                {
                    int textureX = Mathf.Min((int)(u * texture.width), texture.width - 1);
                    int textureY = Mathf.Min((int)(v * texture.height), texture.height - 1);
                    color = pixels[textureY * texture.width + textureX];
                }
                // 픽셀마다 transform을 묻지 않고 DrawBox에서 구한 가운데·축을 쓴다 (같은 값)
                Vector2 worldPoint = center + axisX * localX + axisY * localY;
                DrawPixel(resources, index, color, lighting.DistanceShade(depth) * lighting.PlaceBrightness(worldPoint), depth);
            }
        }

        // RaycastObjectRenderer2D와 같은 규칙: 알파 0은 건너뜀, 반투명은 섞기, 불투명만 깊이 기록
        private static void DrawPixel(RaycastRenderResources resources, int index, Color32 color, float brightness, float depth)
        {
            if (color.a == 0) return;
            byte alpha = color.a;
            color = RaycastLighting2D.Shade(color, Mathf.Clamp01(brightness));
            if (alpha < 255)
            {
                Color32 behind = resources.Pixels[index];
                color.r = (byte)((color.r * alpha + behind.r * (255 - alpha)) / 255);
                color.g = (byte)((color.g * alpha + behind.g * (255 - alpha)) / 255);
                color.b = (byte)((color.b * alpha + behind.b * (255 - alpha)) / 255);
            }
            resources.Pixels[index] = color;
            if (alpha == 255) resources.Depths[index] = depth;
        }

        private readonly struct BoxFaces
        {
            public readonly Texture2D Front, Back, Side, Top;
            public readonly Color32[] FrontPixels, BackPixels, SidePixels, TopPixels;

            public BoxFaces(RaycastBox2D box, RaycastRenderResources resources)
            {
                Front = box.FrontTexture; Back = box.BackTexture; Side = box.SideTexture; Top = box.TopTexture;
                FrontPixels = resources.GetTexturePixels(Front);
                BackPixels = resources.GetTexturePixels(Back);
                SidePixels = resources.GetTexturePixels(Side);
                TopPixels = resources.GetTexturePixels(Top);
            }
        }
    }
}