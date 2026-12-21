using UnityEngine;

namespace KazGame.Items
{
    /// <summary>
    /// ドロップ抽選用の仮データ。名前・レアリティ・攻撃力/素材種別だけの最小構成。
    /// 本データ化するときはここを差し替える（DropSystem は RollDrop() だけを呼ぶ）。
    /// </summary>
    public static class ItemDatabase
    {
        private class WeaponTemplate
        {
            public string Id, Ja, En, Icon;
            public int BaseAttack;
            public WeaponTemplate(string id, string ja, string en, string icon, int atk)
            {
                Id = id; Ja = ja; En = en; Icon = icon; BaseAttack = atk;
            }
        }

        private class MaterialTemplate
        {
            public string Id, Ja, En, TypeJa, TypeEn, Icon;
            public int Rarity;
            public float Weight;
            public MaterialTemplate(string id, string ja, string en, string typeJa, string typeEn, string icon, int rarity, float weight)
            {
                Id = id; Ja = ja; En = en; TypeJa = typeJa; TypeEn = typeEn; Icon = icon; Rarity = rarity; Weight = weight;
            }
        }

        private static readonly WeaponTemplate[] Weapons =
        {
            new WeaponTemplate("short_sword", "ショートソード", "Short Sword", "sword", 12),
            new WeaponTemplate("dagger", "ダガー", "Dagger", "dagger", 8),
            new WeaponTemplate("battle_axe", "バトルアックス", "Battle Axe", "axe", 18),
            new WeaponTemplate("mace", "メイス", "Mace", "mace", 15),
            new WeaponTemplate("wood_staff", "ウッドスタッフ", "Wood Staff", "staff", 10)
        };

        private static readonly MaterialTemplate[] Materials =
        {
            new MaterialTemplate("slime_jelly", "スライムゼリー", "Slime Jelly", "ゼリー", "Jelly", "jelly", 1, 40f),
            new MaterialTemplate("slime_goo", "ねばねば粘液", "Sticky Goo", "粘液", "Goo", "goo", 1, 30f),
            new MaterialTemplate("old_gear", "古びた歯車", "Old Gear", "金属", "Metal", "gear", 2, 15f),
            new MaterialTemplate("mana_crystal", "魔力の結晶", "Mana Crystal", "結晶", "Crystal", "crystal", 3, 10f),
            new MaterialTemplate("slime_core", "スライムの核", "Slime Core", "核", "Core", "core", 4, 4f),
            new MaterialTemplate("royal_core", "王家の核", "Royal Core", "核", "Core", "core", 5, 1f),
            new MaterialTemplate("wind_feather", "風の羽根", "Wind Feather", "羽根", "Feather", "feather", 3, 8f),
            new MaterialTemplate("earth_crystal", "大地の結晶", "Earth Crystal", "結晶", "Crystal", "earth", 4, 3f)
        };

        // ★1〜5 の出やすさ（武器用）
        private static readonly float[] RarityWeights = { 50f, 28f, 14f, 6f, 2f };

        private static readonly string[] PrefixJa = { "錆びた", "", "上質な", "名工の", "伝説の" };
        private static readonly string[] PrefixEn = { "Rusty ", "", "Fine ", "Master's ", "Legendary " };

        public static ItemData RollDrop()
        {
            return Random.value < ItemSettings.WeaponDropChance ? RollWeapon() : RollMaterial();
        }

        public static ItemData RollWeapon()
        {
            WeaponTemplate t = Weapons[Random.Range(0, Weapons.Length)];
            int rarity = RollRarity();
            float scale = (1f + 0.4f * (rarity - 1)) * Random.Range(0.9f, 1.1f);

            ItemData item = new ItemData();
            item.Id = t.Id;
            item.Kind = ItemKind.Weapon;
            item.Rarity = rarity;
            item.IconKind = t.Icon;
            item.Attack = Mathf.Max(1, Mathf.RoundToInt(t.BaseAttack * scale));
            item.MaxDurability = 40 + 10 * rarity;
            item.Durability = item.MaxDurability;
            item.NameJa = PrefixJa[rarity - 1] + t.Ja;
            item.NameEn = PrefixEn[rarity - 1] + t.En;
            return item;
        }

        public static ItemData RollMaterial()
        {
            float total = 0f;
            for (int i = 0; i < Materials.Length; i++)
            {
                total += Materials[i].Weight;
            }

            float r = Random.value * total;
            MaterialTemplate pick = Materials[Materials.Length - 1];
            for (int i = 0; i < Materials.Length; i++)
            {
                r -= Materials[i].Weight;
                if (r <= 0f)
                {
                    pick = Materials[i];
                    break;
                }
            }

            ItemData item = new ItemData();
            item.Id = pick.Id;
            item.Kind = ItemKind.Material;
            item.Rarity = pick.Rarity;
            item.IconKind = pick.Icon;
            item.NameJa = pick.Ja;
            item.NameEn = pick.En;
            item.MaterialTypeJa = pick.TypeJa;
            item.MaterialTypeEn = pick.TypeEn;
            item.Count = 1;
            return item;
        }

        private static int RollRarity()
        {
            float total = 0f;
            for (int i = 0; i < RarityWeights.Length; i++)
            {
                total += RarityWeights[i];
            }

            float r = Random.value * total;
            for (int i = 0; i < RarityWeights.Length; i++)
            {
                r -= RarityWeights[i];
                if (r <= 0f)
                {
                    return i + 1;
                }
            }
            return 1;
        }
    }
}
