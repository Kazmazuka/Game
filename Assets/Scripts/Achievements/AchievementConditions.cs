using System;
using KazGame.Codex;
using KazGame.Records;

namespace KazGame.Achievements
{
    /// <summary>実績第2弾の判定。図鑑と最速記録を読むだけで、独自の保存データは持たない。</summary>
    public static class AchievementConditions
    {
        const int FastClearMs = 5 * 60 * 1000;

        public static int DarkMageKills()
        {
            int i = Array.IndexOf(CodexData.EnemyNames, "闇魔法使い");
            return i >= 0 ? CodexData.EnemyKillCount(i) : 0;
        }

        public static int BossKills()
        {
            long n = 0;
            for (int i = 0; i < CodexData.BossNames.Length; i++) n += CodexData.BossKillCount(i);
            return (int)Math.Min(n, int.MaxValue);
        }

        /// <summary>どれかのダンジョン・難易度の最速記録が5分以内なら 1。</summary>
        public static int FastClear()
        {
            int[] records = ClearTimes.Snapshot(); // [キー, ミリ秒] の繰り返し
            for (int i = 1; i < records.Length; i += 2)
                if (records[i] <= FastClearMs) return 1;
            return 0;
        }
    }
}
