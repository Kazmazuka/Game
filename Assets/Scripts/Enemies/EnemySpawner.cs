// =============================================================================
//  EnemySpawner.cs  (Round 10 / 新規)
//  ダンジョン生成のたびに、開始部屋とボス部屋を除く各部屋へ敵を配置する。
//  RuntimeInitializeOnLoadMethod で自動生成。シーン編集不要。
// =============================================================================
using UnityEngine;
using KazGame.Dungeon;

namespace KazGame.Enemies
{
    public sealed class EnemySpawner : MonoBehaviour
    {
        const float SpawnDelay = 0.3f;          // 生成直後の物理同期を待つ
        const float SecondEnemyChance = 0.5f;   // 部屋に2体目が出る確率
        const float SpawnSpread = 2.5f;         // 部屋中心からの最大ずれ(m)

        static EnemySpawner instance;

        GameObject root;
        bool pending;
        float spawnAt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            instance = null;
            EnemyBase.ResetStatics();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoCreate()
        {
            if (instance != null) return;
            GameObject go = new GameObject("[EnemySpawner]");
            instance = go.AddComponent<EnemySpawner>();
        }

        void OnEnable() { DungeonBootstrap.DungeonGenerated += OnDungeonGenerated; }
        void OnDisable() { DungeonBootstrap.DungeonGenerated -= OnDungeonGenerated; }

        void Start()
        {
            if (DungeonBootstrap.IsDungeonActive && root == null) OnDungeonGenerated();
        }

        void OnDungeonGenerated()
        {
            if (root != null)
            {
                root.SetActive(false); // 古い敵とナイフを即停止
                Destroy(root);
                root = null;
            }
            pending = true;
            spawnAt = Time.time + SpawnDelay;
        }

        void Update()
        {
            bool active = DungeonBootstrap.IsDungeonActive;
            if (root != null && root.activeSelf != active) root.SetActive(active); // F8 切替
            if (pending && active && Time.time >= spawnAt)
            {
                pending = false;
                Spawn();
            }
        }

        void Spawn()
        {
            Physics.SyncTransforms();
            root = new GameObject("DungeonEnemies");
            System.Random rng = new System.Random(DungeonBootstrap.CurrentSeed ^ 0x51A7E3);

            // 3種の順番をシャッフルし、部屋ごとに順番に割り当てる（3部屋以上で全種出る）
            int[] order = { 0, 1, 2 };
            for (int i = order.Length - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                int t = order[i]; order[i] = order[j]; order[j] = t;
            }

            int used = 0;
            for (int room = 0; room < DungeonBootstrap.RoomCount; room++)
            {
                if (room == DungeonBootstrap.StartRoomIndex || room == DungeonBootstrap.DeepestRoomIndex) continue;
                Vector3 center = DungeonBootstrap.RoomCenters[room];
                SpawnOne(order[used % 3], center, rng);
                if (rng.NextDouble() < SecondEnemyChance) SpawnOne(rng.Next(3), center, rng);
                used++;
            }
            EnemyVariants.Apply(root.transform, DungeonBootstrap.CurrentSeed); // Round 23: 一部を新種に差し替え
        }

        void SpawnOne(int kind, Vector3 center, System.Random rng)
        {
            Vector3 pos = center;
            for (int attempt = 0; attempt < 10; attempt++)
            {
                float x = ((float)rng.NextDouble() * 2f - 1f) * SpawnSpread;
                float z = ((float)rng.NextDouble() * 2f - 1f) * SpawnSpread;
                Vector3 c = center + new Vector3(x, 0f, z);
                if (Physics.CheckSphere(c + Vector3.up * 0.9f, 0.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                pos = c;
                break;
            }
            if (kind == 2) pos.y += EnemyBat.HoverHeight;

            GameObject go = new GameObject(kind == 0 ? "Skeleton" : kind == 1 ? "Goblin" : "Bat");
            go.transform.SetParent(root.transform, false);
            go.transform.position = pos; // Awake が home を記録するので、AddComponent より先に置く
            go.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);

            if (kind == 0) go.AddComponent<EnemySkeleton>();
            else if (kind == 1) go.AddComponent<EnemyGoblin>();
            else go.AddComponent<EnemyBat>();
        }
    }
}
