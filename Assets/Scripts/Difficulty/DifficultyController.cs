using UnityEngine;
using UnityEngine.InputSystem;
using KazGame.Core;
using KazGame.Dungeon;
using KazGame.Floors;
using KazGame.Food;
using KazGame.Forge;
using KazGame.GameLoop;
using KazGame.Magic;
using KazGame.Player;
using KazGame.UI;

namespace KazGame.Difficulty
{
    /// <summary>難易度のHUD表示と切替メニュー（Kキー）。シーン編集不要。</summary>
    public sealed class DifficultyController : MonoBehaviour
    {
        /// <summary>他UIからの参照用。</summary>
        public static bool IsOpen { get; private set; }

        CursorLockController lockController;
        bool reenablePending;
        int cursor;
        int openedFrame;
        string toast;
        float toastUntil;
        GUIStyle style;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { IsOpen = false; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (FindAnyObjectByType<DifficultyController>() != null) return;
            var go = new GameObject("[Difficulty]");
            DontDestroyOnLoad(go);
            go.AddComponent<DifficultyController>();
        }

        void Awake() { FloorRunManager.FloorChanged += OnFloorChanged; }

        void OnDestroy()
        {
            FloorRunManager.FloorChanged -= OnFloorChanged;
            if (IsOpen) Close();
            if (lockController != null) lockController.enabled = true;
        }

        void OnFloorChanged(int floor) { DifficultySettings.Refresh(); }

        void Update()
        {
            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;

            if (!IsOpen)
            {
                if (kb == null || !kb.kKey.wasPressedThisFrame || !CanOpen()) return;
                if (DungeonBootstrap.IsDungeonActive) Toast("探索中は難易度を変更できない（キャンプで変更）");
                else Open();
                return;
            }

            if (DungeonBootstrap.IsDungeonActive || PlayerHealth.IsDead) { Close(); return; }
            if (Time.frameCount == openedFrame) return;

            if (kb != null)
            {
                if (kb.kKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame) { Close(); return; }
                if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) cursor = (cursor + 2) % 3;
                if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) cursor = (cursor + 1) % 3;
                if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) { Choose(cursor); return; }
            }
            if (mouse == null) return;
            if (mouse.rightButton.wasPressedThisFrame) { Close(); return; }
            if (mouse.leftButton.wasPressedThisFrame)
            {
                Vector2 p = MousePosition(mouse);
                for (int i = 0; i < 3; i++)
                    if (RowRect(i).Contains(p)) { Choose(i); return; }
            }
        }

        static bool CanOpen()
        {
            return CursorLockController.IsLocked && !PlayerHealth.IsDead
                && !InventoryUI.IsOpen && !ForgeUI.IsOpen && !FoodCraftPanel.IsOpen
                && !SpellWheel.IsOpen && !DungeonSelectMenu.IsOpen;
        }

        void Open()
        {
            IsOpen = true;
            openedFrame = Time.frameCount;
            cursor = (int)DifficultySettings.Current;
            // DungeonSelectMenu と同じく、開いている間は CursorLockController を止める
            if (!reenablePending)
            {
                lockController = FindAnyObjectByType<CursorLockController>();
                if (lockController != null && lockController.enabled) lockController.enabled = false;
                else lockController = null;
            }
            reenablePending = false;
            CursorLockController.Unlock();
        }

        void Close()
        {
            IsOpen = false;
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

        void Choose(int index)
        {
            if (DifficultySettings.TrySet((DifficultyLevel)index))
                Toast("難易度: " + DifficultySettings.CurrentName);
            Close();
        }

        void Toast(string message) { toast = message; toastUntil = Time.unscaledTime + 2.8f; }

        static Vector2 MousePosition(Mouse mouse)
        {
            Vector2 p = mouse.position.ReadValue();
            return new Vector2(p.x, Screen.height - p.y);
        }

        static Rect PanelRect()
        {
            float fs = ItemGui.FontSize;
            float w = Mathf.Min(Screen.width * 0.9f, fs * 24f);
            float h = fs * 14f;
            return new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
        }

        static Rect RowRect(int i)
        {
            float fs = ItemGui.FontSize;
            Rect p = PanelRect();
            return new Rect(p.x + fs, p.y + fs * (3.3f + 2.7f * i), p.width - fs * 2f, fs * 2.4f);
        }

        void OnGUI()
        {
            if (InventoryUI.IsOpen || ForgeUI.IsOpen || DungeonSelectMenu.IsOpen) return;
            if (style == null) style = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, wordWrap = false };
            float k = Mathf.Max(0.75f, Screen.height / 1080f);

            GUI.depth = IsOpen ? -900 : 0;
            // 左上: 階層表示(FloorHud)と目的表示(GameLoopManager)の下
            string label = "難易度: " + DifficultySettings.CurrentName
                + (DungeonBootstrap.IsDungeonActive ? "" : "　[K] 変更");
            Label(new Rect(14f, 16f + 92f * k, 420f * k, 26f * k), label, 16f * k, Color.white, TextAnchor.UpperLeft);

            if (Time.unscaledTime < toastUntil)
                Label(new Rect(0f, Screen.height * 0.38f, Screen.width, 44f * k), toast, 26f * k, Color.white, TextAnchor.MiddleCenter);

            if (!IsOpen) return;
            float fs = ItemGui.FontSize;
            Rect panel = PanelRect();
            ItemGui.Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0f, 0f, 0f, 0.6f));
            ItemGui.Fill(panel, new Color(0.08f, 0.07f, 0.13f, 0.97f));
            ItemGui.Frame(panel, Mathf.Max(2f, fs * 0.12f), new Color(0.55f, 0.3f, 0.9f, 1f));
            Label(new Rect(panel.x, panel.y + fs * 0.7f, panel.width, fs * 2f), "難易度を選ぶ", fs * 1.3f, Color.white, TextAnchor.MiddleCenter);
            for (int i = 0; i < 3; i++)
            {
                Rect r = RowRect(i);
                ItemGui.Fill(r, i == cursor ? new Color(0.35f, 0.25f, 0.65f, 0.95f) : new Color(0.2f, 0.17f, 0.35f, 0.95f));
                var level = (DifficultyLevel)i;
                string name = DifficultySettings.NameOf(level) + (level == DifficultySettings.Current ? "（選択中）" : "");
                Label(r, name, fs * 1.1f, Color.white, TextAnchor.MiddleCenter);
            }
            Label(new Rect(panel.x, panel.yMax - fs * 2.2f, panel.width, fs * 1.6f),
                "クリック / Enter: 決定　K / Esc / 右クリック: 閉じる", fs * 0.8f, new Color(0.7f, 0.7f, 0.8f), TextAnchor.MiddleCenter);
        }

        void Label(Rect r, string text, float size, Color color, TextAnchor anchor)
        {
            style.fontSize = Mathf.RoundToInt(size);
            style.alignment = anchor;
            style.normal.textColor = Color.black;
            GUI.Label(new Rect(r.x + 2f, r.y + 2f, r.width, r.height), text, style);
            style.normal.textColor = color;
            GUI.Label(r, text, style);
        }
    }
}
