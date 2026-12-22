// =============================================================================
//  EnemyBase.cs  (Round 10 / 新規)
//  スケルトン・ゴブリン・コウモリの共通処理。
//  HP / IDamageable / 剣の当たり / 索敵(視線) / 壁を貫通しない移動 / 撃破ドロップ / ボクセル生成
// =============================================================================
using System.Collections.Generic;
using UnityEngine;
using KazGame.Core;
using KazGame.Dungeon;
using KazGame.Items;
using KazGame.Magic;
using KazGame.Player;
using KazGame.Weapons;

namespace KazGame.Enemies
{
    public abstract class EnemyBase : MonoBehaviour, IDamageable
    {
        const float SenseInterval = 0.15f;
        const float MemoryTime = 4f;                // 見失ってから追跡を続ける秒数
        const float ReactionTime = 0.4f;            // 発見してから動き出すまで
        const float FlashTime = 0.14f;

        public static readonly List<EnemyBase> All = new List<EnemyBase>();

        // ---- 派生クラスが決める値
        protected abstract float MaxHp { get; }
        protected abstract float Radius { get; }
        protected abstract float Height { get; }
        protected abstract float DetectRange { get; }
        protected abstract Color[] DeathPalette { get; }
        /// <summary>true なら transform.position が体の中心（飛行）。false なら足元。</summary>
        protected virtual bool Flying { get { return false; } }

        protected float hp;
        protected bool dead;
        protected bool alerted;
        protected bool canSee;
        protected float floorY;
        protected Vector3 home;
        protected Vector3 lastSeen;
        protected Transform visual;

        Transform playerTf;
        CharacterController playerCc;
        Collider body;
        Renderer[] renderers;
        MaterialPropertyBlock flashBlock;
        Vector3 knockback;
        float senseTimer, memory, reaction, flashTimer;

        static Mesh cubeMesh;
        static VoxelMaterialFactory materials;
        static readonly Dictionary<Color, Material> glowMats = new Dictionary<Color, Material>();

        public static void ResetStatics()
        {
            All.Clear();
            cubeMesh = null;
            materials = null;
            glowMats.Clear();
        }

        // ------------------------------------------------------------ 派生クラス用
        protected abstract void BuildModel(Transform root);
        /// <summary>プレイヤーに気づいている間の行動。</summary>
        protected abstract void Combat(float dt);
        protected abstract void Animate(float dt, bool moving);
        protected virtual void ResetCombat() { }
        protected virtual void Return(float dt)
        {
            Vector3 to = Flat(home - transform.position);
            if (to.magnitude > 0.4f)
            {
                Face(home, 360f, dt);
                Move(to.normalized * (1.2f * dt));
            }
        }

        // ------------------------------------------------------------ ライフサイクル
        protected virtual void Awake()
        {
            hp = MaxHp;
            home = transform.position;
            floorY = Flying ? 0f : home.y;

            Rigidbody rb = gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            if (Flying)
            {
                SphereCollider s = gameObject.AddComponent<SphereCollider>();
                s.radius = Radius;
                body = s;
            }
            else
            {
                CapsuleCollider c = gameObject.AddComponent<CapsuleCollider>();
                c.radius = Radius;
                c.height = Height;
                c.center = new Vector3(0f, Height * 0.5f, 0f);
                body = c;
            }

            visual = Pivot("Visual", transform, Vector3.zero);
            BuildModel(visual);
            renderers = GetComponentsInChildren<Renderer>();
            flashBlock = new MaterialPropertyBlock();
            flashBlock.SetColor("_BaseColor", new Color(1f, 0.35f, 0.3f));
            flashBlock.SetColor("_Color", new Color(1f, 0.35f, 0.3f));
        }

        protected virtual void OnEnable()
        {
            All.Add(this);
            WeaponViewmodel.SwingStarted += OnPlayerSwing;
        }

        protected virtual void OnDisable()
        {
            All.Remove(this);
            WeaponViewmodel.SwingStarted -= OnPlayerSwing;
        }

        void Update()
        {
            if (dead || !FindPlayer()) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f); // 処理落ち時のすり抜け防止
            if (dt <= 0f) return;

            Sense(dt);
            Vector3 before = transform.position;

            if (alerted)
            {
                if (reaction > 0f)
                {
                    reaction -= dt;
                    Face(lastSeen, 360f, dt);
                }
                else Combat(dt);
            }
            else Return(dt);

            if (knockback.sqrMagnitude > 0.01f)
            {
                Move(knockback * dt);
                knockback = Vector3.MoveTowards(knockback, Vector3.zero, 18f * dt);
            }
            Separate(dt);
            Depenetrate();

            Animate(dt, Flat(transform.position - before).sqrMagnitude > 0.00001f);

            if (flashTimer > 0f)
            {
                flashTimer -= dt;
                if (flashTimer <= 0f) SetFlash(false);
            }
        }

        // ------------------------------------------------------------ 索敵
        bool FindPlayer()
        {
            if (playerTf != null) return true;
            playerTf = DungeonBootstrap.PlayerTransform;
            if (playerTf != null) playerCc = playerTf.GetComponent<CharacterController>();
            return playerTf != null;
        }

        protected Vector3 PlayerCenter { get { return playerCc != null ? playerCc.bounds.center : playerTf.position; } }

        protected Bounds PlayerBounds
        {
            get { return playerCc != null ? playerCc.bounds : new Bounds(playerTf.position, new Vector3(0.6f, 1.8f, 0.6f)); }
        }

        protected Vector3 Center
        {
            get { return Flying ? transform.position : transform.position + Vector3.up * (Height * 0.6f); }
        }

        void Sense(float dt)
        {
            if (PlayerHealth.IsDead)
            {
                if (alerted || hp < MaxHp)
                {
                    alerted = false;
                    canSee = false;
                    hp = MaxHp;
                    ResetCombat();
                }
                return;
            }

            senseTimer -= dt;
            if (senseTimer <= 0f)
            {
                senseTimer = SenseInterval;
                canSee = Vector3.Distance(Center, PlayerCenter) <= DetectRange && LineClear(Center, PlayerCenter);
            }

            if (canSee)
            {
                if (!alerted) reaction = ReactionTime;
                alerted = true;
                memory = MemoryTime;
                lastSeen = PlayerCenter;
            }
            else if (alerted)
            {
                memory -= dt;
                if (memory <= 0f) { alerted = false; ResetCombat(); }
            }
        }

        // ------------------------------------------------------------ 衝突・移動
        /// <summary>壁などの障害物か。敵同士とプレイヤーは壁扱いしない。</summary>
        public static bool IsWall(Collider c)
        {
            if (c == null || c.isTrigger) return false;
            if (c.GetComponentInParent<EnemyBase>() != null) return false;
            if (c.GetComponentInParent<EnemySlime>() != null) return false;
            if (c.GetComponentInParent<CharacterController>() != null) return false;
            return true;
        }

        public static bool LineClear(Vector3 from, Vector3 to)
        {
            Vector3 d = to - from;
            float len = d.magnitude;
            if (len < 0.01f) return true;
            RaycastHit[] hits = Physics.RaycastAll(from, d / len, len, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
                if (IsWall(hits[i].collider)) return false;
            return true;
        }

        void CastPoints(out Vector3 a, out Vector3 b)
        {
            if (Flying) { a = transform.position; b = a; return; }
            float low = Radius + 0.15f;   // 床の凹凸を拾わない高さ
            a = transform.position + Vector3.up * low;
            b = transform.position + Vector3.up * Mathf.Max(low, Height - Radius);
        }

        bool FirstWall(Vector3 dir, float dist, out RaycastHit best)
        {
            Vector3 a, b;
            CastPoints(out a, out b);
            RaycastHit[] hits = Physics.CapsuleCastAll(a, b, Radius * 0.95f, dir, dist, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            best = default(RaycastHit);
            float min = float.MaxValue;
            for (int i = 0; i < hits.Length; i++)
            {
                // distance 0 は開始時点の重なり → Depenetrate で押し出す
                if (hits[i].distance <= 0f || !IsWall(hits[i].collider)) continue;
                if (hits[i].distance < min) { min = hits[i].distance; best = hits[i]; }
            }
            return min < float.MaxValue;
        }

        /// <summary>水平移動。壁に当たったら壁沿いに滑る。</summary>
        protected void Move(Vector3 delta)
        {
            delta.y = 0f;
            for (int i = 0; i < 2; i++)
            {
                float len = delta.magnitude;
                if (len < 0.0001f) return;
                Vector3 dir = delta / len;
                RaycastHit hit;
                if (!FirstWall(dir, len + 0.02f, out hit))
                {
                    transform.position += delta;
                    return;
                }
                float allowed = Mathf.Clamp(hit.distance - 0.02f, 0f, len);
                transform.position += dir * allowed;
                Vector3 n = Flat(hit.normal);
                if (n.sqrMagnitude < 0.001f) return;
                n.Normalize();
                Vector3 rest = dir * (len - allowed);
                delta = rest - n * Vector3.Dot(rest, n);
                delta.y = 0f;
            }
        }

        void Depenetrate()
        {
            Vector3 a, b;
            CastPoints(out a, out b);
            Collider[] cols = Physics.OverlapCapsule(a, b, Radius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < cols.Length; i++)
            {
                if (!IsWall(cols[i])) continue;
                Vector3 dir;
                float depth;
                if (!Physics.ComputePenetration(body, transform.position, transform.rotation,
                        cols[i], cols[i].transform.position, cols[i].transform.rotation, out dir, out depth)) continue;
                Vector3 push = Flat(dir);
                if (push.sqrMagnitude > 0.001f) transform.position += push.normalized * (depth + 0.01f);
            }
        }

        void Separate(float dt)
        {
            for (int i = 0; i < All.Count; i++)
            {
                EnemyBase o = All[i];
                if (o == this || o.dead) continue;
                Vector3 away = transform.position - o.transform.position;
                if (Mathf.Abs(away.y) > 1f) continue;
                away.y = 0f;
                float min = Radius + o.Radius;
                float d = away.magnitude;
                if (d >= min) continue;
                Vector3 dir = d > 0.01f ? away / d : transform.right;
                Move(dir * Mathf.Min(min - d, 1.5f * dt));
            }
        }

        /// <summary>直進移動。壁に当たったら手前で止まり false（突進用・壁沿いに滑らない）。</summary>
        protected bool MoveStraight(Vector3 delta)
        {
            delta.y = 0f;
            float len = delta.magnitude;
            if (len < 0.0001f) return true;
            Vector3 dir = delta / len;
            RaycastHit hit;
            if (!FirstWall(dir, len + 0.02f, out hit))
            {
                transform.position += delta;
                return true;
            }
            transform.position += dir * Mathf.Clamp(hit.distance - 0.02f, 0f, len);
            return false;
        }

        /// <summary>被弾フラッシュ中か。</summary>
        protected bool Flashing { get { return flashTimer > 0f; } }

        protected static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        protected float FlatDistanceToPlayer { get { return Flat(PlayerCenter - transform.position).magnitude; } }

        protected void Face(Vector3 target, float degPerSec, float dt)
        {
            Vector3 d = Flat(target - transform.position);
            if (d.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), degPerSec * dt);
        }

        // ------------------------------------------------------------ ダメージ
        void OnPlayerSwing()
        {
            if (dead || !FindPlayer()) return;
            Camera cam = Camera.main;
            Transform eye = cam != null ? cam.transform : playerTf;
            Vector3 to = Flat(transform.position - playerTf.position);
            if (to.magnitude > WeaponSpellResolver.SwingReach) return;
            if (Vector3.Angle(Flat(eye.forward), to) > WeaponSpellResolver.SwingHalfAngle) return;
            if (!LineClear(eye.position, Center)) return; // 壁越しには当たらない
            TakeDamage(new DamageInfo(WeaponSpellResolver.SwingMeleeDamage, DamageType.Physical,
                Center, to.normalized, playerTf.gameObject)); KazGame.Items.LootPouch.Wear();
        }

        public void RescaleHp(float ratio) { hp *= ratio; }

        public void TakeDamage(DamageInfo info)
        {
            if (dead || info.Amount <= 0f) return;
            hp -= info.Amount;
            flashTimer = FlashTime;
            SetFlash(true);
            knockback = Flat(info.Direction).normalized * 3.5f;

            if (FindPlayer() && !PlayerHealth.IsDead)
            {
                if (!alerted) reaction = 0.15f;
                alerted = true;
                memory = MemoryTime;
                lastSeen = PlayerCenter;
            }

            VoxelFx.Burst(Center, DeathPalette, 6, 3f, 0.07f, 0.4f, 9f, FxBlend.Opaque, Vector3.up);
            CombatFx.ShowHit(info.Point == Vector3.zero ? Center : info.Point, info.Amount, info.Type, info.Direction);
            if (hp <= 0f) Die();
        }

        void Die()
        {
            dead = true;
            body.enabled = false; // ドロップの着地判定を邪魔しない
            VoxelFx.Burst(Center, DeathPalette, 30, 4.5f, 0.13f, 0.8f, 10f, FxBlend.Opaque, Vector3.up);
            Vector3 ground = new Vector3(transform.position.x, floorY, transform.position.z);
            SpawnLoot(ground);
            KazGame.Quests.QuestBoard.EnemyKilled(this);
            if (ManaPool.Instance != null) ManaPool.Instance.Restore(8f);
            Destroy(gameObject);
        }

        protected virtual void SpawnLoot(Vector3 ground) { DropSystem.SpawnDrop(ground); }

        void SetFlash(bool on)
        {
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i] != null) renderers[i].SetPropertyBlock(on ? flashBlock : null);
        }

        // ------------------------------------------------------------ ボクセル生成
        protected static Transform Pivot(string name, Transform parent, Vector3 localPos)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            return t;
        }

        protected static Transform Box(Transform parent, float x, float y, float z, float w, float h, float d, Color color)
        {
            if (materials == null) materials = new VoxelMaterialFactory();
            return CreateBox(parent, new Vector3(x, y, z), new Vector3(w, h, d), materials.Get(color));
        }

        protected static Transform GlowBox(Transform parent, float x, float y, float z, float w, float h, float d, Color color)
        {
            Material m;
            if (!glowMats.TryGetValue(color, out m) || m == null)
            {
                if (materials == null) materials = new VoxelMaterialFactory();
                m = new Material(materials.Get(color));
                m.EnableKeyword("_EMISSION");
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", color * 2f);
                glowMats[color] = m;
            }
            return CreateBox(parent, new Vector3(x, y, z), new Vector3(w, h, d), m);
        }

        static Transform CreateBox(Transform parent, Vector3 pos, Vector3 size, Material mat)
        {
            if (cubeMesh == null)
            {
                GameObject tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cubeMesh = tmp.GetComponent<MeshFilter>().sharedMesh;
                tmp.SetActive(false);
                Destroy(tmp);
            }
            Transform t = Pivot("Voxel", parent, pos);
            t.localScale = size;
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = cubeMesh;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return t;
        }
    }
}
