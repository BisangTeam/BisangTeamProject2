using UnityEngine;

namespace Hyunwoo._Scripts.Write
{
    // 읽은 기록물을 다시 보는 목록(기록물 [J])은 2026-12-06에 뺐다.
    // 여러 씬(팀원 씬 포함)의 Map View에 이 컴포넌트가 붙어 있어, 빈 컴포넌트로 남겨 참조가 끊기지 않게 한다.
    [RequireComponent(typeof(RaycastDocumentReader))]
    public sealed class ReadDocumentArchive : MonoBehaviour
    {
    }
}
