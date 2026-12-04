using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

namespace Hyunwoo.Raycasting2D.Scripts
{
    [Serializable]
    public struct WallTexture
    {
        public TileBase tile;
        public Texture2D texture;
    }

    public class RaycastRenderer2D : MonoBehaviour
    {
        [Header("Components")]
        [SerializeField] private Transform player;
        [SerializeField] private RawImage rawImage;
        [SerializeField] private LayerMask wallMask;

        [Header("WallTextures")]
        [SerializeField] private Tilemap wallTilemap;
        [SerializeField] private Texture2D defaultWallTexture;
        [SerializeField] private WallTexture[] wallTextures;

        [Header("Floor")]
        [SerializeField] private Texture2D floorTexture;
        [SerializeField] private Texture2D ceilingTexture;
        [SerializeField, Min(0.01f)] private float surfaceTileSize = 1f;

        [Tooltip("비워 두면 모든 바닥에 Floor Texture를 쓴다. 지정하면 이 타일맵의 타일별 텍스처를 쓴다.")]
        [SerializeField] private Tilemap floorTilemap;
        [SerializeField] private WallTexture[] floorTextures;

        [Tooltip("비워 두면 어디나 천장을 그린다. Floor Tilemap에서 여기 적은 바닥 타일 위는 천장 대신 하늘 텍스처를 그리고, " +
                 "벽 높이보다 키 큰 물체(나무 따위)가 잘리지 않게 그 자리의 깊이를 비워 둔다.")]
        [SerializeField] private WallTexture[] skyTextures;

        [Header("Settings")]
        [SerializeField, Range(10f, 150f)] private float fieldOfView = 80f;
        [SerializeField, Min(0.01f)] private float wallHeight = 1f;
        [SerializeField, Min(0.1f)] private float maxDistance = 30f;

        [Header("DistanceDarkness")]
        [field:SerializeField, Min(0f)] public float ShadowStrength { get; set; } = 1f;
        public float EyeVisibility { get; set; } = 1f;
        [SerializeField, Min(0f)] private float shadowStartDistance = 2f;
        [SerializeField, Min(0.01f)] private float shadowEndDistance = 8f;
        [SerializeField, Range(0f, 1f)] private float sideWallBrightness = 0.8f;

        [SerializeField, Range(0.01f, 0.3f)]
        private float peekSlitWidth = 0.08f;
        
        [Tooltip("거울에 비친 장면을 이 배수만큼 거칠게 그린다 (1 = 화면과 같게). 2면 가로세로 반이라 거울 패스가 1/4 남짓으로 준다")]
        [SerializeField, Range(1, 4)] private int mirrorDownscale = 2;

        private float _activeFieldOfView;
        private float _verticalViewOffset;
        
        private RaycastDoor2D _peekingDoor;

        public void SetPeekDoor(RaycastDoor2D door)
        {
            _peekingDoor = door;
        }

        [Header("Corridor Lighting")]
        [SerializeField, Range(0f, 1f)] private float ambientBrightness = 1f;
        public float AmbientBrightness { get => ambientBrightness; set => ambientBrightness = Mathf.Clamp01(value); }
        [SerializeField] private LowBloodPulse lowBloodPulse;
        private readonly List<RaycastLight2D.Sample> _lights = new();
        private readonly RaycastLightGrid2D _lightGrid = new();

        private const int ScreenWidth = 320;

        private readonly RaycastRenderResources _resources = new();
        private readonly RaycastWallRenderer2D _walls = new();
        private readonly RaycastObjectRenderer2D _objects = new();
        
        private readonly RaycastBoxRenderer2D _boxes = new();
        private readonly RaycastMeshRenderer2D _meshes = new();
        private readonly RaycastSurfaceMap _floorMap = new();
        private readonly RaycastSurfaceMap _skyMap = new();
        private RaycastMirrorPass2D _mirrors;

        // 선택 사항. 넣어 두면 바닥·벽·물체 대신 이것이 화면을 그린다 (환풍구 안처럼 다른 공간). 비우면 예전과 같다.
        public IRaycastSceneOverride SceneOverride { get; set; }
        // 선택 사항. 천장 픽셀 자리에 다른 그림을 그린다 (천장의 환풍구 철망). 비우면 예전과 같다.
        public IRaycastCeilingOverlay CeilingOverlay { get; set; }
        // 선택 사항. 넣어 두면 눈높이를 이 값(벽 높이 1 기준)으로 바꿔 그린다 (환풍구 철창 너머를 바닥 높이에서 볼 때). 비우면 예전과 같다.
        public float? EyeHeightOverride { get; set; }
        // 선택 사항. 화면을 다 그린 뒤, 내보내기 전에 픽셀 위에 덧그린다 (철창 너머로 볼 때의 창살·테두리). 비우면 예전과 같다.
        public Action<RaycastRenderResources, RaycastView2D> AfterDraw { get; set; }

        // 다른 공간을 그리는 쪽(SceneOverride)이 이 맵의 바닥 그림을 같이 쓸 때 읽는다 (환풍구 철망 너머의 방 바닥).
        public RaycastSurfaceMap FloorMap => _floorMap;
        public Texture2D FloorTexture => floorTexture;
        public float SurfaceTileSize => surfaceTileSize;


        private void Awake()
        {
            _walls.SetTileTextures(wallTextures);
            _floorMap.Build(floorTilemap, floorTextures);
            _skyMap.Build(floorTilemap, skyTextures);
            _resources.Resize(rawImage, ScreenWidth);

            _activeFieldOfView = fieldOfView;
            _verticalViewOffset = 0f;
        }

        private void LateUpdate()
        {
            RenderFrame();
        }

        private void RenderFrame()
        {
            if (!_resources.Resize(rawImage, ScreenWidth)) return;

            var view = new RaycastView2D(player, ScreenWidth, _resources.Height,
                _activeFieldOfView, wallHeight, maxDistance, lowBloodPulse != null ? lowBloodPulse.HeightOffset : 0f);
            if (EyeHeightOverride.HasValue)
                view = view.WithHeights(wallHeight, Mathf.Clamp(EyeHeightOverride.Value, wallHeight * 0.01f, wallHeight * 0.99f));
            RaycastLight2D.Collect(gameObject.scene, view, Time.time, _lights);
            var lighting = new RaycastLighting2D(ShadowStrength, shadowStartDistance,
                shadowEndDistance, sideWallBrightness, ambientBrightness, _lights, EyeVisibility, _lightGrid);

            if (SceneOverride != null)
            {
                SceneOverride.Render(_resources, view, lighting);
                AfterDraw?.Invoke(_resources, view);
                _resources.Present();
                return;
            }

            _floorMap.Resolve(_resources);
            _skyMap.Resolve(_resources);
            RaycastFloorRenderer2D.Draw(_resources, view, lighting, floorTexture, ceilingTexture, surfaceTileSize, _floorMap, _skyMap,
                ceilingOverlay: CeilingOverlay);
            _mirrors ??= new RaycastMirrorPass2D(_resources);
            _mirrors.BeginFrame(view);
            _walls.Draw(_resources, view, lighting, wallMask, wallTilemap, defaultWallTexture, _peekingDoor, peekSlitWidth, _mirrors);
            _mirrors.EndRecording(view, mirrorDownscale);
            if (_mirrors.HasColumns) RenderMirrors(view, lighting);
            _boxes.Draw(_resources, view, lighting);
            if (RaycastMesh2D.Active.Count > 0) _meshes.Draw(_resources, view, lighting);
            _objects.Draw(_resources, view, lighting);
            AfterDraw?.Invoke(_resources, view);
            _resources.Present();
        }

        // 거울 유리(RaycastMirror2D)에 비친 장면. 거울이 화면에 없으면 부르지 않는다.
        // 비친 장면은 mirrorDownscale배 거친 보조 버퍼에 그리고 Composite가 늘려 덮는다 (유리 색이 덮여 거친 것이 잘 안 보인다).
        private void RenderMirrors(RaycastView2D view, RaycastLighting2D lighting)
        {
            RaycastRenderResources target = _mirrors.Target;
            int scale = _mirrors.Downscale;
            RaycastView2D small = view.Downscaled(scale);
            for (int g = 0; g < _mirrors.Groups.Count; g++)
            {
                RaycastMirrorPass2D.Group group = _mirrors.Groups[g];
                RaycastView2D mirrored = small.Reflected(group.Point, group.Normal);
                int first = group.First / scale, end = Mathf.Min(small.Width, (group.End + scale - 1) / scale);
                var clip = new RaycastClip2D(group.Point, group.Normal, first, end, true);
                target.ClearColumns(small.Width, first, end);
                RaycastFloorRenderer2D.Draw(target, mirrored, lighting, floorTexture, ceilingTexture, surfaceTileSize, _floorMap, _skyMap,
                    first, end, false);
                for (int x = first; x < end; x++)
                    if (_mirrors.BelongsScaled(x, g, out Vector2 start))
                        _walls.DrawReflected(target, mirrored, lighting, wallMask, wallTilemap, defaultWallTexture, x, start);
                _boxes.Draw(target, mirrored, lighting, clip);
                if (RaycastMesh2D.Active.Count > 0) _meshes.Draw(target, mirrored, lighting, clip);
                _objects.Draw(target, mirrored, lighting, clip);
                _mirrors.Composite(g, _resources, view.Width);
            }
        }

        private void OnDestroy()
        {
            _resources.Dispose(rawImage);
        }

        public RaycastSprite2D SpriteAtScreenPoint(Vector2 screenPoint, Camera eventCamera)
        {
            Texture2D texture = _resources.Texture;
            if (!isActiveAndEnabled || texture == null || rawImage.texture != texture) return null;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rawImage.rectTransform, screenPoint,
                    eventCamera, out Vector2 localPoint)) return null;

            Rect rect = rawImage.GetPixelAdjustedRect();
            if (!rect.Contains(localPoint)) return null;
            Vector2 point = Rect.PointToNormalized(rect, localPoint);
            Vector2 uv = Rect.NormalizedToPoint(rawImage.uvRect, point);
            int x = Mathf.Clamp(Mathf.FloorToInt(uv.x * texture.width), 0, texture.width - 1);
            int y = Mathf.Clamp(Mathf.FloorToInt(uv.y * texture.height), 0, texture.height - 1);
            return _resources.Sprites[y * texture.width + x];
        }

        // 마지막으로 그린 화면에서 이 물체가 minBrightness보다 밝게 보인 픽셀 수. 07과 눈이 마주쳤는지 잴 때 쓴다.
        public int VisiblePixels(RaycastSprite2D sprite, byte minBrightness)
        {
            RaycastSprite2D[] sprites = _resources.Sprites;
            Color32[] pixels = _resources.Pixels;
            if (sprite == null || sprites == null || pixels == null) return 0;
            int count = 0;
            for (int i = 0; i < sprites.Length; i++)
            {
                if (sprites[i] != sprite) continue;
                Color32 c = pixels[i];
                if (c.r > minBrightness || c.g > minBrightness || c.b > minBrightness) count++;
            }
            return count;
        }

        // 지금 그리는 시야각과, 숨지 않았을 때의 시야각
        public float FieldOfView => _activeFieldOfView;
        public float DefaultFieldOfView => fieldOfView;

        public void SetHideView(float fieldOfView, float verticalOffset)
        {
            _activeFieldOfView = Mathf.Clamp(fieldOfView, 10f, 150f);
            _verticalViewOffset = Mathf.Clamp(verticalOffset, -0.3f, 0.3f);
        }

        public void ResetHideView()
        {
            _activeFieldOfView = fieldOfView;
            _verticalViewOffset = 0f;
        }
    }
}
