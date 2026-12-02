using System.Collections.Generic;
using UnityEngine;

namespace Hyunwoo.Raycasting2D.Scripts
{
    public readonly struct RaycastLighting2D
    {
        private readonly float _strength;
        private readonly float _startDistance;
        private readonly float _endDistance;
        private readonly float _sideBrightness;
        private readonly float _ambient;
        private readonly float _eyeVisibility;
        private readonly List<RaycastLight2D.Sample> _lights;
        private readonly RaycastLightGrid2D _lightGrid;

        public bool DistanceDarknessEnabled => _strength > 0f;

        public RaycastLighting2D(float strength, float startDistance, float endDistance, float sideBrightness,
            float ambient = 1f, List<RaycastLight2D.Sample> lights = null, float eyeVisibility = 1f)
            : this(strength, startDistance, endDistance, sideBrightness, ambient, lights, eyeVisibility, null)
        {
        }

        internal RaycastLighting2D(float strength, float startDistance, float endDistance, float sideBrightness,
            float ambient, List<RaycastLight2D.Sample> lights, float eyeVisibility, RaycastLightGrid2D lightGrid)
        {
            _strength = strength;
            _startDistance = startDistance;
            _endDistance = endDistance;
            _sideBrightness = sideBrightness;
            _ambient = ambient;
            // 픽셀 버퍼는 sRGB다. 밝기 비율을 그대로 곱하면 디더링에서 낮은 혈액 구간이 전부 검정이 된다.
            _eyeVisibility = Mathf.LinearToGammaSpace(Mathf.Clamp01(eyeVisibility));
            _lights = lights;
            // 전등이 한두 개면 바로 계산한다.
            _lightGrid = lights != null && lights.Count > 2 ? lightGrid : null;
            _lightGrid?.BeginFrame();
        }

        public float PlaceBrightness(Vector2 point)
        {
            float result = _ambient;
            var lights = _lightGrid == null ? _lights : _lightGrid.LightsAt(point, _lights);
            if (lights != null)
                for (int i = 0; i < lights.Count; i++)
                    result += lights[i].At(point);
            return Mathf.Clamp01(result);
        }

        public float DistanceShade(float depth)
        {
            if (!DistanceDarknessEnabled) return _eyeVisibility;

            float start = Mathf.Max(0f, _startDistance) / _strength;
            float end = Mathf.Max(start + 0.01f, _endDistance) / _strength;
            float t = Mathf.InverseLerp(start, end, depth);

            float smoothStep = 1f - t * t * (3f - 2f * t);
            return smoothStep * _eyeVisibility;
        }

        public float WallShade(Vector2 normal, float depth)
        {
            bool isSide = Mathf.Abs(normal.x) > 0.5f;
            float directionShade = isSide ? _sideBrightness : 1f;

            return directionShade * DistanceShade(depth);
        }

        public static Color32 Shade(Color32 color, float brightness)
        {
            return new Color32(
                (byte)(color.r * brightness),
                (byte)(color.g * brightness),
                (byte)(color.b * brightness),
                255
            );
        }
    }
}
