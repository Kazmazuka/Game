// EnemyGoblin.cs (Round 10) ゴブリン: 距離を取りながらナイフを投げる
using UnityEngine;
using KazGame.Player;

namespace KazGame.Enemies
{
    public sealed class EnemyGoblin : EnemyBase
    {
        public const float Hp = 68f;
        public const float Speed = 2.6f;
        public const float RetreatDistance = 3.5f;
        public const float ApproachDistance = 7.5f;
        public const float ThrowRange = 10f;
        public static float Damage { get { return 10f * KazGame.Difficulty.DifficultySettings.DamageMultiplier; } }
        public const float Windup = 0.6f;
        public const float Cooldown = 2.2f;
        public const float KnifeSpeed = 11f;
        public const float KnifeGravity = 6f;

        static readonly Color Skin = new Color(0.38f, 0.62f, 0.22f);
        static readonly Color SkinDark = new Color(0.27f, 0.46f, 0.17f);
        static readonly Color Leather = new Color(0.46f, 0.28f, 0.14f);
        static readonly Color Cloth = new Color(0.55f, 0.16f, 0.12f);
        static readonly Color Steel = new Color(0.72f, 0.74f, 0.80f);
        static readonly Color[] Palette = { Skin, SkinDark, Leather };

        protected override float MaxHp { get { return Hp * KazGame.Difficulty.DifficultySettings.HpMultiplier; } }
        protected override float Radius { get { return 0.32f; } }
        protected override float Height { get { return 1.25f; } }
        protected override float DetectRange { get { return 12f; } }
        protected override Color[] DeathPalette { get { return Palette; } }

        Transform armR, legL, legR, heldKnife;
        float windupT = -1f;
        float cooldown = 0.8f;
        float walk;

        protected override void BuildModel(Transform root)
        {
            legL = Pivot("LegL", root, new Vector3(-0.13f, 0.4f, 0f));
            legR = Pivot("LegR", root, new Vector3(0.13f, 0.4f, 0f));
            foreach (Transform leg in new[] { legL, legR })
            {
                Box(leg, 0f, -0.18f, 0f, 0.15f, 0.34f, 0.15f, SkinDark);
                Box(leg, 0f, -0.36f, 0.06f, 0.19f, 0.09f, 0.28f, Leather);
            }
            Box(root, 0f, 0.62f, 0f, 0.44f, 0.42f, 0.28f, Leather);      // 胴
            Box(root, 0f, 0.43f, 0f, 0.46f, 0.12f, 0.30f, Cloth);        // 腰布
            Box(root, 0f, 1.04f, 0.02f, 0.48f, 0.38f, 0.40f, Skin);      // 頭
            Box(root, -0.36f, 1.10f, 0f, 0.24f, 0.10f, 0.06f, Skin);     // 耳
            Box(root, 0.36f, 1.10f, 0f, 0.24f, 0.10f, 0.06f, Skin);
            Box(root, -0.50f, 1.14f, 0f, 0.08f, 0.06f, 0.05f, SkinDark);
            Box(root, 0.50f, 1.14f, 0f, 0.08f, 0.06f, 0.05f, SkinDark);
            Box(root, 0f, 1.01f, 0.27f, 0.09f, 0.12f, 0.12f, SkinDark);  // 鼻
            GlowBox(root, -0.12f, 1.09f, 0.23f, 0.09f, 0.06f, 0.02f, new Color(1f, 0.85f, 0.1f));
            GlowBox(root, 0.12f, 1.09f, 0.23f, 0.09f, 0.06f, 0.02f, new Color(1f, 0.85f, 0.1f));
            Box(root, 0f, 0.91f, 0.225f, 0.24f, 0.04f, 0.02f, Cloth);    // 口

            Transform armL = Pivot("ArmL", root, new Vector3(-0.29f, 0.78f, 0f));
            Box(armL, 0f, -0.2f, 0f, 0.12f, 0.42f, 0.12f, Skin);
            armR = Pivot("ArmR", root, new Vector3(0.29f, 0.78f, 0f));
            Box(armR, 0f, -0.2f, 0f, 0.12f, 0.42f, 0.12f, Skin);
            heldKnife = Pivot("Knife", armR, new Vector3(0f, -0.44f, 0.1f));
            BuildKnife(heldKnife);
        }

        static void BuildKnife(Transform t)
        {
            Box(t, 0f, 0f, -0.08f, 0.06f, 0.06f, 0.14f, Leather);
            Box(t, 0f, 0f, 0f, 0.16f, 0.05f, 0.04f, Cloth);
            Box(t, 0f, 0f, 0.15f, 0.04f, 0.09f, 0.26f, Steel);
        }

        protected override void ResetCombat()
        {
            windupT = -1f;
            cooldown = 0.8f;
            heldKnife.gameObject.SetActive(true);
        }

        protected override void Combat(float dt)
        {
            Face(lastSeen, 360f, dt);
            cooldown -= dt;
            if (cooldown <= 0.3f) heldKnife.gameObject.SetActive(true);

            if (windupT >= 0f)
            {
                windupT += dt;
                if (windupT >= Windup)
                {
                    windupT = -1f;
                    cooldown = Cooldown;
                    if (canSee) Throw();
                }
                return;
            }

            float dist = FlatDistanceToPlayer;
            Vector3 toSeen = Flat(lastSeen - transform.position);
            if (canSee && dist < RetreatDistance) Move(-toSeen.normalized * (Speed * dt));
            else if ((!canSee || dist > ApproachDistance) && toSeen.magnitude > 0.5f) Move(toSeen.normalized * (Speed * dt));

            if (canSee && cooldown <= 0f && dist <= ThrowRange) windupT = 0f;
        }

        void Throw()
        {
            Vector3 start = Center + transform.right * 0.3f + transform.forward * 0.3f + Vector3.up * 0.2f;
            if (!LineClear(Center, start)) start = Center; // 手が壁の中なら体の中心から

            Vector3 d = PlayerCenter - start;
            float time = Mathf.Max(0.15f, Flat(d).magnitude / KnifeSpeed);
            Vector3 velocity = d / time;
            velocity.y += 0.5f * KnifeGravity * time;

            GameObject go = new GameObject("GoblinKnife");
            go.transform.SetParent(transform.parent, false);
            go.transform.position = start;
            BuildKnife(go.transform);
            go.AddComponent<GoblinKnife>().Launch(velocity, KnifeGravity, Damage);
            heldKnife.gameObject.SetActive(false);
        }

        protected override void Animate(float dt, bool moving)
        {
            walk += dt * 10f;
            float swing = moving ? Mathf.Sin(walk) * 35f : 0f;
            legL.localRotation = Quaternion.Euler(swing, 0f, 0f);
            legR.localRotation = Quaternion.Euler(-swing, 0f, 0f);
            float a = windupT >= 0f ? Mathf.Lerp(0f, -170f, windupT / (Windup * 0.8f)) : -10f - swing * 0.5f;
            armR.localRotation = Quaternion.Euler(a, 0f, 0f);
        }
    }

    /// <summary>投げナイフ。コライダーを持たず、毎フレーム掃引して判定する。</summary>
    public sealed class GoblinKnife : MonoBehaviour
    {
        const float HitRadius = 0.12f;
        Vector3 velocity;
        float gravity, damage;
        float life = 3f;

        public void Launch(Vector3 v, float g, float dmg)
        {
            velocity = v;
            gravity = g;
            damage = dmg;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;
            life -= dt;
            if (life <= 0f || PlayerHealth.IsDead) { Destroy(gameObject); return; }

            velocity.y -= gravity * dt;
            Vector3 from = transform.position;
            Vector3 step = velocity * dt;
            float len = step.magnitude;
            if (len < 0.0001f) return;
            Vector3 dir = step / len;

            // まず壁までの距離を求める
            float wall = float.MaxValue;
            RaycastHit[] hits = Physics.SphereCastAll(from, HitRadius, dir, len, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
                if (EnemyBase.IsWall(hits[i].collider) && hits[i].distance < wall) wall = hits[i].distance;

            // 壁より手前でプレイヤーに当たるか
            Transform p = KazGame.Dungeon.DungeonBootstrap.PlayerTransform;
            CharacterController cc = p != null ? p.GetComponent<CharacterController>() : null;
            if (cc != null)
            {
                Bounds b = cc.bounds;
                float reach = Mathf.Min(len, wall);
                for (float s = 0f; s <= reach; s += 0.1f)
                {
                    if (b.SqrDistance(from + dir * s) > HitRadius * HitRadius) continue;
                    PlayerHealth.DamagePlayer(damage);
                    Destroy(gameObject);
                    return;
                }
            }

            if (wall <= len || from.y + step.y < 0.05f) { Destroy(gameObject); return; }
            transform.position = from + step;
            transform.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(life * -1080f, 0f, 0f);
        }
    }
}
