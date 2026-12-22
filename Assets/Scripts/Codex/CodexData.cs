using System;
using UnityEngine;

namespace KazGame.Codex
{
    /// <summary>
    /// 図鑑の記録（討伐数と、入手した武器の最高★）。
    /// 配列の添字はセーブ形式そのもの。項目を増やすときは必ず末尾に足し、並べ替えないこと。
    /// </summary>
    public static class CodexData
    {
        // 敵の派生クラス名（EnemySkeletonArcher は EnemySkeleton の派生なので、派生側から照合する）
        static readonly string[] EnemyClasses = { "EnemySlime", "EnemySkeleton", "EnemySkeletonArcher", "EnemyGoblin", "EnemyGoblinCharger", "EnemyBat", "EnemyMimic", "EnemyDarkMage" };
        public static readonly string[] EnemyNames = { "スライム", "スケルトン", "弓スケルトン", "ゴブリン", "突進ゴブリン", "コウモリ", "ミミック", "闇魔法使い" };
        // BossVariant.Kind の順
        public static readonly string[] BossNames = { "石の守護者", "水没の守護者", "溶岩の守護者", "氷結の守護者" };

        static readonly string[] WeaponIds = { "short_sword", "dagger", "battle_axe", "mace", "wood_staff", "jelly_blade", "royal_axe", "earth_staff", "spear" };
        public static readonly string[] WeaponNames = { "ショートソード", "ダガー", "バトルアックス", "メイス", "ウッドスタッフ", "ゼリーブレード", "王家の大斧", "大地の杖", "槍" };

        static readonly int[] enemyKills = new int[8];
        const int LegacyEnemies = 6; // セーブ上は 0〜5=敵、6〜9=ボス、10〜=後から追加した敵
        static readonly int[] bossKills = new int[4];
        static readonly int[] stars = new int[9]; // 0 = 未入手

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Array.Clear(enemyKills, 0, enemyKills.Length);
            Array.Clear(bossKills, 0, bossKills.Length);
            Array.Clear(stars, 0, stars.Length);
        }

        public static int EnemyKillCount(int i) { return enemyKills[i]; }
        public static int BossKillCount(int i) { return bossKills[i]; }
        public static int BestStar(int i) { return stars[i]; }

        public static int Total { get { return enemyKills.Length + bossKills.Length + stars.Length; } }

        public static int Found
        {
            get
            {
                int n = 0;
                foreach (int k in enemyKills) if (k > 0) n++;
                foreach (int k in bossKills) if (k > 0) n++;
                foreach (int s in stars) if (s > 0) n++;
                return n;
            }
        }

        public static void RecordKill(object enemy)
        {
            if (enemy == null) return;
            for (Type t = enemy.GetType(); t != null; t = t.BaseType)
            {
                int i = Array.IndexOf(EnemyClasses, t.Name);
                if (i < 0) continue;
                if (enemyKills[i] < int.MaxValue) enemyKills[i]++;
                return;
            }
        }

        public static void RecordBossKill(int kind)
        {
            if (kind >= 0 && kind < bossKills.Length && bossKills[kind] < int.MaxValue) bossKills[kind]++;
        }

        public static void RecordWeapon(string id, int rarity)
        {
            int i = Array.IndexOf(WeaponIds, id);
            if (i >= 0) stars[i] = Mathf.Max(stars[i], Mathf.Clamp(rarity, 1, 5));
        }

        // ---- セーブ連携（添字 0〜5 = 敵、6〜9 = ボス） ----
        public static int[] SnapshotKills()
        {
            var a = new int[enemyKills.Length + bossKills.Length];
            for (int i = 0; i < a.Length; i++)
            {
                int boss = i - LegacyEnemies;
                a[i] = boss >= 0 && boss < bossKills.Length ? bossKills[boss] : enemyKills[boss < 0 ? i : i - bossKills.Length];
            }
            return a;
        }

        public static int[] SnapshotStars() { return (int[])stars.Clone(); }

        /// <summary>
        /// 旧セーブでは null。復元時点で既に記録された分（持ち物の復元通知など）を消さないよう、大きい方を採る。
        /// </summary>
        public static void Restore(int[] kills, int[] bestStars)
        {
            if (kills != null)
                for (int i = 0; i < kills.Length && i < enemyKills.Length + bossKills.Length; i++)
                {
                    int boss = i - LegacyEnemies;
                    if (boss >= 0 && boss < bossKills.Length) bossKills[boss] = Mathf.Max(bossKills[boss], kills[i]);
                    else
                    {
                        int e = boss < 0 ? i : i - bossKills.Length;
                        enemyKills[e] = Mathf.Max(enemyKills[e], kills[i]);
                    }
                }
            if (bestStars != null)
                for (int i = 0; i < bestStars.Length && i < stars.Length; i++)
                    stars[i] = Mathf.Max(stars[i], Mathf.Clamp(bestStars[i], 0, 5));
        }
    }
}
