using KazGame.Enemies;
using UnityEngine;

namespace KazGame.Items
{
    /// <summary>
    /// 敵撃破時のドロップ生成。EnemySlime.TakeDamage の hp&lt;=0 分岐から
    /// <c>KazGame.Items.DropSystem.SpawnDrop(transform.position);</c> を1行呼ぶだけで使える。
    /// </summary>
    public static class DropSystem
    {
        /// <summary>抽選して1〜2個ドロップする。</summary>
        public static void SpawnDrop(Vector3 position)
        {
            int count = Random.value < ItemSettings.ExtraDropChance ? 2 : 1;
            float baseAngle = Random.value * Mathf.PI * 2f;
            for (int i = 0; i < count; i++)
            {
                Vector3 offset = Vector3.zero;
                if (count > 1)
                {
                    float angle = baseAngle + i * Mathf.PI;
                    offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 0.45f;
                }
                SpawnItem(ItemDatabase.RollDrop(), position, offset);
            }
        }

        public static DroppedItem SpawnItem(ItemData item, Vector3 position)
        {
            return SpawnItem(item, position, Vector3.zero);
        }

        public static DroppedItem SpawnItem(ItemData item, Vector3 position, Vector3 offset)
        {
            if (item == null)
            {
                return null;
            }

            Vector3 start = position + Vector3.up * 0.4f;
            Vector3 flat = position + offset;

            // 壁の向こうに落とさない
            if (offset != Vector3.zero &&
                Physics.Linecast(position + Vector3.up * 0.5f, flat + Vector3.up * 0.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                flat = position;
            }

            Vector3 land = new Vector3(flat.x, FindGroundY(flat), flat.z);

            GameObject go = new GameObject("Drop_" + item.Id);
            DroppedItem drop = go.AddComponent<DroppedItem>();
            drop.Init(item, start, land);
            return drop;
        }

        // 真下の地面の高さ。スライム自身・プレイヤーのコライダーは無視する。
        private static float FindGroundY(Vector3 position)
        {
            Vector3 origin = position + Vector3.up * 1.0f;
            RaycastHit[] hits = Physics.RaycastAll(origin, Vector3.down, 8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            for (int i = 0; i < hits.Length; i++)
            {
                Collider col = hits[i].collider;
                if (col.GetComponentInParent<EnemySlime>() != null || col.GetComponentInParent<CharacterController>() != null)
                {
                    continue;
                }
                if (hits[i].distance < best)
                {
                    best = hits[i].distance;
                }
            }
            return best < float.MaxValue ? origin.y - best : position.y;
        }
    }
}
