using System;
using System.Collections.Generic;
using KazGame.Codex;
using KazGame.Dungeon;
using KazGame.Floors;
using KazGame.Items;
using KazGame.Warehouse;
using UnityEngine;

namespace KazGame.Achievements
{
    public sealed class Achievement
    {
        public readonly string Id, Name, Title, Condition;
        public readonly int Target;
        public readonly Func<int> Progress;
        public Achievement(string id, string name, string title, string condition, int target, Func<int> progress)
        {
            Id = id; Name = name; Title = title; Condition = condition; Target = target; Progress = progress;
        }
    }

    /// <summary>実績の定義、カウンタ、解放状態、装備中の称号。Id はセーブに書くので変えないこと。</summary>
    public static class AchievementData
    {
        public static readonly Achievement[] All =
        {
            new Achievement("first_kill", "初討伐", "駆け出し", "魔物を1体倒す", 1, TotalKills),
            new Achievement("kills_100", "百の討伐", "魔物狩り", "魔物を100体倒す", 100, TotalKills),
            new Achievement("first_boss", "大物食い", "巨人殺し", "ボスを初めて倒す", 1, BossKilled),
            new Achievement("clear_stone", "石の地下迷宮 踏破", "迷宮の踏破者", "ダンジョンを1回クリア", 1, () => FloorRunManager.ClearCount),
            new Achievement("clear_drowned", "水没遺跡 踏破", "潜水者", "苔むす水没遺跡をクリア", 1, () => FloorRunManager.DrownedClearCount),
            new Achievement("clear_lava", "鍛冶遺跡 踏破", "炎を越えし者", "溶岩の鍛冶遺跡をクリア", 1, () => FrozenTheme.LavaClears),
            new Achievement("clear_frozen", "氷結の霊廟 踏破", "霜の王", "氷結の霊廟をクリア", 1, () => frozenClears),
            new Achievement("boss_rush", "連戦の覇者", "無敗の闘士", "ボスラッシュを全撃破", 1, () => bossRushClears),
            new Achievement("coins_1000", "小金持ち", "蓄財家", "コインを累計1000入手", 1000, () => coinsEarned),
            new Achievement("star5", "至高の一振り", "名器の主", "★5の武器を手に入れる", 1, HasStar5),
            new Achievement("codex_50", "見聞録", "探究者", "図鑑の達成率50%", 50, CodexPercent),
            new Achievement("codex_100", "万物の記録者", "博物学者", "図鑑の達成率100%", 100, CodexPercent),
            new Achievement("quests_10", "頼れる冒険者", "請負人", "依頼を10件達成", 10, () => questsDone),
            new Achievement("chests_50", "宝箱荒らし", "宝探し", "宝箱を50個開ける", 50, () => chestsOpened),
            new Achievement("darkmage_10", "闇を祓う者", "祓魔師", "闇魔法使いを10体倒す", 10, AchievementConditions.DarkMageKills),
            new Achievement("kills_500", "五百の討伐", "殲滅者", "魔物を500体倒す", 500, TotalKills),
            new Achievement("bosses_10", "守護者殺し", "守護者殺し", "ボスを累計10体倒す", 10, AchievementConditions.BossKills),
            new Achievement("coins_5000", "大富豪", "大富豪", "コインを累計5000入手", 5000, () => coinsEarned),
            new Achievement("quests_30", "伝説の請負人", "伝説の請負人", "依頼を30件達成", 30, () => questsDone),
            new Achievement("fast_clear", "疾風の踏破者", "疾風", "いずれかのダンジョンを5分以内にクリア", 1, AchievementConditions.FastClear),
        };

        static int coinsEarned, questsDone, chestsOpened, frozenClears, bossRushClears;
        static readonly HashSet<string> unlocked = new HashSet<string>();
        static string titleId = "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            coinsEarned = questsDone = chestsOpened = frozenClears = bossRushClears = 0;
            unlocked.Clear();
            titleId = "";
        }

        // ---------------- カウンタ（各所から呼ぶ） ----------------
        public static void AddCoins(int amount) { if (amount > 0) coinsEarned = (int)Math.Min(int.MaxValue, (long)coinsEarned + amount); }
        public static void AddQuest() { questsDone++; }
        public static void AddChest() { chestsOpened++; }
        public static void AddFrozenClear() { frozenClears++; }
        /// <summary>ボスラッシュを全撃破した所で1回呼ぶ。</summary>
        public static void NotifyBossRushCleared() { bossRushClears++; }

        // ---------------- 解放と称号 ----------------
        public static bool IsUnlocked(Achievement a) { return unlocked.Contains(a.Id); }
        public static int UnlockedCount { get { int n = 0; foreach (var a in All) if (IsUnlocked(a)) n++; return n; } }

        /// <summary>条件を満たした未解放の実績を解放して返す。一度解放したら取り消さない。</summary>
        public static List<Achievement> Evaluate()
        {
            var got = new List<Achievement>();
            foreach (Achievement a in All)
                if (!unlocked.Contains(a.Id) && a.Progress() >= a.Target) { unlocked.Add(a.Id); got.Add(a); }
            return got;
        }

        public static string EquippedTitle
        {
            get { foreach (var a in All) if (a.Id == titleId && IsUnlocked(a)) return a.Title; return null; }
        }

        public static bool IsEquipped(Achievement a) { return a.Id == titleId; }

        public static void ToggleTitle(Achievement a)
        {
            if (IsUnlocked(a)) titleId = titleId == a.Id ? "" : a.Id;
        }

        // ---------------- セーブ連携 ----------------
        public static int[] SnapshotCounters() { return new[] { coinsEarned, questsDone, chestsOpened, frozenClears, bossRushClears }; }
        public static string[] SnapshotUnlocked() { var a = new string[unlocked.Count]; unlocked.CopyTo(a); Array.Sort(a, StringComparer.Ordinal); return a; }
        public static string SnapshotTitle() { return titleId; }

        /// <summary>旧セーブ（項目なし）では、累計コインを所持コインから始める。</summary>
        public static void Restore(int[] counters, string[] ids, string title, int heldCoins)
        {
            if (counters == null || counters.Length == 0) coinsEarned = Mathf.Max(coinsEarned, heldCoins);
            else
            {
                coinsEarned = Read(counters, 0);
                questsDone = Read(counters, 1);
                chestsOpened = Read(counters, 2);
                frozenClears = Read(counters, 3);
                bossRushClears = Read(counters, 4);
            }
            unlocked.Clear();
            if (ids != null) foreach (string id in ids) if (!string.IsNullOrEmpty(id)) unlocked.Add(id);
            titleId = title ?? "";
        }

        static int Read(int[] a, int i) { return i < a.Length ? Mathf.Max(0, a[i]) : 0; }

        // ---------------- 既存データからの判定 ----------------
        static int TotalKills()
        {
            long n = 0;
            for (int i = 0; i < CodexData.EnemyNames.Length; i++) n += CodexData.EnemyKillCount(i);
            for (int i = 0; i < CodexData.BossNames.Length; i++) n += CodexData.BossKillCount(i);
            return (int)Math.Min(n, int.MaxValue);
        }

        static int BossKilled()
        {
            for (int i = 0; i < CodexData.BossNames.Length; i++) if (CodexData.BossKillCount(i) > 0) return 1;
            return FloorRunManager.ClearCount > 0 ? 1 : 0; // クリア済みならボスは倒している
        }

        static int HasStar5()
        {
            for (int i = 0; i < CodexData.WeaponNames.Length; i++) if (CodexData.BestStar(i) >= 5) return 1;
            PlayerInventory inv = PlayerInventory.Instance;
            if (inv != null) foreach (ItemData w in inv.Items) if (w.IsWeapon && w.Rarity >= 5) return 1;
            foreach (ItemData w in StorageBox.Items) if (w.IsWeapon && w.Rarity >= 5) return 1;
            return 0;
        }

        static int CodexPercent() { return CodexData.Total > 0 ? CodexData.Found * 100 / CodexData.Total : 0; }
    }
}
