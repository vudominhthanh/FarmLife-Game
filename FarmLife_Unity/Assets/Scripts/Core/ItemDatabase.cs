using System.Collections.Generic;
using UnityEngine;

namespace FarmLife.Core
{
    [CreateAssetMenu(fileName = "ItemDatabase", menuName = "FarmLife/Core/Item Database")]
    public class ItemDatabase : ScriptableObject
    {
        [SerializeField] private List<ItemDefinition> items = new();
        private Dictionary<string, ItemDefinition> lookup;

        public IReadOnlyList<ItemDefinition> Items => items;

        public ItemDefinition GetByID(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            EnsureLookup();
            return lookup.TryGetValue(id, out var result) ? result : null;
        }

        public void RegisterRuntime(ItemDefinition def)
        {
            if (def == null || string.IsNullOrEmpty(def.ItemCode)) return;
            EnsureLookup();
            if (!lookup.ContainsKey(def.ItemCode))
            {
                items.Add(def);
                lookup[def.ItemCode] = def;
            }
        }

        private void EnsureLookup()
        {
            if (lookup != null) return;
            lookup = new Dictionary<string, ItemDefinition>(items.Count);
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                if (it != null && !string.IsNullOrEmpty(it.ItemCode) && !lookup.ContainsKey(it.ItemCode))
                {
                    lookup[it.ItemCode] = it;
                }
            }
        }
    }
}
