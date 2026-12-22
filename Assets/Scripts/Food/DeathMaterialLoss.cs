using System.Collections.Generic;
using KazGame.Dungeon;
using KazGame.Items;
using KazGame.Player;
using UnityEngine;

namespace KazGame.Food
{
    /// <summary>ダンジョン内で増えた素材を死亡時に取り除く。</summary>
    public sealed class DeathMaterialLoss : MonoBehaviour
    {
        readonly Dictionary<string, int> snapshot = new Dictionary<string, int>();
        bool runActive;      // 探索中(スナップショット有効)
        bool seenActive;     // 探索中にIsDungeonActive==trueを確認した
        FoodToast toast;

        void Awake()
        {
            toast = GetComponent<FoodToast>();
            DungeonBootstrap.DungeonGenerated -= OnDungeonGenerated;
            DungeonBootstrap.DungeonGenerated += OnDungeonGenerated;
            PlayerHealth.Died -= OnDied;
            PlayerHealth.Died += OnDied;
            PlayerHealth.Respawned -= OnRespawned;
            PlayerHealth.Respawned += OnRespawned;
        }

        void OnDestroy()
        {
            DungeonBootstrap.DungeonGenerated -= OnDungeonGenerated;
            PlayerHealth.Died -= OnDied;
            PlayerHealth.Respawned -= OnRespawned;
        }

        void Update()
        {
            if (!runActive) return;
            if (DungeonBootstrap.IsDungeonActive)
            {
                seenActive = true;
            }
            else if (seenActive && !PlayerHealth.IsDead)
            {
                // 生きたままダンジョン外へ出た(F8など) = 脱出成功
                EndRun();
            }
        }

        void OnDungeonGenerated()
        {
            // 探索中の再生成(次の階など)では取り直さない。取り直すと前の階の拾得分が守られてしまう
            if (!runActive) BeginRun();
        }

        void OnRespawned()
        {
            // ダンジョン内で復活し、再生成が走らない場合に備える
            if (!runActive && DungeonBootstrap.IsDungeonActive) BeginRun();
        }

        void BeginRun()
        {
            PlayerInventory inventory = PlayerInventory.Instance;
            // 記録できないときは開始しない(空の記録で全素材が消えるのを防ぐ)
            if (inventory == null) return;

            snapshot.Clear();
            foreach (string id in MaterialIds(inventory))
                snapshot[id] = inventory.CountMaterial(id);
            runActive = true;
            seenActive = DungeonBootstrap.IsDungeonActive;
        }

        void EndRun()
        {
            runActive = false;
            seenActive = false;
            snapshot.Clear();
        }

        void OnDied()
        {
            // IsDungeonActiveは見ない(他のDied購読者が先にダンジョンを閉じる可能性がある)
            if (KazGame.Rush.BossRush.Active) { EndRun(); return; }
            if (!runActive) return;

            PlayerInventory inventory = PlayerInventory.Instance;
            int lost = 0;
            if (inventory != null)
            {
                foreach (string id in MaterialIds(inventory))
                {
                    int before;
                    snapshot.TryGetValue(id, out before);
                    int gained = inventory.CountMaterial(id) - before;
                    if (gained > 0 && inventory.ConsumeMaterial(id, gained)) lost += gained;
                }
            }
            EndRun();

            if (lost > 0 && toast != null) toast.ShowLoss("素材を失った… (" + lost + "個)");
        }

        // 消費でItemsが変化するため、先にIdの一覧を作る
        static HashSet<string> MaterialIds(PlayerInventory inventory)
        {
            HashSet<string> ids = new HashSet<string>();
            foreach (ItemData item in inventory.Items)
                if (item != null && item.Kind == ItemKind.Material) ids.Add(item.Id);
            return ids;
        }
    }
}
