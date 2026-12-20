using KazGame.Core;
using UnityEngine;

namespace KazGame.Magic
{
    public enum SpellKind
    {
        Fireball,
        IceLance,
        Lightning
    }

    /// <summary>魔法1種のデータ。</summary>
    public sealed class SpellDefinition
    {
        public SpellKind Kind;
        public string JapaneseName;
        public string EnglishName;
        public float ManaCost;
        public float Damage;
        public DamageType DamageType;
        public Color Color = Color.white;

        /// <summary>弾の速さ（m/秒）。雷撃は未使用。</summary>
        public float Speed;
        /// <summary>弾の寿命（秒）。雷撃は未使用。</summary>
        public float Lifetime;
        /// <summary>雷撃の射程（m）。弾は未使用。</summary>
        public float Range;
        /// <summary>当たり判定の球の半径（m）。</summary>
        public float Radius = 0.1f;
        /// <summary>爆発の範囲ダメージ半径（m）。0 で範囲ダメージなし。</summary>
        public float SplashRadius;
        /// <summary>範囲ダメージの倍率（直撃ダメージに対する割合）。</summary>
        public float SplashFactor = 0.5f;

        /// <summary>7x7 のドットアイコン（'#' が塗り）。</summary>
        public string[] Icon;
    }

    /// <summary>仮の魔法3種。順番がスペルホイールの並び（上から時計回り）。</summary>
    public static class SpellLibrary
    {
        public static readonly SpellDefinition[] All = new SpellDefinition[]
        {
            new SpellDefinition
            {
                Kind = SpellKind.Fireball,
                JapaneseName = "火球",
                EnglishName = "FIREBALL",
                ManaCost = 10f,
                Damage = 25f,
                DamageType = DamageType.Fire,
                Color = new Color(1f, 0.55f, 0.12f),
                Speed = 22f,
                Lifetime = 3f,
                Radius = 0.25f,
                SplashRadius = 1.6f,
                SplashFactor = 0.5f,
                Icon = new string[]
                {
                    "...#...",
                    "..##...",
                    ".###.#.",
                    ".#####.",
                    "#######",
                    ".#####.",
                    "..###.."
                }
            },
            new SpellDefinition
            {
                Kind = SpellKind.IceLance,
                JapaneseName = "氷槍",
                EnglishName = "ICE LANCE",
                ManaCost = 6f,
                Damage = 14f,
                DamageType = DamageType.Ice,
                Color = new Color(0.55f, 0.9f, 1f),
                Speed = 55f,
                Lifetime = 2f,
                Radius = 0.1f,
                Icon = new string[]
                {
                    "...#...",
                    ".#.#.#.",
                    "..###..",
                    "#######",
                    "..###..",
                    ".#.#.#.",
                    "...#..."
                }
            },
            new SpellDefinition
            {
                Kind = SpellKind.Lightning,
                JapaneseName = "雷撃",
                EnglishName = "LIGHTNING",
                ManaCost = 18f,
                Damage = 32f,
                DamageType = DamageType.Lightning,
                Color = new Color(1f, 0.95f, 0.4f),
                Range = 45f,
                Radius = 0.2f,
                Icon = new string[]
                {
                    "....##.",
                    "...##..",
                    "..##...",
                    ".#####.",
                    "...##..",
                    "..##...",
                    ".#....."
                }
            }
        };
    }
}
