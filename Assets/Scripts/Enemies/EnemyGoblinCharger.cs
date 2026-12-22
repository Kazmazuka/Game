// EnemyGoblinCharger.cs (Round 23) 突進ゴブリン: 接近 → 溜め → 高速突進 → 硬直
using UnityEngine;
using KazGame.Magic;
using KazGame.Player;

namespace KazGame.Enemies
{
    public sealed class EnemyGoblinCharger : EnemyGoblin
    {
        public const float HpRatio = 1.1f;        // 通常ゴブリン比
        public const float DamageRatio = 1.5f;    // 通常ゴブリン比
        public const float ChargeMinRange = 6f;
        public const float ChargeMaxRange = 9f;
        public const float ChargeWindup = 0.6f;
        public const float AimLockTime = 0.15f;   // 溜めの最後は向き固定（横に避けられる）
        public const float ChargeSpeed = 13f;
        public const float ChargeOvershoot = 3f;  // 狙った位置より先まで走る距離
        public const float ChargeMaxDistance = 12f;
        public const float StunTime = 1.2f;
        public const float CloseChargeDelay = 2.5f; // 6m未満に張り付かれ続けた場合は突進する

        static readonly Color Tone = new Color(0.90f, 0.20f, 0.10f);
        static readonly Color[] TintedPalette = { new Color(0.74f, 0.33f, 0.14f), new Color(0.60f, 0.25f, 0.12f) };

        public static float ChargeDamage { get { return Damage * DamageRatio; } } // Damage に難易度・階層・ダンジョン倍率込み

        protected override float MaxHp { get { return base.MaxHp * HpRatio; } }
        protected override Color[] DeathPalette { get { return TintedPalette; } }

        enum State { Approach, Windup, Charge, Stun }

        State state;
        float timer, closeTime, remaining;
        Vector3 chargeDir;
        bool locked, tinted;
        Renderer[] parts;
        MaterialPropertyBlock warn;

        protected override void BuildModel(Transform root)
        {
            base.BuildModel(root);
            EnemyVariants.Tint(root, Tone, 0.7f);
            parts = root.GetComponentsInChildren<Renderer>();
            warn = new MaterialPropertyBlock();
            warn.SetColor("_BaseColor", new Color(1f, 0.92f, 0.35f));
            warn.SetColor("_Color", new Color(1f, 0.92f, 0.35f));
        }

        protected override void ResetCombat()
        {
            base.ResetCombat();
            Enter(State.Approach, 0f);
            closeTime = 0f;
            SetWarn(false);
            visual.localPosition = Vector3.zero;
            visual.localRotation = Quaternion.identity;
        }

        void Enter(State next, float time)
        {
            state = next;
            timer = time;
            locked = false;
        }

        protected override void Combat(float dt)
        {
            switch (state)
            {
                case State.Approach: Approach(dt); break;
                case State.Windup: DoWindup(dt); break;
                case State.Charge: DoCharge(dt); break;
                default:
                    timer -= dt;
                    if (timer <= 0f) Enter(State.Approach, 0f);
                    break;
            }
        }

        void Approach(float dt)
        {
            Face(lastSeen, 360f, dt);
            float dist = FlatDistanceToPlayer;
            Vector3 toSeen = Flat(lastSeen - transform.position);

            if (canSee && dist < ChargeMinRange)
            {
                closeTime += dt;
                Move(-toSeen.normalized * (Speed * dt)); // 助走距離を取る
                if (closeTime >= CloseChargeDelay) StartWindup();
                return;
            }
            closeTime = 0f;
            if (canSee && dist <= ChargeMaxRange) StartWindup();
            else if (toSeen.magnitude > 0.5f) Move(toSeen.normalized * (Speed * dt));
        }

        void StartWindup()
        {
            closeTime = 0f;
            Enter(State.Windup, ChargeWindup);
        }

        void DoWindup(float dt)
        {
            timer -= dt;
            if (!locked)
            {
                Face(lastSeen, 540f, dt);
                if (timer <= AimLockTime)
                {
                    locked = true;
                    Vector3 to = Flat(lastSeen - transform.position);
                    chargeDir = to.sqrMagnitude > 0.01f ? to.normalized : transform.forward;
                    remaining = Mathf.Min(to.magnitude + ChargeOvershoot, ChargeMaxDistance);
                    transform.rotation = Quaternion.LookRotation(chargeDir);
                }
            }
            if (timer <= 0f)
            {
                state = State.Charge;
                SetWarn(false);
            }
        }

        void DoCharge(float dt)
        {
            float len = Mathf.Min(ChargeSpeed * dt, remaining);

            // このフレームの移動線分でプレイヤーに触れるか
            Bounds p = PlayerBounds;
            float reach = Radius + p.extents.x + 0.15f;
            Vector3 rel = Flat(p.center - transform.position);
            float along = Vector3.Dot(rel, chargeDir);
            float sideSq = rel.sqrMagnitude - along * along;
            bool sameHeight = p.min.y < transform.position.y + Height && p.max.y > transform.position.y;
            if (sameHeight && along > 0f && sideSq <= reach * reach)
            {
                float entry = Mathf.Max(0f, along - Mathf.Sqrt(reach * reach - sideSq));
                if (entry <= len)
                {
                    if (MoveStraight(chargeDir * entry) && LineClear(Center, PlayerCenter))
                        PlayerHealth.DamagePlayer(ChargeDamage); // 1回の突進で1度だけ
                    Enter(State.Stun, StunTime);
                    return;
                }
            }

            if (!MoveStraight(chargeDir * len))
            {
                VoxelFx.Burst(Center + chargeDir * Radius, DeathPalette, 8, 3f, 0.08f, 0.4f, 9f, FxBlend.Opaque, Vector3.up);
                Enter(State.Stun, StunTime);
                return;
            }
            remaining -= len;
            if (remaining <= 0.001f) Enter(State.Stun, StunTime);
        }

        protected override void Animate(float dt, bool moving)
        {
            base.Animate(dt, moving); // 歩行
            Vector3 offset = Vector3.zero;
            float lean = 0f, roll = 0f;

            if (state == State.Windup)
            {
                offset = new Vector3(Mathf.Sin(Time.time * 70f) * 0.06f, 0f, Mathf.Cos(Time.time * 53f) * 0.03f);
                lean = 18f;
                // 点滅。被弾フラッシュ中はそちらを優先
                if (!Flashing) SetWarn(Mathf.Repeat(Time.time, 0.16f) < 0.1f);
            }
            else
            {
                if (tinted && !Flashing) SetWarn(false);
                if (state == State.Charge) lean = 35f;
                else if (state == State.Stun) { lean = -10f; roll = Mathf.Sin(Time.time * 8f) * 8f; }
            }
            visual.localPosition = offset;
            visual.localRotation = Quaternion.Euler(lean, 0f, roll);
        }

        void SetWarn(bool on)
        {
            tinted = on;
            for (int i = 0; i < parts.Length; i++)
                if (parts[i] != null) parts[i].SetPropertyBlock(on ? warn : null);
        }
    }
}
