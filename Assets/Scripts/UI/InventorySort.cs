// InventorySort.cs (Round 24) インベントリの表示順。所持品の実順序は変えない。
using System.Collections.Generic;
using System.Linq;
using KazGame.Items;
using KazGame.Magic;

namespace KazGame.UI
{
    public enum InventorySortMode { Acquired, Rarity, Attack, Kind }

    public static class InventorySort
    {
        public static InventorySortMode Next(InventorySortMode mode)
        {
            return (InventorySortMode)(((int)mode + 1) % 4);
        }

        public static string Label(InventorySortMode mode)
        {
            switch (mode)
            {
                case InventorySortMode.Rarity: return ItemSettings.T("★高い順", "Rarity");
                case InventorySortMode.Attack: return ItemSettings.T("攻撃力高い順", "Attack");
                case InventorySortMode.Kind: return ItemSettings.T("種類順", "Type");
                default: return ItemSettings.T("入手順", "Acquired");
            }
        }

        /// <summary>
        /// 表示用の新しい並びを返す。OrderBy は安定ソートなので、同順位は入手順のまま。
        /// 素材は PlayerInventory 側で同種が1件にまとまっているので、そのまま1行になる。
        /// </summary>
        public static IEnumerable<ItemData> Apply(IEnumerable<ItemData> items, InventorySortMode mode)
        {
            switch (mode)
            {
                case InventorySortMode.Rarity:
                    return items.OrderByDescending(i => i.Rarity);
                case InventorySortMode.Attack:
                    // 一覧の右端に出る「与ダメ」（攻撃力×武器種倍率）で並べる。素材は後ろ
                    return items.OrderBy(i => i.IsWeapon ? 0 : 1)
                        .ThenByDescending(i => i.IsWeapon ? WeaponSpellResolver.DamageOf(i) : 0f);
                case InventorySortMode.Kind:
                    return items.OrderBy(i => i.IsWeapon ? 0 : 1)
                        .ThenBy(i => i.IsWeapon ? ClassOrder(i.IconKind) : 0)
                        .ThenByDescending(i => i.Rarity)
                        .ThenBy(i => i.NameEn);
                default:
                    return items;
            }
        }

        static int ClassOrder(string iconKind)
        {
            switch (iconKind)
            {
                case "dagger": return 1;
                case "axe": return 2;
                case "mace": return 3;
                case "staff": return 4;
                case "spear": return 5;
                default: return 0; // 剣
            }
        }
    }
}
