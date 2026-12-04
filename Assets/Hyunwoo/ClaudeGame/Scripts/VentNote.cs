using Hyunwoo.Raycasting2D.Scripts;
using Seonho._09.SO.Scripts;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 덕트 바닥에 놓인 것 (쪽지, 핏자국). VentNetwork가 덕트 바닥에 그림을 그리고,
    // 기록(record)이 있으면 VentCrawler가 가까이 온 플레이어에게 '쪽지 읽기'를 띄운다.
    public sealed class VentNote : MonoBehaviour
    {
        [SerializeField] private Texture2D image;
        [Tooltip("바닥에 놓인 크기 (유닛, 가로·세로)")]
        [SerializeField] private Vector2 size = new(0.16f, 0.2f);
        [SerializeField] private DocumentWritingDataSO record;
        [SerializeField] private RaycastDocumentReader reader;

        public Texture2D Image => image;
        public Vector2 Size => size;
        public DocumentWritingDataSO Record => record;
        public Vector2 At => transform.position;

        public void Setup(Texture2D look, Vector2 footprint, DocumentWritingDataSO writing, RaycastDocumentReader documentReader)
        {
            image = look;
            size = footprint;
            record = writing;
            reader = documentReader;
        }

        public bool Read()
        {
            if (reader == null || record == null) return false;
            Canvas canvas = reader.GetComponentInParent<Canvas>();
            Camera camera = canvas != null ? canvas.rootCanvas.worldCamera : null;
            reader.OpenDocument(record, camera);
            if (!RaycastPaperView.IsReading) return false;
            RecordLog.MarkRead(record);
            if (AudioHub.Instance != null) AudioHub.Instance.Play2D(AudioHub.Instance.PageTurn, 0.7f, Random.Range(0.95f, 1.05f));
            return true;
        }

        // 바닥 점 p에서 이 그림의 색. 그림 밖이면 false.
        public bool Sample(Color32[] pixels, Vector2 p, out Color32 color)
        {
            color = default;
            if (pixels == null || image == null) return false;
            Vector2 local = p - (Vector2)transform.position;
            Vector2 right = transform.right, up = transform.up;
            float u = Vector2.Dot(local, right) / size.x + 0.5f;
            float v = Vector2.Dot(local, up) / size.y + 0.5f;
            if (u < 0f || u >= 1f || v < 0f || v >= 1f) return false;
            color = pixels[Mathf.Min((int)(v * image.height), image.height - 1) * image.width + Mathf.Min((int)(u * image.width), image.width - 1)];
            return color.a > 96;
        }
    }
}
