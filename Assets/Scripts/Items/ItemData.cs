using UnityEngine;

namespace KazGame.Items
{
    public enum ItemKind
    {
        Weapon,
        Material
    }

    /// <summary>
    /// 所持品/ドロップ品1件分のデータ（仮データ）。武器は抽選時に攻撃力が決まる個体、素材は Count で重ねる。
    /// </summary>
    public class ItemData
    {
        public string Id;
        public ItemKind Kind;
        public string NameJa;
        public string NameEn;
        /// <summary>1〜5。★の数。</summary>
        public int Rarity = 1;
        /// <summary>アイコン種別（ItemIconFactory が描き分ける）。</summary>
        public string IconKind;

        // 武器
        public int Attack;
        /// <summary>耐久。0でも消えず、拠点の鍛冶で修理できる。</summary>
        public int Durability = 50;
        public int MaxDurability = 50;
        /// <summary>付与魔法（SpellKind名の文字列）。上限は★の数。</summary>
        public System.Collections.Generic.List<string> AttachedSpells =
            new System.Collections.Generic.List<string>();

        /// <summary>接頭辞・接尾辞による魔法の消費MP倍率（個体値）。</summary>
        public float MpCostMult = 1f;
        /// <summary>付いた接頭辞・接尾辞の効果説明（インベントリ表示用）。</summary>
        public readonly System.Collections.Generic.List<string> AffixLinesJa =
            new System.Collections.Generic.List<string>();
        public readonly System.Collections.Generic.List<string> AffixLinesEn =
            new System.Collections.Generic.List<string>();

        public System.Collections.Generic.List<string> AffixLines
        {
            get { return ItemSettings.UseJapanese ? AffixLinesJa : AffixLinesEn; }
        }

        public WeaponClass Class
        {
            get { return WeaponClasses.Get(IconKind); }
        }

        /// <summary>武器種と個体値を合わせた消費MP倍率。</summary>
        public float TotalMpCostMult
        {
            get { return Class.MpCostMult * MpCostMult; }
        }

        /// <summary>素材専用（装備不可）。</summary>
        public bool MaterialOnly;
        /// <summary>回数制限魔法の残り回数（SpellKind名 → 回数）。</summary>
        public readonly System.Collections.Generic.Dictionary<string, int> Uses =
            new System.Collections.Generic.Dictionary<string, int>();

        // 素材
        public string MaterialTypeJa;
        public string MaterialTypeEn;
        public int Count = 1;

        public string DisplayName
        {
            get { return ItemSettings.UseJapanese ? NameJa : NameEn; }
        }

        public string MaterialType
        {
            get { return ItemSettings.UseJapanese ? MaterialTypeJa : MaterialTypeEn; }
        }

        public bool IsWeapon
        {
            get { return Kind == ItemKind.Weapon; }
        }

        public static Color RarityColor(int rarity)
        {
            switch (Mathf.Clamp(rarity, 1, 5))
            {
                case 1: return new Color(0.80f, 0.80f, 0.80f);
                case 2: return new Color(0.45f, 0.90f, 0.50f);
                case 3: return new Color(0.45f, 0.70f, 1.00f);
                case 4: return new Color(0.78f, 0.52f, 1.00f);
                default: return new Color(1.00f, 0.82f, 0.30f);
            }
        }
    }
}
