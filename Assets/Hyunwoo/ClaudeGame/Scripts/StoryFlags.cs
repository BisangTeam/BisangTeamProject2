using System;
using System.Collections.Generic;

namespace Hyunwoo.ClaudeGame
{
    // 진행 상황 표시. "밸브를 열었다", "카드를 찾았다" 같은 사실을 이름으로 남긴다.
    // 같은 이름을 여러 번 올리면 횟수가 쌓인다 (밸브 세 개처럼).
    public static class StoryFlags
    {
        private static readonly Dictionary<string, int> Counts = new();

        public static event Action<string> Raised;

        public static void Clear() => Counts.Clear();

        public static bool Has(string flag) => !string.IsNullOrEmpty(flag) && Counts.ContainsKey(flag);

        public static int Count(string flag) => Counts.TryGetValue(flag, out int count) ? count : 0;

        public static void Raise(string flag)
        {
            if (string.IsNullOrEmpty(flag)) return;
            Counts[flag] = Count(flag) + 1;
            Raised?.Invoke(flag);
        }

        public static IEnumerable<KeyValuePair<string, int>> All => Counts;
    }
}
