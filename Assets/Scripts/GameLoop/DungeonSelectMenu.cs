using System;
using System.Collections.Generic;
using KazGame.Core;
using KazGame.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KazGame.GameLoop
{
    /// <summary>ダンジョン1件の定義。追加するときは DungeonCatalog.All に足す。</summary>
    public sealed class DungeonDefinition
    {
        public readonly int Id;
        public readonly string Name;
        public readonly string Description;
        public readonly string UnlockText;
        public readonly int FloorCount;
        readonly Func<bool> unlocked;

        public DungeonDefinition(int id, string name, string description, string unlockText, int floorCount, Func<bool> unlocked)
        {
            Id = id; Name = name; Description = description; UnlockText = unlockText;
            FloorCount = floorCount; this.unlocked = unlocked;
        }

        public bool IsUnlocked { get { return unlocked != null && unlocked(); } }
    }

    public static class DungeonCatalog
    {
        // 注意: 敵・ドロップのレアリティは現状 3階まで。4階以上を作る場合は ItemDatabase も要調整。
        public static readonly List<DungeonDefinition> All = new List<DungeonDefinition>
        {
            new DungeonDefinition(1, "石の地下迷宮", "石の守護者が眠る小さなダンジョン。ボスを倒せば脱出。", "最初から挑戦できる", 1, () => true),
            new DungeonDefinition(2, "苔むす水没遺跡", "水に沈んだ遺跡。敵は強いが、良い物が眠る。", "石の地下迷宮を1回クリア", 3,
                () => KazGame.Floors.FloorRunManager.ClearCount >= 1),
            new DungeonDefinition(3, "溶岩の鍛冶遺跡", "溶岩に呑まれた鍛冶の遺跡。敵は非常に強いが、報酬も大きい。", "苔むす水没遺跡を1回クリア", 3,
                () => KazGame.Floors.FloorRunManager.DrownedClearCount >= 1),
        };

        public static int SelectedId = 1;

        public static DungeonDefinition Selected
        {
            get
            {
                for (int i = 0; i < All.Count; i++)
                    if (All[i].Id == SelectedId) return All[i];
                return All[0];
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { SelectedId = 1; }
    }

    /// <summary>出発ゲートの選択メニュー。GameLoopManager が生成して Open する。</summary>
    public sealed class DungeonSelectMenu : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }

        Action onDepart;
        CursorLockController lockController;
        bool reenablePending;
        int openedFrame;
        int cursor;
        GUIStyle style;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { IsOpen = false; }

        public void Open(Action depart)
        {
            if (IsOpen) return;
            IsOpen = true;
            onDepart = depart;
            openedFrame = Time.frameCount;
            cursor = Mathf.Max(0, DungeonCatalog.All.FindIndex(d => d.Id == KazGame.Dungeon.SelectionReset.LastId));
            // InventoryUI と同じく、開いている間は CursorLockController を止める
            if (!reenablePending)
            {
                lockController = FindAnyObjectByType<CursorLockController>();
                if (lockController != null && lockController.enabled) lockController.enabled = false;
                else lockController = null;
            }
            reenablePending = false;
            CursorLockController.Unlock();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            onDepart = null;
            CursorLockController.Lock();
            reenablePending = true;
        }

        void LateUpdate()
        {
            if (IsOpen)
            {
                if (Cursor.lockState == CursorLockMode.Locked) CursorLockController.Unlock();
            }
            else if (reenablePending)
            {
                if (lockController != null) lockController.enabled = true;
                reenablePending = false;
            }
        }

        void OnDisable()
        {
            if (IsOpen) Close();
            if (lockController != null) lockController.enabled = true;
            reenablePending = false;
        }

        void Update()
        {
            if (!IsOpen) return;
            if (KazGame.Dungeon.DungeonBootstrap.IsDungeonActive) { Close(); return; } // F7/F8
            if (Time.frameCount == openedFrame) return; // 開いた右クリックで閉じない

            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;
            if ((kb != null && kb.escapeKey.wasPressedThisFrame) || (mouse != null && mouse.rightButton.wasPressedThisFrame))
            {
                Close();
                return;
            }
            if (kb != null)
            {
                int n = DungeonCatalog.All.Count;
                if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) cursor = (cursor + n - 1) % n;
                if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) cursor = (cursor + 1) % n;
                if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) { TryDepart(cursor); return; }
            }
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                Vector2 p = MousePosition(mouse);
                for (int i = 0; i < DungeonCatalog.All.Count; i++)
                    if (RowRect(i).Contains(p)) { cursor = i; TryDepart(i); return; }
            }
        }

        void TryDepart(int index)
        {
            DungeonDefinition d = DungeonCatalog.All[index];
            if (!d.IsUnlocked) return;
            KazGame.Save.SaveSystem.SaveNow(); // 入る直前のキャンプ状態を保存
            DungeonCatalog.SelectedId = d.Id;
            KazGame.Difficulty.DifficultySettings.Refresh(); // ダンジョン倍率を敵の生成前に反映
            Action depart = onDepart;
            Close();
            if (depart != null) depart();
        }

        static Vector2 MousePosition(Mouse mouse)
        {
            Vector2 p = mouse.position.ReadValue();
            return new Vector2(p.x, Screen.height - p.y);
        }

        static Rect PanelRect()
        {
            float fs = ItemGui.FontSize;
            float w = Mathf.Min(Screen.width * 0.9f, fs * 34f);
            float h = fs * (7f + 4.4f * DungeonCatalog.All.Count);
            return new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
        }

        static Rect RowRect(int i)
        {
            float fs = ItemGui.FontSize;
            Rect p = PanelRect();
            return new Rect(p.x + fs, p.y + fs * (3.5f + 4.4f * i), p.width - fs * 2f, fs * 4f);
        }

        void OnGUI()
        {
            if (!IsOpen || Event.current.type != EventType.Repaint) return;
            GUI.depth = -900;
            if (style == null) style = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };
            float fs = ItemGui.FontSize;
            Rect panel = PanelRect();
            ItemGui.Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0f, 0f, 0f, 0.6f));
            ItemGui.Fill(panel, new Color(0.08f, 0.07f, 0.13f, 0.97f));
            ItemGui.Frame(panel, Mathf.Max(2f, fs * 0.12f), new Color(0.55f, 0.3f, 0.9f, 1f));
            Label(new Rect(panel.x, panel.y + fs * 0.8f, panel.width, fs * 2f), "行き先を選ぶ", fs * 1.4f, Color.white, TextAnchor.MiddleCenter);

            Vector2 mouse = Mouse.current != null ? MousePosition(Mouse.current) : new Vector2(-1f, -1f);
            for (int i = 0; i < DungeonCatalog.All.Count; i++)
            {
                DungeonDefinition d = DungeonCatalog.All[i];
                Rect r = RowRect(i);
                bool open = d.IsUnlocked;
                bool hot = r.Contains(mouse) || i == cursor;
                ItemGui.Fill(r, !open ? new Color(1f, 1f, 1f, 0.03f)
                    : hot ? new Color(0.35f, 0.25f, 0.65f, 0.95f) : new Color(0.2f, 0.17f, 0.35f, 0.95f));
                if (i == cursor) ItemGui.Frame(r, Mathf.Max(1f, fs * 0.1f), new Color(0.8f, 0.7f, 1f, 1f));
                Color text = open ? Color.white : new Color(0.5f, 0.5f, 0.55f);
                string title = (i + 1) + ". " + d.Name + (open ? "（地下" + d.FloorCount + "階）" : "");
                Label(new Rect(r.x + fs * 0.6f, r.y + fs * 0.4f, r.width, fs * 1.6f), title, fs * 1.1f, text, TextAnchor.MiddleLeft);
                Label(new Rect(r.x, r.y + fs * 0.4f, r.width - fs * 0.6f, fs * 1.6f), "最速 " + KazGame.Records.ClearTimes.BestText(d.Id), fs * 0.9f, text, TextAnchor.MiddleRight);
                Label(new Rect(r.x + fs * 0.6f, r.y + fs * 2.1f, r.width, fs * 1.4f), open ? d.Description : d.UnlockText, fs * 0.9f, text, TextAnchor.MiddleLeft);
            }
            Label(new Rect(panel.x, panel.yMax - fs * 2.4f, panel.width, fs * 1.8f),
                "クリック / Enter: 出発　　Esc / 右クリック: 閉じる", fs * 0.85f, new Color(0.7f, 0.7f, 0.8f), TextAnchor.MiddleCenter);
        }

        void Label(Rect r, string text, float size, Color color, TextAnchor anchor)
        {
            style.fontSize = Mathf.RoundToInt(size);
            style.alignment = anchor;
            style.normal.textColor = color;
            GUI.Label(r, text, style);
        }
    }
}
