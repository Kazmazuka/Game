using System.Collections.Generic;
using KazGame.Core;
using UnityEngine;

namespace KazGame.Magic
{
    /// <summary>SpellLibrary.All = 既存5種（Base）＋ 新魔法（末尾に追加）。順番はスペルホイールの並び。</summary>
    public static partial class SpellLibrary
    {
        static SpellDefinition[] all;

        public static SpellDefinition[] All
        {
            get
            {
                if (all == null)
                {
                    var list = new List<SpellDefinition>(Base);
                    list.Add(new SpellDefinition
                    {
                        Kind = SpellKind.PoisonMist, JapaneseName = "毒霧", EnglishName = "POISON MIST",
                        ManaCost = 12f, Damage = 25f, // Damage = 霧が与える総ダメージ（6回に分けて与える）
                        DamageType = DamageType.Earth, // 既存の値を流用（DamageTypeは変更しない）
                        Color = new Color(0.55f, 0.85f, 0.25f),
                        Speed = 20f, Lifetime = 2.5f, Radius = 0.25f, SplashRadius = 2f,
                        Icon = new[] { "..###..", ".#####.", "#######", "#.###.#", "#######", ".#.#.#.", "..#.#.." }
                    });
                    list.Add(new SpellDefinition
                    {
                        Kind = SpellKind.ShadowBolt, JapaneseName = "影弾", EnglishName = "SHADOW BOLT",
                        ManaCost = 8f, Damage = 17f, // 1体あたり（貫通）。氷槍14より少し上
                        DamageType = DamageType.Physical,
                        Color = new Color(0.45f, 0.25f, 0.65f),
                        Speed = 60f, Lifetime = 2f, Radius = 0.2f,
                        Icon = new[] { "..#....", ".###...", "#####..", "#######", "#####..", ".###...", "..#...." }
                    });
                    all = list.ToArray();
                }
                return all;
            }
        }
    }

    /// <summary>毒霧・影弾の発射。SpellCaster.Cast から呼ぶ。</summary>
    public static class ExtraSpells
    {
        public static bool TryCast(SpellDefinition spell, Vector3 muzzle, Vector3 dir, Transform ignoreRoot)
        {
            if (spell.Kind != SpellKind.PoisonMist && spell.Kind != SpellKind.ShadowBolt) return false;
            var go = new GameObject("Spell_" + spell.EnglishName);
            go.transform.position = muzzle;
            go.transform.rotation = Quaternion.LookRotation(dir);
            go.AddComponent<ExtraSpellProjectile>().Init(spell, dir, ignoreRoot);
            return true;
        }
    }

    public sealed class ExtraSpellProjectile : MonoBehaviour
    {
        SpellDefinition spell;
        Vector3 dir;
        Transform ignoreRoot;
        float age, trail;
        readonly HashSet<IDamageable> pierced = new HashSet<IDamageable>();

        public void Init(SpellDefinition s, Vector3 d, Transform ignore)
        {
            spell = s; dir = d.normalized; ignoreRoot = ignore;
            float size = s.Kind == SpellKind.ShadowBolt ? 0.16f : 0.3f;
            VoxelFx.MakeCube(transform, Vector3.zero, new Vector3(size, size, size * (s.Kind == SpellKind.ShadowBolt ? 3f : 1f)), s.Color, FxBlend.Opaque);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            age += dt;
            Vector3 pos = transform.position;
            float step = spell.Speed * dt;
            if (spell.Kind == SpellKind.ShadowBolt) StepShadow(pos, step); else StepMist(pos, step);
            if (this == null) return;
            trail -= dt;
            if (trail <= 0f)
            {
                trail = 0.04f;
                Color[] palette = { spell.Color, spell.Color * 0.6f };
                VoxelFx.Burst(transform.position, palette, 2, 1.2f, 0.08f, 0.4f, 0f, FxBlend.Opaque, -dir);
            }
            if (age >= spell.Lifetime) Destroy(gameObject);
        }

        // 貫通: 敵は貫通して進み、1体につき1回だけダメージ。壁（ダメージを受けない物）で消える
        void StepShadow(Vector3 pos, float step)
        {
            RaycastHit[] hits = Physics.SphereCastAll(pos, spell.Radius, dir, step, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (RaycastHit h in hits)
            {
                if (SpellPhysics.IsIgnored(h.collider, ignoreRoot)) continue;
                IDamageable target = h.collider.GetComponentInParent<IDamageable>();
                if (target == null)
                {
                    transform.position = pos + dir * Mathf.Max(0f, h.distance);
                    VoxelFx.Burst(transform.position, new[] { spell.Color, spell.Color * 0.5f }, 10, 5f, 0.1f, 0.4f, 4f, FxBlend.Opaque, h.normal);
                    Destroy(gameObject);
                    return;
                }
                if (pierced.Add(target))
                    target.TakeDamage(new DamageInfo(spell.Damage, spell.DamageType, h.point, dir, ignoreRoot != null ? ignoreRoot.gameObject : null));
            }
            transform.position = pos + dir * step;
        }

        void StepMist(Vector3 pos, float step)
        {
            RaycastHit hit;
            if (SpellPhysics.Cast(pos, dir, step, spell.Radius, ignoreRoot, out hit))
            {
                Vector3 center = hit.point + hit.normal * 0.2f + Vector3.up * 0.5f;
                var cloud = new GameObject("PoisonCloud");
                cloud.transform.position = center;
                cloud.AddComponent<PoisonCloud>().Init(spell, ignoreRoot);
                Destroy(gameObject);
                return;
            }
            transform.position = pos + dir * step;
        }
    }

    /// <summary>毒の霧。半径内の敵に 0.5 秒ごとに小ダメージ。霧の外に出ればダメージは止まる。</summary>
    public sealed class PoisonCloud : MonoBehaviour
    {
        public const float Life = 3f, Tick = 0.5f;
        SpellDefinition spell;
        Transform ignoreRoot;
        float age, tick, puff;

        public void Init(SpellDefinition s, Transform ignore) { spell = s; ignoreRoot = ignore; }

        void Update()
        {
            age += Time.deltaTime; tick += Time.deltaTime; puff -= Time.deltaTime;
            float r = spell.SplashRadius;
            if (puff <= 0f)
            {
                puff = 0.12f;
                Vector3 p = transform.position + Random.insideUnitSphere * r * 0.8f;
                VoxelFx.Burst(p, new[] { spell.Color, spell.Color * 0.7f, new Color(0.3f, 0.5f, 0.15f) }, 2, 0.5f, 0.22f, 0.9f, -0.3f, FxBlend.Opaque, Vector3.up);
            }
            if (tick >= Tick)
            {
                tick -= Tick;
                float each = spell.Damage / (Life / Tick); // 総ダメージ = Damage
                var seen = new HashSet<IDamageable>();
                foreach (Collider c in Physics.OverlapSphere(transform.position, r, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (SpellPhysics.IsIgnored(c, ignoreRoot)) continue;
                    IDamageable t = c.GetComponentInParent<IDamageable>();
                    if (t != null && seen.Add(t))
                        t.TakeDamage(new DamageInfo(each, spell.DamageType, c.bounds.center, Vector3.up, ignoreRoot != null ? ignoreRoot.gameObject : null));
                }
            }
            if (age >= Life) Destroy(gameObject);
        }
    }
}
