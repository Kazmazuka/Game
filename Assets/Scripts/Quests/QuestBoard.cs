using System.Collections.Generic;
using KazGame.Enemies;
using KazGame.Dungeon;
using KazGame.GameLoop;
using KazGame.Items;
using UnityEngine;
using KazGame.Floors;

namespace KazGame.Quests
{
    public enum QuestKind { Kill = 0, Boss = 1, Chest = 2 }

    public sealed class Quest
    {
        public QuestKind Kind;
        public int Enemy;   // Kill のみ: 0=スライム 1=スケルトン 2=ゴブリン 3=コウモリ
        public int Target, Reward, Progress;
        public bool Done { get { return Progress >= Target; } }
        public string Title
        {
            get
            {
                if (Kind == QuestKind.Boss) return QuestBossRules.Title(Enemy);
                if (Kind == QuestKind.Chest) return "宝箱を開ける x" + Target;
                return QuestBoard.EnemyNames[Enemy] + "を討伐 x" + Target;
            }
        }
    }

    /// <summary>キャンプの依頼板の状態・進捗検知・HUD。討伐カウントはダンジョン内のみ。</summary>
    public class QuestBoard : MonoBehaviour
    {
        public static readonly string[] EnemyNames = { "スライム", "スケルトン", "ゴブリン", "コウモリ", "ミミック", "闇魔法使い" };
        static readonly string[] EnemyTypeKey = { "Slime", "Skeleton", "Goblin", "Bat", "Mimic", "DarkMage" };
        static readonly int[] EnemyUnit = { 9, 15, 13, 11, 120, 40 };

        public static readonly List<Quest> Offers = new List<Quest>();
        public static Quest Active;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Offers.Clear(); Active = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create() { new GameObject("QuestBoard").AddComponent<QuestBoard>(); }

        // ---- 依頼の生成 ----
        static int Tier()
        {
            int unlocked = DungeonCatalog.All.FindAll(d => d.IsUnlocked).Count;
            return Mathf.Min(FloorRunManager.ClearCount, 6) + Mathf.Max(0, unlocked - 1);
        }

        static Quest Roll()
        {
            int tier = Tier();
            float mult = 1f + 0.1f * tier;
            var q = new Quest();
            float r = Random.value;
            if (r < 0.55f)
            {
                q.Kind = QuestKind.Kill; q.Enemy = QuestEnemyRules.Pick();
                q.Target = 6 + tier / 2 + Random.Range(0, 4);
                if (q.Enemy == 4) q.Target = 1; // 出現が稀
                if (q.Enemy == 5) q.Target = Random.Range(2, 4);
                q.Reward = Mathf.RoundToInt(EnemyUnit[q.Enemy] * q.Target * mult);
            }
            else if (r < 0.75f)
            {
                q.Kind = QuestKind.Boss; q.Target = 1;
                q.Enemy = QuestBossRules.PickDungeon(); q.Reward = QuestBossRules.Reward(q.Enemy);
            }
            else
            {
                q.Kind = QuestKind.Chest; q.Target = 2 + tier / 3 + Random.Range(0, 3);
                q.Reward = Mathf.RoundToInt(45f * q.Target * mult);
            }
            if (q.Kind != QuestKind.Boss) q.Reward = Mathf.Clamp(q.Reward, 60, 300);
            return q;
        }

        public static void Refill()
        {
            for (int guard = 0; Offers.Count < 3 && guard < 40; guard++)
            {
                Quest q = Roll();
                if (!Offers.Exists(o => o.Kind == q.Kind && (o.Enemy == q.Enemy || q.Kind == QuestKind.Boss))
                    && (Active == null || Active.Kind != q.Kind || (Active.Enemy != q.Enemy && q.Kind != QuestKind.Boss)))
                    Offers.Add(q);
            }
        }

        public static bool Accept(Quest q)
        {
            if (Active != null || !Offers.Remove(q)) return false;
            Active = q; Refill();
            return true;
        }

        public static void Abandon() { Active = null; Refill(); }

        public static int Claim()
        {
            if (Active == null || !Active.Done) return 0;
            int reward = Active.Reward;
            LootPouch.Coins += reward;
            KazGame.Achievements.AchievementData.AddCoins(reward);
            KazGame.Achievements.AchievementData.AddQuest();
            Active = null; Refill();
            return reward;
        }

        // ---- セーブ連携（[有効, 種類, 敵, 目標, 報酬, 進捗]） ----
        public static int[] Snapshot()
        {
            return Active == null ? new int[6] : new[] { 1, (int)Active.Kind, Active.Enemy, Active.Target, Active.Reward, Active.Progress };
        }

        public static void Restore(int[] s)
        {
            Active = null;
            if (s == null || s.Length < 6 || s[0] != 1 || s[1] < 0 || s[1] > 2 || s[2] < 0 || s[2] >= EnemyNames.Length || s[3] < 1) return;
            Active = new Quest { Kind = (QuestKind)s[1], Enemy = s[2], Target = s[3], Reward = Mathf.Clamp(s[4], 0, 100000), Progress = Mathf.Clamp(s[5], 0, s[3]) };
        }

        // ---- 進捗 ----
        static void Add(QuestKind kind, int enemy)
        {
            if (Active == null || Active.Kind != kind || !DungeonBootstrap.IsDungeonActive) return;
            if (kind == QuestKind.Kill && Active.Enemy != enemy) return;
            if (kind == QuestKind.Boss && Active.Enemy != 0 && Active.Enemy != enemy) return;
            Active.Progress = Mathf.Min(Active.Target, Active.Progress + 1);
        }

        /// <summary>敵の死亡処理から呼ぶ。クラス名（基底クラスも含む）で種類を判定する。</summary>
        public static void EnemyKilled(object enemy)
        {
            KazGame.Codex.CodexData.RecordKill(enemy);
            for (System.Type t = enemy.GetType(); t != null; t = t.BaseType)
                for (int i = 0; i < EnemyTypeKey.Length; i++)
                    if (t.Name.Contains(EnemyTypeKey[i])) { Add(QuestKind.Kill, i); return; }
        }

        readonly HashSet<BossGolem> bosses = new HashSet<BossGolem>();
        readonly HashSet<TreasureChest> chests = new HashSet<TreasureChest>();
        float poll;

        void Start() { Refill(); }

        void Update()
        {
            poll -= Time.unscaledDeltaTime;
            if (poll > 0f) return;
            poll = 0.4f;
            if (!DungeonBootstrap.IsDungeonActive) { bosses.Clear(); chests.Clear(); return; }
            foreach (BossGolem b in FindObjectsByType<BossGolem>())
                if (bosses.Add(b))
                {
                    BossGolem boss = b;
                    b.Died += () => { if (QuestBossRules.Counts(boss)) Add(QuestKind.Boss, QuestBossRules.CurrentBossDungeon); };
                }
            foreach (TreasureChest c in FindObjectsByType<TreasureChest>())
            {
                bool seen = chests.Contains(c);
                if (c.IsOpened && !seen) Add(QuestKind.Chest, 0);
                if (c.IsOpened || !seen) { if (c.IsOpened) chests.Add(c); }
            }
        }

        void OnGUI()
        {
            if (Active == null || !DungeonBootstrap.IsDungeonActive && ForgeUIOpen()) return;
            int u = Mathf.Max(1, Mathf.RoundToInt(Screen.height / 360f));
            var style = new GUIStyle(GUI.skin.label) { fontSize = 8 * u };
            string text = "依頼: " + Active.Title + "  " + Active.Progress + "/" + Active.Target + (Active.Done ? "  達成！依頼板で報告" : "");
            // 依頼表示はミニマップ＋場所表示の下、右寄せ
            Rect map = KazGame.UI.DungeonMinimap.SmallMapRect;
            float k = Mathf.Max(0.75f, Screen.height / 1080f);
            Rect r = new Rect(map.x - 260f * u, map.yMax + 40f * k, map.width + 260f * u, 12f * u);
            style.alignment = TextAnchor.UpperRight;
            style.normal.textColor = Color.black;
            GUI.Label(new Rect(r.x + 1f, r.y + 1f, r.width, r.height), text, style);
            style.normal.textColor = Active.Done ? new Color(0.5f, 1f, 0.5f) : Color.white;
            GUI.Label(r, text, style);
        }

        static bool ForgeUIOpen() { return KazGame.Forge.ForgeUI.IsOpen; }
    }
}
