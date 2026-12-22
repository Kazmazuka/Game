using KazGame.Items;
using KazGame.Magic;
using UnityEngine;

namespace KazGame.Forge
{
    /// <summary>素材でしか作れない専用武器。ItemDatabase の抽選テーブルには入れない。</summary>
    public partial class ForgeUI
    {
        private bool craftMode;

        private sealed class CraftRecipe
        {
            public string Id, Ja, En, Icon;
            public int Rarity, Attack;
            public SpellKind Spell;
            public string[] Materials, MaterialNames;
            public int[] Counts;
        }

        private static readonly CraftRecipe[] CraftRecipes =
        {
            new CraftRecipe { Id = "jelly_blade", Ja = "ゼリーブレード", En = "Jelly Blade", Icon = "sword", Rarity = 3, Attack = 28, Spell = SpellKind.IceLance,
                Materials = new[] { "slime_jelly", "slime_core" }, MaterialNames = new[] { "スライムゼリー", "スライムの核" }, Counts = new[] { 5, 1 } },
            new CraftRecipe { Id = "royal_axe", Ja = "王家の大斧", En = "Royal Greataxe", Icon = "axe", Rarity = 4, Attack = 42, Spell = SpellKind.Lightning,
                Materials = new[] { "old_gear", "royal_core" }, MaterialNames = new[] { "古びた歯車", "王家の核" }, Counts = new[] { 4, 1 } },
            new CraftRecipe { Id = "earth_staff", Ja = "大地の杖", En = "Earth Staff", Icon = "staff", Rarity = 4, Attack = 30, Spell = SpellKind.RockBullet,
                Materials = new[] { "earth_crystal", "mana_crystal" }, MaterialNames = new[] { "大地の結晶", "魔力の結晶" }, Counts = new[] { 2, 2 } },
        };

        private static bool HasMaterials(PlayerInventory inv, CraftRecipe r)
        {
            for (int i = 0; i < r.Materials.Length; i++)
                if (inv.CountMaterial(r.Materials[i]) < r.Counts[i]) return false;
            return true;
        }

        private void DrawCraft(PlayerInventory inv)
        {
            for (int n = 0; n < CraftRecipes.Length; n++)
            {
                CraftRecipe r = CraftRecipes[n];
                float y = 48f + n * 158f;
                Fill(new Rect(490f, y, 450f, 150f), new Color(0.16f, 0.15f, 0.18f));

                Color old = GUI.color;
                GUI.color = ItemData.RarityColor(r.Rarity);
                GUI.Label(new Rect(500f, y + 4f, 430f, 22f), r.Ja + " " + new string('★', r.Rarity));
                GUI.color = old;
                string spell = ForgeService.SpellName(r.Spell.ToString());
                int uses = SpellUses.Max(r.Spell.ToString());
                GUI.Label(new Rect(500f, y + 26f, 430f, 22f), "攻撃力 " + r.Attack + "　耐久 " + (40 + 10 * r.Rarity)
                    + "　魔法 " + spell + (uses > 0 ? "（" + uses + "回）" : "（無制限）"));

                for (int i = 0; i < r.Materials.Length; i++)
                {
                    int have = inv.CountMaterial(r.Materials[i]);
                    int lack = r.Counts[i] - have;
                    GUI.color = lack > 0 ? new Color(1f, 0.45f, 0.4f) : old;
                    GUI.Label(new Rect(500f, y + 50f + i * 22f, 430f, 22f), r.MaterialNames[i] + "　所持 " + have + " / 必要 " + r.Counts[i]
                        + (lack > 0 ? "（あと " + lack + "）" : ""));
                    GUI.color = old;
                }

                bool ready = HasMaterials(inv, r);
                bool full = inv.Items.Count >= inv.Capacity;
                bool wasEnabled = GUI.enabled;
                GUI.enabled = ready && !full;
                string label = !ready ? "素材が足りません" : full ? "持ち物がいっぱいです" : "作る";
                if (GUI.Button(new Rect(500f, y + 108f, 430f, 34f), label)) Craft(inv, r);
                GUI.enabled = wasEnabled;
            }
        }

        private void Craft(PlayerInventory inv, CraftRecipe r)
        {
            // 全素材と空きを先に確認してから消費する
            if (!HasMaterials(inv, r)) { message = "素材が足りません。"; return; }

            var item = new ItemData();
            item.Id = r.Id;
            item.Kind = ItemKind.Weapon;
            item.NameJa = r.Ja;
            item.NameEn = r.En;
            item.IconKind = r.Icon;
            item.Rarity = r.Rarity;
            item.Attack = r.Attack;
            item.MaxDurability = item.Durability = 40 + 10 * r.Rarity;
            string kind = r.Spell.ToString();
            SpellUses.Add(item, kind, SpellUses.Max(kind)); // AttachedSpells へ追加する前に呼ぶ
            item.AttachedSpells.Add(kind);

            if (!inv.Add(item)) { message = "持ち物がいっぱいです。"; return; }
            for (int i = 0; i < r.Materials.Length; i++) inv.ConsumeMaterial(r.Materials[i], r.Counts[i]);
            selected = item;
            message = r.Ja + " を作りました！";
        }
    }
}
