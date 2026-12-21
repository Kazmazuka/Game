using System.Collections.Generic;
using KazGame.Core;
using KazGame.Dungeon;
using KazGame.Player;
using UnityEngine;

namespace KazGame.Enemies
{
    /// <summary>
    /// ボス部屋の入場検知・入口の格子封鎖・登場演出・撃破後の開放。シーン編集不要。
    /// </summary>
    public sealed class BossArena : MonoBehaviour
    {
        const float EnterMargin = 1.0f;     // 部屋の縁からこれ以上内側に入ったら開始（格子に挟まらない距離）
        const float GateThickness = 0.5f;
        const float GateHeight = 6f;
        const float CloseTime = 0.3f;
        const float OpenTime = 1.0f;

        enum Phase { Waiting, Fighting, Cleared }

        static BossArena instance;

        sealed class Gate
        {
            public GameObject root;
            public Transform visual;
        }

        readonly List<Gate> gates = new List<Gate>();
        Phase phase;
        BossGolem boss;
        float closeT, openT = -1f;
        Material ironMat, stoneMat;
        GUIStyle style;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { instance = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoCreate()
        {
            if (instance != null) return;
            GameObject go = new GameObject("[BossArena]");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<BossArena>();
        }

        /// <summary>ボス部屋の情報がある（演出を使える）。</summary>
        public static bool CanControl { get { return instance != null && DungeonBootstrap.CurrentLayout != null; } }

        void OnEnable()
        {
            DungeonBootstrap.DungeonGenerated += ResetArena;
            PlayerHealth.Died += ResetArena;
        }

        void OnDisable()
        {
            DungeonBootstrap.DungeonGenerated -= ResetArena;
            PlayerHealth.Died -= ResetArena;
        }

        void OnDestroy()
        {
            ResetArena();
            if (ironMat != null) Destroy(ironMat);
            if (stoneMat != null) Destroy(stoneMat);
        }

        /// <summary>格子を消し、ボスを出現前の状態へ戻す。</summary>
        void ResetArena()
        {
            RemoveGates();
            phase = Phase.Waiting;
            if (boss != null)
            {
                boss.Died -= OnBossDied;
                if (!boss.IsDead) boss.HideForIntro();
                boss = null;
            }
        }

        static Rect RoomRect(DungeonLayout l)
        {
            DungeonRoom r = l.Rooms[l.DeepestRoomIndex];
            return new Rect(DungeonLayout.CellMinX(r.X), DungeonLayout.CellMinZ(r.Z),
                r.W * DungeonLayout.CellSize, r.H * DungeonLayout.CellSize);
        }

        static bool Inside(Rect rect, Vector3 p, float margin)
        {
            return p.x > rect.xMin + margin && p.x < rect.xMax - margin
                && p.z > rect.yMin + margin && p.z < rect.yMax - margin;
        }

        void Update()
        {
            if (openT >= 0f) UpdateOpening();

            DungeonLayout layout = DungeonBootstrap.CurrentLayout;
            if (!DungeonBootstrap.IsDungeonActive || layout == null)
            {
                if (phase != Phase.Waiting || gates.Count > 0) ResetArena();
                return;
            }

            Transform player = DungeonBootstrap.PlayerTransform;
            if (player == null) return;

            if (phase == Phase.Waiting)
            {
                BossGolem current = BossBootstrap.CurrentBoss;
                if (current == null || current.IsDead || !current.IsHidden || PlayerHealth.IsDead) return;
                if (!Inside(RoomRect(layout), player.position, EnterMargin)) return;

                boss = current;
                boss.Died += OnBossDied;
                phase = Phase.Fighting;
                CloseGates(layout);
                boss.PlayIntro();
            }
            else if (phase == Phase.Fighting)
            {
                // ボスがリセットされた／プレイヤーが部屋の外へ移動させられた場合は閉じ込めない
                if (boss == null || boss.IsHidden || !Inside(RoomRect(layout), player.position, -1f))
                {
                    ResetArena();
                    return;
                }
                if (closeT < 1f)
                {
                    closeT = Mathf.Min(1f, closeT + Time.deltaTime / CloseTime);
                    SetGateHeight(closeT);
                }
            }
        }

        void OnBossDied()
        {
            phase = Phase.Cleared;
            openT = 0f;
        }

        void UpdateOpening()
        {
            openT += Time.deltaTime / OpenTime;
            SetGateHeight(1f - Mathf.Clamp01(openT));
            if (openT >= 1f) RemoveGates();
        }

        void SetGateHeight(float k)
        {
            for (int i = 0; i < gates.Count; i++)
                if (gates[i].visual != null) gates[i].visual.localPosition = new Vector3(0f, -GateHeight * (1f - k), 0f);
        }

        void RemoveGates()
        {
            for (int i = 0; i < gates.Count; i++)
            {
                if (gates[i].root == null) continue;
                gates[i].root.SetActive(false); // コライダーは即座に無効化
                Destroy(gates[i].root);
            }
            gates.Clear();
            openT = -1f;
        }

        // ------------------------------------------------------------ 格子
        void CloseGates(DungeonLayout l)
        {
            RemoveGates();
            closeT = 0f;
            DungeonRoom r = l.Rooms[l.DeepestRoomIndex];
            BuildSide(l, r.X, r.W, r.Z - 1, true, DungeonLayout.CellMinZ(r.Z) - GateThickness * 0.5f);
            BuildSide(l, r.X, r.W, r.Z + r.H, true, DungeonLayout.CellMinZ(r.Z + r.H) + GateThickness * 0.5f);
            BuildSide(l, r.Z, r.H, r.X - 1, false, DungeonLayout.CellMinX(r.X) - GateThickness * 0.5f);
            BuildSide(l, r.Z, r.H, r.X + r.W, false, DungeonLayout.CellMinX(r.X + r.W) + GateThickness * 0.5f);
            SetGateHeight(0f);
            Physics.SyncTransforms();
        }

        /// <summary>部屋の1辺の外側セルを走査し、床が連続する所（入口）に格子を置く。</summary>
        void BuildSide(DungeonLayout l, int start, int count, int outside, bool alongX, float fixedPos)
        {
            int runStart = -1;
            for (int i = start; i <= start + count; i++)
            {
                bool floor = i < start + count && (alongX ? l.IsFloor(i, outside) : l.IsFloor(outside, i));
                if (floor && runStart < 0) runStart = i;
                if (floor || runStart < 0) continue;

                float a = alongX ? DungeonLayout.CellMinX(runStart) : DungeonLayout.CellMinZ(runStart);
                float b = alongX ? DungeonLayout.CellMinX(i) : DungeonLayout.CellMinZ(i);
                Vector3 pos = alongX ? new Vector3((a + b) * 0.5f, 0f, fixedPos) : new Vector3(fixedPos, 0f, (a + b) * 0.5f);
                gates.Add(BuildGate(pos, b - a, alongX));
                runStart = -1;
            }
        }

        Gate BuildGate(Vector3 pos, float width, bool alongX)
        {
            if (ironMat == null) ironMat = BossFx.NewMaterial(new Color(0.16f, 0.16f, 0.2f), Color.black);
            if (stoneMat == null) stoneMat = BossFx.NewMaterial(new Color(0.42f, 0.4f, 0.42f), Color.black);

            Gate g = new Gate();
            g.root = new GameObject("BossGate");
            g.root.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, alongX ? 0f : 90f, 0f));
            BoxCollider col = g.root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, GateHeight * 0.5f, 0f);
            col.size = new Vector3(width, GateHeight, GateThickness);

            g.visual = new GameObject("Bars").transform;
            g.visual.SetParent(g.root.transform, false);
            int bars = Mathf.Max(3, Mathf.RoundToInt(width / 0.5f));
            for (int i = 0; i < bars; i++)
            {
                float x = -width * 0.5f + (i + 0.5f) * width / bars;
                BossFx.CreateCube(g.visual, "Bar", new Vector3(x, GateHeight * 0.5f, 0f), new Vector3(0.14f, GateHeight, 0.14f), ironMat, false);
            }
            for (int i = 0; i < 4; i++)
                BossFx.CreateCube(g.visual, "Beam", new Vector3(0f, 0.5f + i * 1.6f, 0f), new Vector3(width, 0.25f, 0.28f), stoneMat, false);
            return g;
        }

        /// <summary>F6用: 入口から部屋へ少し入った位置。</summary>
        public static bool TryGetWarpPoint(out Vector3 point)
        {
            point = Vector3.zero;
            DungeonLayout l = DungeonBootstrap.CurrentLayout;
            if (l == null) return false;
            DungeonRoom r = l.Rooms[l.DeepestRoomIndex];
            Rect rect = RoomRect(l);
            for (int x = r.X; x < r.X + r.W; x++)
                for (int z = r.Z; z < r.Z + r.H; z++)
                {
                    bool door = (x == r.X && l.IsFloor(x - 1, z)) || (x == r.X + r.W - 1 && l.IsFloor(x + 1, z))
                        || (z == r.Z && l.IsFloor(x, z - 1)) || (z == r.Z + r.H - 1 && l.IsFloor(x, z + 1));
                    if (!door) continue;
                    Vector3 p = DungeonLayout.CellCenterWorld(x, z);
                    p.x = Mathf.Clamp(p.x, rect.xMin + 2f, rect.xMax - 2f);
                    p.z = Mathf.Clamp(p.z, rect.yMin + 2f, rect.yMax - 2f);
                    point = p + Vector3.up * 0.05f;
                    return true;
                }
            return false;
        }

        void OnGUI()
        {
            if (phase != Phase.Fighting || boss == null || !boss.IsIntroPlaying) return;
            if (style == null) style = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            float k = Mathf.Max(0.75f, Screen.height / 1080f);
            style.fontSize = Mathf.RoundToInt(64f * k);
            Rect r = new Rect(0f, Screen.height * 0.12f, Screen.width, 90f * k);
            style.normal.textColor = Color.black;
            GUI.Label(new Rect(r.x + 4f * k, r.y + 4f * k, r.width, r.height), BossGolem.BossName, style);
            style.normal.textColor = new Color(0.95f, 0.9f, 0.75f);
            GUI.Label(r, BossGolem.BossName, style);
        }
    }
}
