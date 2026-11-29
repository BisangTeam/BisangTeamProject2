using Hyunwoo.Raycasting2D.Scripts;
using Seonho._09.SO.Scripts;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 책상이나 바닥에 놓인 기록물. F로 집어 들면 기존 종이 열람 화면(RaycastDocumentReader)이 열린다.
    public sealed class RecordPickup : FacingInteractable
    {
        [SerializeField] private DocumentWritingDataSO record;
        [SerializeField] private RaycastDocumentReader reader;

        public DocumentWritingDataSO Record => record;
        public override string Prompt => RecordLog.HasRead(record) ? "다시 읽기" : prompt;

        public override void Interact(PlayerInteractor interactor)
        {
            if (reader == null || record == null) return;
            Canvas canvas = reader.GetComponentInParent<Canvas>();
            Camera camera = canvas != null ? canvas.rootCanvas.worldCamera : null;
            reader.OpenDocument(record, camera);
            if (!RaycastPaperView.IsReading) return;

            RecordLog.MarkRead(record);
            if (AudioHub.Instance != null) AudioHub.Instance.Play2D(AudioHub.Instance.PageTurn, 0.7f, Random.Range(0.95f, 1.05f));
        }
    }
}
