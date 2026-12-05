using System.Collections.Generic;
using UnityEngine;

namespace Hyunwoo.Raycasting2D.Scripts
{
    public readonly struct RaycastLighting2D
    {
        private readonly float _startDistance;
        private readonly float _endDistance;
        private readonly float _sideBrightness;
        private readonly float _ambient;
        private readonly float _eyeVisibility;
        private readonly List<RaycastLight2D.Sample> _lights;
        private readonly RaycastLightGrid2D _lightGrid;

        public bool DistanceDarknessEnabled { get; }

        public RaycastLighting2D(float strength, float startDistance, float endDistance, float sideBrightness,
            float ambient = 1f, List<RaycastLight2D.Sample> lights = null, float eyeVisibility = 1f)
            : this(strength, startDistance, endDistance, sideBrightness, ambient, lights, eyeVisibility, null)
        {
        }

        internal RaycastLighting2D(float strength, float startDistance, float endDistance, float sideBrightness,
            float ambient, List<RaycastLight2D.Sample> lights, float eyeVisibility, RaycastLightGrid2D lightGrid)
        {
            DistanceDarknessEnabled = strength > 0f;
            _startDistance = DistanceDarknessEnabled ? Mathf.Max(0f, startDistance) / strength : 0f;
            _endDistance = DistanceDarknessEnabled ? Mathf.Max(_startDistance + 0.01f, endDistance) / strength : 0f;
            _sideBrightness = sideBrightness;
            _ambient = ambient;
            // 픽셀 버퍼는 sRGB다. 밝기 비율을 그대로 곱하면 디더링에서 낮은 혈액 구간이 전부 검정이 된다.
            _eyeVisibility = Mathf.LinearToGammaSpace(Mathf.Clamp01(eyeVisibility));
            _lights = lights;
            // 전등이 한두 개면 바로 계산한다.
            _lightGrid = lights != null && lights.Count > 2 ? lightGrid : null;
            _lightGrid?.Prepare(lights);
        }

        public float PlaceBrightness(Vector2 point)
        {
            float result = _ambient;
            if (_lightGrid != null)
            {
                foreach (int index in _lightGrid.LightsAt(point))
                    result += _lights[index].At(point);
            }
            else if (_lights != null)
            {
                foreach (var light in _lights)
                    result += light.At(point);
            }
            return Mathf.Clamp01(result);
        }

        public float DistanceShade(float depth)
        {
            if (!DistanceDarknessEnabled) return _eyeVisibility;

            float t = Mathf.InverseLerp(_startDistance, _endDistance, depth);
            return (1f - Mathf.SmoothStep(0f, 1f, t)) * _eyeVisibility;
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
