using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Hyunwoo.Raycasting2D.Scripts
{
    public sealed class RaycastWallRenderer2D
    {
        private readonly Dictionary<TileBase, Texture2D> _tileTextures = new();
        private readonly RaycastHit2D[] _hits = new RaycastHit2D[32];

        private ContactFilter2D _filter;

        public void SetTileTextures(WallTexture[] wallTextures)
        {
            _tileTextures.Clear();

            foreach (WallTexture wallTexture in wallTextures)
            {
                if (wallTexture.tile != null && wallTexture.texture != null)
                    _tileTextures[wallTexture.tile] = wallTexture.texture;
            }
        }

        public void Draw(RaycastRenderResources resources, RaycastView2D view, RaycastLighting2D lighting,
            LayerMask wallMask, Tilemap wallTilemap, Texture2D defaultWallTexture,
            RaycastDoor2D peekDoor = null, float slitWidth = 0.08f)
        {
            Physics2D.SyncTransforms();

            _filter.SetLayerMask(wallMask);
            _filter.useTriggers = false;
            for (int x = 0; x < view.Width; x++)
            {
                Vector2 direction = view.GetDirection(x);

                bool throughSlit = peekDoor != null &&
                                   Mathf.Abs((x + 0.5f) / view.Width - 0.5f)
                                   <= slitWidth * 0.5f;

                int hitCount = Physics2D.Raycast(
                    view.Origin, direction, _filter, _hits, view.MaxDistance);

                int nearestIndex = -1;
                float nearestDistance = float.MaxValue;

                for (int i = 0; i < hitCount; i++)
                {
                    Collider2D hitCollider = _hits[i].collider;
                    if (hitCollider == null)
                        continue;

                    if (throughSlit &&
                        hitCollider.GetComponentInParent<RaycastDoor2D>() == peekDoor)
                        continue;

                    // 투명 관찰창은 양쪽에서, 코팅 유리는 안쪽에서만 통과한다.
                    if (RaycastMirror2D.SeeThrough(hitCollider, direction))
                        continue;

                    if (_hits[i].distance < nearestDistance)
                    {
                        nearestDistance = _hits[i].distance;
                        nearestIndex = i;
                    }
                }

                RaycastHit2D visibleHit = nearestIndex >= 0 ? _hits[nearestIndex] : default;
                resources.WallHits[x] = visibleHit;
                if (nearestIndex < 0) continue;
                DrawColumn(x, visibleHit, resources, view, lighting, wallTilemap, defaultWallTexture);
            }
        }

        private void DrawColumn(int x, RaycastHit2D hit, RaycastRenderResources resources, RaycastView2D view,
            RaycastLighting2D lighting, Tilemap wallTilemap, Texture2D defaultWallTexture)
        {
            // 광선 길이 대신 정면 방향 거리를 쓰면 화면 가장자리의 벽도 휘지 않는다.
            float depth = Mathf.Max(0.01f, Vector2.Dot(hit.point - view.Origin, view.Forward));
            float scale = view.PixelLength / depth;
            float height = view.WallHeight * scale;
            float bottom = view.Horizon - view.EyeHeight * scale;
            int firstRow = Mathf.Clamp(Mathf.CeilToInt(bottom - 0.5f), 0, view.Height);
            int endRow = Mathf.Clamp(Mathf.CeilToInt(bottom + height - 0.5f), 0, view.Height);

            Texture2D texture = GetWallTexture(hit, wallTilemap, defaultWallTexture, out float u);
            Color32[] pixels = resources.GetTexturePixels(texture);
            int textureX = pixels != null ? Mathf.Min((int)(u * texture.width), texture.width - 1) : 0;
            float brightness = lighting.WallShade(hit.normal, depth) * lighting.PlaceBrightness(hit.point);
            for (int y = firstRow; y < endRow; y++)
            {
                Color32 color = Color.black;
                if (pixels != null)
                {
                    float v = (y + 0.5f - bottom) / height;
                    int textureY = Mathf.Clamp((int)(v * texture.height), 0, texture.height - 1);
                    color = pixels[textureY * texture.width + textureX];
                }
                int index = y * view.Width + x;
                resources.Pixels[index] = RaycastLighting2D.Shade(color, brightness);
                resources.Depths[index] = depth;
            }
        }

        private Texture2D GetWallTexture(RaycastHit2D hit, Tilemap tilemap, Texture2D fallback, out float u)
        {
            // 문과 유리는 타일 대신 충돌체에 붙은 표면 이미지를 쓴다.
            if (hit.collider.TryGetComponent(out RaycastWallSurface2D surface))
            {
                u = surface.GetTextureU(hit.point, hit.normal);
                return surface.Image != null ? surface.Image : fallback;
            }

            if (hit.collider.TryGetComponent(out Tilemap hitMap)) tilemap = hitMap;
            if (tilemap == null)
            {
                u = 0f;
                return fallback;
            }

            Vector3Int cell = tilemap.WorldToCell(hit.point - hit.normal * 0.001f);
            TileBase tile = tilemap.GetTile(cell);
            u = CalculateU(hit, tilemap, cell);
            return tile != null && _tileTextures.TryGetValue(tile, out Texture2D texture) ? texture : fallback;
        }

        private static float CalculateU(RaycastHit2D hit, Tilemap tilemap, Vector3Int cell)
        {
            Vector2 corner = tilemap.CellToWorld(cell);

            Vector2 axisX = (Vector2)tilemap.CellToWorld(cell + Vector3Int.right) - corner;
            Vector2 axisY = (Vector2)tilemap.CellToWorld(cell + Vector3Int.up) - corner;

            Vector2 offset = hit.point - corner;

            float faceX = Vector2.Dot(hit.normal, axisX.normalized);
            float faceY = Vector2.Dot(hit.normal, axisY.normalized);
            bool isSide = Mathf.Abs(faceX) > Mathf.Abs(faceY);

            Vector2 axis = isSide ? axisY : axisX;

            float distance = Vector2.Dot(offset, axis.normalized);
            float u = distance / Mathf.Max(axis.magnitude, 0.000001f);

            u = Mathf.Repeat(u, 1f);
            if (isSide ? faceX < 0f : faceY > 0f) u = 1f - u;

            return u;
        }
    }
}
