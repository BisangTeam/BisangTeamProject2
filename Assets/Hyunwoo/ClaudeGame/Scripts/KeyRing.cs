using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Hyunwoo.ClaudeGame
{
    // 열쇠, 출입 카드, 경유 통 같은 이야기용 소지품. 혈액팩은 기존 PlayerInventory가 맡는다.
    public sealed class KeyRing : MonoBehaviour
    {
        private sealed class Entry
        {
            public string Id;
            public string Name;
            public int Count;
        }

        private readonly List<Entry> _items = new();

        public event Action Changed;

        public bool Has(string id) => Count(id) > 0;

        public int Count(string id)
        {
            Entry entry = Find(id);
            return entry != null ? entry.Count : 0;
        }

        public void Add(string id, string displayName, int amount = 1)
        {
            if (string.IsNullOrEmpty(id) || amount <= 0) return;
            Entry entry = Find(id);
            if (entry == null)
            {
                entry = new Entry { Id = id, Name = string.IsNullOrEmpty(displayName) ? id : displayName };
                _items.Add(entry);
            }
            entry.Count += amount;
            Changed?.Invoke();
        }

        public bool Take(string id, int amount = 1)
        {
            Entry entry = Find(id);
            if (entry == null || entry.Count < amount) return false;
            entry.Count -= amount;
            if (entry.Count == 0) _items.Remove(entry);
            Changed?.Invoke();
            return true;
        }

        // "경유 통 ×2 · 관리자 키" 처럼. 구분자를 줄바꿈으로 주면 한 줄에 하나씩.
        public string Summary(string separator = "  ·  ")
        {
            var sb = new StringBuilder();
            foreach (Entry entry in _items)
            {
                if (sb.Length > 0) sb.Append(separator);
                sb.Append(entry.Name);
                if (entry.Count > 1) sb.Append(" ×").Append(entry.Count);
            }
            return sb.ToString();
        }

        private Entry Find(string id)
        {
            foreach (Entry entry in _items)
                if (entry.Id == id) return entry;
            return null;
        }
    }
}
