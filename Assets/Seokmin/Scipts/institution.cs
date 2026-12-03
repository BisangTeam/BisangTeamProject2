using Hyunwoo.BloodPack;
using Hyunwoo.HumanBodySystem;
using UnityEngine;

public class institution : MonoBehaviour
{
    [SerializeField] private RectTransform _pos;
    [SerializeField] private AbstractViscera viscera;
    private LineTest _nowLine;
    private Camera _connectCamera;
    private BloodPulse _pulse;
    private RectTransform _hitArea;

    public AbstractViscera Organ => viscera;
    public bool Connected => _nowLine != null && _nowLine._isCon;
    public bool HasVessel => insManager.Instance != null && insManager.Instance.SelectedOrgan == this;

    public MedicalHover Hover { get; private set; }

    private void Awake()
    {
        Hover = GetComponent<MedicalHover>();
        _hitArea = _pos;
        if (_hitArea == null || _hitArea.rect.width <= 0f || _hitArea.rect.height <= 0f)
        {
            _hitArea = transform.Find("Frame") as RectTransform ?? (RectTransform)transform;
            if (_pos == null) _pos = _hitArea;
        }
    }

    public bool TryHit(Vector2 pointer, Camera camera, out float distance)
    {
        distance = float.PositiveInfinity;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_hitArea, pointer, camera, out var local)) return false;
        Rect rect = _hitArea.rect;
        if (!rect.Contains(local)) return false;
        Vector2 centred = Rect.PointToNormalized(rect, local) - Vector2.one * 0.5f;
        distance = centred.sqrMagnitude;
        return true;
    }

    public void Attach(LineTest line, Camera camera)
    {
        if (line == null || line._isCon || line._isRest) return;
        var manager = insManager.Instance;
        manager.SelectOrgan(this);
        _nowLine = line;
        if (viscera != null)
        {
            viscera.ConnectionBlood();
            if (!viscera.ConnectedToHeart)
            {
                IsRelease();
                return;
            }
            _pulse = line.GetComponent<BloodPulse>();
            if (_pulse != null) viscera.BloodSupplied += PlayBloodPulse;
        }
        line.AttachTo(manager.GetBloodPoint(camera, _pos));
    }

    private void PlayBloodPulse() => _pulse.Play(viscera);

    public void ConnectToHeart(Camera camera)
    {
        if (!isActiveAndEnabled || HasVessel) return;
        _connectCamera = camera;
        insManager.Instance.SelectOrgan(this);
    }

    public void RestoreConnection()
    {
        var manager = insManager.Instance;
        if (!isActiveAndEnabled || manager.SelectedOrgan != null) return;
        ConnectToHeart(Camera.main);
        _nowLine = manager.TryStartVessel(_connectCamera);
        if (_nowLine == null) return;
        _nowLine.PlaceStraight(manager.GetBloodPoint(_connectCamera, _pos));
        Attach(_nowLine, _connectCamera);
    }

    private void Update()
    {
        if (!HasVessel || Connected || Time.deltaTime <= 0f) return;
        var manager = insManager.Instance;
        if (_nowLine == null)
        {
            _nowLine = manager.TryStartVessel(_connectCamera);
            if (_nowLine == null) return;
        }
        Vector3 target = manager.GetBloodPoint(_connectCamera, _pos);
        if (_nowLine.ExtendTowards(target))
            Attach(_nowLine, _connectCamera);
    }

    public void IsRelease()
    {
        if (insManager.Instance != null) insManager.Instance.ClearSelection(this);
        if (Connected && viscera != null)
        {
            if (_pulse != null) viscera.BloodSupplied -= PlayBloodPulse;
            viscera.DisConnectionBlood();
        }
        if (_nowLine != null)
        {
            if (_nowLine.isActiveAndEnabled) _nowLine.Retract();
            else _nowLine.gameObject.SetActive(false);
        }
        _nowLine = null;
        _pulse = null;
    }

    private void OnDisable() => IsRelease();
}
