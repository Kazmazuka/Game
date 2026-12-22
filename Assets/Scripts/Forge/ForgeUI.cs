using System.Collections.Generic;
using KazGame.Core;
using KazGame.Items;
using KazGame.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KazGame.Forge
{
    /// <summary>鍛冶画面（OnGUI、960x600基準で拡縮）。</summary>
    public partial class ForgeUI : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }

        private const float RowHeight = 62f;
        private readonly List<ItemData> weapons = new List<ItemData>();
        private CursorLockController cursorController;
        private InventoryUI inventoryUI;
        private ItemData selected;
        private Vector2 scroll;
        private int basic;
        private int special;
        private string message = "";
        private int restoreFrame = -1;
        private int openedFrame = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic() { IsOpen = false; }

        private bool shopMode;

        public void OpenShop()
        {
            if (IsOpen) return;
            Open();
            shopMode = IsOpen;
        }

        public void Open()
        {
            if (IsOpen || PlayerInventory.Instance == null) return;
            Restore();
            IsOpen = true;
            shopMode = false;
            codexMode = false;
            achievementMode = false;
            openedFrame = Time.frameCount;
            message = "";

            // クリックで再ロックされるのと、Tabでの同時表示を防ぐ
            cursorController = FindAnyObjectByType<CursorLockController>();
            if (cursorController != null && cursorController.enabled) cursorController.enabled = false;
            else cursorController = null;
            inventoryUI = FindAnyObjectByType<InventoryUI>();
            if (inventoryUI != null && inventoryUI.enabled) inventoryUI.enabled = false;
            else inventoryUI = null;
            CursorLockController.Unlock();

            Refresh();
            if (selected == null) selected = PlayerInventory.Instance.EquippedWeapon;
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            CursorLockController.Lock();
            // 閉じたキー(Esc/Tab)を同じフレームで拾われないよう、復帰は次のフレーム
            restoreFrame = Time.frameCount + 1;
        }

        private void Restore()
        {
            restoreFrame = -1;
            if (cursorController != null) cursorController.enabled = true;
            if (inventoryUI != null) inventoryUI.enabled = true;
            cursorController = null;
            inventoryUI = null;
        }

        private void OnDisable()
        {
            IsOpen = false;
            Restore();
        }

        private void Refresh()
        {
            weapons.Clear();
            PlayerInventory inv = PlayerInventory.Instance;
            if (inv == null) return;
            foreach (ItemData item in inv.Items)
                if (item.IsWeapon) weapons.Add(item);
            if (!weapons.Contains(selected)) selected = weapons.Count > 0 ? weapons[0] : null;
        }

        private void Update()
        {
            if (restoreFrame >= 0 && Time.frameCount >= restoreFrame) Restore();
            if (!IsOpen) return;

            CursorLockController.Unlock();
            Keyboard kb = Keyboard.current;
            if (kb == null) return;
            // Eはインベントリ用。鍛冶はEscで閉じる
            if (kb.escapeKey.wasPressedThisFrame)
            {
                Close();
                return;
            }

            Refresh();
            int step = (kb.downArrowKey.wasPressedThisFrame ? 1 : 0) - (kb.upArrowKey.wasPressedThisFrame ? 1 : 0);
            if (step != 0 && weapons.Count > 0)
            {
                int index = Mathf.Clamp(weapons.IndexOf(selected) + step, 0, weapons.Count - 1);
                selected = weapons[index];
                scroll.y = Mathf.Max(0f, (index - 3) * RowHeight);
            }
        }

        private void OnGUI()
        {
            if (!IsOpen) return;
            PlayerInventory inv = PlayerInventory.Instance;
            if (inv == null) return;
            Refresh();

            GUI.depth = -100;
            Matrix4x4 oldMatrix = GUI.matrix;
            float s = Mathf.Min(Screen.width / 960f, Screen.height / 600f);
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 960f * s) * 0.5f, (Screen.height - 600f * s) * 0.5f, 0f),
                Quaternion.identity, new Vector3(s, s, 1f));

            Fill(new Rect(0f, 0f, 960f, 600f), new Color(0.08f, 0.07f, 0.09f, 0.95f));
            if (codexMode) { DrawCodex(); GUI.matrix = oldMatrix; return; }
            if (achievementMode) { DrawAchievements(); GUI.matrix = oldMatrix; return; }
            if (rushMode || storageMode || boardMode || shopMode)
            {
                if (rushMode) DrawRush(); else if (storageMode) DrawStorage(inv); else if (boardMode) DrawBoard(inv); else DrawShop(inv);
                GUI.matrix = oldMatrix;
                return;
            }
            GUI.Label(new Rect(20f, 12f, 300f, 28f), "鍛冶");
            if (GUI.Button(new Rect(840f, 10f, 100f, 30f), "閉じる")) Close();

            if (GUI.Button(new Rect(660f, 10f, 160f, 30f), fusionMode ? "修理・付与へ" : "星上げ合成へ")) { fusionMode = !fusionMode; craftMode = false; }
            if (GUI.Button(new Rect(480f, 10f, 170f, 30f), craftMode ? "クラフトを閉じる" : "専用武器クラフトへ")) { craftMode = !craftMode; fusionMode = false; }

            DrawList(inv);
            if (craftMode) DrawCraft(inv);
            else if (selected != null && fusionMode) DrawFusion(inv, selected);
            else if (selected != null && selected.MaterialOnly) GUI.Label(new Rect(490f, 50f, 450f, 24f), "素材専用武器です。合成画面で素材に使います。");
            else if (selected != null) DrawActions(inv, selected);
            else GUI.Label(new Rect(500f, 70f, 420f, 30f), "武器がありません。");

            string owned = "所持素材：";
            for (int i = 0; i < 3; i++) owned += ForgeService.BasicNames[i] + "×" + inv.CountMaterial(ForgeService.BasicIds[i]) + "  ";
            for (int i = 0; i < ForgeService.SpecialNames.Length; i++) owned += ForgeService.SpecialNames[i] + "×" + inv.CountMaterial(ForgeService.SpecialIds[i]) + "  ";
            GUI.Label(new Rect(20f, 530f, 920f, 24f), owned);
            GUI.Label(new Rect(20f, 562f, 920f, 24f), message);
            GUI.matrix = oldMatrix;
        }

        private void DrawList(PlayerInventory inv)
        {
            var view = new Rect(0f, 0f, 430f, weapons.Count * RowHeight);
            scroll = GUI.BeginScrollView(new Rect(20f, 50f, 450f, 470f), scroll, view);
            for (int i = 0; i < weapons.Count; i++)
            {
                ItemData w = weapons[i];
                var row = new Rect(0f, i * RowHeight, 430f, RowHeight - 4f);
                Fill(row, w == selected ? new Color(0.35f, 0.28f, 0.14f) : new Color(0.16f, 0.15f, 0.18f));
                if (GUI.Button(row, GUIContent.none, GUIStyle.none)) selected = w;
                Texture2D icon = ItemIconFactory.GetTexture(w);
                if (icon != null) GUI.DrawTexture(new Rect(6f, row.y + 5f, 48f, 48f), icon, ScaleMode.ScaleToFit);

                Color old = GUI.color;
                GUI.color = ItemData.RarityColor(w.Rarity);
                GUI.Label(new Rect(62f, row.y + 2f, 360f, 20f),
                    w.DisplayName + " " + new string('★', w.Rarity) + (inv.IsEquipped(w) ? "［装備中］" : ""));
                GUI.color = old;
                GUI.Label(new Rect(62f, row.y + 20f, 360f, 20f),
                    "攻撃力 " + w.Attack + "　消費MP x" + w.TotalMpCostMult.ToString("0.00") + "　耐久 " + w.Durability + "/" + w.MaxDurability + (w.Durability <= 0 ? "（使用不可）" : ""));
                string slots = "魔法 ";
                for (int k = 0; k < ForgeService.MaxSlots(w); k++)
                    slots += "[" + (k < w.AttachedSpells.Count ? ForgeService.SpellName(w.AttachedSpells[k]) + KazGame.Magic.SpellUses.Label(w, w.AttachedSpells[k]) : "－") + "]";
                GUI.Label(new Rect(62f, row.y + 38f, 360f, 20f), slots);
            }
            GUI.EndScrollView();
        }

        private void DrawActions(PlayerInventory inv, ItemData w)
        {
            bool needs = ForgeService.NeedsSpecialForRepair(w);
            string recipeId, recipeName;
            int recipeCount;
            ForgeService.RepairRecipe(w, out recipeId, out recipeName, out recipeCount);
            GUI.Label(new Rect(490f, 50f, 450f, 24f),
                "修理素材（この武器の材料）: " + recipeName + "×" + recipeCount
                + "（所持 " + inv.CountMaterial(recipeId) + "）");

            string cost = recipeName + "×" + recipeCount;
            if (needs)
            {
                GUI.Label(new Rect(490f, 120f, 450f, 24f), "修理に使う特殊素材（スロットが埋まるまで必要）");
                special = ForgeService.Resolve(inv, ForgeService.SpecialIds, special);
                special = GUI.SelectionGrid(new Rect(490f, 146f, 450f, 32f), special, ForgeService.SpecialNames, ForgeService.SpecialNames.Length);
                cost += "＋" + ForgeService.SpecialNames[special] + "×1";
            }
            if (GUI.Button(new Rect(490f, 192f, 450f, 40f), "修理（消費: " + cost + "）"))
                message = ForgeService.Repair(inv, w, basic, special);

            GUI.Label(new Rect(490f, 260f, 450f, 24f), "魔法付与（特殊素材×1）");
            for (int i = 0; i < ForgeService.SpecialNames.Length; i++)
            {
                string label = ForgeService.SpecialNames[i] + " → " + ForgeService.SpellName(ForgeService.SpecialSpells[i].ToString());
                if (GUI.Button(new Rect(490f + (i % 2) * 228f, 288f + (i / 2) * 44f, 222f, 38f), label))
                    message = ForgeService.Enchant(inv, w, i);
            }
            if (GUI.Button(new Rect(490f, 450f, 450f, 40f), "全部剥がす（素材は戻らない）"))
                message = ForgeService.Strip(w);
            DrawExtraEnchant(inv, w);
        }

        private bool fusionMode;
        private int materialIndex;

        private void DrawFusion(PlayerInventory inv, ItemData w)
        {
            if (w.MaterialOnly) { GUI.Label(new Rect(490f, 50f, 450f, 24f), "左でベース（通常の武器）を選んでください。"); return; }
            var list = new System.Collections.Generic.List<ItemData>();
            foreach (ItemData i in inv.Items)
                if (i.IsWeapon && i != w && !inv.IsEquipped(i) && (i.Rarity == w.Rarity || i.MaterialOnly)) list.Add(i);
            if (list.Count == 0) { GUI.Label(new Rect(490f, 50f, 450f, 48f), "素材がありません（同じ★の未装備武器、または素材専用武器）。"); return; }
            materialIndex %= list.Count;
            ItemData m = list[materialIndex];
            if (GUI.Button(new Rect(490f, 50f, 450f, 34f), "素材を切替（" + (materialIndex + 1) + "/" + list.Count + "）")) materialIndex++;
            GUI.Label(new Rect(490f, 96f, 450f, 24f), "ベース: " + Describe(w));
            GUI.Label(new Rect(490f, 120f, 450f, 24f), "素材(消える): " + Describe(m));
            GUI.Label(new Rect(490f, 144f, 450f, 48f), "魔法: " + Spells(w) + " ＋ " + Spells(m));

            if (m.Rarity == w.Rarity && w.Rarity < 5)
            {
                int attack = Mathf.RoundToInt(Mathf.Max(w.Attack, m.Attack) * 1.25f);
                int max = Mathf.Max(w.MaxDurability, m.MaxDurability) + 10;
                int now = Mathf.Min(max, w.Durability + m.Durability);
                GUI.Label(new Rect(490f, 200f, 450f, 48f),
                    "合成後: ★" + (w.Rarity + 1) + "　攻撃力 " + w.Attack + "→" + attack + "\n耐久 " + now + "/" + max + "　魔法枠 " + (w.Rarity + 1));
                if (GUI.Button(new Rect(490f, 256f, 450f, 40f), "星上げ合成する"))
                {
                    w.Rarity++;
                    w.Attack = attack; w.MaxDurability = max; w.Durability = now;
                    MoveSpells(w, m);
                    inv.Remove(m);
                    message = "★" + w.Rarity + " になりました。";
                }
            }
            else GUI.Label(new Rect(490f, 200f, 450f, 24f), w.Rarity >= 5 ? "★5が上限です。" : "星上げには同じ★が必要です。");

            if (m.MaterialOnly && w.AttachedSpells.Count < ForgeService.MaxSlots(w)
                && GUI.Button(new Rect(490f, 310f, 450f, 40f), "素材の魔法だけ付与する（素材は消える）"))
            {
                MoveSpells(w, m);
                inv.Remove(m);
                message = "魔法を付与しました。";
            }
        }

        /// <summary>ベースの魔法を優先し、空き枠の分だけ素材の魔法を残り回数ごと移す。</summary>
        private static void MoveSpells(ItemData to, ItemData from)
        {
            var moved = new System.Collections.Generic.HashSet<string>();
            foreach (string kind in from.AttachedSpells)
            {
                if (to.AttachedSpells.Count >= ForgeService.MaxSlots(to)) break;
                // 同じ種類の残り回数はまとめて1回だけ足す
                KazGame.Magic.SpellUses.Add(to, kind, moved.Add(kind) ? KazGame.Magic.SpellUses.Left(from, kind) : 0);
                to.AttachedSpells.Add(kind);
            }
        }

        private static string Describe(ItemData i)
        {
            return i.DisplayName + " ★" + i.Rarity + " 攻" + i.Attack;
        }

        private static string Spells(ItemData i)
        {
            string s = "";
            foreach (string k in i.AttachedSpells) s += "[" + ForgeService.SpellName(k) + KazGame.Magic.SpellUses.Label(i, k) + "]";
            return s.Length > 0 ? s : "なし";
        }

        private static void Fill(Rect rect, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
