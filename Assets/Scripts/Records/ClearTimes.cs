using System.Collections.Generic;
using KazGame.Difficulty;
using KazGame.Dungeon;
using KazGame.Floors;
using KazGame.GameLoop;
using KazGame.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KazGame.Records
{
    /// <summary>出発ゲートから脱出までのタイム計測と、ダンジョン×難易度ごとの最速記録。</summary>
    public class ClearTimes : MonoBehaviour
    {
        const float ToastSeconds = 5f;

        // キー = ダンジョンId * 10 + 難易度、値 = ミリ秒
        static readonly Dictionary<int, int> best = new Dictionary<int, int>();
        static bool running;
        static float elapsed;
        static int dungeonId, floor;
        static DifficultyLevel difficulty;

        string toast;
        float toastUntil;
        GUIStyle style;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { best.Clear(); running = false; elapsed = 0f; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create() { DontDestroyOnLoad(new GameObject("ClearTimes").AddComponent<ClearTimes>().gameObject); }

        void OnEnable()
        {
            FloorRunManager.RunCleared += OnCleared;
            PlayerHealth.Died += Cancel;
            DungeonBootstrap.DungeonGenerated += OnGenerated;
        }

        void OnDisable()
        {
            FloorRunManager.RunCleared -= OnCleared;
            PlayerHealth.Died -= Cancel;
            DungeonBootstrap.DungeonGenerated -= OnGenerated;
        }

        /// <summary>出発ゲートからダンジョンに入った直後に呼ぶ。</summary>
        public static void Begin()
        {
            running = DungeonBootstrap.IsDungeonActive;
            elapsed = 0f;
            dungeonId = DungeonCatalog.SelectedId;
            difficulty = DifficultySettings.Current;
            floor = FloorRunManager.CurrentFloor;
        }

        static void Cancel() { running = false; }

        // 下り階段では、生成前に階が1つ増えている。それ以外の作り直し（F7など）は中断
        static void OnGenerated()
        {
            if (!running) return;
            if (FloorRunManager.CurrentFloor == floor + 1) floor++;
            else Cancel();
        }

        void Update()
        {
            if (!running) return;
            Keyboard kb = Keyboard.current;
            // F8で離脱、または F3（デバッグのボス撃破扱い）を使った回は記録しない
            if (!DungeonBootstrap.IsDungeonActive || (kb != null && kb.f3Key.wasPressedThisFrame)) { Cancel(); return; }
            // インベントリの一時停止中は数えない。1フレームの上限は、生成時の停止などを長く数えないため
            if (Time.timeScale > 0f) elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.25f);
        }

        void OnCleared(int clearCount)
        {
            if (!running) return;
            running = false;
            int ms = Mathf.Max(1, Mathf.RoundToInt(elapsed * 1000f));
            int key = Key(dungeonId, difficulty);
            int previous;
            bool record = !best.TryGetValue(key, out previous) || ms < previous;
            if (record) best[key] = ms;
            toast = "クリアタイム " + Format(ms) + (record ? "（最速更新！）" : "（最速 " + Format(previous) + "）");
            toastUntil = Time.unscaledTime + ToastSeconds;
        }

        static int Key(int id, DifficultyLevel level) { return id * 10 + (int)level; }

        static string Format(int ms) { int s = ms / 1000; return (s / 60) + ":" + (s % 60).ToString("00"); }

        /// <summary>現在の難易度での最速記録。未記録は "--:--"。</summary>
        public static string BestText(int id)
        {
            int ms;
            return best.TryGetValue(Key(id, DifficultySettings.Current), out ms) ? Format(ms) : "--:--";
        }

        // ---------------- セーブ連携（[キー, ミリ秒] の繰り返し） ----------------
        public static int[] Snapshot()
        {
            var keys = new List<int>(best.Keys);
            keys.Sort();
            var a = new int[keys.Count * 2];
            for (int i = 0; i < keys.Count; i++) { a[i * 2] = keys[i]; a[i * 2 + 1] = best[keys[i]]; }
            return a;
        }

        /// <summary>旧セーブでは null。</summary>
        public static void Restore(int[] a)
        {
            best.Clear();
            if (a == null) return;
            for (int i = 0; i + 1 < a.Length; i += 2)
                if (a[i + 1] > 0) best[a[i]] = a[i + 1];
        }

        void OnGUI()
        {
            if (toast == null || Time.unscaledTime >= toastUntil || DungeonSelectMenu.IsOpen) return;
            float k = Mathf.Max(0.75f, Screen.height / 1080f);
            if (style == null) style = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            style.fontSize = Mathf.RoundToInt(24f * k);
            var r = new Rect(0f, Screen.height * 0.37f, Screen.width, 40f * k);
            style.normal.textColor = Color.black;
            GUI.Label(new Rect(r.x + 2f, r.y + 2f, r.width, r.height), toast, style);
            style.normal.textColor = new Color(1f, 0.9f, 0.55f);
            GUI.Label(r, toast, style);
        }
    }
}
