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

            root.AddComponent<PlayerInventory>();
            root.AddComponent<DropInteractor>();
            root.AddComponent<InventoryUI>();
        }
    }
}
