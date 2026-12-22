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
            var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(root.transform, false);
            g.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            g.transform.localScale = new Vector3(0.36f, 0.05f, 0.36f);
            var m = new Material(KazGame.Dungeon.ChestTextureData.GetLockMaterial());
            g.GetComponent<Renderer>().material = m;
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
            Destroy(gameObject);
        }

        void OnDestroy() { var r = GetComponentInChildren<Renderer>(); if (r != null) Destroy(r.sharedMaterial); }
    }
}
