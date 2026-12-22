using KazGame.Enemies;
using UnityEngine;

namespace KazGame.Items
{
    /// <summary>
    /// 敵撃破時のドロップ生成。EnemySlime.TakeDamage の hp&lt;=0 分岐から
    /// <c>KazGame.Items.DropSystem.SpawnDrop(transform.position);</c> を1行呼ぶだけで使える。
    /// 着地点は壁コライダー内にならないよう検証し、塞がっていたら
    /// プレイヤー方向・周囲の開けた床へ寄せる（壁の中で拾えなくなる事故防止）。
    /// </summary>
    public static class DropSystem
    {
        private const float ClearRadius = 0.55f;

        /// <summary>抽選して1〜2個ドロップする。</summary>
        public static void SpawnDrop(Vector3 position)
        {
            KazGame.Items.LootPouch.RollEnemyCoins(position);
            if (Random.value >= 0.45f) return; // アイテムは45%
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

            Vector3 flat = position + offset;

            // 壁の向こうに落とさない
            if (offset != Vector3.zero &&
                Physics.Linecast(position + Vector3.up * 0.5f, flat + Vector3.up * 0.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                flat = position;
            }

            Vector3 land = FindClearLand(flat, position);
            // 出現位置（敵のいた場所）が壁内なら、着地点の真上から出す
            Vector3 start = position + Vector3.up * 0.4f;
            if (!IsClear(start))
            {
                start = land + Vector3.up * 0.4f;
            }

            GameObject go = new GameObject("Drop_" + item.Id);
            DroppedItem drop = go.AddComponent<DroppedItem>();
            drop.Init(item, start, land);
            return drop;
        }

        /// <summary>
        /// desired が壁内なら、origin（敵の位置）→プレイヤー方向と周囲のリング状候補から
        /// 最初に見つかった開けた床を返す。DroppedItem の埋没救出にも使う。
        /// </summary>
        public static Vector3 FindClearLand(Vector3 desired, Vector3 origin)
        {
            Vector3 land = new Vector3(desired.x, FindGroundY(desired), desired.z);
            if (IsClear(land + Vector3.up * ItemSettings.HoverHeight))
            {
                return land;
            }

            // プレイヤー方向へ少しずつ寄せる（拾える側へ出す）
            Camera cam = Camera.main;
            if (cam != null)
            {
                Vector3 toPlayer = cam.transform.position - origin;
                toPlayer.y = 0f;
                if (toPlayer.sqrMagnitude > 0.01f)
                {
                    toPlayer.Normalize();
                    for (float d = 0.4f; d <= 3.6f; d += 0.4f)
                    {
                        Vector3 cand = origin + toPlayer * d;
                        Vector3 candLand = new Vector3(cand.x, FindGroundY(cand), cand.z);
                        if (IsClear(candLand + Vector3.up * ItemSettings.HoverHeight))
                        {
                            return candLand;
                        }
                    }
                }
            }

            // 周囲リング状に開けた場所を探す
            for (float radius = 0.5f; radius <= 4.0f; radius += 0.5f)
            {
                for (int i = 0; i < 8; i++)
                {
                    float angle = i * Mathf.PI * 0.25f + radius;
                    Vector3 cand = desired + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
                    Vector3 candLand = new Vector3(cand.x, FindGroundY(cand), cand.z);
                    if (IsClear(candLand + Vector3.up * ItemSettings.HoverHeight))
                    {
                        return candLand;
                    }
                }
            }

            // 最終手段: プレイヤー足元周辺の開けた床（壁内埋没を確実に解消）
            if (cam != null)
            {
                Vector3 feet = cam.transform.position;
                feet.y -= 1.6f;
                for (float radius = 0.6f; radius <= 2.4f; radius += 0.6f)
                {
                    for (int i = 0; i < 8; i++)
                    {
                        float angle = i * Mathf.PI * 0.25f;
                        Vector3 cand = feet + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
                        Vector3 candLand = new Vector3(cand.x, FindGroundY(cand), cand.z);
                        if (IsClear(candLand + Vector3.up * ItemSettings.HoverHeight))
                        {
                            return candLand;
                        }
                    }
                }
            }

            return land; // 見つからなければ元の場所（救出側で再試行される）
        }

        /// <summary>その点が壁等のソリッドコライダーに埋まっていないか。</summary>
        public static bool IsClear(Vector3 point)
        {
            Collider[] hits = Physics.OverlapSphere(point, ClearRadius,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider col = hits[i];
                if (col.GetComponentInParent<CharacterController>() != null) continue;
                if (col.GetComponentInParent<EnemySlime>() != null) continue;
                if (col.GetComponentInParent<EnemyBase>() != null) continue;
                if (col.GetComponentInParent<DroppedItem>() != null) continue;
                // 床は下にあるだけなら埋没ではない（中心より十分下の面は無視）
                if (col.bounds.max.y < point.y - ClearRadius * 0.5f) continue;
                return false;
            }
            return true;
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
                if (col.GetComponentInParent<EnemySlime>() != null || col.GetComponentInParent<EnemyBase>() != null
                    || col.GetComponentInParent<CharacterController>() != null)
                {
                    continue;
                }
                if (hits[i].normal.y < 0.5f)
                {
                    continue; // 壁の側面・天井裏は地面にしない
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
