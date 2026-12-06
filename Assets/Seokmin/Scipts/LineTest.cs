using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(LineRenderer))]
public class LineTest : MonoBehaviour
{
    private enum State { Extending, Dragging, Connected, Retracting }

    [SerializeField, Min(2)] private int _pointCount = 15;
    [SerializeField, Min(0.05f)] private float _extensionDuration = 0.45f;
    [SerializeField, Min(0f)] private float _settleDuration = 0.35f;
    [SerializeField, Min(0.05f)] private float _retractDuration = 0.45f;
    [SerializeField, Range(0f, 0.25f)] private float _motionBend = 0.12f;

    public bool IsRetracting => _state == State.Retracting;
    public bool IsConnected => _state == State.Connected;

    private LineRenderer _line;
    private Mouse _mouse;
    private Camera _camera;
    private State _state;
    private Vector3 _heart;
    private Vector3 _organ;
    private Vector3[] _points;
    private Vector3[] _lastShape;
    private float _elapsed;

    private void Awake()
    {
        _line = GetComponent<LineRenderer>();
        int count = Mathf.Max(2, _pointCount);
        _points = new Vector3[count];
        _lastShape = new Vector3[count];
    }

    public void Begin(Vector3 heartPos, Mouse mouse = null)
    {
        _heart = heartPos;
        _mouse = mouse;
        _camera = Camera.main;
        _state = mouse == null ? State.Extending : State.Dragging;
        _elapsed = 0f;
        _line.positionCount = _points.Length;
        DrawCurve(heartPos, 0f);
    }

    private void LateUpdate()
    {
        if (_state == State.Dragging && _mouse != null && _mouse.added)
        {
            Vector3 tip = insManager.Instance.GetBloodPoint(_camera, _mouse.position.ReadValue());
            DrawCurve(tip, _motionBend);
        }
        else if (_state == State.Connected && _elapsed < _settleDuration)
        {
            float t = Advance(_settleDuration);
            for (int i = 0; i < _points.Length; i++)
                _points[i] = Vector3.Lerp(_lastShape[i], PointOnCurve(_organ, i, _motionBend * 0.3f), t);
            _line.SetPositions(_points);
        }
        else if (_state == State.Retracting)
        {
            UpdateRetraction();
        }
    }

    public bool ExtendTowards(Vector3 target)
    {
        float t = Advance(_extensionDuration);
        DrawCurve(Vector3.Lerp(_heart, target, t), _motionBend * (1f - 0.55f * t));
        return t >= 1f;
    }

    public void PlaceStraight(Vector3 endPos) => DrawCurve(endPos, 0f);

    public void AttachTo(Vector3 endPos)
    {
        _mouse = null;
        _state = State.Connected;
        _elapsed = 0f;
        _organ = endPos;
        _points[_points.Length - 1] = endPos;
        _line.SetPositions(_points);
        System.Array.Copy(_points, _lastShape, _points.Length);
    }

    public void Retract()
    {
        _mouse = null;
        _state = State.Retracting;
        _elapsed = 0f;
        System.Array.Copy(_points, _lastShape, _points.Length);
    }

    private void UpdateRetraction()
    {
        float t = Advance(_retractDuration);
        // 분리할 때의 곡선을 따라 각 마디가 심장 쪽으로 되감긴다.
        for (int i = 1; i < _points.Length; i++)
        {
            float index = i * (1f - t);
            int left = Mathf.FloorToInt(index);
            int right = Mathf.Min(left + 1, _points.Length - 1);
            _points[i] = Vector3.Lerp(_lastShape[left], _lastShape[right], index - left);
        }
        _line.SetPositions(_points);
        if (t >= 1f) gameObject.SetActive(false);
    }

    private float Advance(float duration)
    {
        _elapsed += Time.deltaTime;
        return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_elapsed / Mathf.Max(0.05f, duration)));
    }

    private void DrawCurve(Vector3 tip, float bend)
    {
        for (int i = 0; i < _points.Length; i++)
            _points[i] = PointOnCurve(tip, i, bend);
        _line.SetPositions(_points);
    }

    private Vector3 PointOnCurve(Vector3 tip, int index, float bend)
    {
        float t = (float)index / (_points.Length - 1);
        Vector3 side = Vector3.Cross(Vector3.forward, tip - _heart);
        // 양 끝은 고정하고 가운데 점을 옆으로 밀어 한 줄의 곡선을 만든다.
        return Vector3.Lerp(_heart, tip, t) + side * (4f * t * (1f - t) * bend);
    }
}
