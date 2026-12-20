using KazGame.Core;
using UnityEngine;

namespace KazGame.Magic
{
    /// <summary>雷撃。カメラ正面へ即時にレイを飛ばし、命中点まで稲妻の線を描く。</summary>
    public static class LightningBolt
    {
        private static readonly Color[] Sparks =
        {
            new Color(1f, 1f, 1f),
            new Color(1f, 0.95f, 0.45f),
            new Color(0.6f, 0.75f, 1f)
        };

        public static void Cast(SpellDefinition spell, Transform cameraTransform, Vector3 muzzle, Transform ignoreRoot)
        {
            Vector3 origin = cameraTransform.position;
            Vector3 dir = cameraTransform.forward;

            RaycastHit hit;
            bool hasHit = SpellPhysics.Cast(origin, dir, spell.Range, spell.Radius, ignoreRoot, out hit);
            Vector3 end = hasHit ? hit.point : origin + dir * spell.Range;
            Vector3 normal = hasHit ? hit.normal : -dir;

            LightningFx.Spawn(muzzle, end);
            VoxelFx.Flash(muzzle, new Color(0.7f, 0.8f, 1f), 3f, 6f, 0.12f);

            if (!hasHit)
            {
                return;
            }

            IDamageable target = hit.collider != null ? hit.collider.GetComponentInParent<IDamageable>() : null;
            if (target != null)
            {
                GameObject source = ignoreRoot != null ? ignoreRoot.gameObject : null;
                target.TakeDamage(new DamageInfo(spell.Damage, spell.DamageType, end, dir, source));
            }

            Vector3 fxPoint = end + normal * 0.05f;
            VoxelFx.Burst(fxPoint, Sparks, 16, 9f, 0.08f, 0.3f, 4f, FxBlend.Opaque, normal);
            VoxelFx.Pulse(fxPoint, new Color(0.8f, 0.85f, 1f), 0.8f, 0.12f);
            VoxelFx.Flash(end + normal * 0.3f, new Color(0.75f, 0.85f, 1f), 5f, 8f, 0.2f);
        }
    }

    /// <summary>稲妻の線（LineRenderer 2本）。短時間ちらつきながら細くなって消える。</summary>
    public sealed class LightningFx : MonoBehaviour
    {
        private const float Life = 0.22f;
        private const float RerollInterval = 0.045f;
        private const float CoreWidth = 0.07f;
        private const float GlowWidth = 0.28f;
        private const float Amplitude = 0.35f;
        private const float Grid = 0.08f;

        private Vector3 start;
        private Vector3 end;
        private LineRenderer core;
        private LineRenderer glow;
        private float age;
        private float rerollTimer;

        public static void Spawn(Vector3 start, Vector3 end)
        {
            GameObject go = new GameObject("LightningFx");
            LightningFx fx = go.AddComponent<LightningFx>();
            fx.Init(start, end);
        }

        private void Init(Vector3 from, Vector3 to)
        {
            start = from;
            end = to;

            core = CreateLine(transform, "Core", VoxelFx.GetMaterial(new Color(0.95f, 0.97f, 1f), FxBlend.Additive), CoreWidth);

            GameObject glowObject = new GameObject("Glow");
            glowObject.transform.SetParent(transform, false);
            glow = CreateLine(glowObject.transform, "GlowLine", VoxelFx.GetMaterial(new Color(0.28f, 0.42f, 1f), FxBlend.Additive), GlowWidth);

            Rebuild();
        }

        private static LineRenderer CreateLine(Transform parent, string name, Material material, float width)
        {
            LineRenderer line = parent.gameObject.AddComponent<LineRenderer>();
            line.sharedMaterial = material;
            line.useWorldSpace = true;
            line.widthMultiplier = width;
            line.numCapVertices = 0;
            line.numCornerVertices = 0;
            line.alignment = LineAlignment.View;
            line.textureMode = LineTextureMode.Stretch;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }

        private static float Quantize(float value)
        {
            return Mathf.Round(value / Grid) * Grid;
        }

        private void Rebuild()
        {
            Vector3 delta = end - start;
            float length = delta.magnitude;
            Vector3 forward = length > 0.001f ? delta / length : Vector3.forward;
            Vector3 right = Vector3.Cross(forward, Vector3.up);
            if (right.sqrMagnitude < 0.01f)
            {
                right = Vector3.right;
            }

            right.Normalize();
            Vector3 up = Vector3.Cross(right, forward);

            int segments = Mathf.Clamp(Mathf.CeilToInt(length / 1.2f), 4, 40);
            core.positionCount = segments + 1;
            glow.positionCount = segments + 1;

            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments;
                Vector3 p = Vector3.Lerp(start, end, t);
                if (i > 0 && i < segments)
                {
                    float a = Quantize(Random.Range(-Amplitude, Amplitude));
                    float b = Quantize(Random.Range(-Amplitude, Amplitude));
                    p += right * a + up * b;
                }

                core.SetPosition(i, p);
                glow.SetPosition(i, p);
            }
        }

        private void Update()
        {
            age += Time.deltaTime;
            if (age >= Life)
            {
                Destroy(gameObject);
                return;
            }

            rerollTimer += Time.deltaTime;
            if (rerollTimer >= RerollInterval)
            {
                rerollTimer = 0f;
                Rebuild();
            }

            float k = 1f - age / Life;
            core.widthMultiplier = CoreWidth * k;
            glow.widthMultiplier = GlowWidth * k;
        }
    }
}
