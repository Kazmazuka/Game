using System;
using UnityEngine;
using UnityEngine.InputSystem;
using KazGame.Dungeon;
using KazGame.Enemies;
using KazGame.Player;

namespace KazGame.Floors
{
    /// <summary>1周 = B1→B2→B3。ボス撃破→ポータル→次階層／脱出。シーン編集不要。</summary>
    public class FloorRunManager : MonoBehaviour
    {
        public const int FinalFloor = 3;

        public static int CurrentFloor { get; private set; } = 1;
        public static int ClearCount { get; private set; }

        /// <summary>セーブ復元用。</summary>
        public static void RestoreClearCount(int count) { ClearCount = Mathf.Max(0, count); }
        /// <summary>ダンジョン2（水没遺跡）のクリア回数。ダンジョン3の解放条件。</summary>
        public static int DrownedClearCount { get; private set; }
        public static void RestoreDrownedClearCount(int count) { DrownedClearCount = Mathf.Max(0, count); }
        public static bool IsFinalFloor => CurrentFloor >= KazGame.GameLoop.DungeonCatalog.Selected.FloorCount;
        /// <summary>GameLoopの起動差し戻し・死亡帰還では「探索を中断した」を出さない。</summary>
        public static bool SuppressNextInterruptToast;
        /// <summary>階層の値が変わった時（引数 = 新しい階層 1..3）。</summary>
        public static event Action<int> FloorChanged;
        /// <summary>脱出して1周クリアした時（引数 = クリア回数）。</summary>
        public static event Action<int> RunCleared;

        static FloorRunManager _instance;

        BossGolem _boss;
        FloorPortal _portal;
        FloorHud _hud;
        bool _bossDefeated;
        bool _interrupted;     // 死亡 or 拠点へ戻って1周が切れた
        bool _pendingPortal;   // ポータル経由の Regenerate 中
        bool _wasInDungeon;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _instance = null;
            CurrentFloor = 1;
            ClearCount = 0;
            DrownedClearCount = 0;
            SuppressNextInterruptToast = false;
            FloorChanged = null;
            RunCleared = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (_instance != null) return;
            var go = new GameObject("[FloorRunManager]");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<FloorRunManager>();
        }

        void Awake()
        {
            _hud = gameObject.AddComponent<FloorHud>();
            DungeonBootstrap.DungeonGenerated += OnDungeonGenerated;
            PlayerHealth.Died += OnPlayerDied;
            _wasInDungeon = DungeonBootstrap.IsDungeonActive;
        }

        void OnDestroy()
        {
            DungeonBootstrap.DungeonGenerated -= OnDungeonGenerated;
            PlayerHealth.Died -= OnPlayerDied;
            HookBoss(null);
            RemovePortal();
            if (_instance == this) _instance = null;
        }

        static void SetFloor(int floor)
        {
            if (CurrentFloor == floor) return;
            CurrentFloor = floor;
            FloorChanged?.Invoke(floor);
        }

        void OnDungeonGenerated()
        {
            bool viaPortal = _pendingPortal;
            _pendingPortal = false;
            _interrupted = false;
            _bossDefeated = false;
            RemovePortal();
            HookBoss(null); // 新しいボスは Update で掴み直す（購読順に依存しない）
            if (!viaPortal) SetFloor(1); // F7 など手動の再生成は新しい1周
        }

        void OnPlayerDied()
        {
            if (!DungeonBootstrap.IsDungeonActive) return;
            Interrupt();
        }

        void Interrupt()
        {
            _interrupted = true;
            RemovePortal();
            SetFloor(1);
        }

        void HookBoss(BossGolem boss)
        {
            // 破棄済みオブジェクトからも解除できるよう object 比較
            if ((object)_boss != null) _boss.Died -= OnBossDied;
            _boss = boss;
            if ((object)_boss != null) _boss.Died += OnBossDied;
        }

        void OnBossDied() => _bossDefeated = true;

        void Update()
        {
            bool inDungeon = DungeonBootstrap.IsDungeonActive;
            if (_wasInDungeon && !inDungeon)
            {
                Interrupt(); // F8 などで拠点へ戻った
                if (!SuppressNextInterruptToast) _hud.Toast("探索を中断した");
                SuppressNextInterruptToast = false;
            }
            _wasInDungeon = inDungeon;

            var current = BossBootstrap.CurrentBoss;
            if (current != null && current != _boss && !current.IsDead) HookBoss(current);
            if (_boss != null && _boss.IsDead) _bossDefeated = true;

            _hud.InDungeon = inDungeon;
            _hud.Prompt = null;
            if (!inDungeon || PlayerHealth.IsDead || _pendingPortal) return;

            var kb = Keyboard.current;
            if (kb != null && kb.f3Key.wasPressedThisFrame) _bossDefeated = true;

            if (_interrupted)
            {
                // ボス撃破後に1周が切れた階にはもう進む手段が無いので、B1を作り直す
                if (_bossDefeated) { Regenerate(false); return; }
                _interrupted = false; // ボス健在ならこのマップを B1 として続行
            }

            if (!_bossDefeated) return;
            if (_portal == null) SpawnPortal();
            UpdatePortal();
        }

        void SpawnPortal()
        {
            Vector3 boss = _boss != null ? _boss.transform.position : DungeonBootstrap.DeepestRoomCenter;
            _portal = FloorPortal.Create(DungeonBootstrap.DeepestRoomCenter, boss,
                DungeonBootstrap.PlayerTransform, IsFinalFloor);
            _hud.Toast(IsFinalFloor ? "ボス撃破！ 脱出ポータルが現れた" : "ボス撃破！ 下り階段が現れた");
        }

        void UpdatePortal()
        {
            var player = DungeonBootstrap.PlayerTransform;
            if (player == null || _portal == null) return;

            Vector3 d = player.position - _portal.transform.position;
            float flat = new Vector2(d.x, d.z).magnitude;
            if (flat > 4f) { if (_portal.IsArmed) _portal.SawPlayerOutside = true; return; }

            string dest = IsFinalFloor ? "拠点へ脱出" : $"地下{CurrentFloor + 1}階へ";
            if (!_portal.IsArmed) { _hud.Prompt = "ポータル起動中…"; return; }
            _hud.Prompt = $"歩いて入ると{dest}（戦利品を拾ってから）";

            if (flat > 0.9f) { _portal.SawPlayerOutside = true; return; }
            if (Mathf.Abs(d.y) > 3f) return;
            if (!_portal.SawPlayerOutside) { _hud.Prompt = "一度離れてから入り直す"; return; }

            if (IsFinalFloor) Escape();
            else Regenerate(true);
        }

        void Regenerate(bool descend)
        {
            RemovePortal();
            int seed = unchecked(Environment.TickCount * 397 ^ UnityEngine.Random.Range(1, int.MaxValue));
            if (seed == DungeonBootstrap.CurrentSeed) seed = unchecked(seed + 1);

            int previous = CurrentFloor;
            _pendingPortal = true;
            // 他の DungeonGenerated 購読者が新しい階層を読めるよう、先に更新する
            SetFloor(descend ? previous + 1 : 1);
            try { DungeonBootstrap.Regenerate(seed); }
            catch (Exception e)
            {
                Debug.LogException(e);
                _pendingPortal = false;
                SetFloor(previous);
                return;
            }
            _hud.Toast(descend ? $"地下{CurrentFloor}階へ降りた" : "地下1階からやり直し");
        }

        void Escape()
        {
            RemovePortal();
            DungeonBootstrap.ExitToTestRoom();
            _wasInDungeon = DungeonBootstrap.IsDungeonActive;
            if (_wasInDungeon) return; // 退出できなかった場合はポータルを出し直す

            _interrupted = true; // F8で古いマップに戻った場合は作り直す
            ClearCount++;
            if (KazGame.GameLoop.DungeonCatalog.SelectedId == 2) DrownedClearCount++;
            SetFloor(1);
            _hud.Toast("脱出成功！ 素材を持ち帰った");
            RunCleared?.Invoke(ClearCount);
        }

        void RemovePortal()
        {
            if (_portal != null) Destroy(_portal.gameObject);
            _portal = null;
        }
    }
}
