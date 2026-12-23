using System.Collections.Generic;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 지난번 빌드 때 놓은 PlacedObject 이름표 목록. 씬에서 지운 물건을 알아내는 데 쓴다. 레벨 뿌리에 붙는다.
    [DisallowMultipleComponent]
    public sealed class PlacedObjectRegistry : MonoBehaviour
    {
        [SerializeField, HideInInspector] private List<string> keys = new();

        public IReadOnlyList<string> Keys => keys;

        public void SetKeys(IEnumerable<string> values)
        {
            keys.Clear();
            keys.AddRange(values);
        }
    }
}
