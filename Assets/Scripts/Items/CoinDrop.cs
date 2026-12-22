using UnityEngine;
using PlayerController = KazGame.Player.PlayerController;

namespace KazGame.Items
{
    /// <summary>床に落ちる厚みのあるコイン。近づくと拾う。</summary>
    public class CoinDrop : MonoBehaviour
    {
        int value; float age; PlayerController player;
        object floor;

        public static void Spawn(Vector3 p, int value)
        {
            value = Mathf.RoundToInt(value * KazGame.Dungeon.DungeonTheme.RewardFactor * KazGame.Dungeon.FrozenTheme.Reward);
            var root = new GameObject("Coin");
            root.transform.position = new Vector3(p.x, 0.4f, p.z);
            var m = new Material(KazGame.Dungeon.ChestTextureData.GetLockMaterial());
            // ドット調の八角形（3つの板の重ね）
            Vector3[] parts = { new Vector3(0.3f, 0.14f, 0.06f), new Vector3(0.14f, 0.3f, 0.06f), new Vector3(0.24f, 0.24f, 0.06f) };
            foreach (Vector3 s in parts)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(g.GetComponent<Collider>());
                g.transform.SetParent(root.transform, false);
                g.transform.localScale = s;
                g.GetComponent<Renderer>().sharedMaterial = m;
            }
            var c = root.AddComponent<CoinDrop>();
            c.value = value; c.floor = KazGame.Dungeon.DungeonBootstrap.CurrentLayout;
        }

        void Update()
        {
            if (floor != (object)KazGame.Dungeon.DungeonBootstrap.CurrentLayout) { Destroy(gameObject); return; }
            age += Time.deltaTime;
            transform.Rotate(0f, 120f * Time.deltaTime, 0f);
            if (player == null) player = FindAnyObjectByType<PlayerController>();
            if (player == null || age < 0.6f) return;
            Vector3 d = player.transform.position - transform.position; d.y = 0f;
            if (d.sqrMagnitude > 2.6f) return;
            LootPouch.Coins += value;
            KazGame.Achievements.AchievementData.AddCoins(value);
            LootPouch.NotifyCoin(value);
            KazGame.Magic.VoxelFx.Burst(transform.position + Vector3.up * 0.3f, new[] { new Color(1f, 0.85f, 0.25f), Color.white, new Color(0.8f, 0.55f, 0.1f) },
                10, 3.5f, 0.07f, 0.5f, 3f, KazGame.Magic.FxBlend.Opaque, Vector3.up);
            Destroy(gameObject);
        }

        void OnDestroy() { var r = GetComponentInChildren<Renderer>(); if (r != null) Destroy(r.sharedMaterial); }
    }
}
