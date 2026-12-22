using System.Collections.Generic;
using KazGame.Difficulty;
using KazGame.Dungeon;
using KazGame.Floors;
using KazGame.Food;
using KazGame.Forge;
using KazGame.GameLoop;
using KazGame.UI;
using UnityEngine;

namespace KazGame.Achievements
{
    /// <summary>達成判定、解放トースト（右側中段）、キャンプの称号表示。</summary>
    public class AchievementTracker : MonoBehaviour
    {
        const float ToastSeconds = 4f;
        const int FrozenDungeonId = 4; // FrozenTheme が追加する「氷結の霊廟」

        readonly Queue<string> queue = new Queue<string>();
        string current;
        float left, poll;
        float startDelay = 1f; // SaveSystem の復元（Start）が済んでから判定する
        bool first = true;
        GUIStyle style;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create() { DontDestroyOnLoad(new GameObject("AchievementTracker").AddComponent<AchievementTracker>().gameObject); }

        void OnEnable() { FloorRunManager.RunCleared += OnRunCleared; }
        void OnDisable() { FloorRunManager.RunCleared -= OnRunCleared; }

        // 脱出の処理中に呼ばれるので、選択中ダンジョンはまだ今回のもの
        static void OnRunCleared(int clears)
        {
            if (DungeonCatalog.SelectedId == FrozenDungeonId) AchievementData.AddFrozenClear();
        }

        static bool MenuOpen
        {
            get
            {
                return InventoryUI.IsOpen || ForgeUI.IsOpen || FoodCraftPanel.IsOpen
                    || DungeonSelectMenu.IsOpen || DifficultyController.IsOpen;
            }
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (startDelay > 0f) { startDelay -= Mathf.Min(dt, 0.1f); return; }

            poll -= dt;
            if (poll <= 0f)
            {
                poll = 0.5f;
                List<Achievement> got = AchievementData.Evaluate();
                // 起動直後の分と、同時に多数解放した分はまとめる
                if (got.Count > 0 && (first || got.Count > 3)) queue.Enqueue("実績を " + got.Count + " 件解放しました\n実績ボードで確認できます");
                else foreach (Achievement a in got) queue.Enqueue("実績解除: " + a.Name + "\n称号「" + a.Title + "」を解放");
                first = false;
            }

            if (MenuOpen) return; // 隠れている間は時間を進めない
            if (current != null && (left -= dt) <= 0f) current = null;
            if (current == null && queue.Count > 0) { current = queue.Dequeue(); left = ToastSeconds; }
        }

        void OnGUI()
        {
            if (MenuOpen) return;
            float k = Mathf.Max(0.75f, Screen.height / 1080f);
            if (style == null) style = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };

            if (current != null)
            {
                var r = new Rect(Screen.width - 374f * k, Screen.height * 0.42f, 360f * k, 72f * k);
                Color old = GUI.color;
                GUI.color = new Color(0.08f, 0.06f, 0.02f, 0.85f);
                GUI.DrawTexture(r, Texture2D.whiteTexture);
                GUI.color = new Color(1f, 0.8f, 0.25f);
                GUI.DrawTexture(new Rect(r.x, r.y, 5f * k, r.height), Texture2D.whiteTexture);
                GUI.color = old;
                Draw(new Rect(r.x + 16f * k, r.y + 10f * k, r.width - 20f * k, r.height - 12f * k), current, 19f * k, Color.white);
            }

            string title = AchievementData.EquippedTitle;
            if (title != null && !DungeonBootstrap.IsDungeonActive)
                Draw(new Rect(14f, 16f + 90f * k, 420f * k, 28f * k), "称号: " + title, 17f * k, new Color(1f, 0.85f, 0.4f));
        }

        void Draw(Rect r, string text, float size, Color color)
        {
            style.fontSize = Mathf.RoundToInt(size);
            style.normal.textColor = Color.black;
            GUI.Label(new Rect(r.x + 2f, r.y + 2f, r.width, r.height), text, style);
            style.normal.textColor = color;
            GUI.Label(r, text, style);
        }
    }
}
