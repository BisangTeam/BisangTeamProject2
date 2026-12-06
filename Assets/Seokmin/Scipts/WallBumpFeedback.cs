using UnityEngine;
using System;

public abstract class WallBumpFeedback : MonoBehaviour
{
    [SerializeField] private WalkFeedback walkFeedback;

    protected virtual void OnEnable()
    {
        Debug.Log("OnEnable 실행");

        if (walkFeedback == null)
        {
            Debug.LogError("WalkFeedback 연결 안됨");
            return;
        }

        walkFeedback.OnBump += PlayBump;

        Debug.Log("벽 충돌 이벤트 구독 완료");
    }

    protected virtual void OnDisable()
    {
        walkFeedback.OnBump -= PlayBump;
    }

    protected abstract void PlayBump();
}