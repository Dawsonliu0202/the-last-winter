using System;
using System.Collections.Generic;
using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Data.Generated;

namespace ConcreteWinter.Core.Simulation
{
    public sealed class InventoryItemEntry
    {
        public string ItemId { get; set; } = string.Empty;
        public int Count { get; set; }
        public float Spoilage { get; set; }
        public float RemainingShelfDays { get; set; } = -1f;
    }

    public sealed class InventorySystem
    {
        private readonly ConfigTables _tables;
        private readonly List<InventoryItemEntry> _slots = new List<InventoryItemEntry>();

        public int SlotCapacity { get; private set; } = 12;
        public float BaseMaxCarryWeightKg { get; } = 35.0f;
        /// <summary>Extra carry weight unlocked by gear upgrades (waterproof reinforced pack).</summary>
        public float BonusCarryWeightKg { get; private set; }
        public float MaxCarryWeightKg => BaseMaxCarryWeightKg + BonusCarryWeightKg;
        public bool IsWaterproofReinforced { get; private set; }

        public IReadOnlyList<InventoryItemEntry> Entries => _slots;

        public InventorySystem(ConfigTables tables)
        {
            _tables = tables ?? throw new ArgumentNullException(nameof(tables));
        }

        public void SetCapacity(int capacity, bool waterproof, float bonusCarryWeightKg = 0f)
        {
            SlotCapacity = Math.Max(12, capacity);
            IsWaterproofReinforced = waterproof;
            BonusCarryWeightKg = Math.Max(0f, bonusCarryWeightKg);
        }

        public void ClearAndLoad(IEnumerable<InventoryItemEntry> entries, int capacity, bool waterproof)
        {
            _slots.Clear();
            SlotCapacity = Math.Max(12, capacity);
            IsWaterproofReinforced = waterproof;
            BonusCarryWeightKg = 0f;
            if (entries == null) return;

            foreach (var e in entries)
            {
                if (string.IsNullOrEmpty(e.ItemId) || e.Count <= 0) continue;
                _slots.Add(new InventoryItemEntry
                {
                    ItemId = e.ItemId,
                    Count = e.Count,
                    Spoilage = e.Spoilage,
                    RemainingShelfDays = e.RemainingShelfDays
                });
            }
        }

        public float GetTotalWeightKg()
        {
            float total = 0f;
            for (int i = 0; i < _slots.Count; i++)
            {
                var entry = _slots[i];
                if (_tables.Items.TryGetValue(entry.ItemId, out var cfg))
                {
                    total += cfg.WeightKg * entry.Count;
                }
            }
            return total;
        }

        public int GetUsedSlotUnits()
        {
            int used = 0;
            for (int i = 0; i < _slots.Count; i++)
            {
                var entry = _slots[i];
                if (_tables.Items.TryGetValue(entry.ItemId, out var cfg))
                {
                    used += Math.Max(1, cfg.SlotSize);
                }
                else
                {
                    used += 1;
                }
            }
            return used;
        }

        public int GetItemCount(string itemId)
        {
            int count = 0;
            for (int i = 0; i < _slots.Count; i++)
            {
                if (string.Equals(_slots[i].ItemId, itemId, StringComparison.Ordinal))
                {
                    count += _slots[i].Count;
                }
            }
            return count;
        }

        public bool HasItem(string itemId, int count = 1) => GetItemCount(itemId) >= count;

        public bool CanAddItem(string itemId, int count = 1)
        {
            if (count <= 0 || !_tables.Items.TryGetValue(itemId, out var cfg)) return false;

            int remaining = count;
            for (int i = 0; i < _slots.Count; i++)
            {
                if (string.Equals(_slots[i].ItemId, itemId, StringComparison.Ordinal) && _slots[i].Count < cfg.MaxStack)
                {
                    remaining -= (cfg.MaxStack - _slots[i].Count);
                    if (remaining <= 0) return true;
                }
            }

            int slotsNeeded = (int)Math.Ceiling((double)remaining / Math.Max(1, cfg.MaxStack)) * Math.Max(1, cfg.SlotSize);
            return GetUsedSlotUnits() + slotsNeeded <= SlotCapacity;
        }

        public int AddItem(string itemId, int count = 1, float initialSpoilage = 0f)
        {
            if (count <= 0 || !_tables.Items.TryGetValue(itemId, out var cfg)) return 0;

            int added = 0;
            int remaining = count;

            for (int i = 0; i < _slots.Count && remaining > 0; i++)
            {
                var slot = _slots[i];
                if (!string.Equals(slot.ItemId, itemId, StringComparison.Ordinal)) continue;
                int space = cfg.MaxStack - slot.Count;
                if (space <= 0) continue;

                int put = Math.Min(space, remaining);
                slot.Spoilage = (slot.Spoilage * slot.Count + initialSpoilage * put) / (slot.Count + put);
                slot.Count += put;
                remaining -= put;
                added += put;
            }

            int slotUnits = Math.Max(1, cfg.SlotSize);
            while (remaining > 0 && GetUsedSlotUnits() + slotUnits <= SlotCapacity)
            {
                int put = Math.Min(cfg.MaxStack, remaining);
                _slots.Add(new InventoryItemEntry
                {
                    ItemId = itemId,
                    Count = put,
                    Spoilage = Clamp01(initialSpoilage),
                    RemainingShelfDays = cfg.PerishDays > 0f ? cfg.PerishDays * (1f - Clamp01(initialSpoilage)) : -1f
                });
                remaining -= put;
                added += put;
            }

            return added;
        }

        public bool RemoveItem(string itemId, int count = 1)
        {
            if (count <= 0 || GetItemCount(itemId) < count) return false;

            int remaining = count;
            for (int i = _slots.Count - 1; i >= 0 && remaining > 0; i--)
            {
                if (!string.Equals(_slots[i].ItemId, itemId, StringComparison.Ordinal)) continue;
                int take = Math.Min(_slots[i].Count, remaining);
                _slots[i].Count -= take;
                remaining -= take;
                if (_slots[i].Count <= 0)
                {
                    _slots.RemoveAt(i);
                }
            }
            return true;
        }

        public bool RemoveAtSlot(int slotIndex, int count = 1)
        {
            if (slotIndex < 0 || slotIndex >= _slots.Count || count <= 0) return false;
            var slot = _slots[slotIndex];
            if (slot.Count < count) return false;
            slot.Count -= count;
            if (slot.Count <= 0)
            {
                _slots.RemoveAt(slotIndex);
            }
            return true;
        }

        public InventoryItemEntry GetSlot(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= _slots.Count) return null;
            return _slots[slotIndex];
        }

        public int FindFirstSlotIndex(string itemId)
        {
            for (int i = 0; i < _slots.Count; i++)
            {
                if (string.Equals(_slots[i].ItemId, itemId, StringComparison.Ordinal))
                    return i;
            }
            return -1;
        }

        public void StepSpoilageOneMinute(float ambientTempC)
        {
            // Freezing temperatures slow food spoilage by 70%; warm temperatures accelerate slightly.
            float rateScale = ambientTempC < 0f ? 0.30f : (ambientTempC > 10f ? 1.25f : 1.0f);
            for (int i = 0; i < _slots.Count; i++)
            {
                var slot = _slots[i];
                if (!_tables.Items.TryGetValue(slot.ItemId, out var cfg) || cfg.PerishDays <= 0f)
                    continue;

                float spoilPerMinute = (1.0f / (cfg.PerishDays * 1440f)) * rateScale;
                slot.Spoilage = Clamp01(slot.Spoilage + spoilPerMinute);
                slot.RemainingShelfDays = Math.Max(0f, cfg.PerishDays * (1f - slot.Spoilage));
            }
        }

        public IReadOnlyList<InventorySlotSnapshot> BuildSnapshots()
        {
            var list = new List<InventorySlotSnapshot>(_slots.Count);
            for (int i = 0; i < _slots.Count; i++)
            {
                var s = _slots[i];
                string name = _tables.Items.TryGetValue(s.ItemId, out var cfg) ? cfg.Name : s.ItemId;
                float weight = cfg != null ? cfg.WeightKg * s.Count : 0f;
                list.Add(new InventorySlotSnapshot
                {
                    SlotIndex = i,
                    ItemId = s.ItemId,
                    ItemName = name,
                    Count = s.Count,
                    WeightKg = weight,
                    Spoilage = s.Spoilage,
                    RemainingShelfDays = s.RemainingShelfDays
                });
            }
            return list;
        }

        private static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
    }
}
