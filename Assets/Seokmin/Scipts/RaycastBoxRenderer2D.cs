using Hyunwoo._Scripts.Lighting;
using Hyunwoo._Scripts.RenderCore;
using UnityEngine;

namespace Hyunwoo.Raycasting2D.Scripts
{
    public sealed class RaycastBoxRenderer2D
    {
        public void Draw(RaycastRenderResources resources, RaycastView2D view, RaycastLighting2D lighting)
        {
            float eye = view.EyeHeight;

            foreach (RaycastBox2D box in RaycastBox2D.Active)
            {
                if (box == null || !box.isActiveAndEnabled) continue;
                DrawBox(box, resources, view, lighting, eye);
            }
        }

        private static void DrawBox(RaycastBox2D box, RaycastRenderResources resources, RaycastView2D view,
            RaycastLighting2D lighting, float eye)
        {
            Transform t = box.transform;
            Vector2 center = t.position;
            float hx = Mathf.Max(0.001f, box.Size.x * 0.5f);
            float hy = Mathf.Max(0.001f, box.Size.y * 0.5f);
            float radius = Mathf.Sqrt(hx * hx + hy * hy);

            Vector2 offset = center - view.Origin;
            float centerDepth = Vector2.Dot(offset, view.Forward);
            if (centerDepth + radius <= 0.01f || offset.magnitude - radius > view.MaxDistance) return;
            Vector2 axisX = ((Vector2)t.right).normalized;
            Vector2 axisY = ((Vector2)t.up).normalized;
            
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
            if (firstX >= endX) return;
            if (nearDepth > 0.05f && Occluded(box, eye, nearDepth, centerDepth + radius, firstX, endX, resources, view)) return;

            var faces = new BoxFaces(box, resources);
            
            float originX = Vector2.Dot(-offset, axisX);
            float originY = Vector2.Dot(-offset, axisY);

            for (int x = firstX; x < endX; x++)
            {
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
                
                if (tn > 0.01f)
                    DrawFace(x, tn, nearIsX, true, dirX, dirY, originX, originY, hx, hy, axisX, axisY,
                        box, faces, resources, view, lighting, eye, center);
                
                DrawTop(x, ray, tn, tf, originX, originY, dirX, dirY, hx, hy, box, faces, resources, view, lighting, eye, center, axisX, axisY);
                
                DrawFace(x, tf, farIsX, false, dirX, dirY, originX, originY, hx, hy, axisX, axisY,
                    box, faces, resources, view, lighting, eye, center);
            }
        }
        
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
            return resources.IsAreaHidden(firstX, endX, first, end, nearDepth);
        }

        private static void DrawFace(int x, float depth, bool isXFace, bool isNear, float dirX, float dirY,
            float originX, float originY, float hx, float hy, Vector2 axisX, Vector2 axisY,
            RaycastBox2D box, BoxFaces faces, RaycastRenderResources resources, RaycastView2D view,
            RaycastLighting2D lighting, float eye, Vector2 center)
        {
            float hitX = originX + dirX * depth;
            float hitY = originY + dirY * depth;
            
            float sign = isXFace ? (dirX > 0f ? 1f : -1f) : (dirY > 0f ? 1f : -1f);
            if (isNear) sign = -sign;
            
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
                resources.DrawSurfacePixel(index, color, brightness, depth);
            }
        }

        private static void DrawTop(int x, Vector2 ray, float tn, float tf, float originX, float originY,
            float dirX, float dirY, float hx, float hy, RaycastBox2D box, BoxFaces faces,
            RaycastRenderResources resources, RaycastView2D view, RaycastLighting2D lighting, float eye,
            Vector2 center, Vector2 axisX, Vector2 axisY)
        {
            if (!box.DrawTop) return;
            float topZ = box.Elevation + box.Height;
            float drop = eye - topZ;
            if (drop <= 0f) return;
            
            float nearDepth = Mathf.Max(tn, 0.01f);
            int first = Mathf.Clamp(Mathf.CeilToInt(view.Horizon - drop * view.PixelLength / nearDepth - 0.5f), 0, view.Height);
            int end = Mathf.Clamp(Mathf.CeilToInt(view.Horizon - drop * view.PixelLength / tf - 0.5f), 0, view.Height);

            Texture2D texture = faces.Top;
            Color32[] pixels = faces.TopPixels;

            for (int y = first; y < end; y++)
            {
                float fromHorizon = view.Horizon - (y + 0.5f);
                if (fromHorizon <= 0f) continue;
                float depth = drop * view.PixelLength / fromHorizon;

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
                Vector2 worldPoint = center + axisX * localX + axisY * localY;
                resources.DrawSurfacePixel(index, color, lighting.DistanceShade(depth) * lighting.PlaceBrightness(worldPoint), depth);
            }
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