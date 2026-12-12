using System;
using System.Collections.Generic;
using UnityEngine;

namespace sungwook
{
    public sealed class PickupCollector : MonoBehaviour
    {
        private readonly Dictionary<string, int> counts = new();

        public event Action<string, int> Collected;

        public int GetCount(string itemId)
        {
            return counts.TryGetValue(itemId, out int count) ? count : 0;
        }

        internal void Collect(string itemId)
        {
            int count = GetCount(itemId) + 1;
            counts[itemId] = count;
            Collected?.Invoke(itemId, count);
        }
    }
}
