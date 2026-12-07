using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(LineRenderer))]
public class LineTest : MonoBehaviour
{
    private enum State { Extending, Dragging, Connected, Retracting }

    [SerializeField, Min(2)] private int _pointCount = 15;
    [SerializeField, Range(0f, 1f)] private float _damping = 0.99f;
    [SerializeField, Range(0f, 1f)] private float _stiffness = 0.5f;
    [SerializeField, Range(0f, 1f)] private float _bendStiffness = 0.02f;
    [SerializeField, Min(0f)] private float _segSpringStrength = 10f;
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
    private Vector3[] _previous;
    private Vector3[] _lastShape;
    private float[] _releaseDistances;
    private float _elapsed;
    private float _stepRemainder;
    private const float MotionStep = 1f / 60f;

    private void Awake()
    {
        _line = GetComponent<LineRenderer>();
        int count = Mathf.Max(2, _pointCount);
        _points = new Vector3[count];
        _previous = new Vector3[count];
        _lastShape = new Vector3[count];
        _releaseDistances = new float[count];
    }

    public void Begin(Vector3 heartPos, Mouse mouse = null)
    {
        _heart = heartPos;
        _mouse = mouse;
        _camera = Camera.main;
        _state = mouse == null ? State.Extending : State.Dragging;
        _elapsed = 0f;
        _line.positionCount = _points.Length;
        _stepRemainder = 0f;
        PlaceStraight(heartPos);
    }

    private void LateUpdate()
    {
        if (_state == State.Dragging && _mouse != null && _mouse.added)
        {
            Vector3 tip = insManager.Instance.GetBloodPoint(_camera, _mouse.position.ReadValue());
            FollowTip(tip, Time.deltaTime, _damping);
        }
        else if (_state == State.Connected && _elapsed < _settleDuration)
        {
            float step = Mathf.Min(Time.deltaTime, _settleDuration - _elapsed);
            _elapsed += step;
            float damping = _damping * (1f - _elapsed / _settleDuration);
            FollowTip(_organ, step, damping);
        }
        else if (_state == State.Retracting)
        {
            UpdateRetraction();
        }
    }

    public bool ExtendTowards(Vector3 target)
    {
        float t = Advance(_extensionDuration);
        Vector3 travel = target - _heart;
        Vector3 bow = Vector3.Cross(Vector3.forward, travel) * (_motionBend * 4f * t * (1f - t));
        FollowTip(_heart + travel * t + bow, Time.deltaTime, _damping);
        return t >= 1f;
    }

    public void PlaceStraight(Vector3 endPos)
    {
        int last = _points.Length - 1;
        for (int i = 0; i <= last; i++)
            _previous[i] = _points[i] = Vector3.Lerp(_heart, endPos, (float)i / last);
        _line.SetPositions(_points);
    }

    public void AttachTo(Vector3 endPos)
    {
        _mouse = null;
        _state = State.Connected;
        _elapsed = 0f;
        _organ = endPos;
        _points[_points.Length - 1] = endPos;
        _line.SetPositions(_points);
    }

    public void Retract()
    {
        _mouse = null;
        _state = State.Retracting;
        _elapsed = 0f;
        System.Array.Copy(_points, _lastShape, _points.Length);
        for (int i = 1; i < _points.Length; i++)
            _releaseDistances[i] = _releaseDistances[i - 1] + Vector3.Distance(_points[i - 1], _points[i]);
    }

    private void UpdateRetraction()
    {
        _elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(_elapsed / Mathf.Max(0.05f, _retractDuration));
        float remaining = 1f - Mathf.SmoothStep(0f, 1f, t);
        int last = _points.Length - 1;
        Vector3 bend = Vector3.Cross(Vector3.forward, _lastShape[last] - _heart) * _motionBend;
        int segment = 1;
        // 분리할 때의 곡선을 따라 각 마디가 심장 쪽으로 되감긴다.
        for (int i = 1; i < _points.Length; i++)
        {
            float distance = _releaseDistances[i] * remaining;
            while (segment < i && _releaseDistances[segment] < distance) segment++;
            float along = Mathf.InverseLerp(_releaseDistances[segment - 1], _releaseDistances[segment], distance);
            Vector3 onLine = Vector3.Lerp(_lastShape[segment - 1], _lastShape[segment], along);
            // 끝에서 먼저 풀리고 가운데 마디가 뒤이어 튕긴다.
            float u = (float)i / last;
            float delay = 0.2f * (1f - u);
            float phase = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(delay, delay + 0.65f, t));
            float recoil = Mathf.Sin(Mathf.PI * phase) * (1f - phase);
            _points[i] = onLine + bend * (u * recoil * remaining);
        }
        _line.SetPositions(_points);
        if (t >= 1f) gameObject.SetActive(false);
    }

    private float Advance(float duration)
    {
        _elapsed += Time.deltaTime;
        return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_elapsed / Mathf.Max(0.05f, duration)));
    }

    private void FollowTip(Vector3 tip, float deltaTime, float damping)
    {
        int last = _points.Length - 1;
        Vector3 from = _points[last];
        float toStep = MotionStep - _stepRemainder;
        _stepRemainder += deltaTime;
        while (_stepRemainder >= MotionStep)
        {
            _points[last] = Vector3.Lerp(from, tip, toStep / deltaTime);
            SimulateSegments(damping);
            _stepRemainder -= MotionStep;
            toStep += MotionStep;
        }
        _points[last] = tip;
        _line.SetPositions(_points);
    }

    private void SimulateSegments(float damping)
    {
        int last = _points.Length - 1;
        float spacing = Vector3.Distance(_heart, _points[last]) / last;
        // 이전 위치로 관성을 구하면 끝을 꺾어도 가운데 마디가 뒤늦게 따라온다.
        for (int i = 1; i < last; i++)
        {
            Vector3 velocity = (_points[i] - _previous[i]) * damping;
            Vector3 springs = Stretch(_points[i - 1] - _points[i], spacing)
                            + Stretch(_points[i + 1] - _points[i], spacing);
            _previous[i] = _points[i] + velocity + springs * (_segSpringStrength * MotionStep * MotionStep);
        }
        _previous[0] = _heart;
        _previous[last] = _points[last];
        (_points, _previous) = (_previous, _points);
        Constrain(1, spacing, _stiffness);
        Constrain(2, spacing * 2f, _bendStiffness);
    }

    private void Constrain(int stride, float restLength, float strength)
    {
        int last = _points.Length - 1;
        for (int a = 0, b = stride; b <= last; a++, b++)
        {
            Vector3 correction = Stretch(_points[b] - _points[a], restLength) * strength;
            if (a > 0) _points[a] += correction * (b == last ? 1f : 0.5f);
            if (b < last) _points[b] -= correction * (a == 0 ? 1f : 0.5f);
        }
    }

    private static Vector3 Stretch(Vector3 offset, float restLength)
    {
        float length = offset.magnitude;
        return length > 0.000001f ? offset * ((length - restLength) / length) : Vector3.zero;
    }
}
