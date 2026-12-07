using System.Collections.Generic;
using UnityEngine;

namespace Hyunwoo._Scripts.Surfaces
{
    // 벽 타일 한 칸의 한 면에만 다른 그림을 입힌다.
    // 벽 타일은 칸마다 그림 하나라서, 두 방 사이 벽이나 방 둘레에 다른 구역 타일이 섞이면 한 방 안에서 벽 그림이 들쭉날쭉해진다.
    // 이 부품이 씬에 있으면 (칸, 면) → 그림 표를 걸어 두고, RaycastWallRenderer2D가 타일 그림 대신 이것을 쓴다.
    // 씬에 없으면 아무 일도 하지 않는다 (예전과 같다).
    public sealed class RaycastWallFaceSkin2D : MonoBehaviour
    {
        // 면 번호: 0 = 동쪽(+x)을 보는 면, 1 = 서쪽(-x), 2 = 북쪽(+y, 유니티 기준), 3 = 남쪽(-y)
        [SerializeField] private Texture2D[] textures = new Texture2D[0];
        [SerializeField] private Vector3Int[] faces = new Vector3Int[0]; // (칸 x, 칸 y, 면 번호)
        [SerializeField] private int[] textureIndex = new int[0];

        private static readonly Dictionary<Vector3Int, Texture2D> Table = new();
        private static RaycastWallFaceSkin2D _owner;

        public int Count => faces.Length;

        public void Set(Texture2D[] newTextures, Vector3Int[] newFaces, int[] newIndex)
        {
            textures = newTextures;
            faces = newFaces;
            textureIndex = newIndex;
            if (isActiveAndEnabled) Load();
        }

        private void OnEnable() => Load();

        private void OnDisable()
        {
            if (_owner != this) return;
            Table.Clear();
            _owner = null;
        }

        private void Load()
        {
            Table.Clear();
            _owner = this;
            int n = Mathf.Min(faces.Length, textureIndex.Length);
            for (int i = 0; i < n; i++)
            {
                int t = textureIndex[i];
                if (t < 0 || t >= textures.Length || textures[t] == null) continue;
                Table[faces[i]] = textures[t];
            }
        }

        public static int FaceOf(Vector2 normal) =>
            Mathf.Abs(normal.x) >= Mathf.Abs(normal.y) ? (normal.x > 0f ? 0 : 1) : (normal.y > 0f ? 2 : 3);

        internal static bool TryGet(Vector3Int cell, Vector2 normal, out Texture2D texture)
        {
            texture = null;
            if (Table.Count == 0) return false;
            return Table.TryGetValue(new Vector3Int(cell.x, cell.y, FaceOf(normal)), out texture);
        }
    }
}
