using Hyunwoo.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Jun.Enemies
{
    public sealed class CaptureHeartbeatTrace : MaskableGraphic
    {
        private static readonly Vector2[] Beat =
        {
            new(-.036f, 0f), new(-.018f, -.15f), new(0f, 1f),
            new(.025f, -.81f), new(.049f, 0f), new(.09f, 0f),
            new(.14f, .16f), new(.20f, 0f)
        };
        private Heartbeat heart;
        private HeartbeatTrace trace;
        private Vector3 restScale;
        private float pulse, center;
        private bool heartWasOn, traceWasOn;

        public void Show(float amplitude)
        {
            if (!enabled)
            {
                trace = GetComponentInParent<HeartbeatTrace>(true);
                heart = GetComponentInParent<Canvas>().GetComponentInChildren<Heartbeat>(true);
                heartWasOn = heart.enabled;
                traceWasOn = trace.enabled;
                heart.enabled = trace.enabled = false;
                restScale = heart.transform.localScale;
                var r = (RectTransform)heart.transform;
                float x = rectTransform.InverseTransformPoint(r.TransformPoint(r.rect.center)).x;
                center = Mathf.InverseLerp(rectTransform.rect.xMin, rectTransform.rect.xMax, x);
                enabled = true;
            }
            pulse = amplitude;
            heart.transform.localScale = restScale * (1f + .16f * pulse);
            SetVerticesDirty();
        }

        public void Restore()
        {
            if (!enabled) return;
            enabled = false;
            if (heart)
            {
                heart.transform.localScale = restScale;
                heart.enabled = heartWasOn;
            }
            if (trace) trace.enabled = traceWasOn;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect r = rectTransform.rect;
            Vector2 previous = new(r.xMin, r.center.y);
            if (pulse > 0f)
            {
                foreach (var point in Beat)
                {
                    Vector2 next = new(Mathf.Lerp(r.xMin, r.xMax, center + point.x),
                        r.center.y + r.height * .48f * pulse * point.y);
                    Stroke(mesh, previous, next);
                    previous = next;
                }
            }
            Stroke(mesh, previous, new Vector2(r.xMax, r.center.y));
        }

        private void Stroke(VertexHelper mesh, Vector2 start, Vector2 end)
        {
            Vector2 halfWidth = Vector2.up * 2.15f;
            int first = mesh.currentVertCount;
            mesh.AddVert(start - halfWidth, color, Vector2.zero);
            mesh.AddVert(start + halfWidth, color, Vector2.zero);
            mesh.AddVert(end + halfWidth, color, Vector2.zero);
            mesh.AddVert(end - halfWidth, color, Vector2.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }
    }
}

