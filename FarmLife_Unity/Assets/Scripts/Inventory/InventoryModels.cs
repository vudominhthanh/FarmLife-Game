using System;
using System.Collections.Generic;
using FarmLife.Core;
using UnityEngine;

namespace FarmLife.Inventory
{
    [Serializable]
    public class FarmItemStack
    {
        [SerializeField] private string itemCode;
        [SerializeField] private int amount;
        [SerializeField] private int lockedAmount;
        [SerializeField] private short quality = 100;
        [SerializeField] private int remainingFreshMinutes = -1; 

        [NonSerialized] private ItemDefinition cachedDefinition;

        public string ItemCode => itemCode;
        public int Amount => amount;
        public int LockedAmount => lockedAmount;
        public int AvailableAmount => Mathf.Max(0, amount - lockedAmount);
        public short Quality => quality;
        public int RemainingFreshMinutes => remainingFreshMinutes;
        public ItemDefinition Definition => cachedDefinition;

        public bool IsEmpty => amount <= 0 || string.IsNullOrEmpty(itemCode);
        public bool IsFull => cachedDefinition != null && amount >= cachedDefinition.MaxStack;
        public bool HasSpoilageTimer => remainingFreshMinutes >= 0;

        public FarmItemStack()
        {
            Clear();
        }

        public FarmItemStack(ItemDefinition def, int qty, short qual = 100)
        {
            if (def != null && qty > 0)
            {
                cachedDefinition = def;
                itemCode = def.ItemCode;
                amount = Mathf.Min(qty, def.MaxStack);
                quality = qual;
                remainingFreshMinutes = def.SpoilageMinutesOutsideSilo > 0 ? def.SpoilageMinutesOutsideSilo : -1;
            }
            else
            {
                Clear();
            }
        }

        public FarmItemStack(string code, int qty, ItemDefinition def = null, short qual = 100, int locked = 0)
        {
            itemCode = code;
            amount = Mathf.Max(0, qty);
            lockedAmount = Mathf.Max(0, locked);
            quality = qual;
            cachedDefinition = def;
            remainingFreshMinutes = (def != null && def.SpoilageMinutesOutsideSilo > 0) ? def.SpoilageMinutesOutsideSilo : -1;
        }

        public void BindDefinition(ItemDefinition def)
        {
            if (def != null && def.ItemCode == itemCode)
            {
                cachedDefinition = def;
                if (remainingFreshMinutes < 0 && def.SpoilageMinutesOutsideSilo > 0)
                {
                    remainingFreshMinutes = def.SpoilageMinutesOutsideSilo;
                }
            }
        }

        public int Add(int qty)
        {
            if (IsEmpty || qty <= 0) return qty;
            int max = cachedDefinition != null ? cachedDefinition.MaxStack : 99;
            int space = max - amount;
            int toAdd = Mathf.Min(space, qty);
            amount += toAdd;
            return qty - toAdd;
        }

        public int Remove(int qty)
        {
            if (IsEmpty || qty <= 0) return 0;
            int toRemove = Mathf.Min(qty, amount);
            amount -= toRemove;
            if (amount <= 0) Clear();
            return toRemove;
        }

        public void SetQuantity(int qty, int locked = 0)
        {
            amount = Mathf.Max(0, qty);
            lockedAmount = Mathf.Max(0, locked);
            if (amount <= 0) Clear();
        }

        /// <summary>
        /// Advances spoilage timer when crop is stored outside Silo. Returns true if spoiled this tick.
        /// </summary>
        public bool AdvanceSpoilage(int minutes, bool isProtectedInSilo)
        {
            if (IsEmpty || isProtectedInSilo || remainingFreshMinutes < 0) return false;
            remainingFreshMinutes = Mathf.Max(0, remainingFreshMinutes - minutes);
            if (remainingFreshMinutes == 0)
            {
                // Hết hạn bảo quản -> mất 50% số lượng và giảm chất lượng
                int lost = Mathf.Max(1, amount / 2);
                Remove(lost);
                quality = (short)Mathf.Max(20, quality - 30);
                if (!IsEmpty && cachedDefinition != null && cachedDefinition.SpoilageMinutesOutsideSilo > 0)
                {
                    remainingFreshMinutes = cachedDefinition.SpoilageMinutesOutsideSilo / 2;
                }
                return true;
            }
            return false;
        }

        public string GetFreshnessLabel()
        {
            if (remainingFreshMinutes < 0) return string.Empty;
            int days = Mathf.CeilToInt((float)remainingFreshMinutes / GameConstants.GAME_MINUTES_PER_DAY);
            return days <= 0 ? "Hỏng!" : $"{days}d";
        }

        public void Clear()
        {
            itemCode = string.Empty;
            amount = 0;
            lockedAmount = 0;
            quality = 100;
            remainingFreshMinutes = -1;
            cachedDefinition = null;
        }

        public FarmItemStack Clone()
        {
            var clone = new FarmItemStack(itemCode, amount, cachedDefinition, quality, lockedAmount);
            clone.remainingFreshMinutes = remainingFreshMinutes;
            return clone;
        }
    }

    [Serializable]
    public class InventoryContainer
    {
        [SerializeField] private string containerId;
        [SerializeField] private ContainerType containerType;
        [SerializeField] private int capacity;
        [SerializeField] private List<FarmItemStack> slots;

        public event Action OnChanged;

        public string ContainerId => containerId;
        public ContainerType ContainerType => containerType;
        public int Capacity => capacity;
        public IReadOnlyList<FarmItemStack> Slots => slots;
        public bool IsSpoilageProtected => containerType == ContainerType.Silo;

        public InventoryContainer(string id, ContainerType type, int cap)
        {
            containerId = id;
            containerType = type;
            capacity = Mathf.Max(1, cap);
            slots = new List<FarmItemStack>(capacity);
            for (int i = 0; i < capacity; i++) slots.Add(new FarmItemStack());
        }

        public FarmItemStack GetSlot(int index) => (index < 0 || index >= slots.Count) ? null : slots[index];

        public bool CanAcceptItem(ItemDefinition item)
        {
            if (item == null) return false;
            return containerType switch
            {
                ContainerType.Silo => item.IsAllowedInSilo,
                ContainerType.Storage => item.IsAllowedInStorage,
                _ => true
            };
        }

        public int AddItem(ItemDefinition item, int qty, short quality = 100)
        {
            if (item == null || qty <= 0 || !CanAcceptItem(item)) return qty;
            int remaining = qty;

            if (item.IsStackable)
            {
                for (int i = 0; i < slots.Count && remaining > 0; i++)
                {
                    var slot = slots[i];
                    if (!slot.IsEmpty && slot.ItemCode == item.ItemCode && slot.Quality == quality && !slot.IsFull)
                    {
                        if (slot.Definition == null) slot.BindDefinition(item);
                        remaining = slot.Add(remaining);
                    }
                }
            }

            for (int i = 0; i < slots.Count && remaining > 0; i++)
            {
                if (slots[i].IsEmpty)
                {
                    int toAdd = Mathf.Min(remaining, item.MaxStack);
                    slots[i] = new FarmItemStack(item, toAdd, quality);
                    remaining -= toAdd;
                }
            }

            if (remaining < qty) NotifyChanged();
            return remaining;
        }

        public bool RemoveItem(string itemCode, int qty)
        {
            if (string.IsNullOrEmpty(itemCode) || qty <= 0 || CountTotal(itemCode) < qty) return false;
            int remaining = qty;
            for (int i = slots.Count - 1; i >= 0 && remaining > 0; i--)
            {
                var slot = slots[i];
                if (!slot.IsEmpty && slot.ItemCode == itemCode) remaining -= slot.Remove(remaining);
            }
            NotifyChanged();
            return true;
        }

        public bool RemoveFromSlot(int index, int qty = 1)
        {
            var slot = GetSlot(index);
            if (slot == null || slot.IsEmpty) return false;
            slot.Remove(qty);
            NotifyChanged();
            return true;
        }

        public void SwapSlots(int fromIndex, int toIndex)
        {
            if (fromIndex == toIndex || fromIndex < 0 || toIndex < 0 || fromIndex >= slots.Count || toIndex >= slots.Count) return;
            (slots[fromIndex], slots[toIndex]) = (slots[toIndex], slots[fromIndex]);
            NotifyChanged();
        }

        public int CountTotal(string itemCode)
        {
            int total = 0;
            for (int i = 0; i < slots.Count; i++)
            {
                if (!slots[i].IsEmpty && slots[i].ItemCode == itemCode) total += slots[i].Amount;
            }
            return total;
        }

        public void SetSlot(int index, FarmItemStack stack, bool notify = true)
        {
            if (index >= 0 && index < slots.Count)
            {
                slots[index] = stack ?? new FarmItemStack();
                if (notify) NotifyChanged();
            }
        }

        public void ClearAll(bool notify = true)
        {
            for (int i = 0; i < slots.Count; i++) slots[i].Clear();
            if (notify) NotifyChanged();
        }

        public void NotifyChanged() => OnChanged?.Invoke();
    }
}
