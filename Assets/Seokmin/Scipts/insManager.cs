using UnityEngine;
using UnityEngine.InputSystem;

public class insManager : MonoBehaviour
{
    public static insManager Instance { get; private set; }
    public institution SelectedOrgan { get; private set; }
    [SerializeField] private GameObject _linePrefab;
    private LineTest _vessel;
    [field:SerializeField]
    public Heart _Heart { get; private set; }
    
    [field:SerializeField]
    public Sprite BloodSprite { get; private set; }
    
    [SerializeField] private GameObject _bloodCav;
    [SerializeField] private Camera _bloodCamera;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        GameObject inst = Instantiate(_linePrefab, _bloodCav.transform);
        inst.transform.position = Vector3.zero;
        if (_bloodCamera != null)
            inst.GetComponent<LineRenderer>().useWorldSpace = true;
        inst.SetActive(false);
        _vessel = inst.GetComponent<LineTest>();
    }

    public Vector3 GetBloodPoint(Camera inputCamera, Vector2 screenPoint)
    {
        if (_bloodCamera == null)
            return LegacyBloodPoint(inputCamera, screenPoint);

        Vector2 viewport = inputCamera.targetTexture == null
            ? (Vector2)inputCamera.ScreenToViewportPoint(screenPoint)
            : new Vector2(screenPoint.x / Screen.width, screenPoint.y / Screen.height);
        return BloodViewportPoint(viewport);
    }

    public Vector3 GetBloodPoint(Camera inputCamera, RectTransform anchor)
    {
        if (_bloodCamera == null)
            return LegacyBloodPoint(inputCamera, anchor.position);

        return BloodViewportPoint(inputCamera.WorldToViewportPoint(anchor.position));
    }

    private Vector3 BloodViewportPoint(Vector2 viewport)
    {
        float depth = _bloodCamera.nearClipPlane + 1f;
        return _bloodCamera.ViewportToWorldPoint(new Vector3(viewport.x, viewport.y, depth));
    }

    private static Vector3 LegacyBloodPoint(Camera inputCamera, Vector3 screenPoint)
    {
        Vector3 point = inputCamera.ScreenToWorldPoint(screenPoint);
        point.z = 0;
        return point;
    }

    internal void SelectOrgan(institution organ)
    {
        if (SelectedOrgan == organ) return;
        if (SelectedOrgan != null) SelectedOrgan.IsRelease();
        SelectedOrgan = organ;
    }

    internal void ClearSelection(institution organ)
    {
        if (SelectedOrgan == organ) SelectedOrgan = null;
    }

    internal LineTest TryStartVessel(Camera inputCamera, Mouse mouse = null)
    {
        if (_vessel.gameObject.activeSelf) return null;
        _vessel.gameObject.SetActive(true);
        _vessel.IsDrClick(GetBloodPoint(inputCamera, _Heart.BloodAnchor), mouse);
        return _vessel;
    }
}
