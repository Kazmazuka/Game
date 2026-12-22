using System;
using System.Collections.Generic;
using KazGame.Difficulty;
using KazGame.Floors;
using KazGame.Items;
using UnityEngine;
using UnityEngine.InputSystem;
using DungeonBootstrap = KazGame.Dungeon.DungeonBootstrap;

namespace KazGame.Save
{
    /// <summary>PlayerPrefs + JSON の自動セーブ。変化の有無を約1秒ごとに比較して書き込む。</summary>
    public class SaveSystem : MonoBehaviour
    {
        const string Key = "KazGame.Save", BackupKey = "KazGame.Save.bak";
        const int Version = 1;
        const float Interval = 1f, DeleteHold = 3f;

        [Serializable]
        class SaveData
        {
            public int version;
            public List<SavedItem> items = new List<SavedItem>();
            public int equipped = -1, coins, clearCount, difficulty = 1;
            public int[] potions = new int[3];
            public int lavaClearCount;
            public System.Collections.Generic.List<SavedItem> storage = new System.Collections.Generic.List<SavedItem>(); // 旧セーブでは空
            public int[] quest; // 旧セーブでは null
            public int drownedClearCount; // Round 25 追加。旧セーブに無ければ 0
            public int[] bestTimes; // Round 40 追加。旧セーブでは null
            public int[] achCounters; public string[] achUnlocked; public string achTitle; // Round 38 追加
            public int[] codexKills, codexStars; // Round 32 追加。旧セーブでは null
        }

        [Serializable]
        class SavedItem
        {
            public string id, nameJa, nameEn, iconKind, materialTypeJa, materialTypeEn;
            public int kind, rarity, attack, durability, maxDurability, count;
            public float mpCostMult;
            public bool materialOnly;
            public List<string> spells, affixJa, affixEn, useKinds;
            public List<int> useCounts;
        }

        static SaveData loaded;
        static bool read;

        /// <summary>読み込めるセーブがあるか。</summary>
        public static bool HasSave { get { Read(); return loaded != null; } }

        static void Read()
        {
            if (read) return;
            read = true;
            string json = PlayerPrefs.GetString(Key, "");
            if (json.Length == 0) return;
            try
            {
                SaveData d = JsonUtility.FromJson<SaveData>(json);
                if (d != null && d.version == Version && d.items != null && d.items.TrueForAll(i => i != null && !string.IsNullOrEmpty(i.id)))
                    loaded = d;
            }
            catch (Exception ex) { Debug.LogWarning("[Save] 読み込み失敗: " + ex.Message); }
            // 読めないデータは上書き前に退避する
            if (loaded == null) PlayerPrefs.SetString(BackupKey, json);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { loaded = null; read = false; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create() { DontDestroyOnLoad(new GameObject("SaveSystem").AddComponent<SaveSystem>().gameObject); }

        string lastJson = "";
        string toast = "";
        float toastUntil, timer, held;
        bool ready, deleted, wasInDungeon;

        // Start は全ての AfterSceneLoad（各所の初期化）より後に呼ばれる
        void Start()
        {
            if (HasSave)
            {
                try { Apply(loaded); }
                catch (Exception ex) { Debug.LogWarning("[Save] 復元失敗: " + ex); Show("セーブの復元に失敗しました"); return; } // 上書きしない
            }
            ready = true;
        }

        static void Apply(SaveData d)
        {
            var list = new List<ItemData>();
            foreach (SavedItem s in d.items) list.Add(FromSaved(s));
            PlayerInventory.Instance.RestoreAll(list, d.equipped);
            KazGame.Dungeon.FrozenTheme.LavaClears = Mathf.Max(0, d.lavaClearCount);
            KazGame.Warehouse.StorageBox.Items.Clear();
            if (d.storage != null) foreach (SavedItem s in d.storage) KazGame.Warehouse.StorageBox.Items.Add(FromSaved(s));
            KazGame.Quests.QuestBoard.Restore(d.quest);
            KazGame.Codex.CodexData.Restore(d.codexKills, d.codexStars);
            LootPouch.Coins = Mathf.Max(0, d.coins);
            KazGame.Records.ClearTimes.Restore(d.bestTimes);
            KazGame.Achievements.AchievementData.Restore(d.achCounters, d.achUnlocked, d.achTitle, LootPouch.Coins);
            for (int i = 0; i < 3; i++) LootPouch.Potions[i] = d.potions != null && i < d.potions.Length ? Mathf.Max(0, d.potions[i]) : 0;
            FloorRunManager.RestoreClearCount(d.clearCount);
            FloorRunManager.RestoreDrownedClearCount(d.drownedClearCount);
            DifficultySettings.TrySet((DifficultyLevel)Mathf.Clamp(d.difficulty, 0, 2));
        }

        static SavedItem ToSaved(ItemData i)
        {
            return new SavedItem
            {
                id = i.Id, kind = (int)i.Kind, nameJa = i.NameJa, nameEn = i.NameEn, rarity = i.Rarity, iconKind = i.IconKind,
                attack = i.Attack, durability = i.Durability, maxDurability = i.MaxDurability, mpCostMult = i.MpCostMult,
                materialOnly = i.MaterialOnly, materialTypeJa = i.MaterialTypeJa, materialTypeEn = i.MaterialTypeEn, count = i.Count,
                spells = new List<string>(i.AttachedSpells), affixJa = new List<string>(i.AffixLinesJa), affixEn = new List<string>(i.AffixLinesEn),
                useKinds = new List<string>(i.Uses.Keys), useCounts = new List<int>(i.Uses.Values)
            };
        }

        static ItemData FromSaved(SavedItem s)
        {
            var i = new ItemData
            {
                Id = s.id, Kind = (ItemKind)s.kind, NameJa = s.nameJa, NameEn = s.nameEn, Rarity = Mathf.Clamp(s.rarity, 1, 5),
                IconKind = s.iconKind, Attack = s.attack, Durability = s.durability, MaxDurability = s.maxDurability,
                MpCostMult = s.mpCostMult, MaterialOnly = s.materialOnly, MaterialTypeJa = s.materialTypeJa,
                MaterialTypeEn = s.materialTypeEn, Count = s.count
            };
            if (s.spells != null) i.AttachedSpells.AddRange(s.spells);
            if (s.affixJa != null) i.AffixLinesJa.AddRange(s.affixJa);
            if (s.affixEn != null) i.AffixLinesEn.AddRange(s.affixEn);
            if (s.useKinds != null && s.useCounts != null)
                for (int n = 0; n < s.useKinds.Count && n < s.useCounts.Count; n++) i.Uses[s.useKinds[n]] = s.useCounts[n];
            return i;
        }

        static SaveSystem instance;
        void Awake() { instance = this; }

        /// <summary>キャンプで即時保存する（出発直前用）。</summary>
        public static void SaveNow() { if (instance != null) instance.Save(); }

        void Save()
        {
            // ダンジョン内は保存しない。終了すると入る直前のキャンプ状態から再開する
            if (DungeonBootstrap.IsDungeonActive) return;
            PlayerInventory inv = PlayerInventory.Instance;
            if (!ready || deleted || inv == null) return;
            var d = new SaveData { version = Version, coins = LootPouch.Coins, clearCount = FloorRunManager.ClearCount, difficulty = (int)DifficultySettings.Current,
                drownedClearCount = FloorRunManager.DrownedClearCount };
            for (int n = 0; n < inv.Items.Count; n++)
            {
                if (inv.IsEquipped(inv.Items[n])) d.equipped = n;
                d.items.Add(ToSaved(inv.Items[n]));
            }
            foreach (ItemData s in KazGame.Warehouse.StorageBox.Items) d.storage.Add(ToSaved(s));
            d.lavaClearCount = KazGame.Dungeon.FrozenTheme.LavaClears;
            for (int n = 0; n < 3; n++) d.potions[n] = LootPouch.Potions[n];
            d.quest = KazGame.Quests.QuestBoard.Snapshot();
            d.bestTimes = KazGame.Records.ClearTimes.Snapshot();
            d.achCounters = KazGame.Achievements.AchievementData.SnapshotCounters();
            d.achUnlocked = KazGame.Achievements.AchievementData.SnapshotUnlocked();
            d.achTitle = KazGame.Achievements.AchievementData.SnapshotTitle();
            d.codexKills = KazGame.Codex.CodexData.SnapshotKills();
            d.codexStars = KazGame.Codex.CodexData.SnapshotStars();
            string json = JsonUtility.ToJson(d);
            if (json == lastJson) return;
            PlayerPrefs.SetString(Key, json);
            PlayerPrefs.Save();
            lastJson = json;
        }

        void Update()
        {
            bool dungeon = DungeonBootstrap.IsDungeonActive;
            timer += Time.unscaledDeltaTime;
            if (timer >= Interval || (wasInDungeon && !dungeon)) { timer = 0f; Save(); }
            wasInDungeon = dungeon;

            Keyboard kb = Keyboard.current;
            held = !dungeon && !deleted && kb != null && kb.f12Key.isPressed ? held + Time.unscaledDeltaTime : 0f;
            if (held < DeleteHold) return;
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.DeleteKey(BackupKey);
            PlayerPrefs.Save();
            deleted = true; // このプレイ中は保存し直さない
            held = 0f;
            Show("セーブを削除しました。次回起動から最初になります");
        }

        void OnApplicationPause(bool paused) { if (paused) Save(); }
        void OnApplicationQuit() { Save(); }

        void Show(string text) { toast = text; toastUntil = Time.unscaledTime + 5f; }

        void OnGUI()
        {
            string text = held > 0f ? "F12を押し続けるとセーブ削除… " + (DeleteHold - held).ToString("0.0") : Time.unscaledTime < toastUntil ? toast : null;
            if (text == null) return;
            GUI.depth = -200;
            var style = new GUIStyle(GUI.skin.box) { fontSize = 20, alignment = TextAnchor.MiddleCenter };
            GUI.Box(new Rect(Screen.width * 0.5f - 270f, 80f, 540f, 40f), text, style);
        }
    }
}
