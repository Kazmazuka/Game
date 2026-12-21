using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using KazGame.Enemies;

namespace KazGame.Dungeon
{
    /// <summary>
    /// ダンジョンの自動生成・テスト部屋との切替・デバッグ表示を担当する。
    /// シーン編集不要。AfterSceneLoad で自動的に GameObject "DungeonBootstrap" を作る。
    ///
    /// F7: 新しいシードでダンジョン再生成（ダンジョンへ移動）
    /// F8: テスト部屋 ⇔ ダンジョン切替
    /// </summary>
    public sealed class DungeonBootstrap : MonoBehaviour
    {
        const string TestRoomName = "TestRoom";
        const string BrickPanelsName = "BrickWallPanels";
        const string PlayerName = "Player";

        static DungeonBootstrap s_instance;
        static readonly List<Vector3> s_roomCenters = new List<Vector3>();
        static readonly List<Vector3> s_chestPositions = new List<Vector3>();

        // ---------------- 後続ラウンド向けの公開情報 ----------------

        public static bool IsDungeonActive { get; private set; }
        /// <summary>現在のレイアウト（ボス部屋の封鎖などで参照）。</summary>
        public static DungeonLayout CurrentLayout { get; private set; }
        public static int CurrentSeed { get; private set; }
        public static int RoomCount { get { return s_roomCenters.Count; } }
        public static int StartRoomIndex { get; private set; }
        public static int DeepestRoomIndex { get; private set; }
        /// <summary>開始部屋の中心（ワールド座標、y=0 は床上面）。</summary>
        public static Vector3 StartRoomCenter { get; private set; }
        /// <summary>開始部屋から通路距離で最も遠い部屋の中心（ボス配置用）。</summary>
        public static Vector3 DeepestRoomCenter { get; private set; }
        public static IReadOnlyList<Vector3> RoomCenters { get { return s_roomCenters; } }
        public static IReadOnlyList<Vector3> ChestPositions { get { return s_chestPositions; } }

        /// <summary>最初の生成に使うシードを固定したい場合、生成前に設定する。未設定ならランダム。</summary>
        public static int? RequestedInitialSeed;

        /// <summary>ダンジョンの生成（とプレイヤー移動）が終わるたびに呼ばれる。</summary>
        public static event System.Action DungeonGenerated;

        public static Transform PlayerTransform
        {
            get { return s_instance != null ? s_instance.FindPlayer() : null; }
        }

        /// <summary>指定シードで再生成してダンジョンへ移動する（同じシード＝同じダンジョン）。</summary>
        public static void Regenerate(int seed)
        {
            if (s_instance != null && s_instance._initialized) s_instance.GenerateAndEnter(seed);
            else RequestedInitialSeed = seed;
        }

        // 脱出ポータルで拠点へ戻った後、次の入場では古いダンジョンに戻らず新シードで作り直す
        static bool _regenerateOnNextEnter;

        /// <summary>拠点（テスト部屋）へ脱出する。次のF8入場は新しいダンジョンになる。</summary>
        public static void ExitToTestRoom()
        {
            if (s_instance == null || !IsDungeonActive) return;
            _regenerateOnNextEnter = true;
            s_instance.EnterTestRoom();
        }

        // ---------------- 自動生成 ----------------

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_instance = null;
            s_roomCenters.Clear();
            s_chestPositions.Clear();
            IsDungeonActive = false;
            CurrentLayout = null;
            CurrentSeed = 0;
            StartRoomIndex = 0;
            DeepestRoomIndex = 0;
            StartRoomCenter = Vector3.zero;
            DeepestRoomCenter = Vector3.zero;
            DungeonGenerated = null;
            _regenerateOnNextEnter = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoCreate()
        {
            if (s_instance != null) return;
            GameObject go = new GameObject("DungeonBootstrap");
            s_instance = go.AddComponent<DungeonBootstrap>();
            go.AddComponent<ChestInteractor>();
        }

        // ---------------- インスタンス ----------------

        bool _initialized;
        GameObject _testRoom;
        GameObject _brickPanels;
        GameObject _dungeonRoot;
        DungeonBuildResult _build;
        Transform _player;
        Vector3 _testPlayerStart;
        bool _hasTestPlayerStart;
        readonly Dictionary<int, Vector3> _slimeOrigins = new Dictionary<int, Vector3>();
        float _recheckTimer;
        float _recheckAcc;
        GUIStyle _hudStyle;

        void Awake()
        {
            if (s_instance != null && s_instance != this)
            {
                Destroy(gameObject);
                return;
            }
            s_instance = this;
        }

        void Start()
        {
            if (s_instance == this) StartCoroutine(InitRoutine());
        }

        void OnDestroy()
        {
            if (s_instance == this)
            {
                s_instance = null;
                IsDungeonActive = false;
            }
        }

        IEnumerator InitRoutine()
        {
            // 他クラスの AfterSceneLoad 初期化（スライム・レンガパネル）が終わるのを2フレーム待つ
            yield return null;
            yield return null;

            CacheTestObjects();
            Transform p = FindPlayer();
            if (p != null)
            {
                _testPlayerStart = new Vector3(p.position.x, 0f, p.position.z);
                _hasTestPlayerStart = true;
            }

            int seed = ResolveInitialSeed();
            _initialized = true;
            GenerateAndEnter(seed);

            // 生成が遅れて作られる可能性に備え、最初の数秒だけテスト部屋を隠し直す
            _recheckTimer = 5f;
        }

        void Update()
        {
            if (!_initialized) return;

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.f7Key.wasPressedThisFrame) GenerateAndEnter(NewRandomSeed());
                else if (kb.f8Key.wasPressedThisFrame) ToggleMode();
            }

            if (_recheckTimer > 0f)
            {
                _recheckTimer -= Time.unscaledDeltaTime;
                _recheckAcc += Time.unscaledDeltaTime;
                if (_recheckAcc >= 0.5f)
                {
                    _recheckAcc = 0f;
                    if (IsDungeonActive) HideTestObjects();
                }
            }
        }

        // ---------------- モード切替 ----------------

        void ToggleMode()
        {
            if (IsDungeonActive) EnterTestRoom();
            else EnterDungeon();
        }

        void GenerateAndEnter(int seed)
        {
            CacheTestObjects();
            if (!IsDungeonActive) RecordSlimeOrigins();

            RebuildDungeon(seed);
            ApplyDungeonMode();

            System.Action handler = DungeonGenerated;
            if (handler != null) handler();
        }

        void EnterDungeon()
        {
            if (_regenerateOnNextEnter)
            {
                _regenerateOnNextEnter = false;
                GenerateAndEnter(NewRandomSeed());
                return;
            }
            if (_dungeonRoot == null)
            {
                GenerateAndEnter(NewRandomSeed());
                return;
            }
            CacheTestObjects();
            RecordSlimeOrigins();
            ApplyDungeonMode();
        }

        void ApplyDungeonMode()
        {
            HideTestObjects();
            if (_dungeonRoot != null) _dungeonRoot.SetActive(true);
            IsDungeonActive = true;

            TeleportPlayer(StartRoomCenter);
            PlaceSlimesInDungeon();
        }

        void EnterTestRoom()
        {
            if (_dungeonRoot != null) _dungeonRoot.SetActive(false);
            IsDungeonActive = false;

            if (_testRoom != null) _testRoom.SetActive(true);
            if (_brickPanels != null) _brickPanels.SetActive(true);

            if (_hasTestPlayerStart) TeleportPlayer(_testPlayerStart);
            RestoreSlimesToTestRoom();
        }

        // ---------------- テスト部屋の退避 ----------------

        void CacheTestObjects()
        {
            if (_testRoom == null) _testRoom = GameObject.Find(TestRoomName);
            if (_brickPanels == null) _brickPanels = GameObject.Find(BrickPanelsName);
        }

        void HideTestObjects()
        {
            CacheTestObjects();
            // 破棄せず SetActive(false) で保持する
            if (_testRoom != null && _testRoom.activeSelf) _testRoom.SetActive(false);
            if (_brickPanels != null && _brickPanels.activeSelf) _brickPanels.SetActive(false);
        }

        // ---------------- 生成 ----------------

        void RebuildDungeon(int seed)
        {
            DestroyCurrentDungeon();

            CurrentSeed = seed;
            DungeonLayout layout = DungeonLayout.Generate(seed);
            CurrentLayout = layout;
            _build = DungeonBuilder.Build(layout);
            _dungeonRoot = _build.Root;

            s_roomCenters.Clear();
            for (int i = 0; i < layout.Rooms.Count; i++) s_roomCenters.Add(layout.RoomCenterWorld(i));
            StartRoomIndex = layout.StartRoomIndex;
            DeepestRoomIndex = layout.DeepestRoomIndex;
            StartRoomCenter = s_roomCenters[StartRoomIndex];
            DeepestRoomCenter = s_roomCenters[DeepestRoomIndex];

            s_chestPositions.Clear();
            for (int i = 0; i < layout.Chests.Count; i++)
            {
                ChestSpot spot = layout.Chests[i];
                int contentSeed = unchecked(seed * 31 + i * 7919 + 17);
                TreasureChest.Create(_dungeonRoot.transform, spot.Position, spot.YawDegrees, contentSeed);
                s_chestPositions.Add(spot.Position);
            }
        }

        void DestroyCurrentDungeon()
        {
            if (_dungeonRoot != null) DestroyImmediate(_dungeonRoot);
            _dungeonRoot = null;

            if (_build != null)
            {
                for (int i = 0; i < _build.Owned.Count; i++)
                {
                    Object o = _build.Owned[i];
                    if (o != null) Destroy(o);
                }
                _build = null;
            }
        }

        // ---------------- シード ----------------

        int ResolveInitialSeed()
        {
            if (RequestedInitialSeed.HasValue) return RequestedInitialSeed.Value;

            // 起動引数: -dungeonSeed 12345
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                int v;
                if (args[i] == "-dungeonSeed" && int.TryParse(args[i + 1], out v)) return v;
            }
            return NewRandomSeed();
        }

        static int NewRandomSeed()
        {
            int mix = unchecked(System.Environment.TickCount * 397) ^ (int)(Time.realtimeSinceStartup * 1000f);
            return new System.Random(mix).Next(1, 1000000);
        }

        // ---------------- プレイヤー ----------------

        Transform FindPlayer()
        {
            if (_player != null) return _player;
            GameObject go = GameObject.Find(PlayerName);
            if (go != null) _player = go.transform;
            else if (Camera.main != null) _player = Camera.main.transform.root;
            return _player;
        }

        /// <summary>groundPos(床の高さ)に足が着く位置へ、CharacterControllerを一時無効化して移動する。</summary>
        void TeleportPlayer(Vector3 groundPos)
        {
            Transform p = FindPlayer();
            if (p == null) return;

            CharacterController cc = p.GetComponent<CharacterController>();
            Vector3 pos = groundPos;
            if (cc != null)
            {
                float feetOffset = (cc.center.y - cc.height * 0.5f) * p.lossyScale.y;
                pos.y = groundPos.y - feetOffset + 0.05f;
            }
            else
            {
                pos.y = groundPos.y + 1f;
            }

            bool wasEnabled = cc != null && cc.enabled;
            if (wasEnabled) cc.enabled = false;
            p.position = pos;
            Physics.SyncTransforms();
            if (wasEnabled) cc.enabled = true;
        }

        // ---------------- スライム ----------------

        void RecordSlimeOrigins()
        {
            EnemySlime[] slimes = FindObjectsByType<EnemySlime>();
            for (int i = 0; i < slimes.Length; i++)
            {
                int id = slimes[i].GetEntityId().GetHashCode();
                if (!_slimeOrigins.ContainsKey(id)) _slimeOrigins[id] = slimes[i].transform.position;
            }
        }

        void PlaceSlimesInDungeon()
        {
            EnemySlime[] slimes = FindObjectsByType<EnemySlime>();
            if (slimes.Length == 0 || s_roomCenters.Count < 2) return;

            // 生成順（InstanceID順）に固定して、同じシードなら同じ配置にする
            System.Array.Sort(slimes, (a, b) => a.GetEntityId().GetHashCode().CompareTo(b.GetEntityId().GetHashCode()));

            List<int> rooms = new List<int>();
            for (int i = 0; i < s_roomCenters.Count; i++)
                if (i != StartRoomIndex) rooms.Add(i);

            System.Random rng = new System.Random(CurrentSeed ^ 0x2F6B1D);
            for (int i = rooms.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                int t = rooms[i]; rooms[i] = rooms[j]; rooms[j] = t;
            }

            for (int i = 0; i < slimes.Length; i++)
            {
                Vector3 center = s_roomCenters[rooms[i % rooms.Count]];
                double ang = rng.NextDouble() * System.Math.PI * 2.0;
                float r = (float)(rng.NextDouble() * 1.5);
                Vector3 pos = center + new Vector3((float)System.Math.Cos(ang) * r, 0f, (float)System.Math.Sin(ang) * r);

                Vector3 origin;
                float y = _slimeOrigins.TryGetValue(slimes[i].GetEntityId().GetHashCode(), out origin)
                    ? origin.y
                    : Mathf.Max(0f, slimes[i].transform.position.y);
                pos.y = y;
                MoveObject(slimes[i].gameObject, pos);
            }
        }

        void RestoreSlimesToTestRoom()
        {
            EnemySlime[] slimes = FindObjectsByType<EnemySlime>();
            int extra = 0;
            for (int i = 0; i < slimes.Length; i++)
            {
                Vector3 origin;
                if (_slimeOrigins.TryGetValue(slimes[i].GetEntityId().GetHashCode(), out origin))
                {
                    MoveObject(slimes[i].gameObject, origin);
                }
                else
                {
                    // 元の位置が不明なスライム（ダンジョン中に追加されたもの）はテスト部屋の開始地点付近へ
                    Vector3 basePos = _hasTestPlayerStart ? _testPlayerStart : Vector3.zero;
                    float a = extra * 2.1f;
                    extra++;
                    MoveObject(slimes[i].gameObject,
                        new Vector3(basePos.x + Mathf.Cos(a) * 5f, Mathf.Max(0f, slimes[i].transform.position.y), basePos.z + Mathf.Sin(a) * 5f));
                }
            }
        }

        static void MoveObject(GameObject go, Vector3 pos)
        {
            CharacterController cc = go.GetComponent<CharacterController>();
            bool ccWasEnabled = cc != null && cc.enabled;
            if (ccWasEnabled) cc.enabled = false;

            go.transform.position = pos;

            Rigidbody rb = go.GetComponent<Rigidbody>();
            if (rb != null && !rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }

            if (ccWasEnabled) cc.enabled = true;
        }

        // ---------------- デバッグ表示 ----------------

        void OnGUI()
        {
            if (!_initialized) return;

            if (_hudStyle == null)
            {
                _hudStyle = new GUIStyle(GUI.skin.label);
                _hudStyle.fontSize = 12;
                _hudStyle.alignment = TextAnchor.UpperRight;
            }

            string line1 = IsDungeonActive
                ? "DUNGEON  seed " + CurrentSeed + "  rooms " + RoomCount
                : "TEST ROOM  (dungeon seed " + CurrentSeed + ", rooms " + RoomCount + ")";
            string text = line1 + "\nF7 regenerate   F8 toggle";

            Rect r = new Rect(Screen.width - 308f, 6f, 300f, 36f);
            Rect shadow = new Rect(r.x + 1f, r.y + 1f, r.width, r.height);
            _hudStyle.normal.textColor = new Color(0f, 0f, 0f, 0.8f);
            GUI.Label(shadow, text, _hudStyle);
            _hudStyle.normal.textColor = new Color(1f, 1f, 1f, 0.85f);
            GUI.Label(r, text, _hudStyle);
        }
    }
}
