using KazGame.Items;
using KazGame.Magic;
using UnityEngine;

namespace KazGame.Forge
{
    /// <summary>修理・付与・剥がしのルール。UIから呼び、結果メッセージを返す。</summary>
    public static class ForgeService
    {
        public static readonly string[] BasicIds = { "slime_jelly", "slime_goo", "old_gear" };
        public static readonly string[] BasicNames = { "スライムゼリー", "スライムの粘液", "古い歯車" };
        // 特殊素材と付く魔法は同じ並び順
        public static readonly string[] SpecialIds = { "mana_crystal", "slime_core", "royal_core", "wind_feather", "earth_crystal" };
        public static readonly string[] SpecialNames = { "魔力結晶", "スライムコア", "ロイヤルコア", "風の羽根", "大地の結晶" };
        public static readonly SpellKind[] SpecialSpells = { SpellKind.Fireball, SpellKind.IceLance, SpellKind.Lightning, SpellKind.GaleBlade, SpellKind.RockBullet };

        // 修理素材 = その武器を作るのに必要な素材（武器種ごと、個数は少なめ）。
        // 剣/短剣/メイス: 古びた歯車×1、斧: 古びた歯車×2（刃が大きい）、杖: スライムゼリー×2（木部＋結着）。
        public static void RepairRecipe(ItemData w, out string materialId, out string materialName, out int count)
        {
            switch (w != null ? w.Id : null)
            {
                case "battle_axe":
                case "royal_axe":
                    materialId = "old_gear"; materialName = "古びた歯車"; count = 2; return;
                case "wood_staff":
                case "earth_staff":
                    materialId = "slime_jelly"; materialName = "スライムゼリー"; count = 2; return;
                case "dagger":
                case "mace":
                case "short_sword":
                default:
                    materialId = "old_gear"; materialName = "古びた歯車"; count = 1; return;
            }
        }

        public static int MaxSlots(ItemData w) { return Mathf.Clamp(w.Rarity, 1, 5); }
        public static bool NeedsSpecialForRepair(ItemData w) { return w.AttachedSpells.Count < MaxSlots(w); }

        public static string SpellName(string kind)
        {
            foreach (SpellDefinition s in SpellLibrary.All)
                if (s.Kind.ToString() == kind) return s.JapaneseName;
            return kind;
        }

        /// <summary>選んだ素材が切れていれば、所持している中で並びが最初のものを使う。</summary>
        public static int Resolve(PlayerInventory inv, string[] ids, int preferred)
        {
            if (inv.CountMaterial(ids[preferred]) > 0) return preferred;
            for (int i = 0; i < ids.Length; i++)
                if (inv.CountMaterial(ids[i]) > 0) return i;
            return preferred;
        }

        public static string Repair(PlayerInventory inv, ItemData w, int basic, int special)
        {
            if (w.Durability >= w.MaxDurability) return "耐久は満タンです。";
            bool needs = NeedsSpecialForRepair(w);
            string recipeId, recipeName;
            int recipeCount;
            RepairRecipe(w, out recipeId, out recipeName, out recipeCount);
            // 片方だけ消費しないよう、先に両方を確認する
            if (inv.CountMaterial(recipeId) < recipeCount)
                return "修理素材が足りません（" + recipeName + "×" + recipeCount + " 必要）。";
            if (needs && inv.CountMaterial(SpecialIds[special]) < 1)
                return "特殊素材が足りません（魔法スロットが埋まるまで修理に必要）。";
            if (!inv.ConsumeMaterial(recipeId, recipeCount)) return "素材を消費できませんでした。";
            if (needs && !inv.ConsumeMaterial(SpecialIds[special], 1)) return "特殊素材を消費できませんでした。";
            w.Durability = w.MaxDurability;
            return w.DisplayName + " を修理しました。";
        }

        public static string Enchant(PlayerInventory inv, ItemData w, int special)
        {
            if (w.AttachedSpells.Count >= MaxSlots(w)) return "魔法スロットが満杯です。";
            if (!inv.ConsumeMaterial(SpecialIds[special], 1)) return SpecialNames[special] + "が足りません。";
            string kind = SpecialSpells[special].ToString();
            KazGame.Magic.SpellUses.Add(w, kind, KazGame.Magic.SpellUses.Max(kind));
            w.AttachedSpells.Add(kind);
            return SpellName(kind) + " を付与しました。";
        }

        public static string Strip(ItemData w)
        {
            if (w.AttachedSpells.Count == 0) return "外す魔法がありません。";
            w.AttachedSpells.Clear();
            w.Uses.Clear();
            return "付与魔法を全て剥がしました（素材は戻りません）。";
        }
    }
}
