using UnityEngine;
using UnityEngine.Tilemaps;

namespace Hyunwoo.Raycasting2D.Scripts
{
    // 바닥 타일맵의 타일별 텍스처를 칸 배열로 미리 풀어 둔다.
    // 픽셀마다 Tilemap.GetTile을 부르지 않고 배열 인덱스만 본다.
    public sealed class RaycastSurfaceMap
    {
        private Texture2D[] _textures;
        private Color32[][] _pixels;
        private byte[] _cells;
        private RectInt _bounds;
        private Vector2 _origin;
        private Vector2 _cellSize = Vector2.one;
        private bool _resolved;

        public bool IsEmpty => _cells == null;

        public void Build(Tilemap tilemap, WallTexture[] textures)
        {
            _cells = null;
            _resolved = false;
            if (tilemap == null || textures == null || textures.Length == 0) return;

            tilemap.CompressBounds();
            BoundsInt bounds = tilemap.cellBounds;
            _bounds = new RectInt(bounds.xMin, bounds.yMin, bounds.size.x, bounds.size.y);
            _origin = tilemap.layoutGrid != null ? (Vector2)tilemap.layoutGrid.transform.position : Vector2.zero;
            _cellSize = tilemap.layoutGrid != null ? (Vector2)tilemap.layoutGrid.cellSize : Vector2.one;
            _textures = new Texture2D[textures.Length + 1];
            for (int i = 0; i < textures.Length; i++) _textures[i + 1] = textures[i].texture;

            _cells = new byte[_bounds.width * _bounds.height];
            for (int y = 0; y < _bounds.height; y++)
            for (int x = 0; x < _bounds.width; x++)
            {
                TileBase tile = tilemap.GetTile(new Vector3Int(_bounds.xMin + x, _bounds.yMin + y, 0));
                if (tile == null) continue;
                for (int i = 0; i < textures.Length; i++)
                {
                    if (textures[i].tile != tile) continue;
                    _cells[y * _bounds.width + x] = (byte)(i + 1);
                    break;
                }
            }
        }

        // 첫 프레임에 텍스처 픽셀을 한 번만 읽는다.
        public void Resolve(RaycastRenderResources resources)
        {
            if (_resolved || _cells == null) return;
            _resolved = true;
            _pixels = new Color32[_textures.Length][];
            for (int i = 1; i < _textures.Length; i++) _pixels[i] = resources.GetTexturePixels(_textures[i]);
        }

        public bool TryGet(Vector2 world, out Texture2D texture, out Color32[] pixels)
        {
            texture = null;
            pixels = null;
            if (_cells == null || !_resolved) return false;
            int x = Mathf.FloorToInt((world.x - _origin.x) / _cellSize.x) - _bounds.xMin;
            int y = Mathf.FloorToInt((world.y - _origin.y) / _cellSize.y) - _bounds.yMin;
            if (x < 0 || y < 0 || x >= _bounds.width || y >= _bounds.height) return false;
            int index = _cells[y * _bounds.width + x];
            if (index == 0 || _pixels[index] == null) return false;
            texture = _textures[index];
            pixels = _pixels[index];
            return true;
        }
    }
}
