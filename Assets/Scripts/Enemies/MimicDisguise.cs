using KazGame.Core;
using KazGame.Dungeon;
using KazGame.Floors;
using KazGame.Items;
using KazGame.Magic;
using KazGame.Player;
using KazGame.Weapons;
using UnityEngine;

namespace KazGame.Enemies
{
    /// <summary>
    /// 宝箱に後付けする擬態。見た目・当たり判定・プロンプト・クロスヘア反応は本物の TreasureChest のまま。
    /// 開ける／近づく／攻撃する のいずれかで EnemyMimic に置き換わる。
    /// </summary>
    public sealed class MimicDisguise : MonoBehaviour, IDamageable
    {
        public const float Chance = 0.15f;
        const float TriggerRange = 1.3f; // 水平距離

        EnemyMimic spawned;

        /// <summary>TreasureChest.Create から呼ぶ。同じシードなら同じ結果。</summary>
        public static void Roll(TreasureChest chest, int contentSeed)
        {
            if (FloorRunManager.CurrentFloor <= 1) return;
            uint h = unchecked((uint)contentSeed * 2654435761u);
            h ^= h >> 15;
            h = unchecked(h * 2246822519u);
            h ^= h >> 13;
            if (h % 10000u < (uint)(Chance * 10000f)) chest.gameObject.AddComponent<MimicDisguise>();
        }

        /// <summary>正体を現す。B1では何もせず false（普通の宝箱として扱う）。</summary>
        public bool TryReveal()
        {
            if (spawned != null) return true;
            if (FloorRunManager.CurrentFloor <= 1) return false;

            var go = new GameObject("Mimic");
            go.transform.SetParent(transform.parent, false);
            go.transform.position = transform.position;
            go.transform.rotation = transform.rotation;

            gameObject.SetActive(false); // 宝箱一覧・当たり判定から即座に外す
            Destroy(gameObject);

            spawned = go.AddComponent<EnemyMimic>();
            return true;
        }

        void OnEnable() { WeaponViewmodel.SwingStarted += OnPlayerSwing; }
        void OnDisable() { WeaponViewmodel.SwingStarted -= OnPlayerSwing; }

        void Update()
        {
            Transform p = DungeonBootstrap.PlayerTransform;
            if (p == null || !DungeonBootstrap.IsDungeonActive || PlayerHealth.IsDead) return;
            Vector3 d = transform.position - p.position;
            d.y = 0f;
            if (d.sqrMagnitude <= TriggerRange * TriggerRange && Visible(p.position + Vector3.up * 0.3f)) TryReveal();
        }

        public void TakeDamage(DamageInfo info)
        {
            if (info.Amount <= 0f || !TryReveal()) return;
            spawned.TakeDamage(info);
        }

        // 判定は EnemyBase の近接と同じ
        void OnPlayerSwing()
        {
            Transform p = DungeonBootstrap.PlayerTransform;
            if (p == null) return;
            Camera cam = Camera.main;
            Transform eye = cam != null ? cam.transform : p;
            Vector3 to = transform.position - p.position;
            to.y = 0f;
            Vector3 forward = eye.forward;
            forward.y = 0f;
            if (to.magnitude > WeaponSpellResolver.SwingReach) return;
            if (Vector3.Angle(forward, to) > WeaponSpellResolver.SwingHalfAngle) return;
            float damage = WeaponSpellResolver.SwingMeleeDamage;
            if (damage <= 0f || !Visible(eye.position)) return;
            Vector3 center = transform.position + Vector3.up * 0.6f;
            TakeDamage(new DamageInfo(damage, DamageType.Physical, center, to.normalized, p.gameObject));
            if (spawned != null) LootPouch.Wear();
        }

        /// <summary>自分自身の当たり判定を除いて、壁に遮られていないか。</summary>
        bool Visible(Vector3 from)
        {
            Vector3 d = transform.position + Vector3.up * 0.6f - from;
            float len = d.magnitude;
            if (len < 0.01f) return true;
            foreach (RaycastHit hit in Physics.RaycastAll(from, d / len, len, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (EnemyBase.IsWall(hit.collider) && !hit.transform.IsChildOf(transform)) return false;
            return true;
        }
    }
}
