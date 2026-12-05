using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Hyunwoo.Raycasting2D.Scripts
{
    public sealed class RaycastRenderResources
    {
        private readonly Dictionary<Texture2D, Color32[]> _texturePixels = new();

        public Texture2D Texture { get; private set; }
        public Color32[] Pixels { get; private set; }
        public float[] Depths { get; private set; }
        public RaycastSprite2D[] Sprites { get; private set; }
        public RaycastHit2D[] WallHits { get; private set; }
        public int Height { get; private set; }

        public bool Resize(RawImage rawImage, int width)
        {
            Rect rect = rawImage.rectTransform.rect;
            if (rect.width <= 0f || rect.height <= 0f) return false;
            
            int height = Mathf.Max(1, Mathf.RoundToInt(width * rect.height / rect.width));

            if (Height != height || Texture == null || Texture.width != width)
            {
                Dispose(rawImage);
                Height = height;

                Pixels = new Color32[width * height];
                Depths = new float[Pixels.Length];
                Sprites = new RaycastSprite2D[Pixels.Length];
                WallHits = new RaycastHit2D[width];

                Texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp
                };

                rawImage.texture = Texture;
            }
            return true;
        }

        public void Clear()
        {
            Array.Fill(Pixels, new Color32(0, 0, 0, 255));
            Array.Fill(Depths, float.MaxValue);
            Array.Clear(Sprites, 0, Sprites.Length);
        }

        public Color32[] GetTexturePixels(Texture2D source)
        {
            if (source == null) return null;

            if (_texturePixels.TryGetValue(source, out Color32[] colors)) return colors;

            if (source.isReadable)
            {
                colors = source.GetPixels32();
            }
            else
            {
                Debug.LogWarning($"{source.name}: 텍스처 Import Settings에서 Read/Write를 켜야만 해", source);
                return null;
            }

            _texturePixels[source] = colors;
            return colors;
        }

        // 화면의 이 사각형을 이미 더 가까운 물체로 전부 채웠다면 소품을 통째로 생략한다.
        public bool IsAreaHidden(int left, int right, int bottom, int top, float nearestDepth)
        {
            int width = WallHits.Length;
            int horizon = Height / 2;
            if (horizon >= bottom && horizon < top)
            {
                for (int x = left; x < right; x++)
                    if (Depths[horizon * width + x] > nearestDepth) return false;
            }
            for (int y = bottom; y < top; y++)
            {
                int row = y * width;
                for (int x = left; x < right; x++)
                    if (Depths[row + x] > nearestDepth) return false;
            }
            return true;
        }

        public void DrawSurfacePixel(int index, Color32 color, float brightness,
            float depth, RaycastSprite2D sprite = null)
        {
            if (color.a == 0) return;
            byte alpha = color.a;
            color = RaycastLighting2D.Shade(color, Mathf.Clamp01(brightness));
            if (alpha < 255)
            {
                // 반투명 픽셀은 이미 그려진 색과 섞고, 불투명 픽셀만 깊이를 기록한다.
                Color32 behind = Pixels[index];
                color.r = (byte)((color.r * alpha + behind.r * (255 - alpha)) / 255);
                color.g = (byte)((color.g * alpha + behind.g * (255 - alpha)) / 255);
                color.b = (byte)((color.b * alpha + behind.b * (255 - alpha)) / 255);
            }
            Pixels[index] = color;
            // 마지막에 보이게 그린 물체만 클릭할 수 있다. 벽 장식은 뒤쪽 물체의 선택을 가린다.
            Sprites[index] = brightness > 0f ? sprite : null;
            if (alpha == 255) Depths[index] = depth;
        }

        public void Present()
        {
            Texture.SetPixels32(Pixels);
            Texture.Apply(false);
        }

        public void Dispose(RawImage rawImage)
        {
            if (rawImage != null && rawImage.texture == Texture) 
                rawImage.texture = null;

            if (Texture == null) return;
            
            Object.Destroy(Texture);
            Texture = null;
        }
    }
}
