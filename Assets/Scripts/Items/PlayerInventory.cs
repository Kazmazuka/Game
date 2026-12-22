using System;
using System.Collections.Generic;
using UnityEngine;

namespace KazGame.Items
{
    /// <summary>所持品の保持と「装備中の武器」の管理（データのみ。見た目の差し替えは今回なし）。</summary>
    public class PlayerInventory : MonoBehaviour
    {
        public static PlayerInventory Instance { get; private set; }

        public static event Action Changed;

        private readonly List<ItemData> items = new List<ItemData>();

        public IReadOnlyList<ItemData> Items
        {
            get { return items; }
        }

        public ItemData EquippedWeapon { get; private set; }

        public int Capacity
        {
            get { return ItemSettings.InventoryCapacity; }
        }

        public static void ResetStatics()
        {
            Instance = null;
            Changed = null;
        }

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>追加できたら true。素材は同じ種類に重ねる（満杯でも重ねられる）。</summary>
        public bool Add(ItemData item)
        {
            if (item == null)
            {
                return false;
            }

            if (item.Kind == ItemKind.Material)
            {
                for (int i = 0; i < items.Count; i++)
                {
                    if (items[i].Kind == ItemKind.Material && items[i].Id == item.Id)
                    {
                        items[i].Count += Mathf.Max(1, item.Count);
                        RaiseChanged();
                        return true;
                    }
                }
            }

            if (items.Count >= Capacity)
            {
                return false;
            }

            items.Add(item);
            RaiseChanged();
            return true;
        }

        public int CountMaterial(string id)
        {
            int total = 0;
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i].Kind == ItemKind.Material && items[i].Id == id)
                {
                    total += items[i].Count;
                }
            }
            return total;
        }

        /// <summary>素材をId指定で消費。不足なら何も減らさず false。</summary>
        public bool ConsumeMaterial(string id, int count)
        {
            if (count <= 0 || CountMaterial(id) < count)
            {
                return false;
            }

            for (int i = items.Count - 1; i >= 0 && count > 0; i--)
            {
                ItemData item = items[i];
                if (item.Kind != ItemKind.Material || item.Id != id)
                {
                    continue;
                }
                int used = Mathf.Min(item.Count, count);
                item.Count -= used;
                count -= used;
                if (item.Count <= 0)
                {
                    items.RemoveAt(i);
                }
            }
            RaiseChanged();
            return true;
        }

        public bool Equip(ItemData item)
        {
            if (item == null || item.Kind != ItemKind.Weapon || item.MaterialOnly || !items.Contains(item))
            {
                return false;
            }

            EquippedWeapon = item;
            RaiseChanged();
            return true;
        }

        /// <summary>セーブ復元用。中身を丸ごと置き換える（容量判定・素材の重ねはしない）。</summary>
        public void RestoreAll(List<ItemData> saved, int equippedIndex)
        {
            items.Clear();
            items.AddRange(saved);
            EquippedWeapon = equippedIndex >= 0 && equippedIndex < items.Count && items[equippedIndex].IsWeapon
                && !items[equippedIndex].MaterialOnly ? items[equippedIndex] : null;
            RaiseChanged();
        }

        public bool Remove(ItemData item)
        {
            if (!items.Remove(item)) return false;
            if (EquippedWeapon == item) EquippedWeapon = null;
            RaiseChanged();
            return true;
        }

        public bool IsEquipped(ItemData item)
        {
            return item != null && EquippedWeapon == item;
        }

        private static void RaiseChanged()
        {
            Action handler = Changed;
            if (handler != null)
            {
                handler();
            }
        }
    }
}
