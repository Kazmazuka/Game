// EnemySkeletonArcher.cs (Round 23) 弓スケルトン: 8〜14m を保ち、まっすぐ飛ぶ矢を撃つ
using UnityEngine;
using KazGame.Player;

namespace KazGame.Enemies
{
    public sealed class EnemySkeletonArcher : EnemySkeleton
    {
        public const float HpRatio = 0.8f;       // 通常スケルトン比
        public const float DamageRatio = 0.9f;   // 通常スケルトン比
        public const float MinRange = 8f;
        public const float MaxRange = 14f;
        public const float ShotInterval = 2.5f;
        public const float DrawTime = 0.5f;      // 間隔の最後の0.5秒が弓を引く予兆
        public const float ArrowSpeed = 18f;
        public const float SightRange = 16f;

        static readonly Color Tone = new Color(0.32f, 0.30f, 0.78f);
        static readonly Color Wood = new Color(0.45f, 0.27f, 0.12f);
        static readonly Color Cord = new Color(0.90f, 0.90f, 0.85f);
        static readonly Color[] TintedPalette = { new Color(0.52f, 0.50f, 0.76f), new Color(0.42f, 0.40f, 0.66f) };

        public static float ArrowDamage { get { return Damage * DamageRatio; } } // Damage に難易度・階層・ダンジョン倍率込み

        protected override float MaxHp { get { return base.MaxHp * HpRatio; } }
        protected override float DetectRange { get { return SightRange; } }
        protected override Color[] DeathPalette { get { return TintedPalette; } }

        Transform bowArm, drawArm;
        float cooldown = 1f;
        float strafeSign = 1f;
        bool drawing;

        protected override void BuildModel(Transform root)
        {
            base.BuildModel(root);
            bowArm = root.Find("ArmL");
            drawArm = root.Find("ArmR");
            foreach (Transform part in drawArm)
                if (part.localPosition.z > 0.1f) part.gameObject.SetActive(false); // 剣（柄・鍔・刃）を隠す
            EnemyVariants.Tint(root, Tone, 0.6f);

            // 弓。腕を前に上げるとローカル z が上下になる
            Box(bowArm, 0f, -0.66f, 0f, 0.07f, 0.07f, 0.20f, Wood);
            Box(bowArm, 0f, -0.62f, 0.21f, 0.05f, 0.05f, 0.24f, Wood);
            Box(bowArm, 0f, -0.62f, -0.21f, 0.05f, 0.05f, 0.24f, Wood);
            Box(bowArm, 0f, -0.56f, 0.37f, 0.05f, 0.05f, 0.12f, Wood);
            Box(bowArm, 0f, -0.56f, -0.37f, 0.05f, 0.05f, 0.12f, Wood);
            Box(bowArm, 0f, -0.52f, 0f, 0.015f, 0.015f, 0.82f, Cord);
        }

        protected override void ResetCombat() { cooldown = 1f; drawing = false; }

        protected override void Combat(float dt)
        {
            Face(lastSeen, 300f, dt);

            float dist = FlatDistanceToPlayer;
            Vector3 toSeen = Flat(lastSeen - transform.position);
            bool clear = canSee && ShotClear(Muzzle());
            // 射線が通らない間は引き始めの状態で待つ（開いた瞬間の即射を防ぐ）
            cooldown = Mathf.Max(clear ? 0f : DrawTime, cooldown - dt);
            drawing = clear && cooldown <= DrawTime;

            if (canSee && dist < MinRange) Retreat(toSeen.normalized, Speed * dt); // 近づかれたら引きながらでも撃つ
            else if (!drawing && (!clear || dist > MaxRange) && toSeen.magnitude > 0.5f)
                Move(toSeen.normalized * (Speed * dt)); // 遠い・射線が通らない → 詰める

            if (clear && cooldown <= 0f)
            {
                Shoot();
                cooldown = ShotInterval;
            }
        }

        /// <summary>後退。壁で下がれない時は横へ逃げる。</summary>
        void Retreat(Vector3 toPlayer, float step)
        {
            Vector3 before = transform.position;
            Move(-toPlayer * step);
            if (Flat(transform.position - before).magnitude >= step * 0.4f) return;

            before = transform.position;
            Move(Vector3.Cross(Vector3.up, toPlayer) * (step * strafeSign));
            if (Flat(transform.position - before).magnitude < step * 0.4f) strafeSign = -strafeSign;
        }

        Vector3 Muzzle()
        {
            Vector3 start = Center + transform.forward * 0.4f + Vector3.up * 0.3f;
            return LineClear(Center, start) ? start : Center; // 弓が壁の中なら体の中心から
        }

        /// <summary>矢の太さまで考慮した射線確認。</summary>
        bool ShotClear(Vector3 from)
        {
            Vector3 d = PlayerCenter - from;
            float len = d.magnitude;
            if (len < 0.01f) return true;
            if (!LineClear(from, PlayerCenter)) return false;
            RaycastHit[] hits = Physics.SphereCastAll(from, EnemyArrow.HitRadius, d / len, len,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
                if (IsWall(hits[i].collider)) return false;
            return true;
        }

        void Shoot()
        {
            Vector3 start = Muzzle();
            Vector3 dir = (PlayerCenter - start).normalized;

            var go = new GameObject("SkeletonArrow");
            go.transform.SetParent(transform.parent, false);
            go.transform.position = start;
            go.transform.rotation = Quaternion.LookRotation(dir);
            Box(go.transform, 0f, 0f, 0f, 0.05f, 0.05f, 0.62f, Wood);
            Box(go.transform, 0f, 0f, 0.36f, 0.10f, 0.10f, 0.12f, new Color(0.72f, 0.74f, 0.80f));
            Box(go.transform, 0f, 0f, -0.28f, 0.14f, 0.02f, 0.14f, Cord);
            Box(go.transform, 0f, 0f, -0.28f, 0.02f, 0.14f, 0.14f, Cord);
            go.AddComponent<EnemyArrow>().Launch(dir * ArrowSpeed, ArrowDamage);
        }

        protected override void Animate(float dt, bool moving)
        {
            base.Animate(dt, moving); // 歩行
            if (!alerted)
            {
                drawArm.localRotation = Quaternion.Euler(-10f, 0f, 0f);
                return;
            }
            bowArm.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            drawArm.localRotation = Quaternion.Euler(drawing ? -90f : -30f, 0f, 0f);
        }
    }

    /// <summary>骨の矢。重力なしで直進。コライダーを持たず、毎フレーム掃引して判定する。</summary>
    public sealed class EnemyArrow : MonoBehaviour
    {
        public const float HitRadius = 0.08f;
        Vector3 velocity;
        float damage;
        float life = 3f;

        public void Launch(Vector3 v, float dmg)
        {
            velocity = v;
            damage = dmg;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;
            life -= dt;
            if (life <= 0f || PlayerHealth.IsDead) { Destroy(gameObject); return; }

            Vector3 from = transform.position;
            Vector3 step = velocity * dt;
            float len = step.magnitude;
            if (len < 0.0001f) return;
            Vector3 dir = step / len;

            float wall = float.MaxValue;
            RaycastHit[] hits = Physics.SphereCastAll(from, HitRadius, dir, len, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
                if (EnemyBase.IsWall(hits[i].collider) && hits[i].distance < wall) wall = hits[i].distance;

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

            if (wall <= len) { Destroy(gameObject); return; }
            transform.position = from + step;
        }
    }
}
