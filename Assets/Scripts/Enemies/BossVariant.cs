using System.Collections;
using UnityEngine;
using KazGame.Core;
using KazGame.Dungeon;
using KazGame.Player;

namespace KazGame.Enemies
{
    /// <summary>ボスのダンジョン別パレット。石の守護者（ダンジョン1）は何も変えない。</summary>
    internal static class BossVariant
    {
        public enum Kind { Stone, Drowned, Lava, Frozen }

        public static Kind Current()
        {
            if (FrozenTheme.IsFrozen) return Kind.Frozen;
            if (DungeonTheme.IsLava) return Kind.Lava;
            if (DungeonTheme.IsDrowned) return Kind.Drowned;
            return Kind.Stone;
        }

        static readonly Color[] Orig =
        {
            new Color(0.47f, 0.47f, 0.51f), new Color(0.37f, 0.38f, 0.42f), new Color(0.58f, 0.58f, 0.60f),
            new Color(0.25f, 0.26f, 0.29f), new Color(0.26f, 0.47f, 0.19f), new Color(0.38f, 0.58f, 0.27f),
        };
        // 石A, 石B, 石C, 暗, 苔, 苔2
        static readonly Color[] Drowned =
        {
            new Color(0.30f, 0.46f, 0.50f), new Color(0.22f, 0.36f, 0.42f), new Color(0.42f, 0.60f, 0.62f),
            new Color(0.14f, 0.24f, 0.28f), new Color(0.10f, 0.40f, 0.18f), new Color(0.16f, 0.50f, 0.26f),
        };
        static readonly Color[] Lava =
        {
            new Color(0.30f, 0.17f, 0.13f), new Color(0.22f, 0.12f, 0.10f), new Color(0.40f, 0.24f, 0.17f),
            new Color(0.12f, 0.07f, 0.06f), new Color(0.20f, 0.10f, 0.07f), new Color(0.28f, 0.15f, 0.08f),
        };
        static readonly Color EyeOrig = new Color(0.35f, 0.95f, 1f);
        static readonly Color EyeDrowned = new Color(0.45f, 0.75f, 1f);
        static readonly Color EyeLava = new Color(1f, 0.62f, 0.12f); // 怒りの赤目(1,0.12,0.08)とは色相が違う琥珀色

        static bool Near(Color a, Color b) { return Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.012f; }

        public static Color CalmEye()
        {
            Kind k = Current();
            return k == Kind.Drowned ? EyeDrowned : k == Kind.Lava ? EyeLava : k == Kind.Frozen ? FrozenTheme.Eye : EyeOrig;
        }

        /// <summary>GetMat に渡る色を差し替える。石の守護者では何もしない。</summary>
        public static void Remap(ref Color c, ref Color emis)
        {
            Kind k = Current();
            if (k == Kind.Stone) return;
            if (Near(c, EyeOrig)) { c = CalmEye(); emis = c * 0.4f; return; }
            Color[] to = k == Kind.Drowned ? Drowned : k == Kind.Frozen ? FrozenTheme.Palette : Lava;
            for (int i = 0; i < Orig.Length; i++)
                if (Near(c, Orig[i])) { c = to[i]; return; }
        }

        static Material waveMat, poolMat, edgeMat;
        public static Material WaveMat { get { if (waveMat == null) waveMat = BossFx.NewMaterial(new Color(0.2f, 0.7f, 0.9f), new Color(0.2f, 0.9f, 1.3f)); return waveMat; } }
        public static Material PoolMat { get { if (poolMat == null) poolMat = BossFx.NewMaterial(new Color(1f, 0.4f, 0.05f), new Color(2.4f, 0.8f, 0.1f)); return poolMat; } }
        public static Material EdgeMat { get { if (edgeMat == null) edgeMat = BossFx.NewMaterial(new Color(0.3f, 0.8f, 1f), new Color(0.4f, 1.2f, 1.6f)); return edgeMat; } }

        public static GameObject Cube(Vector3 pos, Vector3 size, Material m, float life)
        {
            GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(g.GetComponent<Collider>());
            g.transform.position = pos; g.transform.localScale = size;
            g.GetComponent<Renderer>().sharedMaterial = m;
            Object.Destroy(g, life);
            return g;
        }
    }

    public partial class BossGolem
    {
        // ---- 特殊技の設定（READMEに記載） ----
        const float SpecialRange = 18f;
        const float WaveRange = 11f, WaveHalfAngle = 35f, WaveTelegraph = 1.1f, WaveSpeed = 9f, WaveDamageMul = 0.8f, WaveKnock = 2.5f;
        const float PoolRadius = 2.2f, PoolTelegraph = 1.1f, PoolLife = 5f, PoolTick = 0.5f, PoolTickMul = 0.04f;
        int normalsSinceSpecial;

        /// <summary>通常攻撃（叩きつけ・岩投げ）が出せる状況なら、数回に1回だけ特殊技に置き換える。</summary>
        bool TryStartSpecial(float dist)
        {
            BossVariant.Kind kind = BossVariant.Current();
            if (kind == BossVariant.Kind.Stone) return false;
            bool normal = dist <= SlamTriggerRange || (dist >= RockMinRange && dist <= RockMaxRange);
            int need = enraged ? 1 : 2; // 通常攻撃 2回（怒り時1回）ごとに1回
            if (normalsSinceSpecial >= need && dist <= SpecialRange)
            {
                normalsSinceSpecial = 0;
                state = State.Attack;
                StartCoroutine(kind == BossVariant.Kind.Drowned ? WaveRoutine() : kind == BossVariant.Kind.Frozen ? FrostRoutine() : PoolRoutine());
                return true;
            }
            if (normal) normalsSinceSpecial++;
            return false;
        }

        void AddVariantDecor()
        {
            if (BossVariant.Current() == BossVariant.Kind.Frozen) { AddFrozenDecor(); return; }
            BossVariant.Kind kind = BossVariant.Current();
            if (kind == BossVariant.Kind.Drowned)
            {
                MatEntry coral = GetMat(new Color(0.95f, 0.45f, 0.5f)), coral2 = GetMat(new Color(0.95f, 0.62f, 0.35f)), shell = GetMat(new Color(0.9f, 0.88f, 0.82f));
                for (int i = -1; i <= 1; i += 2)
                {
                    Box(upper, V(i * 1.15f, 2.68f, 0f), V(0.12f, 0.34f, 0.12f), coral, false, "Coral");
                    Box(upper, V(i * 1.0f, 2.62f, 0.15f), V(0.1f, 0.22f, 0.1f), coral2, false, "Coral");
                    Box(upper, V(i * 1.2f, 2.58f, -0.2f), V(0.22f, 0.1f, 0.18f), shell, false, "Shell");
                }
                Box(upper, V(0f, 3.2f, 0.05f), V(0.1f, 0.3f, 0.1f), coral, false, "Coral");
                Box(upper, V(0.18f, 3.16f, 0.1f), V(0.1f, 0.2f, 0.1f), coral2, false, "Coral");
                Box(upper, V(-0.2f, 3.15f, -0.05f), V(0.24f, 0.08f, 0.2f), shell, false, "Shell");
            }
            else if (kind == BossVariant.Kind.Lava)
            {
                MatEntry glow = GetMat(new Color(1f, 0.45f, 0.1f), new Color(1.6f, 0.55f, 0.1f));
                float[] xs = { -0.5f, -0.15f, 0.25f, 0.55f, -0.3f, 0.4f };
                float[] ys = { 1.5f, 1.95f, 1.4f, 2.0f, 2.2f, 1.7f };
                for (int i = 0; i < xs.Length; i++)
                {
                    bool tall = (i & 1) == 0;
                    Box(upper, V(xs[i], ys[i], 0.6f), tall ? V(0.07f, 0.4f, 0.03f) : V(0.3f, 0.06f, 0.03f), glow, false, "Crack");
                    Box(upper, V(-xs[i], ys[i], -0.54f), tall ? V(0.07f, 0.4f, 0.03f) : V(0.3f, 0.06f, 0.03f), glow, false, "Crack");
                }
                Box(upper, V(-0.4f, 2.98f, 0.52f), V(0.06f, 0.2f, 0.03f), glow, false, "Crack");
                if (legPivotL != null) Box(legPivotL, V(0.1f, -0.4f, 0.37f), V(0.06f, 0.35f, 0.03f), glow, false, "Crack");
                if (legPivotR != null) Box(legPivotR, V(-0.1f, -0.3f, 0.37f), V(0.25f, 0.05f, 0.03f), glow, false, "Crack");
            }
        }

        // ============================================================ 水没: 水流の波
        IEnumerator WaveRoutine()
        {
            state = State.Attack;
            Transform pl = GetPlayer();
            if (pl == null || !HasLineOfSight(pl)) { attackCd = 0.5f; state = State.Chase; yield break; }
            SnapFace(pl.position);
            Vector3 origin = transform.position; origin.y = groundY;
            Vector3 fwd = transform.forward; fwd.y = 0f; fwd.Normalize();

            // 予兆: 扇形の輪郭（両辺と外周）に光る小キューブ
            for (float d = 1.5f; d <= WaveRange; d += 0.9f)
                for (int s = -1; s <= 1; s += 2)
                    BossVariant.Cube(origin + Quaternion.Euler(0f, s * WaveHalfAngle, 0f) * fwd * d + Vector3.up * 0.06f, new Vector3(0.22f, 0.08f, 0.22f), BossVariant.EdgeMat, WaveTelegraph);
            for (float a = -WaveHalfAngle; a <= WaveHalfAngle; a += 5f)
                BossVariant.Cube(origin + Quaternion.Euler(0f, a, 0f) * fwd * WaveRange + Vector3.up * 0.06f, new Vector3(0.3f, 0.08f, 0.3f), BossVariant.EdgeMat, WaveTelegraph);

            float t = 0f;
            while (t < WaveTelegraph)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, t / WaveTelegraph);
                SetArms(Mathf.Lerp(0f, -130f, k), Mathf.Lerp(0f, -130f, k));
                lean = Mathf.Lerp(0f, -8f, k);
                yield return null;
            }
            SetArms(-40f, -40f); lean = 25f;

            // 波: 弧状に並べたキューブが前進する
            int n = 11;
            var pieces = new Transform[n];
            for (int i = 0; i < n; i++)
                pieces[i] = BossVariant.Cube(origin, new Vector3(0.9f, 0.7f, 0.4f), BossVariant.WaveMat, 3f).transform;
            bool hit = false;
            for (float r = 2f; r < WaveRange; r += WaveSpeed * Time.deltaTime)
            {
                for (int i = 0; i < n; i++)
                {
                    float a = Mathf.Lerp(-WaveHalfAngle, WaveHalfAngle, i / (float)(n - 1));
                    Vector3 dir = Quaternion.Euler(0f, a, 0f) * fwd;
                    if (pieces[i] != null)
                    {
                        pieces[i].position = origin + dir * r + Vector3.up * 0.35f;
                        pieces[i].rotation = Quaternion.LookRotation(dir);
                    }
                }
                Transform p = GetPlayer();
                if (!hit && p != null && !PlayerHealth.IsDead)
                {
                    Vector3 d = p.position - origin; float dy = d.y; d.y = 0f;
                    if (Mathf.Abs(dy) < 2.5f && d.magnitude > r - 1f && d.magnitude < r + 0.5f && Vector3.Angle(fwd, d) <= WaveHalfAngle && HasLineOfSight(p))
                    {
                        hit = true;
                        PlayerHealth.DamagePlayer(RockDamage * WaveDamageMul);
                        StartCoroutine(Knockback(p, d.normalized));
                    }
                }
                yield return null;
            }
            for (int i = 0; i < n; i++) if (pieces[i] != null) Destroy(pieces[i].gameObject);

            yield return new WaitForSeconds(0.35f);
            SetArms(-3f, -3f); lean = 0f;
            attackCd = enraged ? CooldownRage : CooldownNormal;
            state = State.Chase;
        }

        IEnumerator Knockback(Transform p, Vector3 dir)
        {
            CharacterController cc = p.GetComponent<CharacterController>();
            if (cc == null) yield break;
            for (float t = 0f; t < 0.25f; t += Time.deltaTime)
            {
                if (cc == null || !cc.enabled) yield break;
                cc.Move(dir * (WaveKnock / 0.25f * Time.deltaTime));
                yield return null;
            }
        }

        // ============================================================ 溶岩: 溶岩だまり
        IEnumerator PoolRoutine()
        {
            state = State.Attack;
            Transform pl = GetPlayer();
            if (pl == null || !HasLineOfSight(pl)) { attackCd = 0.5f; state = State.Chase; yield break; }
            SnapFace(pl.position);
            Vector3 center = pl.position; center.y = groundY; // 予兆時点のプレイヤー位置（動けば避けられる）
            BossFx.SpawnRing(center, PoolRadius, PoolTelegraph, groundY);

            float t = 0f;
            while (t < PoolTelegraph)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, t / PoolTelegraph);
                SetArms(Mathf.Lerp(0f, -110f, k), Mathf.Lerp(0f, -110f, k));
                lean = Mathf.Lerp(0f, -6f, k);
                yield return null;
            }
            SetArms(-30f, -30f); lean = 20f;

            GameObject pool = BossVariant.Cube(center + Vector3.up * 0.04f, new Vector3(PoolRadius * 2f, 0.05f, PoolRadius * 2f), BossVariant.PoolMat, PoolLife + 0.2f);
            pool.GetComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");
            StartCoroutine(PoolBurn(pool, center));

            yield return new WaitForSeconds(0.4f);
            SetArms(-3f, -3f); lean = 0f;
            attackCd = enraged ? CooldownRage : CooldownNormal;
            state = State.Chase;
        }

        // 1回あたりの総ダメージ上限 = SlamDamage x PoolTickMul x (PoolLife/PoolTick) = SlamDamage x 0.4
        IEnumerator PoolBurn(GameObject pool, Vector3 center)
        {
            float life = 0f, tick = 0f;
            while (life < PoolLife && pool != null)
            {
                life += Time.deltaTime; tick += Time.deltaTime;
                float fade = Mathf.Clamp01((PoolLife - life) / 0.8f);
                pool.transform.localScale = new Vector3(PoolRadius * 2f * fade, 0.05f, PoolRadius * 2f * fade);
                if (tick >= PoolTick)
                {
                    tick = 0f;
                    Transform p = GetPlayer();
                    if (p != null && !PlayerHealth.IsDead)
                    {
                        Vector3 d = p.position - center; float dy = d.y; d.y = 0f;
                        if (d.magnitude <= PoolRadius * fade && Mathf.Abs(dy) < 1.2f) PlayerHealth.DamagePlayer(SlamDamage * PoolTickMul);
                    }
                }
                yield return null;
            }
            if (pool != null) Destroy(pool);
        }
    }
}
