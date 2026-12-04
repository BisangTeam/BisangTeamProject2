using UnityEngine;

namespace Hyunwoo.Raycasting2D.Scripts
{
    public static class RaycastFloorRenderer2D
    {
        public static void Draw(RaycastRenderResources resources, RaycastView2D view, RaycastLighting2D lighting,
            Texture2D floorTexture, Texture2D ceilingTexture, float surfaceTileSize, RaycastSurfaceMap floorMap = null,
            RaycastSurfaceMap skyMap = null, int firstColumn = 0, int endColumn = -1, bool clear = true,
            IRaycastCeilingOverlay ceilingOverlay = null)
        {
            // 거울에 비친 장면은 화면 일부 열만, 버퍼를 비우지 않고 그린다 (RaycastMirrorPass2D).
            if (clear) resources.Clear();
            int first = Mathf.Clamp(firstColumn, 0, view.Width);
            int end = endColumn < 0 ? view.Width : Mathf.Clamp(endColumn, first, view.Width);

            Color32[] floorPixels = resources.GetTexturePixels(floorTexture);
            Color32[] ceilingPixels = resources.GetTexturePixels(ceilingTexture);

            float tileSize = Mathf.Max(0.01f, surfaceTileSize);
            bool tiledFloor = floorMap != null && !floorMap.IsEmpty;
            bool openSky = skyMap != null && !skyMap.IsEmpty;
            var sampler = new TextureSampler();

            Vector2 leftRay = view.Forward - view.Right * view.HalfPlaneWidth;
            Vector2 rayStep = view.Right * (2f * view.HalfPlaneWidth / view.Width);

            for (int y = 0; y < view.Height; y++)
            {
                if (!TryCalculateDepth(view, y, out float depth, out bool isFloor))
                    continue;

                Texture2D source = isFloor ? floorTexture : ceilingTexture;
                Color32[] colors = isFloor ? floorPixels : ceilingPixels;
                RaycastSurfaceMap rowMap = isFloor && tiledFloor ? floorMap : null;
                bool skyRow = !isFloor && openSky;
                // 천장 위에 다른 그림을 얹는다 (선택 사항, 환풍구 철망 따위). 없으면 예전과 같다.
                IRaycastCeilingOverlay overlay = isFloor ? null : ceilingOverlay;

                Vector2 ray = leftRay + rayStep * 0.5f;
                float brightness = lighting.DistanceShade(depth);

                float depthSquared = depth * depth;
                float maxDistanceSquared = view.MaxDistance * view.MaxDistance;

                // 거리 어둠 너머의 줄은 어차피 검은색이다. 깊이만 기록하고 텍스처·조명 계산은 건너뛴다.
                if (brightness <= 0f)
                {
                    int rowStart = y * view.Width;
                    for (int x = first; x < end; x++) resources.Depths[rowStart + x] = depth;
                    continue;
                }

                float place = 1f;
                ray += rayStep * first;
                for (int x = first; x < end; x++, ray += rayStep)
                {
                    if (depthSquared * ray.sqrMagnitude > maxDistanceSquared)
                        continue;

                    // 조명은 두 픽셀마다 한 번 계산해 옆 픽셀과 나눠 쓴다.
                    Vector2 worldPoint = view.Origin + ray * depth;
                    if ((x & 1) == 0 || x == first) place = lighting.PlaceBrightness(worldPoint);
                    int index = y * view.Width + x;
                    if (skyRow && skyMap.TryGet(worldPoint, out Texture2D skyTexture, out Color32[] skyPixels))
                    {
                        // 하늘: 전등에 밝아지지 않고 거리로만 어두워진다. 깊이를 비워 두어 벽보다 키 큰 물체도 잘리지 않는다.
                        Color32 sky = sampler.Sample(worldPoint, tileSize * 4f, skyTexture, skyPixels, null);
                        resources.Depths[index] = float.MaxValue;
                        resources.Pixels[index] = RaycastLighting2D.Shade(sky, brightness);
                        continue;
                    }
                    Color32 color = overlay != null && overlay.TryCeiling(worldPoint, out Color32 over)
                        ? over
                        : sampler.Sample(worldPoint, tileSize, source, colors, rowMap);
                    resources.Depths[index] = depth;
                    resources.Pixels[index] = RaycastLighting2D.Shade(color, brightness * place);
                }
            }
        }   

        private static bool TryCalculateDepth(RaycastView2D view, int y, out float depth, out bool isFloor)
        {
            float fromHorizon = y + 0.5f - view.Horizon;

            if (Mathf.Abs(fromHorizon) < 0.0001f)
            {
                depth = 0;
                isFloor = false;
                return false;
            }

            isFloor = fromHorizon < 0f;
            float distanceToPlane = isFloor ? view.EyeHeight : view.WallHeight - view.EyeHeight;
            depth = distanceToPlane * view.PixelLength / Mathf.Abs(fromHorizon);

            return true;
        }

        private struct TextureSampler
        {
            private Color32[] _pixels;
            private int _width;
            private int _height;

            public Color32 Sample(Vector2 worldPoint, float tileSize, Texture2D source, Color32[] pixels, RaycastSurfaceMap floorMap)
            {
                if (floorMap != null && floorMap.TryGet(worldPoint, out Texture2D tileTexture, out Color32[] tilePixels))
                {
                    source = tileTexture;
                    pixels = tilePixels;
                }
                if (pixels == null) return new Color32(0, 0, 0, 255);

                if (pixels != _pixels)
                {
                    _pixels = pixels;
                    _width = source.width;
                    _height = source.height;
                }

                Vector2 texturePoint = worldPoint / tileSize;
                float u = Mathf.Repeat(texturePoint.x, 1f);
                float v = Mathf.Repeat(texturePoint.y, 1f);
                int x = Mathf.Min((int)(u * _width), _width - 1);
                int y = Mathf.Min((int)(v * _height), _height - 1);
                return pixels[y * _width + x];
            }
        }
    }
}
