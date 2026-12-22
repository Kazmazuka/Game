using System.Collections.Generic;
using KazGame.Codex;
using KazGame.Enemies;
using KazGame.GameLoop;
using UnityEngine;

namespace KazGame.Quests
{
    /// <summary>
    /// ダンジョン指定のボス討伐依頼。Quest.Enemy をダンジョンId(1〜4)として使う。
    /// 0 は旧セーブの「どのボスでもよい」依頼。
    /// </summary>
    public class QuestBossRules : MonoBehaviour
    {
        static readonly int[] Rewards = { 150, 250, 400, 600 };

        /// <summary>ボスラッシュが BossBootstrap のボスを使う場合は、開始で true、終了で false にする。</summary>
        public static bool BossRushActive;

        float delay = 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { BossRushActive = false; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create() { new GameObject("QuestBossRules").AddComponent<QuestBossRules>(); }

        // 起動時の依頼一覧はセーブ復元より先に作られることがあるので、復元後にボスの行き先だけ引き直す
        void Update()
        {
            delay -= Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (delay > 0f) return;
            foreach (Quest q in QuestBoard.Offers)
                if (q.Kind == QuestKind.Boss) { q.Enemy = PickDungeon(); q.Reward = Reward(q.Enemy); }
            enabled = false;
        }

        /// <summary>解放済みダンジョンから1つ選ぶ。</summary>
        public static int PickDungeon()
        {
            var ok = new List<int>();
            foreach (DungeonDefinition d in DungeonCatalog.All)
                if (d.IsUnlocked && d.Id >= 1 && d.Id <= Rewards.Length) ok.Add(d.Id);
            return ok.Count > 0 ? ok[Random.Range(0, ok.Count)] : 1;
        }

        public static int Reward(int dungeonId) { return Rewards[Mathf.Clamp(dungeonId, 1, Rewards.Length) - 1]; }

        public static string Title(int dungeonId)
        {
            return dungeonId >= 1 && dungeonId <= CodexData.BossNames.Length
                ? CodexData.BossNames[dungeonId - 1] + "を倒す" : "ボス討伐 x1";
        }

        /// <summary>通常ダンジョンに配置されたボスの撃破だけを数える。</summary>
        public static bool Counts(BossGolem boss) { return !BossRushActive && boss == BossBootstrap.CurrentBoss; }

        /// <summary>いま戦っているボスのダンジョンId。</summary>
        public static int CurrentBossDungeon { get { return (int)BossVariant.Current() + 1; } }
    }
}
