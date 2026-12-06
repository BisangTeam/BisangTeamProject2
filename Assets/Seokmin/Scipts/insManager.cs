using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

public class insManager : MonoBehaviour
{
    public static insManager Instance { get; private set; }
    [FormerlySerializedAs("<InstCount>k__BackingField")]
    [SerializeField, Min(0)] private int maxConnections = 1;
    [SerializeField] private GameObject _linePrefab;
    [FormerlySerializedAs("<_Heart>k__BackingField")]
    [SerializeField] private Heart heart;
    public RectTransform HeartAnchor => heart.BloodAnchor;
    private readonly List<LineTest> _lines = new();
    
    [SerializeField] private GameObject _bloodCav;
    [SerializeField] private Camera _bloodCamera;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private LineTest CreateLine()
    {
        GameObject inst = Instantiate(_linePrefab, _bloodCav.transform);
        inst.transform.position = Vector3.zero;
        if (_bloodCamera != null)
            inst.GetComponent<LineRenderer>().useWorldSpace = true;
        inst.SetActive(false);
        return inst.GetComponent<LineTest>();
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

    public LineTest StartVessel(Vector3 start, Mouse mouse = null)
    {
        LineTest available = null;
        int inUse = 0;
        foreach (LineTest line in _lines)
        {
            if (!line.gameObject.activeSelf) available = line;
            else if (!line.IsRetracting) inUse++;
        }
        if (inUse >= maxConnections) return null;
        if (available == null)
        {
            available = CreateLine();
            _lines.Add(available);
        }
        available.gameObject.SetActive(true);
        available.Begin(start, mouse);
        return available;
    }
}
