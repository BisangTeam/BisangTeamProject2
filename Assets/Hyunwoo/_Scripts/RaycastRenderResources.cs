using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Hyunwoo.Raycasting2D.Scripts
{
    public sealed class RaycastRenderResources
    {
        private readonly Dictionary<Texture2D, Color32[]> _texturePixels;

        public Texture2D Texture { get; private set; }
        public Color32[] Pixels { get; private set; }
        public float[] Depths { get; private set; }
        public RaycastSprite2D[] Sprites { get; private set; }
        public RaycastHit2D[] WallHits { get; private set; }
        public int Height { get; private set; }

        public RaycastRenderResources()
        {
            _texturePixels = new Dictionary<Texture2D, Color32[]>();
        }

        // 화면에 내보내지 않는 보조 버퍼 (거울에 비친 장면). 텍스처 픽셀 캐시는 원래 버퍼와 나눠 쓴다.
        public RaycastRenderResources(RaycastRenderResources shareTextureCache)
        {
            _texturePixels = shareTextureCache._texturePixels;
        }

        public void ResizeOffscreen(int width, int height)
        {
            if (Pixels != null && Height == height && WallHits.Length == width) return;
            Height = height;
            Pixels = new Color32[width * height];
            Depths = new float[Pixels.Length];
            Sprites = new RaycastSprite2D[Pixels.Length];
            WallHits = new RaycastHit2D[width];
        }

        // 열 범위 [first, end)만 비운다.
        public void ClearColumns(int width, int first, int end)
        {
            for (int y = 0; y < Height; y++)
            {
                int row = y * width;
                for (int x = first; x < end; x++)
                {
                    Pixels[row + x] = new Color32(0, 0, 0, 255);
                    Depths[row + x] = float.MaxValue;
                    Sprites[row + x] = null;
                }
            }
            for (int x = first; x < end; x++) WallHits[x] = default;
        }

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
