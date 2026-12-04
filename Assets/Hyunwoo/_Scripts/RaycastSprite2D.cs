using System.Collections.Generic;
using Seonho._09.SO.Scripts;
using UnityEngine;

namespace Hyunwoo.Raycasting2D.Scripts
{
    // 빌보드: 늘 플레이어 쪽으로 도는 납작한 그림 한 장.
    // 그림 방침 (AGENTS.md, 예외 없음): 종이·기록물·바닥 자국처럼 납작한 것과 팀원이 그린 캐릭터 그림에만 쓴다.
    // 나무·덤불·가구·기계·등·병처럼 부피 있는 물체는 RaycastBox2D나 RaycastMesh2D(LowPolyProp, LowPolyPlant) 입체로 만든다.
    // 빌더가 씬을 다시 지을 때 ArtPolicyCheck가 부피 있는 물체로 보이는 빌보드를 찾아 경고한다.
    public class RaycastSprite2D : MonoBehaviour
    {
        [SerializeField] private Texture2D image;
        [SerializeField, Min(0.01f)] private float height = 1f;
        [SerializeField, Min(0f)] private float elevation = 0f;

        [SerializeField] private DocumentWritingDataSO document;

        private static readonly List<RaycastSprite2D> ActiveSprites = new();

        public static IReadOnlyList<RaycastSprite2D> Active => ActiveSprites;
        public Texture2D Image => image;
        public float Height => height;
        public float Elevation => elevation;
        public DocumentWritingDataSO Document => document;

        // 선택 사항. 다른 것(RaycastMesh2D 입체)이 이 물체를 대신 그리면 true. 빌보드는 그리지 않는다.
        // 대신 그리는 쪽이 화면 픽셀을 이 스프라이트 것으로 적으므로 클릭·눈 맞춤 검사는 그대로 이 스프라이트를 찾는다.
        public bool DrawnByMesh { get; set; }

        private void OnEnable()
        {
            if (!ActiveSprites.Contains(this))
                ActiveSprites.Add(this);
        }

        private void OnDisable()
        {
            ActiveSprites.Remove(this);
        }
    }
}
