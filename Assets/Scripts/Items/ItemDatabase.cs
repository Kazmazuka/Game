using KazGame.Dungeon;
using KazGame.Floors;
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
            new WeaponTemplate("wood_staff", "ウッドスタッフ", "Wood Staff", "staff", 10),
            new WeaponTemplate("spear", "槍", "Spear", "spear", 14)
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

        // ★1〜5 の出やすさ（武器用）。階層で上限をかける:
        // 最初のダンジョン(B1)はほぼ★1〜2、★3は稀、★4以上は出ない。
        // B2で★4まで、B3で★5まで解禁。キャンプ等ダンジョン外はB1扱い。
        private static readonly float[][] RarityWeightsByFloor =
        {
            new float[] { 70f, 25f, 5f, 0f, 0f },   // B1
            new float[] { 45f, 35f, 15f, 5f, 0f },  // B2
            new float[] { 30f, 30f, 22f, 13f, 5f }, // B3
        };

        /// <summary>現在の階層（1〜3）。ダンジョン外は1。</summary>
        public static int CurrentFloorCap
        {
            get
            {
                if (!DungeonBootstrap.IsDungeonActive) return 1;
            if (KazGame.Dungeon.FrozenTheme.IsFrozen) return 3;
                if (DungeonTheme.IsDrowned || DungeonTheme.IsLava) return 3; // 水没・溶岩は全階B3相当
                return Mathf.Clamp(FloorRunManager.CurrentFloor, 1, 3);
            }
        }

        /// <summary>その階層で出る素材レアリティの上限。</summary>
        private static int MaterialRarityCap(int floor)
        {
            return floor <= 1 ? 3 : (floor == 2 ? 4 : 5);
        }

        public static ItemData RollDrop()
        {
            if (Random.value >= ItemSettings.WeaponDropChance) return RollMaterial();
            return Random.value < 0.4f ? RollRelic() : RollWeapon();
        }

        /// <summary>素材専用武器。必ず付与魔法を1つ持つ。</summary>
        public static ItemData RollRelic()
        {
            ItemData item = RollWeapon();
            item.MaterialOnly = true;
            item.NameJa = "【素材用】" + item.NameJa;
            item.NameEn = "[Relic] " + item.NameEn;
            item.AttachedSpells.Clear();
            item.AttachedSpells.Add(KazGame.Magic.SpellLibrary.All[Random.Range(0, KazGame.Magic.SpellLibrary.All.Length)].Kind.ToString());
            return item;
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
            item.MaxDurability = Mathf.RoundToInt((40 + 10 * rarity) * Random.Range(0.9f, 1.1f));
            // 接頭辞・接尾辞（名前・攻撃力・耐久・消費MPを確定する）
            WeaponAffixes.Roll(item, t.Ja, t.En);
            return item;
        }

        /// <summary>指定IDの素材を1個作る（店用）。</summary>
        public static ItemData CreateMaterial(string id)
        {
            foreach (MaterialTemplate m in Materials)
                if (m.Id == id) return FromTemplate(m);
            return null;
        }

        private static ItemData FromTemplate(MaterialTemplate pick)
        {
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

        public static ItemData RollMaterial()
        {
            int cap = MaterialRarityCap(CurrentFloorCap);
            float total = 0f;
            for (int i = 0; i < Materials.Length; i++)
            {
                if (Materials[i].Rarity <= cap) total += Materials[i].Weight * KazGame.Difficulty.DifficultySettings.RarityFactor(Materials[i].Rarity);
            }

            float r = Random.value * total;
            MaterialTemplate pick = Materials[0];
            for (int i = 0; i < Materials.Length; i++)
            {
                if (Materials[i].Rarity > cap) continue;
                r -= Materials[i].Weight * KazGame.Difficulty.DifficultySettings.RarityFactor(Materials[i].Rarity);
                if (r <= 0f)
                {
                    pick = Materials[i];
                    break;
                }
            }

            return FromTemplate(pick);
        }

        private static int RollRarity()
        {
            float[] weights = KazGame.Difficulty.DifficultySettings.BiasWeights(RarityWeightsByFloor[CurrentFloorCap - 1]);
            float total = 0f;
            for (int i = 0; i < weights.Length; i++)
            {
                total += weights[i];
            }

            float r = Random.value * total;
            for (int i = 0; i < weights.Length; i++)
            {
                r -= weights[i];
                if (r <= 0f)
                {
                    return i + 1;
                }
            }
            return 1;
        }
    }
}
