using System.Collections.Generic;
using UnityEngine;

namespace KazGame.Items
{
    /// <summary>
    /// ドロップ武器の接頭辞・接尾辞。倍率は個体ごとに範囲内で抽選し、入手時に固定する。
    /// 振り速度・リーチは武器種で決まるため、ここでは変えない。
    /// </summary>
    public static class WeaponAffixes
    {
        private sealed class Affix
        {
            public readonly string Ja, En;
            public readonly int MaxRarity;
            public readonly Vector2 Attack, Durability, Mp; // x=最小倍率, y=最大倍率

            public Affix(string ja, string en, Vector2 attack, Vector2 durability, Vector2 mp, int maxRarity = 5)
            {
                Ja = ja; En = en; Attack = attack; Durability = durability; Mp = mp; MaxRarity = maxRarity;
            }
        }

        // ---- 出現率: 基本 + ★1つごとの加算（★1で接頭55% / 接尾25%、★5で95% / 65%）----
        public static float PrefixBaseChance = 0.45f;
        public static float SuffixBaseChance = 0.15f;
        public static float ChancePerRarity = 0.10f;
        /// <summary>接頭辞と接尾辞を合わせた消費MP倍率の下限と上限。</summary>
        public const float MinMpMult = 0.5f;
        public const float MaxMpMult = 2f;

        private static Vector2 R(float min, float max) { return new Vector2(min, max); }
        private static readonly Vector2 Same = new Vector2(1f, 1f);

        private static readonly Affix[] Prefixes =
        {
            //         名前                 攻撃力            耐久              消費MP
            new Affix("鋭い", "Keen",      R(1.15f, 1.30f), R(0.90f, 1.00f), Same),
            new Affix("重い", "Heavy",     R(1.20f, 1.35f), R(1.10f, 1.25f), R(1.10f, 1.20f)),
            new Affix("頑丈な", "Sturdy",  Same,            R(1.35f, 1.70f), Same),
            new Affix("脆い", "Brittle",   R(1.35f, 1.55f), R(0.45f, 0.65f), Same),
            new Affix("魔力の", "Arcane",  R(0.85f, 0.95f), Same,            R(0.65f, 0.80f)),
            new Affix("錆びた", "Rusty",   R(0.75f, 0.90f), R(0.80f, 0.95f), Same, 2)
        };

        private static readonly Affix[] Suffixes =
        {
            new Affix("倹約", "Thrift",    Same,            Same,            R(0.75f, 0.90f)),
            new Affix("不朽", "Endurance", Same,            R(1.20f, 1.40f), Same),
            new Affix("猛攻", "Fury",      R(1.08f, 1.18f), Same,            R(1.05f, 1.15f)),
            new Affix("渇望", "Hunger",    R(1.15f, 1.25f), Same,            R(1.20f, 1.35f)),
            new Affix("賢者", "the Sage",  Same,            R(0.85f, 0.95f), R(0.70f, 0.85f))
        };

        /// <summary>
        /// 生成直後の武器（Attack・MaxDurability・基本名が設定済み）に一度だけ適用する。
        /// </summary>
        public static void Roll(ItemData item, string baseJa, string baseEn)
        {
            float bonus = ChancePerRarity * item.Rarity;
            Affix prefix = Random.value < PrefixBaseChance + bonus ? Pick(Prefixes, item.Rarity) : null;
            Affix suffix = Random.value < SuffixBaseChance + bonus ? Pick(Suffixes, item.Rarity) : null;

            float attack = 1f, durability = 1f, mp = 1f;
            item.AffixLinesJa.Clear();
            item.AffixLinesEn.Clear();
            Apply(item, prefix, ref attack, ref durability, ref mp);
            Apply(item, suffix, ref attack, ref durability, ref mp);

            item.Attack = Mathf.Max(1, Mathf.RoundToInt(item.Attack * attack));
            item.MaxDurability = Mathf.Max(10, Mathf.RoundToInt(item.MaxDurability * durability));
            item.Durability = item.MaxDurability;
            item.MpCostMult = Mathf.Clamp(mp, MinMpMult, MaxMpMult);

            item.NameJa = (prefix != null ? prefix.Ja : "") + baseJa + (suffix != null ? "・" + suffix.Ja : "");
            item.NameEn = (prefix != null ? prefix.En + " " : "") + baseEn + (suffix != null ? " of " + suffix.En : "");
        }

        private static Affix Pick(Affix[] pool, int rarity)
        {
            List<Affix> candidates = new List<Affix>();
            for (int i = 0; i < pool.Length; i++)
            {
                if (rarity <= pool[i].MaxRarity) candidates.Add(pool[i]);
            }
            return candidates[Random.Range(0, candidates.Count)];
        }

        private static void Apply(ItemData item, Affix affix, ref float attack, ref float durability, ref float mp)
        {
            if (affix == null) return;

            float a = Random.Range(affix.Attack.x, affix.Attack.y);
            float d = Random.Range(affix.Durability.x, affix.Durability.y);
            float m = Random.Range(affix.Mp.x, affix.Mp.y);
            attack *= a;
            durability *= d;
            mp *= m;

            item.AffixLinesJa.Add(affix.Ja + ":" + Part(" 攻撃", a) + Part(" 耐久", d) + Part(" 消費MP", m));
            item.AffixLinesEn.Add(affix.En + ":" + Part(" ATK", a) + Part(" DUR", d) + Part(" MP cost", m));
        }

        private static string Part(string label, float mult)
        {
            int percent = Mathf.RoundToInt((mult - 1f) * 100f);
            if (percent == 0) return "";
            return label + (percent > 0 ? "+" : "") + percent + "%";
        }
    }
}
