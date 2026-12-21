using System.Collections.Generic;
using KazGame.Core;
using KazGame.Items;
using KazGame.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KazGame.Forge
{
    /// <summary>鍛冶画面（OnGUI、960x600基準で拡縮）。</summary>
    public class ForgeUI : MonoBehaviour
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

        public void Open()
        {
            if (IsOpen || PlayerInventory.Instance == null) return;
            Restore();
            IsOpen = true;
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
            GUI.Label(new Rect(20f, 12f, 300f, 28f), "鍛冶");
            if (GUI.Button(new Rect(840f, 10f, 100f, 30f), "閉じる")) Close();

            DrawList(inv);
            if (selected != null) DrawActions(inv, selected);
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
                    slots += "[" + (k < w.AttachedSpells.Count ? ForgeService.SpellName(w.AttachedSpells[k]) : "－") + "]";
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
