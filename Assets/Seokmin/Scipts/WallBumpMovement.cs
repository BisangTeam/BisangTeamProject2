using UnityEngine;
using DG.Tweening;

public class WallBumpMovement : WallBumpFeedback
{
    [SerializeField] private Transform renderPivot;
    [SerializeField] private float strength = 0.1f;
    [SerializeField] private float duration = 0.2f;

    private Vector3 _origin;
    private Tween _tween;

    private void Awake()
    {
        try
        {
            _origin = renderPivot.localPosition;
        }
        catch (System.NullReferenceException e)
        {
            Debug.LogError("RenderPivot이 연결되지 않았습니다.");
            Debug.LogException(e); 
            enabled = false;
        } 
    }

    protected override void PlayBump()
    {
        Debug.Log("벽 충돌 연출 실행");
        
        if (_tween != null && _tween.IsActive())
            return;
        
        _tween = renderPivot
            .DOShakePosition(duration, strength)
            .SetLink(renderPivot.gameObject);
    }

    protected override void OnDisable()
    {
        base.OnDisable();

        _tween?.Kill();
        renderPivot.localPosition = _origin;
    }
}
