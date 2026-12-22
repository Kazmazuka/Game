using KazGame.Enemies;
using KazGame.Items;
using KazGame.Warehouse;
using UnityEngine;

namespace KazGame.Codex
{
    /// <summary>
    /// 入手武器の記録（持ち物の変化通知＋0.5秒ごとの走査。持ち物と倉庫を見る）と、ボス撃破の購読。
    /// </summary>
    public class CodexTracker : MonoBehaviour
    {
        BossGolem watched;
        float poll;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create() { DontDestroyOnLoad(new GameObject("CodexTracker").AddComponent<CodexTracker>().gameObject); }

        void OnEnable() { PlayerInventory.Changed += Scan; }

        void OnDisable()
        {
            PlayerInventory.Changed -= Scan;
            if (watched != null) watched.Died -= OnBossDied;
            watched = null;
        }

        void Update()
        {
            BossGolem boss = BossBootstrap.CurrentBoss;
            if (boss != null && boss != watched)
            {
                if (watched != null) watched.Died -= OnBossDied;
                watched = boss;
                watched.Died += OnBossDied;
            }

            poll -= Time.unscaledDeltaTime;
            if (poll > 0f) return;
            poll = 0.5f;
            Scan();
        }

        static void OnBossDied() { CodexData.RecordBossKill((int)BossVariant.Current()); }

        static void Scan()
        {
            PlayerInventory inv = PlayerInventory.Instance;
            if (inv != null)
                foreach (ItemData i in inv.Items)
                    if (i.IsWeapon) CodexData.RecordWeapon(i.Id, i.Rarity);
            foreach (ItemData i in StorageBox.Items)
                if (i.IsWeapon) CodexData.RecordWeapon(i.Id, i.Rarity);
        }
    }
}
