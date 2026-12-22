using KazGame.GameLoop;

namespace KazGame.Quests
{
    /// <summary>
    /// 依頼の討伐対象にできる敵。解放済みのダンジョンのどこかで出る敵だけを選ぶ。
    /// 行 = QuestBoard.EnemyNames の順（スライム, スケルトン, ゴブリン, コウモリ）、列 = ダンジョンId 1〜3。
    /// 出現条件がコードから読み取れない敵は true（対象に含める）。出ない敵が分かったらここを false にする。
    /// </summary>
    public static class QuestEnemyRules
    {
        static readonly bool[,] Appears =
        {
            { true, true, true },   // スライム
            { true, true, true },   // スケルトン（弓スケルトンはB2以降だが、通常のスケルトンは全階）
            { true, true, true },   // ゴブリン
            { true, true, true },   // コウモリ
            { true, true, true },   // ミミック（各ダンジョンのB2以降）
            { true, true, true },   // 闇魔法使い（石の迷宮はB3のみ）
        };

        static bool Possible(int enemy)
        {
            foreach (DungeonDefinition d in DungeonCatalog.All)
                if (d.IsUnlocked && d.Id >= 1 && d.Id <= 3 && Appears[enemy, d.Id - 1]) return true;
            return false;
        }

        /// <summary>出現する敵からランダムに1種を返す。該当が無ければ従来どおり全体から選ぶ。</summary>
        public static int Pick()
        {
            var ok = new System.Collections.Generic.List<int>();
            for (int i = 0; i < 6; i++) if (Possible(i)) ok.Add(i);
            return ok.Count > 0 ? ok[UnityEngine.Random.Range(0, ok.Count)] : UnityEngine.Random.Range(0, 6);
        }
    }
}
