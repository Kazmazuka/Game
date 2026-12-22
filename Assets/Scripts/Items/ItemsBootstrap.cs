using KazGame.UI;
using UnityEngine;

namespace KazGame.Items
{
    /// <summary>再生開始時にドロップ/インベントリ一式を自動生成する。シーン編集・アタッチ不要。</summary>
    public static class ItemsBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetAllStatics()
        {
            // Enter Play Mode のドメインリロード無効時に、前回の static 状態を持ち越さないため
            PlayerInventory.ResetStatics();
            DroppedItem.ResetStatics();
            DropInteractor.ResetStatics();
            InventoryUI.ResetStatics();
            ItemIconFactory.ResetStatics();
            ItemGui.ResetStatics();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (PlayerInventory.Instance != null)
            {
                return;
            }

            GameObject root = new GameObject("KazItemSystems");
            Object.DontDestroyOnLoad(root);

            PlayerInventory inventory = root.AddComponent<PlayerInventory>();
            // セーブがあれば SaveSystem が復元するので、初期武器は付与しない
            if (!KazGame.Save.SaveSystem.HasSave) GrantStarterWeapon(inventory);
            root.AddComponent<DropInteractor>();
            root.AddComponent<InventoryUI>();
        }

        // インベントリ生成時（1プレイにつき1回だけ）に初期武器を入れて装備する
        private static void GrantStarterWeapon(PlayerInventory inventory)
        {
            ItemData sword = new ItemData
            {
                Id = "short_sword",
                Kind = ItemKind.Weapon,
                NameJa = "ショートソード",
                NameEn = "Short Sword",
                Rarity = 1,
                IconKind = "sword",
                Attack = 12,          // ItemDatabase のテンプレート値
                Durability = 50,      // (40 + 10 * ★1)
                MaxDurability = 50
            };
            if (inventory.Add(sword)) inventory.Equip(sword);
        }
    }
}
