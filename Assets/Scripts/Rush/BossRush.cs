using System.Collections;
using KazGame.Core;
using KazGame.Difficulty;
using KazGame.Dungeon;
using KazGame.Enemies;
using KazGame.Floors;
using KazGame.GameLoop;
using KazGame.Items;
using KazGame.Magic;
using KazGame.Player;
using KazGame.UI;
using UnityEngine;

namespace KazGame.Rush
{
    public enum RushState { Off, Fighting, Resting, Cleared }

    /// <summary>
    /// ボスラッシュ。既存のダンジョン生成・ボス部屋・格子・出現演出をそのまま使い、
    /// 石→水没→溶岩→氷結の順に、ダンジョンを作り直してボス部屋の入口へ運ぶ。
    /// ClearCount・解放条件・クリア実績には触れない（脱出ポータルは消す）。
    /// </summary>
    public class BossRush : MonoBehaviour
    {
        public const float RestSeconds = 20f;
        public const int RewardCoins = 400;
        public static readonly int[] DungeonIds = { 1, 2, 3, 4 };
        public static readonly string[] BossNames = { "石の守護者", "水没の守護者", "溶岩の守護者", "氷結の守護者" };

        public static RushState State { get; private set; }
        public static bool Active { get { return State != RushState.Off; } }
        public static bool Unlocked { get { return FloorRunManager.ClearCount >= 1; } } // ダンジョン1クリア後

        static BossRush instance;
        int stage;
        float restUntil, bannerUntil, cleanup;
        BossGolem hooked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { State = RushState.Off; instance = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create() { instance = new GameObject("BossRush").AddComponent<BossRush>(); }

        public static bool TryStart()
        {
            if (instance == null || Active || !Unlocked || DungeonBootstrap.IsDungeonActive) return false;
            instance.stage = 0;
            KazGame.Quests.QuestBossRules.BossRushActive = true;
            instance.BeginStage();
            return true;
        }

        void BeginStage()
        {
            State = RushState.Fighting;
            hooked = null;
            DungeonCatalog.SelectedId = DungeonIds[stage];
            DifficultySettings.Refresh();
            DungeonBootstrap.Regenerate(Random.Range(1, int.MaxValue)); // 階層は1（ポータル経由ではない再生成）
            StartCoroutine(WarpToBossRoom());
        }

        IEnumerator WarpToBossRoom()
        {
            for (float t = 0f; t < 12f; t += 0.2f)
            {
                yield return new WaitForSeconds(0.2f);
                if (!Active) yield break;
                Vector3 p;
                BossGolem boss = BossBootstrap.CurrentBoss;
                if (boss != null && BossArena.TryGetWarpPoint(out p))
                {
                    PlayerHealth.TeleportPlayer(p);
                    hooked = boss;
                    boss.Died += OnBossDied;
                    yield break;
                }
            }
            Finish("ボスラッシュを開始できませんでした");
        }

        void OnBossDied()
        {
            if (State != RushState.Fighting) return;
            stage++;
            if (stage >= DungeonIds.Length)
            {
                State = RushState.Cleared;
                LootPouch.Coins += RewardCoins;
                KazGame.Achievements.AchievementData.AddCoins(RewardCoins);
                KazGame.Achievements.AchievementData.NotifyBossRushCleared();
                LootPouch.NotifyCoin(RewardCoins);
                bannerUntil = Time.time + 6f;
            }
            else
            {
                State = RushState.Resting;
                restUntil = Time.time + RestSeconds;
            }
        }

        void Finish(string toast)
        {
            if (hooked != null) hooked.Died -= OnBossDied;
            hooked = null;
            bool wasCleared = State == RushState.Cleared;
            State = RushState.Off;
            KazGame.Quests.QuestBossRules.BossRushActive = false;
            SelectionReset.LastId = 1;
            if (DungeonBootstrap.IsDungeonActive) DungeonBootstrap.ExitToTestRoom(); // 生きて出る＝素材は失わない
            if (!wasCleared) Debug.Log("[BossRush] " + toast);
        }

        void Update()
        {
            if (!Active) return;
            // 死亡などでダンジョン外へ戻った（GameLoopManager が拠点へ運ぶ）
            if (!DungeonBootstrap.IsDungeonActive) { Finish("中断"); return; }

            cleanup -= Time.deltaTime;
            if (cleanup <= 0f)
            {
                cleanup = 0.4f;
                foreach (EnemyBase e in FindObjectsByType<EnemyBase>()) Destroy(e.gameObject); // ボス以外の敵は出さない
                foreach (string n in new[] { "StairsPortal", "EscapePortal" })
                {
                    GameObject portal = GameObject.Find(n);
                    if (portal != null) Destroy(portal); // クリア実績を増やさないため、ポータルは使わせない
                }
            }

            if (State == RushState.Resting && Time.time >= restUntil) BeginStage();
            if (State == RushState.Cleared && Time.time >= bannerUntil) Finish("クリア");
        }

        void OnGUI()
        {
            if (!Active) return;
            GUI.depth = -50;
            var style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.Max(14, Screen.height / 30) };
            style.normal.textColor = Color.white;
            string text = State == RushState.Fighting ? "BOSS RUSH " + (stage + 1) + "/4　" + BossNames[stage]
                : State == RushState.Resting ? "撃破！ 休憩 " + Mathf.CeilToInt(restUntil - Time.time) + " 秒　次: " + BossNames[stage] + "（ポーション使用可）"
                : "BOSS RUSH CLEAR!　報酬 " + RewardCoins + " コイン";
            if (State == RushState.Cleared) style.normal.textColor = new Color(1f, 0.9f, 0.3f);
            var r = new Rect(0f, Screen.height * 0.08f, Screen.width, 40f);
            style.normal.textColor = Color.black; GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), text, style);
            style.normal.textColor = State == RushState.Cleared ? new Color(1f, 0.9f, 0.3f) : Color.white; GUI.Label(r, text, style);
        }
    }

    /// <summary>キャンプの入口（暗い石のアーチと赤い旗）。見て右クリックで開始確認。</summary>
    public class BossRushGate : MonoBehaviour
    {
        static readonly Vector3 Position = new Vector3(-9f, 0f, -11f);
        GameObject root;
        bool aiming;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create() { new GameObject("BossRushGate").AddComponent<BossRushGate>(); }

        void Start()
        {
            root = new GameObject("BossRushGateModel");
            root.transform.position = Position;
            Color stone = new Color(0.2f, 0.18f, 0.2f), red = new Color(0.65f, 0.08f, 0.08f), glow = new Color(0.9f, 0.25f, 0.1f);
            Box(stone, -1.2f, 1.5f, 0f, 0.5f, 3f, 0.6f); Box(stone, 1.2f, 1.5f, 0f, 0.5f, 3f, 0.6f);
            Box(stone, 0f, 3.2f, 0f, 3.1f, 0.55f, 0.6f);
            Box(red, -0.8f, 1.7f, -0.35f, 0.5f, 2.2f, 0.06f); Box(red, 0.8f, 1.7f, -0.35f, 0.5f, 2.2f, 0.06f);
            Box(glow, 0f, 3.6f, 0f, 0.4f, 0.4f, 0.4f);
        }

        void Box(Color c, float x, float y, float z, float sx, float sy, float sz)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(root.transform, false);
            g.transform.localPosition = new Vector3(x, y, z);
            g.transform.localScale = new Vector3(sx, sy, sz);
            g.GetComponent<Renderer>().sharedMaterial = new Material(ChestTextureData.GetWoodMaterial()) { mainTexture = null, color = c };
        }

        void Update()
        {
            if (root == null) return;
            bool dungeon = DungeonBootstrap.IsDungeonActive;
            if (root.activeSelf == dungeon) root.SetActive(!dungeon);
            Camera cam = Camera.main;
            KazGame.Forge.ForgeUI ui = FindAnyObjectByType<KazGame.Forge.ForgeUI>();
            if (ui != null && !KazGame.Forge.ForgeUI.IsOpen) ui.EndRush();
            aiming = false;
            if (dungeon || cam == null || ui == null || KazGame.Forge.ForgeUI.IsOpen || InventoryUI.IsOpen || !CursorLockController.IsLocked) return;
            Vector3 to = Position + Vector3.up * 1.6f - cam.transform.position;
            aiming = to.magnitude < 3.6f && Vector3.Angle(cam.transform.forward, to) < 35f;
            if (!aiming || !InteractClick.TapThisFrame || InteractClick.ConsumedThisFrame) return;
            InteractClick.Consume();
            ui.OpenRush();
        }

        void OnGUI()
        {
            if (!aiming || KazGame.Forge.ForgeUI.IsOpen) return;
            var style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 22 };
            GUI.Label(new Rect(Screen.width * 0.5f - 150f, Screen.height * 0.5f + 30f, 300f, 34f), "[右クリック] ボスラッシュ", style);
        }
    }
}
