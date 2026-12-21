using System.Collections.Generic;
using KazGame.Core;
using UnityEngine;

namespace KazGame.Magic
{
    /// <summary>
    /// 火球・氷槍の弾。毎フレーム SphereCast で進路を確認して着弾判定する（高速でもすり抜けない）。
    /// 当たったコライダーの親方向から IDamageable を探して TakeDamage を呼ぶ。
    /// </summary>
    public sealed class SpellProjectile : MonoBehaviour
    {
        private static readonly Color[] FireBurst =
        {
            new Color(1f, 0.95f, 0.5f),
            new Color(1f, 0.6f, 0.1f),
            new Color(0.9f, 0.25f, 0.05f),
            new Color(0.35f, 0.1f, 0.05f)
        };

        private static readonly Color[] FireTrail =
        {
            new Color(1f, 0.6f, 0.1f),
            new Color(0.9f, 0.25f, 0.05f),
            new Color(0.4f, 0.12f, 0.06f)
        };

        private static readonly Color[] IceBurst =
        {
            new Color(1f, 1f, 1f),
            new Color(0.7f, 0.93f, 1f),
            new Color(0.35f, 0.7f, 1f)
        };

        private static readonly Color[] IceTrail =
        {
            new Color(0.8f, 0.95f, 1f),
            new Color(0.4f, 0.75f, 1f)
        };

        private SpellDefinition spell;
        private Vector3 direction;
        private Transform ignoreRoot;
        private Transform spinner;
        private Vector3 spinSpeed;
        private float age;
        private float trailTimer;
        private bool finished;

        public static SpellProjectile Spawn(SpellDefinition spell, Vector3 position, Vector3 direction, Transform ignoreRoot)
        {
            GameObject go = new GameObject("Spell_" + spell.EnglishName);
            go.transform.position = position;
            go.transform.rotation = Quaternion.LookRotation(direction);
            SpellProjectile projectile = go.AddComponent<SpellProjectile>();
            projectile.Init(spell, direction, ignoreRoot);
            return projectile;
        }

        private void Init(SpellDefinition definition, Vector3 dir, Transform ignore)
        {
            spell = definition;
            direction = dir.normalized;
            ignoreRoot = ignore;

            if (NewSpellFx.TryBuild(spell.Kind, transform))
            {
                return;
            }

            if (spell.Kind == SpellKind.Fireball)
            {
                BuildFireball();
            }
            else
            {
                BuildIceLance();
            }
        }

        private void BuildFireball()
        {
            spinner = new GameObject("Spin").transform;
            spinner.SetParent(transform, false);
            spinSpeed = new Vector3(200f, 280f, 120f);

            VoxelFx.MakeCube(spinner, Vector3.zero, Vector3.one * 0.22f, new Color(1f, 0.95f, 0.6f), FxBlend.Opaque);
            Color ember = new Color(1f, 0.45f, 0.08f);
            Color red = new Color(0.9f, 0.2f, 0.05f);
            VoxelFx.MakeCube(spinner, new Vector3(0.17f, 0f, 0f), Vector3.one * 0.12f, ember, FxBlend.Opaque);
            VoxelFx.MakeCube(spinner, new Vector3(-0.17f, 0f, 0f), Vector3.one * 0.12f, red, FxBlend.Opaque);
            VoxelFx.MakeCube(spinner, new Vector3(0f, 0.17f, 0f), Vector3.one * 0.12f, red, FxBlend.Opaque);
            VoxelFx.MakeCube(spinner, new Vector3(0f, -0.17f, 0f), Vector3.one * 0.12f, ember, FxBlend.Opaque);
            GameObject halo = VoxelFx.MakeCube(spinner, Vector3.zero, Vector3.one * 0.5f, new Color(0.5f, 0.18f, 0.02f), FxBlend.Additive);
            halo.transform.localRotation = Quaternion.Euler(45f, 45f, 0f);

            VoxelFx.AddLight(transform, new Color(1f, 0.55f, 0.2f), 3f, 7f);
        }

        private void BuildIceLance()
        {
            Color shaft = new Color(0.7f, 0.93f, 1f);
            Color fin = new Color(0.4f, 0.75f, 1f);

            VoxelFx.MakeCube(transform, Vector3.zero, new Vector3(0.07f, 0.07f, 0.5f), shaft, FxBlend.Opaque);
            VoxelFx.MakeCube(transform, new Vector3(0f, 0f, 0.31f), new Vector3(0.05f, 0.05f, 0.1f), shaft, FxBlend.Opaque);
            VoxelFx.MakeCube(transform, new Vector3(0f, 0f, 0.4f), new Vector3(0.03f, 0.03f, 0.08f), Color.white, FxBlend.Opaque);
            VoxelFx.MakeCube(transform, new Vector3(0f, 0f, -0.2f), new Vector3(0.2f, 0.03f, 0.14f), fin, FxBlend.Opaque);
            VoxelFx.MakeCube(transform, new Vector3(0f, 0f, -0.2f), new Vector3(0.03f, 0.2f, 0.14f), fin, FxBlend.Opaque);
            VoxelFx.MakeCube(transform, new Vector3(0f, 0f, -0.45f), new Vector3(0.12f, 0.12f, 0.7f), new Color(0.12f, 0.35f, 0.6f), FxBlend.Additive);

            VoxelFx.AddLight(transform, new Color(0.5f, 0.85f, 1f), 1.6f, 5f);
        }

        private void Update()
        {
            if (finished || spell == null)
            {
                return;
            }

            float dt = Time.deltaTime;
            age += dt;

            if (spinner != null)
            {
                spinner.Rotate(spinSpeed * dt, Space.Self);
            }

            Vector3 position = transform.position;
            float step = spell.Speed * dt;

            RaycastHit hit;
            if (SpellPhysics.Cast(position, direction, step, spell.Radius, ignoreRoot, out hit))
            {
                transform.position = position + direction * hit.distance;
                Impact(hit);
                return;
            }

            transform.position = position + direction * step;

            trailTimer -= dt;
            if (trailTimer <= 0f)
            {
                trailTimer = 0.03f;
                SpawnTrail();
            }

            if (age >= spell.Lifetime)
            {
                Fizzle();
            }
        }

        private void SpawnTrail()
        {
            if (NewSpellFx.TryTrail(spell.Kind, transform.position))
            {
                return;
            }

            if (spell.Kind == SpellKind.Fireball)
            {
                VoxelFx.Burst(transform.position, FireTrail, 1, 0.8f, 0.15f, 0.35f, -1.5f, FxBlend.Opaque, Vector3.zero);
            }
            else
            {
                VoxelFx.Burst(transform.position, IceTrail, 1, 0.4f, 0.07f, 0.25f, 0f, FxBlend.Opaque, Vector3.zero);
            }
        }

        private void Impact(RaycastHit hit)
        {
            finished = true;

            Vector3 point = hit.point;
            Vector3 normal = hit.normal;
            GameObject source = ignoreRoot != null ? ignoreRoot.gameObject : null;

            IDamageable direct = hit.collider != null ? hit.collider.GetComponentInParent<IDamageable>() : null;
            if (direct != null)
            {
                direct.TakeDamage(new DamageInfo(spell.Damage, spell.DamageType, point, direction, source));
            }

            if (spell.SplashRadius > 0f)
            {
                ApplySplash(point, direct, source);
            }

            if (NewSpellFx.TryImpact(spell.Kind, point, normal))
            {
                Destroy(gameObject);
                return;
            }

            Vector3 fxPoint = point + normal * 0.1f;
            if (spell.Kind == SpellKind.Fireball)
            {
                VoxelFx.Burst(fxPoint, FireBurst, 26, 7f, 0.16f, 0.55f, 6f, FxBlend.Opaque, normal);
                VoxelFx.Pulse(fxPoint + normal * 0.05f, new Color(1f, 0.7f, 0.25f), 1.4f, 0.16f);
                VoxelFx.Flash(point + normal * 0.3f, new Color(1f, 0.6f, 0.25f), 6f, 9f, 0.25f);
            }
            else
            {
                VoxelFx.Burst(fxPoint, IceBurst, 14, 5f, 0.09f, 0.45f, 9f, FxBlend.Opaque, normal);
                VoxelFx.Pulse(fxPoint, new Color(0.4f, 0.75f, 1f), 0.7f, 0.1f);
                VoxelFx.Flash(point + normal * 0.3f, new Color(0.5f, 0.85f, 1f), 3f, 6f, 0.18f);
            }

            Destroy(gameObject);
        }

        private void ApplySplash(Vector3 point, IDamageable alreadyHit, GameObject source)
        {
            Collider[] colliders = Physics.OverlapSphere(point, spell.SplashRadius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            HashSet<IDamageable> seen = new HashSet<IDamageable>();
            if (alreadyHit != null)
            {
                seen.Add(alreadyHit);
            }

            for (int i = 0; i < colliders.Length; i++)
            {
                Collider c = colliders[i];
                if (c == null || SpellPhysics.IsIgnored(c, ignoreRoot))
                {
                    continue;
                }

                IDamageable target = c.GetComponentInParent<IDamageable>();
                if (target == null || !seen.Add(target))
                {
                    continue;
                }

                Vector3 away = c.bounds.center - point;
                Vector3 dir = away.sqrMagnitude > 0.0001f ? away.normalized : direction;
                target.TakeDamage(new DamageInfo(spell.Damage * spell.SplashFactor, spell.DamageType, point, dir, source));
            }
        }

        private void Fizzle()
        {
            finished = true;
            if (NewSpellFx.TryTrail(spell.Kind, transform.position))
            {
                Destroy(gameObject);
                return;
            }

            Color[] palette = spell.Kind == SpellKind.Fireball ? FireBurst : IceBurst;
            VoxelFx.Burst(transform.position, palette, 6, 2.5f, 0.1f, 0.35f, 2f, FxBlend.Opaque, Vector3.zero);
            Destroy(gameObject);
        }
    }
}
