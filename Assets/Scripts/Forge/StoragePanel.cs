using KazGame.Items;
using KazGame.Warehouse;
using UnityEngine;

namespace KazGame.Forge
{
    /// <summary>倉庫の画面。ForgeUI のカーソル解放・他UIとの排他をそのまま使う（店・依頼板と同方式）。</summary>
    public partial class ForgeUI
    {
        private bool storageMode;
        private Vector2 invScroll, boxScroll;

        public void OpenStorage()
        {
            if (IsOpen) return;
            Open();
            storageMode = IsOpen;
            shopMode = false;
            boardMode = false;
        }

        public void EndStorage() { storageMode = false; }

        private static string StorageLabel(ItemData i)
        {
            return i.IsWeapon ? i.DisplayName + "　★" + i.Rarity + "　攻" + i.Attack : i.DisplayName + "　x" + i.Count;
        }

        private void DrawStorage(PlayerInventory inv)
        {
            GUI.Label(new Rect(20f, 12f, 600f, 28f), "倉庫　　持ち物 " + inv.Items.Count + "/" + inv.Capacity + "　倉庫 " + StorageBox.Items.Count + "/" + StorageBox.Capacity);
            if (GUI.Button(new Rect(840f, 10f, 100f, 30f), "閉じる")) Close();

            GUI.Label(new Rect(20f, 48f, 440f, 24f), "持ち物（押すと預ける）");
            invScroll = GUI.BeginScrollView(new Rect(20f, 74f, 450f, 470f), invScroll, new Rect(0f, 0f, 430f, inv.Items.Count * 36f));
            ItemData deposit = null;
            for (int i = 0; i < inv.Items.Count; i++)
            {
                ItemData item = inv.Items[i];
                bool equipped = inv.IsEquipped(item);
                GUI.enabled = !equipped;
                if (GUI.Button(new Rect(0f, i * 36f, 430f, 32f), (equipped ? "［装備中］" : "") + StorageLabel(item))) deposit = item;
                GUI.enabled = true;
            }
            GUI.EndScrollView();

            GUI.Label(new Rect(490f, 48f, 440f, 24f), "倉庫（押すと取り出す）");
            boxScroll = GUI.BeginScrollView(new Rect(490f, 74f, 450f, 470f), boxScroll, new Rect(0f, 0f, 430f, StorageBox.Items.Count * 36f));
            ItemData withdraw = null;
            for (int i = 0; i < StorageBox.Items.Count; i++)
                if (GUI.Button(new Rect(0f, i * 36f, 430f, 32f), StorageLabel(StorageBox.Items[i]))) withdraw = StorageBox.Items[i];
            GUI.EndScrollView();

            if (deposit != null) message = StorageBox.Deposit(inv, deposit);
            else if (withdraw != null) message = StorageBox.Withdraw(inv, withdraw);
            GUI.Label(new Rect(20f, 562f, 920f, 24f), message);
        }
    }
}
