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
