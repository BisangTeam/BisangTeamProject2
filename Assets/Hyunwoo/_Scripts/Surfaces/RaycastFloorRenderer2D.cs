using Hyunwoo._Scripts.Lighting;
using Hyunwoo._Scripts.RenderCore;
using Hyunwoo.Raycasting2D.Scripts;
using UnityEngine;

namespace Hyunwoo._Scripts.Surfaces
{
    public static class RaycastFloorRenderer2D
    {
        public static void Draw(RaycastRenderResources resources, RaycastView2D view, RaycastLighting2D lighting,
            Texture2D floorTexture, Texture2D ceilingTexture, float surfaceTileSize, RaycastSurfaceMap floorMap = null,
            RaycastSurfaceMap skyMap = null,
            IRaycastCeilingOverlay ceilingOverlay = null)
        {
            resources.Clear();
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
                IRaycastCeilingOverlay overlay = isFloor ? null : ceilingOverlay;

                Vector2 ray = leftRay + rayStep * 0.5f;
                float brightness = lighting.DistanceShade(depth);

                float depthSquared = depth * depth;
                float maxDistanceSquared = view.MaxDistance * view.MaxDistance;

                if (brightness <= 0f)
                {
                    int rowStart = y * view.Width;
                    for (int x = 0; x < view.Width; x++) resources.Depths[rowStart + x] = depth;
                    continue;
                }

                float place = 1f;
                for (int x = 0; x < view.Width; x++, ray += rayStep)
                {
                    if (depthSquared * ray.sqrMagnitude > maxDistanceSquared)
                        continue;

                    Vector2 worldPoint = view.Origin + ray * depth;
                    if (x % 2 == 0) place = lighting.PlaceBrightness(worldPoint);
                    int index = y * view.Width + x;
                    if (skyRow && skyMap.TryGet(worldPoint, out Texture2D skyTexture, out Color32[] skyPixels))
                    {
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
