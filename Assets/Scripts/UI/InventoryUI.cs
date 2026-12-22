using System.Collections.Generic;
using System.Linq;
using KazGame.Core;
using KazGame.Items;
using KazGame.Magic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KazGame.UI
{
    /// <summary>
    /// E／Tab で開閉するインベントリ（OnGUI描画）。所持品をアイコン＋名前＋★で一覧し、
    /// クリック/Enterで武器を装備中にする。入力は Input System のみ（マウスの当たり判定も自前計算）。
    ///
    /// カーソル: 開いている間は既存の CursorLockController を一時的に無効化してカーソルを解放する
    /// （これをしないと、クリックのたびに CursorLockController が再ロックしてしまう）。
    /// 視点回転・移動・剣の振りは「ロック中のみ有効」な既存仕様のため、解放中は自然に止まる。
    /// 閉じるときに元の状態へ戻す。
    /// </summary>
    public class InventoryUI : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }

        private readonly List<ItemData> view = new List<ItemData>();
        private int cursor;
        private int scroll;
        private InventorySortMode sortMode = InventorySortMode.Acquired; // セーブしない
        private string status;
        private float statusUntil;

        private bool wasLocked;
        private CursorLockController lockController;
        private bool lockControllerDisabled;
        private bool pendingReenable;
        private bool paused;
        private float previousTimeScale = 1f;

        private struct Layout
        {
            public Rect panel, header, list, detail, footer, equipButton, sortButton;
            public float rowH, pad;
            public int visibleRows, fs;
        }

        public static void ResetStatics()
        {
            IsOpen = false;
        }

        private void OnEnable()
        {
            PlayerInventory.Changed += OnInventoryChanged;
        }

        private void OnDisable()
        {
            PlayerInventory.Changed -= OnInventoryChanged;
            ForceClose();
        }

        // ------------------------------------------------------------------
        // 開閉
        // ------------------------------------------------------------------

        private void Open()
        {
            IsOpen = true;
            wasLocked = Cursor.lockState == CursorLockMode.Locked;

            lockController = FindAnyObjectByType<CursorLockController>();
            if (lockController != null && lockController.enabled)
            {
                lockController.enabled = false;
                lockControllerDisabled = true;
            }
            pendingReenable = false;

            CursorLockController.Unlock();

            if (ItemSettings.PauseWhileInventoryOpen && !paused)
            {
                previousTimeScale = Time.timeScale;
                Time.timeScale = 0f;
                paused = true;
            }

            status = null;
            RebuildView();
        }

        /// <summary>デバッグ用（ブリッジdebug_action）: インベントリ開閉。</summary>
        public void DebugToggle() { if (IsOpen) Close(); else Open(); }
        public void DebugOpen() { if (!IsOpen) Open(); }
        public void DebugClose() { if (IsOpen) Close(); }

        private void Close()
        {
            if (!IsOpen)
            {
                return;
            }
            IsOpen = false;

            if (paused)
            {
                Time.timeScale = previousTimeScale;
                paused = false;
            }

            if (wasLocked)
            {
                CursorLockController.Lock();
            }
            else
            {
                Cursor.visible = true; // 剣カーソル用に隠した OS カーソルを戻す
            }

            // CursorLockController は、同じフレームの Esc/クリックで誤反応しないよう LateUpdate で戻す
            pendingReenable = lockControllerDisabled;
        }

        private void ForceClose()
        {
            if (IsOpen)
            {
                IsOpen = false;
                if (paused)
                {
                    Time.timeScale = previousTimeScale;
                    paused = false;
                }
                if (wasLocked)
                {
                    CursorLockController.Lock();
                }
                else
                {
                    Cursor.visible = true;
                }
            }

            if (lockControllerDisabled && lockController != null)
            {
                lockController.enabled = true;
            }
            lockControllerDisabled = false;
            pendingReenable = false;
        }

        private void LateUpdate()
        {
            Highlighted = IsOpen ? SelectedItem() : null;
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (Highlighted != null && kb != null && kb.gKey.wasPressedThisFrame) KazGame.Items.Weight.Discard(Highlighted);
            if (IsOpen)
            {
                // 他の何かがロックしても、開いている間は解放を維持する
                if (Cursor.lockState == CursorLockMode.Locked)
                {
                    CursorLockController.Unlock();
                }
                Cursor.visible = false; // 代わりに OnGUI でドット剣カーソルを描く
            }
            else if (pendingReenable)
            {
                if (lockController != null)
                {
                    lockController.enabled = true;
                }
                lockControllerDisabled = false;
                pendingReenable = false;
            }
        }

        // ------------------------------------------------------------------
        // 入力
        // ------------------------------------------------------------------

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;

            if (!IsOpen)
            {
                // E（メイン）またはTabで開く。鍛冶UI等でカーソル解放中は開かない
                if (keyboard != null && Cursor.lockState == CursorLockMode.Locked
                    && (keyboard.eKey.wasPressedThisFrame || keyboard.tabKey.wasPressedThisFrame))
                {
                    Open();
                }
                return;
            }

            if (keyboard != null)
            {
                if (keyboard.eKey.wasPressedThisFrame || keyboard.tabKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame)
                {
                    Close();
                    return;
                }

                if (keyboard.upArrowKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame)
                {
                    MoveCursor(-1);
                }
                if (keyboard.downArrowKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame)
                {
                    MoveCursor(1);
                }
                if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame)
                {
                    Activate(cursor);
                }
            }

            if (mouse != null)
            {
                Layout lay = ComputeLayout();

                float wheel = mouse.scroll.ReadValue().y;
                if (wheel != 0f)
                {
                    scroll -= (int)Mathf.Sign(wheel) * 2;
                }
                ClampScroll(lay);

                if (mouse.leftButton.wasPressedThisFrame)
                {
                    Vector2 p = MouseGuiPosition(mouse);
                    int row = RowAt(lay, p);
                    if (row >= 0)
                    {
                        cursor = row;
                        Activate(row);
                    }
                    else if (lay.sortButton.Contains(p))
                    {
                        CycleSort();
                    }
                    else if (lay.equipButton.Contains(p) && SelectedItem() != null && SelectedItem().IsWeapon)
                    {
                        Activate(cursor);
                    }
                }
            }
        }

        private static Vector2 MouseGuiPosition(Mouse mouse)
        {
            Vector2 p = mouse.position.ReadValue();
            return new Vector2(p.x, Screen.height - p.y);
        }

        private int RowAt(Layout lay, Vector2 p)
        {
            if (!lay.list.Contains(p))
            {
                return -1;
            }
            int index = scroll + Mathf.FloorToInt((p.y - lay.list.y) / lay.rowH);
            return index >= 0 && index < view.Count ? index : -1;
        }

        private void MoveCursor(int delta)
        {
            if (view.Count == 0)
            {
                return;
            }
            cursor = Mathf.Clamp(cursor + delta, 0, view.Count - 1);
            Layout lay = ComputeLayout();
            if (cursor < scroll)
            {
                scroll = cursor;
            }
            else if (cursor >= scroll + lay.visibleRows)
            {
                scroll = cursor - lay.visibleRows + 1;
            }
            ClampScroll(lay);
        }

        private void ClampScroll(Layout lay)
        {
            scroll = Mathf.Clamp(scroll, 0, Mathf.Max(0, view.Count - lay.visibleRows));
        }

        public static ItemData Highlighted { get; private set; }

        private ItemData SelectedItem()
        {
            return cursor >= 0 && cursor < view.Count ? view[cursor] : null;
        }

        private void Activate(int index)
        {
            PlayerInventory inventory = PlayerInventory.Instance;
            if (inventory == null || index < 0 || index >= view.Count)
            {
                return;
            }

            ItemData item = view[index];
            if (item.IsWeapon)
            {
                if (inventory.IsEquipped(item))
                {
                    SetStatus(ItemSettings.T("すでに装備中です", "Already equipped"));
                }
                else if (inventory.Equip(item))
                {
                    SetStatus(item.DisplayName + ItemSettings.T(" を装備した", " equipped"));
                }
            }
            else
            {
                SetStatus(ItemSettings.T("素材は装備できません", "Materials can't be equipped"));
            }
        }

        private void SetStatus(string text)
        {
            status = text;
            statusUntil = Time.unscaledTime + 2.5f;
        }

        private void OnInventoryChanged()
        {
            if (IsOpen)
            {
                RebuildView();
            }
        }

        private void CycleSort()
        {
            sortMode = InventorySort.Next(sortMode);
            RebuildView();
            MoveCursor(0); // 選択中の項目が見える位置までスクロール
        }

        // 表示順だけを作り直す（PlayerInventory.Items は変えない）
        private void RebuildView()
        {
            PlayerInventory inventory = PlayerInventory.Instance;
            ItemData selected = SelectedItem();

            view.Clear();
            if (inventory != null)
            {
                view.AddRange(InventorySort.Apply(inventory.Items, sortMode));
            }

            int found = selected != null ? view.IndexOf(selected) : -1;
            cursor = found >= 0 ? found : Mathf.Clamp(cursor, 0, Mathf.Max(0, view.Count - 1));
            ClampScroll(ComputeLayout());
        }

        // ------------------------------------------------------------------
        // レイアウト（Update の当たり判定と OnGUI の描画で共通）
        // ------------------------------------------------------------------

        private static Layout ComputeLayout()
        {
            Layout l = new Layout();
            l.fs = ItemGui.FontSize;
            l.pad = l.fs * 0.8f;

            float pw = Mathf.Min(Screen.width * 0.9f, Screen.height * 1.7f);
            float ph = Screen.height * 0.82f;
            l.panel = new Rect((Screen.width - pw) * 0.5f, (Screen.height - ph) * 0.5f, pw, ph);

            float headerH = l.fs * 3.4f;
            float footerH = l.fs * 3f;
            l.header = new Rect(l.panel.x + l.pad, l.panel.y + l.pad * 0.5f, pw - 2f * l.pad, headerH);
            l.footer = new Rect(l.panel.x + l.pad, l.panel.yMax - footerH - l.pad * 0.3f, pw - 2f * l.pad, footerH);

            float bodyY = l.header.yMax + l.pad * 0.3f;
            float bodyH = l.footer.y - l.pad * 0.3f - bodyY;
            float listW = (pw - 3f * l.pad) * 0.52f;
            l.list = new Rect(l.panel.x + l.pad, bodyY, listW, bodyH);
            l.detail = new Rect(l.list.xMax + l.pad, bodyY, pw - 3f * l.pad - listW, bodyH);

            l.rowH = l.fs * 2.6f;
            l.visibleRows = Mathf.Max(1, Mathf.FloorToInt(l.list.height / l.rowH));
            l.equipButton = new Rect(l.detail.x + l.pad, l.detail.yMax - l.fs * 2.4f - l.pad, l.detail.width - 2f * l.pad, l.fs * 2.4f);
            l.sortButton = new Rect(l.header.x + l.fs * 9f, l.header.y, l.fs * 14f, l.fs * 1.6f);
            return l;
        }

        // ------------------------------------------------------------------
        // 描画
        // ------------------------------------------------------------------

        private void OnGUI()
        {
            if (!IsOpen || Event.current.type != EventType.Repaint)
            {
                return;
            }

            GUI.depth = -1000;
            Layout lay = ComputeLayout();
            int fs = lay.fs;
            PlayerInventory inventory = PlayerInventory.Instance;

            ItemGui.Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0f, 0f, 0f, 0.6f));
            ItemGui.Fill(lay.panel, new Color(0.08f, 0.08f, 0.12f, 0.97f));
            ItemGui.Frame(lay.panel, Mathf.Max(2f, fs * 0.12f), new Color(0.45f, 0.45f, 0.62f, 1f));

            DrawHeader(lay, inventory);
            DrawList(lay, inventory);
            DrawDetail(lay, inventory);
            DrawFooter(lay);
            if (Mouse.current != null) SwordCursor.Draw(MouseGuiPosition(Mouse.current));
        }

        private void DrawHeader(Layout lay, PlayerInventory inventory)
        {
            int fs = lay.fs;
            Rect h = lay.header;
            ItemGui.Text(new Rect(h.x, h.y, h.width, fs * 1.6f), ItemSettings.T("インベントリ", "Inventory"), Mathf.RoundToInt(fs * 1.25f), Color.white, TextAnchor.UpperLeft);

            int count = inventory != null ? inventory.Items.Count : 0;
            int cap = inventory != null ? inventory.Capacity : 0;
            ItemGui.Text(new Rect(h.x, h.y, h.width, fs * 1.6f),
                ItemSettings.T("所持 ", "Items ") + count + " / " + cap, fs, new Color(0.75f, 0.75f, 0.85f), TextAnchor.UpperRight);

            bool overSort = Mouse.current != null && lay.sortButton.Contains(MouseGuiPosition(Mouse.current));
            ItemGui.Fill(lay.sortButton, overSort ? new Color(0.35f, 0.45f, 0.8f, 1f) : new Color(0.25f, 0.32f, 0.58f, 1f));
            ItemGui.Frame(lay.sortButton, Mathf.Max(1f, fs * 0.08f), new Color(0.7f, 0.8f, 1f, 1f));
            ItemGui.Text(lay.sortButton, ItemSettings.T("並び替え: ", "Sort: ") + InventorySort.Label(sortMode),
                fs, Color.white, TextAnchor.MiddleCenter);

            ItemData eq = inventory != null ? inventory.EquippedWeapon : null;
            string label = ItemSettings.T("装備中の武器: ", "Equipped: ");
            string value;
            Color color;
            if (eq != null)
            {
                value = eq.DisplayName + "  " + ItemSettings.T("与ダメ ", "DMG ") + Mathf.RoundToInt(WeaponSpellResolver.DamageOf(eq));
                color = ItemData.RarityColor(eq.Rarity);
            }
            else
            {
                value = ItemSettings.T("初期の剣", "Starter Sword");
                color = new Color(0.85f, 0.85f, 0.85f);
            }

            float labelW = ItemGui.Measure(label, fs).x;
            float lineY = h.y + fs * 1.85f;
            ItemGui.Text(new Rect(h.x, lineY, labelW + 4f, fs * 1.4f), label, fs, new Color(0.7f, 0.7f, 0.8f), TextAnchor.UpperLeft);
            ItemGui.Text(new Rect(h.x + labelW + fs * 0.3f, lineY, h.width - labelW, fs * 1.4f), value, fs, color, TextAnchor.UpperLeft);
        }

        private void DrawList(Layout lay, PlayerInventory inventory)
        {
            int fs = lay.fs;
            int scale = ItemGui.StarScale(Mathf.RoundToInt(fs * 0.9f));
            ItemGui.Fill(lay.list, new Color(0f, 0f, 0f, 0.3f));

            if (view.Count == 0)
            {
                ItemGui.Text(lay.list, ItemSettings.T("所持品がありません\nスライムを倒して拾おう", "No items yet\nDefeat slimes and pick up drops"),
                    fs, new Color(0.7f, 0.7f, 0.8f), TextAnchor.MiddleCenter);
                return;
            }

            bool scrollbar = view.Count > lay.visibleRows;
            float sbW = scrollbar ? fs * 0.5f : 0f;
            float rowW = lay.list.width - sbW - 2f;

            Vector2 mouse = Mouse.current != null ? MouseGuiPosition(Mouse.current) : new Vector2(-1f, -1f);
            int hover = RowAt(lay, mouse);

            for (int v = 0; v < lay.visibleRows; v++)
            {
                int index = scroll + v;
                if (index >= view.Count)
                {
                    break;
                }

                ItemData item = view[index];
                Rect row = new Rect(lay.list.x, lay.list.y + v * lay.rowH, rowW, lay.rowH);

                Color bg = (index % 2 == 0) ? new Color(1f, 1f, 1f, 0.04f) : new Color(1f, 1f, 1f, 0.0f);
                if (index == hover) bg = new Color(1f, 1f, 1f, 0.12f);
                if (index == cursor) bg = new Color(0.25f, 0.32f, 0.58f, 0.85f);
                ItemGui.Fill(row, bg);
                if (index == cursor)
                {
                    ItemGui.Frame(row, Mathf.Max(1f, fs * 0.08f), new Color(0.6f, 0.7f, 1f, 1f));
                }

                float iconSize = lay.rowH * 0.78f;
                Rect iconRect = new Rect(row.x + lay.pad * 0.5f, row.y + (lay.rowH - iconSize) * 0.5f, iconSize, iconSize);
                ItemGui.Icon(iconRect, ItemIconFactory.GetTexture(item), 1f);

                float textX = iconRect.xMax + lay.pad * 0.6f;
                Color rc = ItemData.RarityColor(item.Rarity);
                ItemGui.Text(new Rect(textX, row.y + lay.rowH * 0.06f, row.width, fs * 1.3f), item.DisplayName, fs, rc, TextAnchor.UpperLeft);
                ItemGui.Stars(textX, row.y + lay.rowH * 0.06f + fs * 1.3f, scale, item.Rarity, true, 1f);

                // 右端: 装備中バッジ / 攻撃力 / 所持数
                string right = item.IsWeapon
                    ? ItemSettings.T("与ダメ ", "DMG ") + Mathf.RoundToInt(WeaponSpellResolver.DamageOf(item))
                    : "x" + item.Count;
                Rect rightRect = new Rect(row.x, row.y, row.width - lay.pad * 0.6f, lay.rowH);
                if (inventory != null && inventory.IsEquipped(item))
                {
                    string badge = ItemSettings.T("装備中", "Equipped");
                    float bw = ItemGui.Measure(badge, fs).x + fs * 0.8f;
                    Rect br = new Rect(row.xMax - bw - lay.pad * 0.6f, row.y + lay.rowH * 0.5f - fs * 0.85f, bw, fs * 1.7f);
                    ItemGui.Fill(br, new Color(0.18f, 0.55f, 0.28f, 1f));
                    ItemGui.Frame(br, Mathf.Max(1f, fs * 0.06f), new Color(0.6f, 1f, 0.7f, 1f));
                    ItemGui.Text(br, badge, fs, Color.white, TextAnchor.MiddleCenter);
                    ItemGui.Text(new Rect(br.x - lay.pad * 0.4f - 400f, row.y, 400f, lay.rowH), right, fs, new Color(0.85f, 0.85f, 0.9f), TextAnchor.MiddleRight);
                }
                else
                {
                    ItemGui.Text(rightRect, right, fs, new Color(0.85f, 0.85f, 0.9f), TextAnchor.MiddleRight);
                }
            }

            if (scrollbar)
            {
                Rect track = new Rect(lay.list.xMax - sbW, lay.list.y, sbW, lay.list.height);
                ItemGui.Fill(track, new Color(1f, 1f, 1f, 0.08f));
                float maxScroll = Mathf.Max(1, view.Count - lay.visibleRows);
                float thumbH = Mathf.Max(fs, track.height * lay.visibleRows / view.Count);
                float thumbY = track.y + (track.height - thumbH) * (scroll / maxScroll);
                ItemGui.Fill(new Rect(track.x, thumbY, track.width, thumbH), new Color(0.6f, 0.65f, 0.9f, 0.9f));
            }
        }

        private void DrawDetail(Layout lay, PlayerInventory inventory)
        {
            int fs = lay.fs;
            Rect d = lay.detail;
            ItemGui.Fill(d, new Color(0f, 0f, 0f, 0.3f));

            ItemData item = SelectedItem();
            if (item == null)
            {
                return;
            }

            // 比較欄の対象: マウス下の武器があればそれ（装備せずに比べられる）。上段と G は選択中の項目のまま
            ItemData target = item;
            bool preview = false;
            if (Mouse.current != null)
            {
                int hover = RowAt(lay, MouseGuiPosition(Mouse.current));
                if (hover >= 0 && view[hover].IsWeapon && view[hover] != item)
                {
                    target = view[hover];
                    preview = true;
                }
            }

            Color rc = ItemData.RarityColor(item.Rarity);
            float bigIcon = Mathf.Min(d.width * 0.38f, fs * (item.IsWeapon ? 5f : 8f)); // 武器は比較欄の分だけ小さく
            Rect iconRect = new Rect(d.x + lay.pad, d.y + lay.pad, bigIcon, bigIcon);
            ItemGui.Fill(iconRect, new Color(1f, 1f, 1f, 0.05f));
            ItemGui.Frame(iconRect, Mathf.Max(1f, fs * 0.08f), new Color(rc.r, rc.g, rc.b, 0.8f));
            ItemGui.Icon(iconRect, ItemIconFactory.GetTexture(item), 1f);

            float tx = iconRect.xMax + lay.pad;
            float tw = d.xMax - tx - lay.pad;
            int bigFs = Mathf.RoundToInt(fs * 1.2f);
            float nameWidth = ItemGui.Measure(item.DisplayName, bigFs).x;
            if (nameWidth > tw) bigFs = Mathf.Max(10, Mathf.FloorToInt(bigFs * tw / nameWidth));
            ItemGui.Text(new Rect(tx, iconRect.y, tw, bigFs * 1.4f), item.DisplayName, bigFs, rc, TextAnchor.UpperLeft);

            int scale = ItemGui.StarScale(fs);
            ItemGui.Stars(tx, iconRect.y + bigFs * 1.5f, scale, item.Rarity, true, 1f);

            string kind = item.IsWeapon ? item.Class.Name : ItemSettings.T("素材", "Material");
            ItemGui.Text(new Rect(tx, iconRect.y + bigFs * 1.5f + ItemGui.StarSize(scale) + fs * 0.5f, tw, fs * 1.4f),
                ItemSettings.T("種別: ", "Type: ") + kind, fs, new Color(0.8f, 0.8f, 0.9f), TextAnchor.UpperLeft);

            float y = iconRect.yMax + lay.pad;
            Color statColor = new Color(0.92f, 0.92f, 0.96f);
            if (item.IsWeapon)
            {
                WeaponClass wc = item.Class;
                float x = d.x + lay.pad;
                float w = d.width - 2f * lay.pad;
                float line = fs * 1.35f;
                ItemGui.Text(new Rect(x, y, w, line), ItemSettings.T("与ダメ: ", "Damage: ") + Mathf.RoundToInt(WeaponSpellResolver.DamageOf(item))
                    + ItemSettings.T("（攻撃力 ", " (ATK ") + item.Attack + " / x" + wc.DamageMult.ToString("0.00") + ItemSettings.T("）", ")"), fs, statColor, TextAnchor.UpperLeft);
                y += line;
                ItemGui.Text(new Rect(x, y, w, line), ItemSettings.T("耐久: ", "Durability: ") + item.Durability + " / " + item.MaxDurability, fs, statColor, TextAnchor.UpperLeft);
                y += line;
                ItemGui.Text(new Rect(x, y, w, line), ItemSettings.T("振り速度: x", "Speed: x") + wc.SwingSpeed.ToString("0.00")
                    + ItemSettings.T("  リーチ: ", "  Reach: ") + wc.Reach.ToString("0.0") + "m", fs, statColor, TextAnchor.UpperLeft);
                y += line;
                ItemGui.Text(new Rect(x, y, w, line), ItemSettings.T("消費MP: x", "MP cost: x") + item.TotalMpCostMult.ToString("0.00")
                    + ItemSettings.T("  魔法枠: ", "  Slots: ") + item.AttachedSpells.Count + " / " + item.Rarity, fs, statColor, TextAnchor.UpperLeft);
                y += line;
                Color affixColor = new Color(0.65f, 0.85f, 1f);
                for (int i = 0; i < item.AffixLines.Count; i++)
                {
                    ItemGui.Text(new Rect(x, y, w, line), item.AffixLines[i], Mathf.RoundToInt(fs * 0.9f), affixColor, TextAnchor.UpperLeft);
                    y += line;
                }
            }
            else
            {
                ItemGui.Text(new Rect(d.x + lay.pad, y, d.width - 2f * lay.pad, fs * 1.4f), ItemSettings.T("素材種別: ", "Material type: ") + item.MaterialType, fs, statColor, TextAnchor.UpperLeft);
                y += fs * 1.6f;
                ItemGui.Text(new Rect(d.x + lay.pad, y, d.width - 2f * lay.pad, fs * 1.4f), ItemSettings.T("所持数: ", "Owned: ") + item.Count, fs, statColor, TextAnchor.UpperLeft);
            }

            if (item.IsWeapon)
            {
                bool equipped = inventory != null && inventory.IsEquipped(item);
                Vector2 mouse = Mouse.current != null ? MouseGuiPosition(Mouse.current) : new Vector2(-1f, -1f);
                bool hovering = lay.equipButton.Contains(mouse);

                Color bg = equipped ? new Color(0.18f, 0.55f, 0.28f, 1f) : (hovering ? new Color(0.35f, 0.45f, 0.8f, 1f) : new Color(0.25f, 0.32f, 0.58f, 1f));
                ItemGui.Fill(lay.equipButton, bg);
                ItemGui.Frame(lay.equipButton, Mathf.Max(1f, fs * 0.08f), new Color(0.7f, 0.8f, 1f, 1f));
                ItemGui.Text(lay.equipButton, equipped ? ItemSettings.T("装備中", "Equipped") : ItemSettings.T("装備する", "Equip"),
                    fs, Color.white, TextAnchor.MiddleCenter);
            }

            if (target.IsWeapon)
            {
                float h = WeaponCompare.Height(fs);
                Rect box = new Rect(d.x + lay.pad, lay.equipButton.y - lay.pad * 0.5f - h, d.width - 2f * lay.pad, h);
                WeaponCompare.Draw(box, target, inventory != null ? inventory.EquippedWeapon : null, preview, fs);
            }
        }

        private void DrawFooter(Layout lay)
        {
            int fs = lay.fs;
            Rect f = lay.footer;

            if (!string.IsNullOrEmpty(status) && Time.unscaledTime < statusUntil)
            {
                ItemGui.Text(new Rect(f.x, f.y, f.width, fs * 1.4f), status, fs, new Color(1f, 0.95f, 0.55f), TextAnchor.UpperCenter);
            }

            string hint = ItemSettings.T(
                "Tab/Esc: 閉じる   上下キー: 選択   Enter/クリック: 装備   ホイール: スクロール",
                "Tab/Esc: Close   Up/Down: Select   Enter/Click: Equip   Wheel: Scroll");
            ItemGui.Text(new Rect(f.x, f.y + fs * 1.6f, f.width, fs * 1.4f), hint, Mathf.RoundToInt(fs * 0.85f), new Color(0.65f, 0.65f, 0.75f), TextAnchor.UpperCenter);
        }
    }
}
