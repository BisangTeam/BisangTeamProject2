using Hyunwoo._Scripts.Write;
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
            if (reader != null) reader.TryReadWorldDocument(record);
        }
    }
}
