using System;
using UnityEngine;
using KazGame.Enemies;
using KazGame.Floors;

namespace KazGame.Difficulty
{
    public enum DifficultyLevel { Easy, Normal, Hard }

    /// <summary>難易度と階層から決まる倍率。難易度は起動中のみ保持（既定: ふつう）。</summary>
    public static class DifficultySettings
    {
        // 添字 = Easy, Normal, Hard
        static readonly float[] LevelHp = { 0.7f, 1f, 1.4f };
        static readonly float[] LevelDamage = { 0.7f, 1f, 1.35f };
        static readonly float[] LevelRarityBias = { -0.1f, 0f, 0.1f };
        static readonly string[] Names = { "やさしい", "ふつう", "むずかしい" };
        // 添字 = B1, B2, B3
        static readonly float[] FloorHp = { 1f, 1.25f, 1.5f };
        static readonly float[] FloorDamage = { 1f, 1.15f, 1.3f };

        public static DifficultyLevel Current { get; private set; } = DifficultyLevel.Normal;
        /// <summary>難易度か階層が変わった時。</summary>
        public static event Action Changed;

        static float appliedHp = 1f; // 生存中の敵に反映済みのHP倍率

        static int FloorIndex { get { return Mathf.Clamp(FloorRunManager.CurrentFloor, 1, 3) - 1; } }

        public static float HpMultiplier { get { return LevelHp[(int)Current] * FloorHp[FloorIndex] * KazGame.Dungeon.DungeonTheme.EnemyFactor * KazGame.Dungeon.FrozenTheme.EnemyFactor; } }
        public static float DamageMultiplier { get { return LevelDamage[(int)Current] * FloorDamage[FloorIndex] * KazGame.Dungeon.DungeonTheme.EnemyFactor * KazGame.Dungeon.FrozenTheme.EnemyFactor; } }
        public static float DropRarityBias { get { return LevelRarityBias[(int)Current]; } }
        public static string CurrentName { get { return Names[(int)Current]; } }
        public static string NameOf(DifficultyLevel level) { return Names[(int)level]; }

        /// <summary>★rarity(1〜5)の抽選重みに掛ける係数。ふつうは常に1。重み0は0のまま。</summary>
        public static float RarityFactor(int rarity)
        {
            return Mathf.Max(0f, 1f + DropRarityBias * (rarity - 1));
        }

        /// <summary>★1始まりの重み配列に補正をかける。ふつうは元の配列をそのまま返す。</summary>
        public static float[] BiasWeights(float[] source)
        {
            if (Current == DifficultyLevel.Normal) return source;
            var result = new float[source.Length];
            for (int i = 0; i < source.Length; i++) result[i] = source[i] * RarityFactor(i + 1);
            return result;
        }

        /// <summary>難易度を変更する。ダンジョン内では変更せず false。</summary>
        public static bool TrySet(DifficultyLevel level)
        {
            if (KazGame.Dungeon.DungeonBootstrap.IsDungeonActive) return false;
            if (level == Current) return true;
            Current = level;
            Refresh();
            return true;
        }

        /// <summary>生存中の敵の現在HPを、HP割合を保ったまま新しい倍率に合わせる。</summary>
        internal static void Refresh()
        {
            float now = HpMultiplier;
            if (!Mathf.Approximately(now, appliedHp))
            {
                float ratio = now / appliedHp;
                appliedHp = now;
                foreach (var e in UnityEngine.Object.FindObjectsByType<EnemyBase>(FindObjectsInactive.Include)) e.RescaleHp(ratio);
                foreach (var s in UnityEngine.Object.FindObjectsByType<EnemySlime>(FindObjectsInactive.Include)) s.RescaleHp(ratio);
                foreach (var b in UnityEngine.Object.FindObjectsByType<BossGolem>(FindObjectsInactive.Include)) b.RescaleHp(ratio);
            }
            Changed?.Invoke();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Current = DifficultyLevel.Normal;
            appliedHp = 1f;
            Changed = null;
        }
    }
}
