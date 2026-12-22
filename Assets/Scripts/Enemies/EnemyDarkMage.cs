// EnemyDarkMage.cs (Round 39) 闇魔法使い: 6〜11mを保って闇弾を撃ち、近づかれると同じ部屋内へ瞬間移動する
using System.Collections.Generic;
using KazGame.Dungeon;
using KazGame.Floors;
using KazGame.GameLoop;
using KazGame.Magic;
using KazGame.Player;
using UnityEngine;

namespace KazGame.Enemies
{
    public sealed class EnemyDarkMage : EnemyBase
    {
        public const float SpawnRatio = 0.10f;
        public const float HpRatio = 0.9f;        // 通常スケルトン比
        public const float DamageRatio = 0.9f;    // 通常スケルトン比（弓スケルトンと同じ）
        public const float Speed = 2.6f;
        public const float MinRange = 6f;
        public const float MaxRange = 11f;
        public const float ShotInterval = 2.8f;
        public const float CastTime = 0.6f;       // 間隔の最後の0.6秒が予兆
        public const float BoltSpeed = 14f;
        public const float BlinkTrigger = 3f;
        public const float BlinkCooldown = 8f;

        static readonly Color Robe = new Color(0.24f, 0.10f, 0.36f);
        static readonly Color RobeDark = new Color(0.11f, 0.06f, 0.17f);
        static readonly Color Trim = new Color(0.45f, 0.22f, 0.62f);
        static readonly Color Void = new Color(0.03f, 0.02f, 0.05f);
        static readonly Color Wood = new Color(0.22f, 0.14f, 0.10f);
        static readonly Color EyeGlow = new Color(1f, 0.3f, 0.9f);
        static readonly Color OrbGlow = new Color(0.62f, 0.18f, 1f);
        static readonly Color[] Palette = { Robe, RobeDark, Trim };

        // 難易度・階層・ダンジョン倍率は既存の敵と同じ掛け方（Damage には込み）
        public static float BoltDamage { get { return EnemySkeleton.Damage * DamageRatio; } }
        protected override float MaxHp { get { return EnemySkeleton.Hp * HpRatio * KazGame.Difficulty.DifficultySettings.HpMultiplier; } }
        protected override float Radius { get { return 0.35f; } }
        protected override float Height { get { return 1.85f; } }
        protected override float DetectRange { get { return 15f; } }
        protected override Color[] DeathPalette { get { return Palette; } }

        Transform body, staffArm, sleeve, orb;
        float cooldown = 1.2f;
        float blinkReadyAt, blinkCheck, bob, strafeSign = 1f;
        bool casting;

        public static bool Allowed
        {
            get { return FloorRunManager.CurrentFloor >= 3 || DungeonCatalog.SelectedId >= 2; }
        }

        /// <summary>
        /// EnemyVariants.Apply が弓・突進の差し替えを終えた後に呼ぶ。残った元の敵だけを置き換えるので、
        /// 敵の総数も弓・突進の数も変わらない。
        /// </summary>
        public static void ReplaceSome(List<Transform> slots, Dictionary<string, int> left, int total, System.Random rng)
        {
            if (!Allowed) return;
            float expected = total * SpawnRatio;
            int count = Mathf.FloorToInt(expected);
            if (rng.NextDouble() < expected - count) count++;

            for (int i = 0; i < count && slots.Count > 0; i++)
            {
                int pick = 0;
                for (int n = 0; n < slots.Count; n++)
                    if (left[slots[n].name] > 1) { pick = n; break; }
                Transform old = slots[pick];
                slots.RemoveAt(pick);
                left[old.name]--;

                Vector3 pos = old.position;
                if (old.GetComponent<EnemyBat>() != null) pos.y -= EnemyBat.HoverHeight;
                var go = new GameObject("DarkMage");
                go.transform.SetParent(old.parent, false);
                go.transform.position = pos; // Awake が home を記録するので先に置く
                go.transform.rotation = old.rotation;
                old.gameObject.SetActive(false);
                Destroy(old.gameObject);
                go.AddComponent<EnemyDarkMage>();
            }
        }

        protected override void BuildModel(Transform root)
        {
            body = Pivot("Body", root, Vector3.zero);
            // 裾から肩へ細くなるローブ
            Box(body, 0f, 0.14f, 0f, 0.66f, 0.24f, 0.54f, RobeDark);
            Box(body, 0f, 0.42f, 0f, 0.56f, 0.34f, 0.46f, Robe);
            Box(body, 0f, 0.78f, 0f, 0.46f, 0.40f, 0.36f, Robe);
            Box(body, 0f, 1.16f, 0f, 0.44f, 0.38f, 0.30f, RobeDark);
            Box(body, 0f, 0.92f, 0f, 0.48f, 0.08f, 0.38f, Trim);       // 帯
            Box(body, 0f, 0.80f, 0.185f, 0.10f, 0.66f, 0.02f, Trim);   // 前合わせ
            Box(body, 0f, 1.38f, 0f, 0.62f, 0.12f, 0.36f, Robe);       // 肩掛け

            // フードと影の顔
            Box(body, 0f, 1.62f, -0.02f, 0.40f, 0.38f, 0.36f, RobeDark);
            Box(body, 0f, 1.83f, -0.04f, 0.30f, 0.10f, 0.28f, Robe);
            Box(body, 0f, 1.93f, -0.12f, 0.14f, 0.12f, 0.14f, Robe);   // 垂れた先端
            Box(body, 0f, 1.60f, 0.165f, 0.28f, 0.26f, 0.02f, Void);
            GlowBox(body, -0.07f, 1.63f, 0.182f, 0.06f, 0.04f, 0.01f, EyeGlow);
            GlowBox(body, 0.07f, 1.63f, 0.182f, 0.06f, 0.04f, 0.01f, EyeGlow);

            sleeve = Pivot("SleeveL", body, new Vector3(-0.34f, 1.36f, 0f));
            Box(sleeve, 0f, -0.28f, 0f, 0.16f, 0.56f, 0.18f, Robe);
            Box(sleeve, 0f, -0.60f, 0f, 0.10f, 0.10f, 0.10f, Void);

            staffArm = Pivot("StaffArm", body, new Vector3(0.34f, 1.36f, 0f));
            Box(staffArm, 0f, -0.24f, 0.05f, 0.16f, 0.48f, 0.18f, Robe);
            Box(staffArm, 0.02f, -0.45f, 0.18f, 0.10f, 0.10f, 0.10f, Void);
            Box(staffArm, 0.02f, -0.40f, 0.22f, 0.07f, 1.60f, 0.07f, Wood);
            Box(staffArm, -0.06f, 0.45f, 0.22f, 0.06f, 0.20f, 0.06f, Wood);
            Box(staffArm, 0.10f, 0.45f, 0.22f, 0.06f, 0.20f, 0.06f, Wood);
            orb = Pivot("Orb", staffArm, new Vector3(0.02f, 0.52f, 0.22f));
            GlowBox(orb, 0f, 0f, 0f, 0.13f, 0.13f, 0.13f, OrbGlow);
        }

        protected override void ResetCombat()
        {
            cooldown = 1.2f;
            casting = false;
        }

        protected override void Combat(float dt)
        {
            Face(lastSeen, 300f, dt);
            float dist = FlatDistanceToPlayer;

            blinkCheck -= dt;
            if (dist <= BlinkTrigger && Time.time >= blinkReadyAt && blinkCheck <= 0f)
            {
                blinkCheck = 0.5f; // 行き先が無い時の再試行間隔
                if (Blink()) return;
            }

            Vector3 toSeen = Flat(lastSeen - transform.position);
            bool clear = canSee && LineClear(Muzzle(), PlayerCenter);
            // 射線が通らない間は予兆の手前で待つ
            cooldown = Mathf.Max(clear ? 0f : CastTime, cooldown - dt);
            casting = clear && cooldown <= CastTime;

            if (canSee && dist < MinRange) Retreat(toSeen.normalized, Speed * dt);
            else if (!casting && (!clear || dist > MaxRange) && toSeen.magnitude > 0.5f)
                Move(toSeen.normalized * (Speed * dt));

            if (clear && cooldown <= 0f)
            {
                Shoot();
                cooldown = ShotInterval;
                casting = false;
            }
        }

        void Retreat(Vector3 toPlayer, float step)
        {
            Vector3 before = transform.position;
            Move(-toPlayer * step);
            if (Flat(transform.position - before).magnitude >= step * 0.4f) return;
            before = transform.position;
            Move(Vector3.Cross(Vector3.up, toPlayer) * (step * strafeSign));
            if (Flat(transform.position - before).magnitude < step * 0.4f) strafeSign = -strafeSign;
        }

        // ---------------- 瞬間移動 ----------------

        /// <summary>今いる部屋の床マスの中心から、壁や物と重ならない離れた場所を選ぶ。</summary>
        bool Blink()
        {
            DungeonLayout layout = DungeonBootstrap.CurrentLayout;
            if (layout == null) return false;
            int cx = Mathf.FloorToInt((transform.position.x - DungeonLayout.OriginX) / DungeonLayout.CellSize);
            int cz = Mathf.FloorToInt((transform.position.z - DungeonLayout.OriginZ) / DungeonLayout.CellSize);

            foreach (DungeonRoom room in layout.Rooms)
            {
                if (!room.Contains(cx, cz)) continue;
                var good = new List<Vector3>(); // プレイヤーから6〜11m
                var fair = new List<Vector3>(); // 狭い部屋向け: 4.5m以上
                for (int x = room.X; x < room.X + room.W; x++)
                    for (int z = room.Z; z < room.Z + room.H; z++)
                    {
                        if (!layout.IsFloor(x, z)) continue;
                        Vector3 p = DungeonLayout.CellCenterWorld(x, z);
                        p.y = transform.position.y;
                        float toPlayer = Flat(p - PlayerCenter).magnitude;
                        if (toPlayer < 4.5f || Flat(p - transform.position).magnitude < 3f || !Free(p)) continue;
                        (toPlayer >= MinRange && toPlayer <= MaxRange ? good : fair).Add(p);
                    }

                List<Vector3> pool = good.Count > 0 ? good : fair;
                if (pool.Count == 0) return false;

                Puff();
                transform.position = pool[Random.Range(0, pool.Count)];
                Face(PlayerCenter, 360f, 1f);
                Puff();
                blinkReadyAt = Time.time + BlinkCooldown;
                cooldown = Mathf.Max(cooldown, CastTime + 0.3f); // 移動直後は撃たない
                casting = false;
                return true;
            }
            return false; // 通路では移動しない
        }

        bool Free(Vector3 p)
        {
            Collider[] cols = Physics.OverlapCapsule(p + Vector3.up * 0.55f, p + Vector3.up * 1.45f, Radius + 0.1f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            foreach (Collider c in cols)
                if (c.transform != transform && !c.transform.IsChildOf(transform)) return false;
            return true;
        }

        void Puff()
        {
            VoxelFx.Burst(Center, Palette, 24, 3.5f, 0.12f, 0.6f, -1f, FxBlend.Opaque, Vector3.up);
            VoxelFx.Pulse(Center, OrbGlow, 1.1f, 0.18f);
        }

        // ---------------- 攻撃 ----------------

        Vector3 Muzzle()
        {
            Vector3 start = orb.position + transform.forward * 0.15f;
            return LineClear(Center, start) ? start : Center; // 杖先が壁の中なら体の中心から
        }

        void Shoot()
        {
            Vector3 start = Muzzle();
            var go = new GameObject("DarkBolt");
            go.transform.SetParent(transform.parent, false);
            go.transform.position = start;
            GlowBox(go.transform, 0f, 0f, 0f, 0.24f, 0.24f, 0.24f, OrbGlow);
            Box(go.transform, 0f, 0f, 0f, 0.34f, 0.10f, 0.10f, Void);
            Box(go.transform, 0f, 0f, 0f, 0.10f, 0.34f, 0.10f, Void);
            Box(go.transform, 0f, 0f, 0f, 0.10f, 0.10f, 0.34f, Void);
            go.AddComponent<DarkBolt>().Launch((PlayerCenter - start).normalized * BoltSpeed, BoltDamage);
        }

        protected override void Animate(float dt, bool moving)
        {
            bob += dt * (moving ? 6f : 2.5f);
            body.localPosition = new Vector3(0f, 0.04f + Mathf.Sin(bob) * 0.04f, 0f);
            float k = casting ? Mathf.Clamp01(1f - cooldown / CastTime) : 0f;
            staffArm.localRotation = Quaternion.Euler(-35f * k, 0f, 0f);
            sleeve.localRotation = Quaternion.Euler(-80f * k + Mathf.Sin(bob) * 4f, 0f, 0f);
            orb.localScale = Vector3.one * (1f + 1.6f * k); // 予兆: 杖先が膨らむ
            orb.localRotation = Quaternion.Euler(bob * 40f, bob * 60f, 0f);
        }
    }

    /// <summary>闇弾。直進し、壁で消える。コライダーを持たず毎フレーム掃引して判定する。</summary>
    public sealed class DarkBolt : MonoBehaviour
    {
        const float HitRadius = 0.18f;
        static readonly Color[] Trail = { new Color(0.45f, 0.15f, 0.7f), new Color(0.12f, 0.05f, 0.2f) };

        Vector3 velocity;
        float damage, life = 3f, trail;

        public void Launch(Vector3 v, float dmg) { velocity = v; damage = dmg; }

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
            foreach (RaycastHit h in Physics.SphereCastAll(from, HitRadius, dir, len, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (EnemyBase.IsWall(h.collider) && h.distance < wall) wall = h.distance;

            Transform p = DungeonBootstrap.PlayerTransform;
            CharacterController cc = p != null ? p.GetComponent<CharacterController>() : null;
            if (cc != null)
            {
                Bounds b = cc.bounds;
                float reach = Mathf.Min(len, wall);
                for (float s = 0f; s <= reach; s += 0.1f)
                {
                    if (b.SqrDistance(from + dir * s) > HitRadius * HitRadius) continue;
                    PlayerHealth.DamagePlayer(damage);
                    DarkFlash.Show();
                    Destroy(gameObject);
                    return;
                }
            }

            if (wall <= len)
            {
                VoxelFx.Burst(from + dir * Mathf.Max(0f, wall - 0.05f), Trail, 10, 2.5f, 0.08f, 0.3f, 4f, FxBlend.Opaque, -dir);
                Destroy(gameObject);
                return;
            }

            transform.position = from + step;
            transform.Rotate(220f * dt, 340f * dt, 0f);
            trail -= dt;
            if (trail <= 0f)
            {
                trail = 0.05f;
                VoxelFx.Burst(from, Trail, 1, 0.4f, 0.09f, 0.25f, 0f, FxBlend.Opaque, Vector3.zero);
            }
        }
    }

    /// <summary>闇弾を受けた時の短い暗転。HUDより奥に描く。</summary>
    public sealed class DarkFlash : MonoBehaviour
    {
        const float Duration = 0.4f;
        static DarkFlash current;
        float left;

        public static void Show()
        {
            if (current == null) current = new GameObject("DarkFlash").AddComponent<DarkFlash>();
            current.left = Duration;
        }

        void Update()
        {
            left -= Time.deltaTime;
            if (left <= 0f) Destroy(gameObject);
        }

        void OnGUI()
        {
            if (left <= 0f || Event.current.type != EventType.Repaint) return;
            GUI.depth = 90;
            Color old = GUI.color;
            GUI.color = new Color(0.06f, 0f, 0.12f, 0.45f * (left / Duration));
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
