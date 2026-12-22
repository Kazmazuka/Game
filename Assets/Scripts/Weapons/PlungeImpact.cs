using System.Collections.Generic;
using KazGame.Core;
using KazGame.Magic;
using KazGame.Player;
using UnityEngine;

namespace KazGame.Weapons
{
    /// <summary>落下突きの着地: 周囲の IDamageable へ範囲ダメージ、破片と画面揺れ。</summary>
    public static class PlungeImpact
    {
        private static readonly Color[] Dust =
        {
            new Color(0.75f, 0.68f, 0.55f), new Color(0.5f, 0.45f, 0.38f), new Color(0.85f, 0.92f, 1f)
        };

        public static void Hit(PlayerController player, float damage, float radius)
        {
            damage *= KazGame.Items.Weight.PlungePower;
            Transform root = player.transform;
            Vector3 feet = root.position;
            Vector3 eye = feet + Vector3.up * 1f;
            var done = new HashSet<IDamageable>();

            Collider[] cols = Physics.OverlapSphere(feet + Vector3.up * 0.5f, radius, ~0, QueryTriggerInteraction.Collide);
            foreach (Collider col in cols)
            {
                if (col.transform.IsChildOf(root)) continue;
                IDamageable target = col.GetComponentInParent<IDamageable>();
                if (target == null || done.Contains(target)) continue;

                Vector3 center = col.bounds.center;
                if (Blocked(eye, center, root)) continue; // 壁越しには当たらない
                done.Add(target);

                Vector3 direction = center - feet;
                direction.y = 0f;
                target.TakeDamage(new DamageInfo(damage, DamageType.Physical, center,
                    direction.normalized, player.gameObject)); KazGame.Items.LootPouch.Wear();
            }

            // 衝撃波: 足元から輪状に破片を飛ばす
            for (int i = 0; i < 12; i++)
            {
                Vector3 dir = Quaternion.Euler(0f, i * 30f, 0f) * Vector3.forward;
                VoxelFx.Burst(feet + dir * (radius * 0.45f) + Vector3.up * 0.1f, Dust, 4, 3.5f, 0.1f, 0.45f, 9f,
                    FxBlend.Opaque, (dir + Vector3.up * 0.6f).normalized);
            }

            PlayerLook look = player.GetComponent<PlayerLook>();
            if (look != null) look.AddImpact(1f);
        }

        private static bool Blocked(Vector3 from, Vector3 to, Transform playerRoot)
        {
            Vector3 d = to - from;
            float length = d.magnitude;
            if (length < 0.05f) return false;
            RaycastHit[] hits = Physics.RaycastAll(from, d / length, length,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            foreach (RaycastHit hit in hits)
            {
                Collider c = hit.collider;
                if (c.transform.IsChildOf(playerRoot) || c.attachedRigidbody != null) continue;
                if (c.GetComponentInParent<IDamageable>() == null) return true;
            }
            return false;
        }
    }
}
