using System;
using System.Collections.Generic;
using Seonho._09.SO.Scripts;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    [Serializable]
    public class RecordLink
    {
        [Tooltip("본문에서 밑줄을 칠 표현. 처음 나오는 곳 하나에만 친다.")]
        public string term;
        [Tooltip("관련 기록을 아직 안 읽었을 때 보여 줄 짧은 풀이")]
        [TextArea(2, 4)] public string gloss;
        [Tooltip("이미 읽었다면 이 기록의 원문 대목을 대신 보여 준다")]
        public DocumentWritingDataSO related;
        [TextArea(2, 4)] public string excerpt;
    }

    // 뇌가 활성화되면 본문의 지정된 표현에 파란 밑줄이 생기는 기록물.
    [CreateAssetMenu(fileName = "LinkedRecord", menuName = "SO/Claude/Linked Record")]
    public class RecordLinkSO : DocumentWritingDataSO
    {
        public List<RecordLink> links = new();
    }

    // 이번 플레이에서 읽은 기록물
    public static class RecordLog
    {
        private static readonly HashSet<DocumentWritingDataSO> ReadRecords = new();
        public static event Action<DocumentWritingDataSO> Read;

        public static bool HasRead(DocumentWritingDataSO record) => record != null && ReadRecords.Contains(record);
        public static int Count => ReadRecords.Count;

        public static void MarkRead(DocumentWritingDataSO record)
        {
            if (record != null && ReadRecords.Add(record)) Read?.Invoke(record);
        }

        public static void Clear() => ReadRecords.Clear();
    }
}
