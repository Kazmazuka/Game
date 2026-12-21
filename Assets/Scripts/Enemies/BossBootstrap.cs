// =============================================================================
//  BossBootstrap.cs  (Round 7 / 新規ファイル)
//  - DungeonBootstrap.DungeonGenerated のたびに旧ボスを消し、DeepestRoomCenter に新ボスを配置
//  - ダンジョン非アクティブ（テスト部屋）ではボスを出さない／消す
//  - F6 : プレイヤーを最深部（ボス部屋）へワープ（Input System / Keyboard.current）
//  RuntimeInitializeOnLoadMethod で自動生成。シーン編集不要。
// =============================================================================
using UnityEngine;
using UnityEngine.InputSystem;
using KazGame.Dungeon;
using KazGame.Player;

namespace KazGame.Enemies
{
    public class BossBootstrap : MonoBehaviour
    {
        const float SpawnDelay = 0.3f;          // 生成直後は物理(コライダー)が同期されていない可能性があるので少し待つ
        const float MinBossDistanceFromStart = 8f;

        static BossBootstrap instance;

        BossGolem boss;
        bool defeatedThisDungeon;
        bool spawnPending;
        float spawnAt;
        float nextHudCheck;

        public static BossGolem CurrentBoss { get { return instance != null ? instance.boss : null; } }

        // ------------------------------------------------------------ 自動生成
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            instance = null;
            BossFx.ResetStatics();
            BossGolem.ResetStatics();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoCreate()
        {
            if (instance != null) return;
            GameObject go = new GameObject("[BossBootstrap]");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<BossBootstrap>();
        }

        // ------------------------------------------------------------ ライフサイクル
        void OnEnable()
        {
            DungeonBootstrap.DungeonGenerated += OnDungeonGenerated;
        }

        void OnDisable()
        {
            DungeonBootstrap.DungeonGenerated -= OnDungeonGenerated;
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        void Start()
        {
            // 既にダンジョンが生成済みなら（イベントを取り逃した場合）ここで拾う
            if (DungeonBootstrap.IsDungeonActive && boss == null && !defeatedThisDungeon)
                ScheduleSpawn();
        }

        void OnDungeonGenerated()
        {
            // 再生成: 古いボスを消し、撃破フラグをリセットして新ボスを予約
            DespawnBoss();
            defeatedThisDungeon = false;
            ScheduleSpawn();
        }

        void ScheduleSpawn()
        {
            spawnPending = true;
            spawnAt = Time.time + SpawnDelay;
        }

        void Update()
        {
            BossFx.TickOnce();

            bool active = DungeonBootstrap.IsDungeonActive;
            if (!active)
            {
                // テスト部屋ではボスを出さない
                spawnPending = false;
                if (boss != null) DespawnBoss();
            }
            else
            {
                if (boss == null && !defeatedThisDungeon && !spawnPending) ScheduleSpawn();   // テスト部屋から戻った場合など
                if (spawnPending && Time.time >= spawnAt)
                {
                    spawnPending = false;
                    SpawnBoss();
                }
            }

            // HPバー等のUIが無ければ復活させる（シーン再読込でPlayerが破棄された場合の保険）
            if (Time.unscaledTime >= nextHudCheck)
            {
                nextHudCheck = Time.unscaledTime + 1f;
                PlayerHealth.EnsureExists();
            }

            Keyboard kb = Keyboard.current;
            if (kb != null && kb.f6Key.wasPressedThisFrame) WarpToBossRoom();
        }

        // ------------------------------------------------------------ ボスの出し入れ
        void SpawnBoss()
        {
            if (boss != null) return;
            if (!DungeonBootstrap.IsDungeonActive) return;

            var rooms = DungeonBootstrap.RoomCenters;
            if (rooms == null || rooms.Count == 0)
            {
                Debug.LogWarning("[BossBootstrap] RoomCenters が空のためボスを配置しません。");
                return;
            }

            Vector3 deepest = DungeonBootstrap.DeepestRoomCenter;
            Vector3 start = DungeonBootstrap.StartRoomCenter;
            Vector3 flat = deepest - start;
            flat.y = 0f;
            if (flat.magnitude < MinBossDistanceFromStart)
            {
                Debug.LogWarning("[BossBootstrap] 最深部が開始部屋に近すぎるためボスを配置しません（部屋が1つ等）。");
                return;
            }

            boss = BossGolem.Spawn(deepest);
            boss.Died += OnBossDied;
            if (BossArena.CanControl) boss.HideForIntro(); // 入場するまで出現させない
            Debug.Log("[BossBootstrap] ボス「" + BossGolem.BossName + "」を配置: " + boss.transform.position);
        }

        void DespawnBoss()
        {
            if (boss != null)
            {
                boss.Died -= OnBossDied;
                Destroy(boss.gameObject);
                boss = null;
            }
        }

        void OnBossDied()
        {
            defeatedThisDungeon = true;   // 撃破後は、同じダンジョン内では再出現させない
        }

        // ------------------------------------------------------------ F6: ボス部屋へワープ
        void WarpToBossRoom()
        {
            if (!DungeonBootstrap.IsDungeonActive)
            {
                Debug.Log("[BossBootstrap] F6: ダンジョンが非アクティブ（テスト部屋）なのでワープしません。");
                return;
            }

            Vector3 doorPoint;
            if (BossArena.TryGetWarpPoint(out doorPoint))
            {
                PlayerHealth.TeleportPlayer(doorPoint);
                return;
            }

            Vector3 c = DungeonBootstrap.DeepestRoomCenter;
            Vector3 toStart = DungeonBootstrap.StartRoomCenter - c;
            toStart.y = 0f;
            Vector3 baseDir = toStart.sqrMagnitude > 0.01f ? toStart.normalized : Vector3.forward;

            // 8方向のうち、壁までの空きが大きく、入口(開始部屋)側を向いた方向を選ぶ
            const float rayStart = 2.3f;     // ボスの体の外から測る
            const float rayMax = 9f;
            float bestScore = float.MinValue;
            float bestDist = 3.5f;
            Vector3 bestDir = baseDir;
            for (int i = 0; i < 8; i++)
            {
                Vector3 dir = Quaternion.Euler(0f, i * 45f, 0f) * baseDir;
                Vector3 origin = c + dir * rayStart + Vector3.up * 1.0f;

                float free;
                if (Physics.CheckSphere(origin, 0.4f, ~0, QueryTriggerInteraction.Ignore)) free = 0f;
                else
                {
                    RaycastHit hit;
                    free = Physics.Raycast(origin, dir, out hit, rayMax, ~0, QueryTriggerInteraction.Ignore) ? hit.distance : rayMax;
                }

                float score = free + Vector3.Dot(dir, baseDir) * 1.0f;
                if (score > bestScore)
                {
                    bestScore = score;
                    bestDir = dir;
                    bestDist = Mathf.Clamp(rayStart + Mathf.Max(0f, free - 1.0f), 3.5f, rayMax);
                }
            }

            Vector3 target = c + bestDir * bestDist;
            target.y = c.y + 0.05f;

            if (PlayerHealth.TeleportPlayer(target))
                Debug.Log("[BossBootstrap] F6: ボス部屋へワープ " + target);
            else
                Debug.LogWarning("[BossBootstrap] F6: Player が見つからずワープできませんでした。");
        }
    }
}
