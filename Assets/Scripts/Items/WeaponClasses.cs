namespace KazGame.Items
{
    /// <summary>武器種ごとの固定性能。個体差は持たない（DESIGN.md: 振り速度は武器の種類に依存）。</summary>
    public sealed class WeaponClass
    {
        public readonly string NameJa;
        public readonly string NameEn;
        /// <summary>振りの速さ倍率（大きいほど速い。1 = 従来の剣で約0.5秒）。</summary>
        public readonly float SwingSpeed;
        /// <summary>近接の届く距離 (m)。水平距離で判定。</summary>
        public readonly float Reach;
        /// <summary>正面から左右それぞれの当たり角度（度）。</summary>
        public readonly float HalfAngle;
        /// <summary>近接ダメージ倍率。</summary>
        public readonly float DamageMult;
        /// <summary>魔法の消費MP倍率。</summary>
        public readonly float MpCostMult;

        public WeaponClass(string ja, string en, float speed, float reach, float halfAngle, float damage, float mp)
        {
            NameJa = ja;
            NameEn = en;
            SwingSpeed = speed;
            Reach = reach;
            HalfAngle = halfAngle;
            DamageMult = damage;
            MpCostMult = mp;
        }

        public string Name
        {
            get { return ItemSettings.UseJapanese ? NameJa : NameEn; }
        }
    }

    /// <summary>武器種の調整値はここを編集する。</summary>
    public static class WeaponClasses
    {
        /// <summary>従来の剣の間合いと角度。ボスはこの値との差分だけ補正する。</summary>
        public const float BaseReach = 3.2f;
        public const float BaseHalfAngle = 60f;

        //                                                                 速度   リーチ 角度  ダメ  MP
        public static readonly WeaponClass Sword = new WeaponClass("剣", "Sword", 1.00f, BaseReach, BaseHalfAngle, 1.00f, 1.00f);
        public static readonly WeaponClass Dagger = new WeaponClass("短剣", "Dagger", 1.60f, 2.5f, 50f, 0.70f, 1.00f);
        public static readonly WeaponClass Axe = new WeaponClass("斧", "Axe", 0.65f, 3.5f, 70f, 1.50f, 1.00f);
        public static readonly WeaponClass Mace = new WeaponClass("メイス", "Mace", 0.80f, 2.9f, 60f, 1.25f, 1.00f);
        public static readonly WeaponClass Staff = new WeaponClass("杖", "Staff", 0.90f, 3.6f, 45f, 0.70f, 0.75f);
        public static readonly WeaponClass Spear = new WeaponClass("槍", "Spear", 0.85f, 4.2f, 24f, 1.00f, 1.00f);

        /// <summary>ItemData.IconKind から引く。未装備(null)や未知の種類は剣扱い。</summary>
        public static WeaponClass Get(string iconKind)
        {
            switch (iconKind)
            {
                case "dagger": return Dagger;
                case "axe": return Axe;
                case "mace": return Mace;
                case "staff": return Staff;
                case "spear": return Spear;
                default: return Sword;
            }
        }
    }
}
