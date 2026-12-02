using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 병원 빌더(IntroBuilder)가 놓은 소품·벽 장식·조명·기록·아이템·소리 하나하나에 붙는 표시.
    // 씬 창에서 소품의 한 조각을 눌러도 소품 전체가 선택되고(SelectionBase),
    // 빌더가 처음 놓은 자리를 기억해 두어서 씬에서 옮기거나 지운 것을 다시 지을 때 되살린다.
    // 게임 중에는 아무 일도 하지 않는다.
    [SelectionBase, DisallowMultipleComponent]
    public sealed class PlacedObject : MonoBehaviour
    {
        [SerializeField, HideInInspector] private string key;
        [SerializeField, HideInInspector] private Vector3 builtPosition;
        [SerializeField, HideInInspector] private float builtAngle;
        [SerializeField, HideInInspector] private Vector3 builtScale = Vector3.one;

        // 빌더가 붙인 이름표. 비어 있으면 씬에서 직접 만든(복제한) 것이다.
        public string Key => key;
        public Vector3 BuiltPosition => builtPosition;
        public float BuiltAngle => builtAngle;
        public Vector3 BuiltScale => builtScale;

        public void Stamp(string newKey)
        {
            key = newKey;
            builtPosition = transform.localPosition;
            builtAngle = transform.localEulerAngles.z;
            builtScale = transform.localScale;
        }

        public void Forget() => key = string.Empty;

        // 빌더가 놓은 뒤로 씬에서 옮기거나 돌리거나 크기를 바꿨는가
        public bool Edited =>
            (transform.localPosition - builtPosition).sqrMagnitude > 1e-8f ||
            Mathf.Abs(Mathf.DeltaAngle(transform.localEulerAngles.z, builtAngle)) > 0.01f ||
            (transform.localScale - builtScale).sqrMagnitude > 1e-8f;
    }
}
