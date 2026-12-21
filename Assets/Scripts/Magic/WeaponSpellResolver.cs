using System;
using System.Collections.Generic;
using KazGame.Items;
using UnityEngine;

namespace KazGame.Magic
{
    /// <summary>装備中の武器から、使える魔法と近接ダメージを解決する。</summary>
    public static class WeaponSpellResolver
    {
        public const float UnarmedMeleeDamage = 34f;
        public const float WeaponBaseDamage = 20f;
        /// <summary>同じ魔法を1つ重ねるごとの威力の増加率。</summary>
        public const float StackDamageBonus = 0.5f;
        /// <summary>同じ魔法を1つ重ねるごとの消費MPの増加率。</summary>
        public const float StackCostBonus = 0.5f;

        private static readonly SpellKind[] BaseKinds =
            { SpellKind.Fireball, SpellKind.IceLance, SpellKind.Lightning };

        private static readonly List<SpellDefinition> resolved = new List<SpellDefinition>();
        // 前回解決したときの付与内容。Changed イベントがなくても変化を検出する
        private static readonly List<string> signature = new List<string>();
        private static bool built;
        private static float swingDamage = UnarmedMeleeDamage;
        private static float swingReach = WeaponClasses.BaseReach;
        private static float swingHalfAngle = WeaponClasses.BaseHalfAngle;
        // resolved と同じ並びの、武器補正前の消費MP
        private static readonly List<float> baseCosts = new List<float>();
        private static float appliedCostMult = 1f;

        /// <summary>一覧を作り直すたびに増える。</summary>
        public static int Version { get; private set; }

        /// <summary>直近の振り始め時点の近接ダメージ。敵の被弾処理はこれを使う。</summary>
        public static float SwingMeleeDamage
        {
            get { return swingDamage; }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            resolved.Clear();
            signature.Clear();
            built = false;
            Version = 0;
            swingDamage = UnarmedMeleeDamage;
            swingReach = WeaponClasses.BaseReach;
            swingHalfAngle = WeaponClasses.BaseHalfAngle;
            baseCosts.Clear();
            appliedCostMult = 1f;
        }

        /// <summary>直近の振りの間合い (m)。</summary>
        public static float SwingReach { get { return swingReach; } }
        /// <summary>直近の振りの当たり角度（正面から片側、度）。</summary>
        public static float SwingHalfAngle { get { return swingHalfAngle; } }

        /// <summary>今の武器種（未装備は剣）。</summary>
        public static WeaponClass CurrentClass
        {
            get
            {
                ItemData weapon = Equipped;
                return weapon != null ? weapon.Class : WeaponClasses.Sword;
            }
        }

        /// <summary>耐久を考えない、その武器の与ダメージ。</summary>
        public static float DamageOf(ItemData weapon)
        {
            return (WeaponBaseDamage + weapon.Attack) * weapon.Class.DamageMult;
        }

        private static ItemData Equipped
        {
            get
            {
                PlayerInventory inventory = PlayerInventory.Instance;
                return inventory != null ? inventory.EquippedWeapon : null;
            }
        }

        public static bool IsWeaponBroken
        {
            get
            {
                ItemData weapon = Equipped;
                return weapon != null && weapon.Durability <= 0;
            }
        }

        public static float MeleeDamage
        {
            get
            {
                ItemData weapon = Equipped;
                if (weapon == null) return UnarmedMeleeDamage;
                if (weapon.Durability <= 0) return 0f;
                return DamageOf(weapon);
            }
        }

        /// <summary>
        /// WeaponViewmodel.StartSwing の先頭で呼ぶ。耐久0なら false。
        /// 耐久を減らす処理より前にダメージを確定するので、耐久1の最後の一振りは有効になる。
        /// </summary>
        public static bool TryBeginSwing(float damageMultiplier = 1f)
        {
            if (IsWeaponBroken)
            {
                swingDamage = 0f;
                Debug.LogWarning("[WeaponSpellResolver] 耐久0で使用不可です。鍛冶台で修理してください。");
                return false;
            }

            swingDamage = MeleeDamage * damageMultiplier;
            WeaponClass weaponClass = CurrentClass;
            swingReach = weaponClass.Reach;
            swingHalfAngle = weaponClass.HalfAngle;
            return true;
        }

        /// <summary>今使える魔法（常に1件以上）。耐久0でも一覧は返し、発動は振りの段階で止める。</summary>
        public static IReadOnlyList<SpellDefinition> AvailableSpells
        {
            get
            {
                ItemData weapon = Equipped;
                IList<string> attached = weapon != null ? weapon.AttachedSpells : null;
                if (!built || !Matches(attached))
                {
                    Rebuild(attached);
                }

                // 消費MPだけの変化は Version を上げない（ホイールのON/OFFを保つ）
                float costMult = weapon != null ? weapon.TotalMpCostMult : 1f;
                if (!Mathf.Approximately(costMult, appliedCostMult))
                {
                    ApplyCost(costMult);
                }

                return resolved;
            }
        }

        private static bool Matches(IList<string> attached)
        {
            int count = attached != null ? attached.Count : 0;
            if (count != signature.Count) return false;
            for (int i = 0; i < count; i++)
            {
                if (attached[i] != signature[i]) return false;
            }

            return true;
        }

        private static void Rebuild(IList<string> attached)
        {
            signature.Clear();
            resolved.Clear();
            List<SpellKind> order = new List<SpellKind>();
            Dictionary<SpellKind, int> stacks = new Dictionary<SpellKind, int>();

            if (attached != null)
            {
                for (int i = 0; i < attached.Count; i++)
                {
                    signature.Add(attached[i]);
                    SpellKind kind;
                    if (!Enum.TryParse(attached[i], out kind) || Find(kind) == null) continue;
                    if (stacks.ContainsKey(kind))
                    {
                        stacks[kind]++;
                    }
                    else
                    {
                        stacks[kind] = 1;
                        order.Add(kind);
                    }
                }
            }

            if (order.Count == 0)
            {
                for (int i = 0; i < BaseKinds.Length; i++)
                {
                    resolved.Add(Copy(Find(BaseKinds[i]), 1));
                }
            }
            else
            {
                for (int i = 0; i < order.Count; i++)
                {
                    resolved.Add(Copy(Find(order[i]), stacks[order[i]]));
                }
            }

            baseCosts.Clear();
            for (int i = 0; i < resolved.Count; i++) baseCosts.Add(resolved[i].ManaCost);
            ApplyCost(appliedCostMult);

            built = true;
            Version++;
        }

        private static void ApplyCost(float mult)
        {
            appliedCostMult = mult;
            for (int i = 0; i < resolved.Count; i++) resolved[i].ManaCost = baseCosts[i] * mult;
        }

        private static SpellDefinition Find(SpellKind kind)
        {
            SpellDefinition[] all = SpellLibrary.All;
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].Kind == kind) return all[i];
            }

            return null;
        }

        private static SpellDefinition Copy(SpellDefinition s, int stack)
        {
            int extra = stack - 1;
            return new SpellDefinition
            {
                Kind = s.Kind,
                JapaneseName = s.JapaneseName,
                EnglishName = s.EnglishName,
                ManaCost = s.ManaCost * (1f + StackCostBonus * extra),
                Damage = s.Damage * (1f + StackDamageBonus * extra),
                DamageType = s.DamageType,
                Color = s.Color,
                Speed = s.Speed,
                Lifetime = s.Lifetime,
                Range = s.Range,
                Radius = s.Radius,
                SplashRadius = s.SplashRadius,
                SplashFactor = s.SplashFactor,
                Icon = s.Icon
            };
        }
    }
}
