using KazGame.Items;
using KazGame.Magic;
using UnityEngine;

namespace KazGame.Forge
{
    /// <summary>新魔法の付与。既存の特殊素材（スライムコア／ロイヤルコア）を2個使う（素材表や配列は変更しない）。</summary>
    public partial class ForgeUI
    {
        private void DrawExtraEnchant(PlayerInventory inv, ItemData w)
        {
            if (GUI.Button(new Rect(490f, 494f, 222f, 32f), "スライムコア×2 → 毒霧")) message = EnchantExtra(inv, w, "slime_core", "スライムコア", SpellKind.PoisonMist);
            if (GUI.Button(new Rect(718f, 494f, 222f, 32f), "ロイヤルコア×2 → 影弾")) message = EnchantExtra(inv, w, "royal_core", "ロイヤルコア", SpellKind.ShadowBolt);
        }

        private static string EnchantExtra(PlayerInventory inv, ItemData w, string materialId, string materialName, SpellKind spell)
        {
            if (w.AttachedSpells.Count >= ForgeService.MaxSlots(w)) return "魔法スロットが満杯です。";
            if (inv.CountMaterial(materialId) < 2) return materialName + "が2個必要です。";
            if (!inv.ConsumeMaterial(materialId, 2)) return "素材を消費できませんでした。";
            string kind = spell.ToString();
            SpellUses.Add(w, kind, SpellUses.Max(kind));
            w.AttachedSpells.Add(kind);
            return ForgeService.SpellName(kind) + " を付与しました。";
        }
    }
}
