using UnityEngine;
using InventoryUI = KazGame.UI.InventoryUI;
using PlayerController = KazGame.Player.PlayerController;

namespace KazGame.Items
{
    public class Weight : MonoBehaviour
    {
        public static float Of(ItemData i)
        {
            if (i == null) return 0f;
            if (i.Kind != ItemKind.Weapon) return 0.3f;
            if (i.IconKind == SpearSpec.IconKind) return SpearSpec.Weight;
            return i.IconKind == "axe" ? 6f : i.IconKind == "mace" ? 5f : i.IconKind == "dagger" ? 1f : 3f;
        }
        static float Total
        {
            get
            {
                float t = 0.5f * (LootPouch.Potions[0] + LootPouch.Potions[1] + LootPouch.Potions[2]);
                var inv = PlayerInventory.Instance;
                if (inv != null) foreach (var i in inv.Items) t += Of(i);
                return t;
            }
        }
        public const float MaxWeight = 40f;
        public static float TotalWeight { get { return Total; } }
        static float Equipped { get { var inv = PlayerInventory.Instance; return inv != null ? Of(inv.EquippedWeapon) : 0f; } }
        public static float Speed { get { return Mathf.Clamp(1f - (Total - 10f) * 0.008f, 0.75f, 1f) * KazGame.Dungeon.FrozenTheme.Slow; } }
        public static float Step { get { return Mathf.Clamp(1f - (Total - 10f) * 0.01f, 0.7f, 1f); } }
        public static float PlungePower { get { return 1f + Equipped * 0.05f; } }
        public static float HeavyPower { get { return Equipped >= 5f ? 1f + Equipped * 0.04f : 1f; } }

        public static void Discard(ItemData item)
        {
            var p = FindAnyObjectByType<PlayerController>();
            if (p == null || !PlayerInventory.Instance.Remove(item)) return;
            DropSystem.SpawnItem(item, p.transform.position + p.transform.forward * 1.5f + Vector3.up * 0.7f);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create() { new GameObject("Weight").AddComponent<Weight>(); }

        void OnGUI()
        {
            GUI.depth = -100;
            int u = Mathf.Max(1, Mathf.RoundToInt(Screen.height / 360f));
            var st = new GUIStyle(GUI.skin.box) { fontSize = 9 * u, alignment = TextAnchor.MiddleLeft };
            string s = "重量 " + Total.ToString("0.0") + "  歩行 " + Mathf.RoundToInt(Speed * 100) + "%  ステップ " + Mathf.RoundToInt(Step * 100) + "%";
            string uses = "";
            var sel = InventoryUI.Highlighted;
            if (sel != null)
            {
                if (sel.MaterialOnly) uses = "　素材専用（装備不可）";
                foreach (var k in new System.Collections.Generic.HashSet<string>(sel.AttachedSpells))
                    if (KazGame.Magic.SpellUses.Max(k) > 0) uses += "　" + k + " 残り" + KazGame.Magic.SpellUses.Left(sel, k);
            }
            if (!InventoryUI.IsOpen) { return; } // 重量/ステップ表示は本人の指示で非表示（所持品内は残す）
            var h = InventoryUI.Highlighted;
            GUI.Box(new Rect(8 * u, Screen.height - 48 * u, 320 * u, 44 * u),
                s + "\nポーション 通常x" + LootPouch.Potions[0] + " 大x" + LootPouch.Potions[1] + " 全回復x" + LootPouch.Potions[2]
                + "\n" + (h != null ? "選択中の重量 " + Of(h) + "  [G]で捨てる" + uses : ""), st);
        }
    }
}
