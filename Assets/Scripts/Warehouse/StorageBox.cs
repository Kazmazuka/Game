using System.Collections.Generic;
using KazGame.Core;
using KazGame.Forge;
using KazGame.Items;
using KazGame.UI;
using UnityEngine;
using DungeonBootstrap = KazGame.Dungeon.DungeonBootstrap;

namespace KazGame.Warehouse
{
    /// <summary>倉庫の中身（キャンプに置いた物。死亡時の素材消失の対象外）。</summary>
    public static class StorageBox
    {
        public const int Capacity = 60;
        public static readonly List<ItemData> Items = new List<ItemData>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Items.Clear(); }

        static ItemData Stack(string id)
        {
            foreach (ItemData s in Items) if (s.Kind == ItemKind.Material && s.Id == id) return s;
            return null;
        }

        /// <summary>武器は1本、素材は1個を預ける。</summary>
        public static string Deposit(PlayerInventory inv, ItemData item)
        {
            if (item == null) return "";
            if (item.IsWeapon)
            {
                if (inv.IsEquipped(item)) return "装備中の武器は預けられません。";
                if (Items.Count >= Capacity) return "倉庫がいっぱいです（" + Capacity + "）。";
                if (!inv.Remove(item)) return "";
                Items.Add(item);
                return item.DisplayName + " を預けました。";
            }
            ItemData stack = Stack(item.Id);
            if (stack == null && Items.Count >= Capacity) return "倉庫がいっぱいです（" + Capacity + "）。";
            if (stack == null)
            {
                ItemData fresh = ItemDatabase.CreateMaterial(item.Id);
                if (fresh == null) return "この素材は預けられません。";
                fresh.Count = 0;
                Items.Add(fresh);
                stack = fresh;
            }
            if (!inv.ConsumeMaterial(item.Id, 1)) return "";
            stack.Count++;
            return item.DisplayName + " を1個預けました。";
        }

        /// <summary>武器は1本、素材は1個を取り出す。インベントリが満杯なら出せない。</summary>
        public static string Withdraw(PlayerInventory inv, ItemData item)
        {
            if (item == null || !Items.Contains(item)) return "";
            if (inv.Items.Count >= inv.Capacity) return "持ち物がいっぱいです。";
            if (item.IsWeapon)
            {
                if (!inv.Add(item)) return "持ち物がいっぱいです。";
                Items.Remove(item);
                return item.DisplayName + " を取り出しました。";
            }
            ItemData one = ItemDatabase.CreateMaterial(item.Id);
            if (one == null) return "";
            one.Count = 1;
            if (!inv.Add(one)) return "持ち物がいっぱいです。";
            if (--item.Count <= 0) Items.Remove(item);
            return item.DisplayName + " を1個取り出しました。";
        }
    }

    /// <summary>キャンプの倉庫。木箱モデル（当たり判定なし）。見て右クリックで開く。</summary>
    public class StorageStall : MonoBehaviour
    {
        static readonly Vector3 Position = new Vector3(0f, 0f, -18.5f);
        GameObject root;
        bool aiming;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create() { new GameObject("StorageStall").AddComponent<StorageStall>(); }

        void Start()
        {
            root = new GameObject("StorageModel");
            root.transform.position = Position;
            Color wood = new Color(0.45f, 0.28f, 0.12f), dark = new Color(0.25f, 0.15f, 0.07f), iron = new Color(0.3f, 0.3f, 0.34f);
            Box(wood, 0f, 0.45f, 0f, 1.4f, 0.9f, 0.9f);
            Box(dark, 0f, 0.95f, 0f, 1.5f, 0.12f, 1.0f);
            Box(iron, -0.45f, 0.5f, 0f, 0.12f, 1.0f, 0.95f);
            Box(iron, 0.45f, 0.5f, 0f, 0.12f, 1.0f, 0.95f);
            Box(iron, 0f, 0.7f, -0.47f, 0.2f, 0.2f, 0.04f);
        }

        void Box(Color c, float x, float y, float z, float sx, float sy, float sz)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(root.transform, false);
            g.transform.localPosition = new Vector3(x, y, z);
            g.transform.localScale = new Vector3(sx, sy, sz);
            g.GetComponent<Renderer>().sharedMaterial = new Material(KazGame.Dungeon.ChestTextureData.GetWoodMaterial()) { mainTexture = null, color = c };
        }

        void Update()
        {
            if (root == null) return;
            bool dungeon = DungeonBootstrap.IsDungeonActive;
            if (root.activeSelf == dungeon) root.SetActive(!dungeon);
            Camera cam = Camera.main;
            ForgeUI ui = FindAnyObjectByType<ForgeUI>();
            if (ui != null && !ForgeUI.IsOpen) ui.EndStorage();
            aiming = false;
            if (dungeon || cam == null || ui == null || ForgeUI.IsOpen || InventoryUI.IsOpen || !CursorLockController.IsLocked) return;
            Vector3 to = Position + Vector3.up * 0.7f - cam.transform.position;
            aiming = to.magnitude < 3.2f && Vector3.Angle(cam.transform.forward, to) < 35f;
            if (!aiming || !InteractClick.TapThisFrame || InteractClick.ConsumedThisFrame) return;
            InteractClick.Consume();
            ui.OpenStorage();
        }

        void OnGUI()
        {
            if (!aiming || ForgeUI.IsOpen) return;
            var style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 22 };
            GUI.Label(new Rect(Screen.width * 0.5f - 150f, Screen.height * 0.5f + 30f, 300f, 34f), "[右クリック] 倉庫", style);
        }
    }
}
