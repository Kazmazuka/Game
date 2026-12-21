using UnityEngine;

namespace KazGame.Magic
{
    /// <summary>風刃・岩弾の見た目。該当しない魔法では false を返し、既存の演出に任せる。</summary>
    public static class NewSpellFx
    {
        private static readonly Color[] Wind =
        {
            new Color(0.95f, 1f, 0.95f),
            new Color(0.6f, 1f, 0.75f),
            new Color(0.3f, 0.75f, 0.55f)
        };

        private static readonly Color[] Rock =
        {
            new Color(0.72f, 0.55f, 0.35f),
            new Color(0.5f, 0.36f, 0.22f),
            new Color(0.3f, 0.24f, 0.18f)
        };

        public static bool TryBuild(SpellKind kind, Transform root)
        {
            if (kind == SpellKind.GaleBlade)
            {
                // 三日月形の刃
                VoxelFx.MakeCube(root, new Vector3(0f, 0f, 0.1f), new Vector3(0.22f, 0.04f, 0.1f), Wind[0], FxBlend.Opaque);
                for (int side = -1; side <= 1; side += 2)
                {
                    VoxelFx.MakeCube(root, new Vector3(0.18f * side, 0f, 0.02f), new Vector3(0.16f, 0.035f, 0.09f), Wind[1], FxBlend.Opaque);
                    VoxelFx.MakeCube(root, new Vector3(0.3f * side, 0f, -0.1f), new Vector3(0.1f, 0.03f, 0.1f), Wind[2], FxBlend.Opaque);
                }

                VoxelFx.AddLight(root, Wind[1], 1.4f, 4f);
                return true;
            }

            if (kind == SpellKind.RockBullet)
            {
                VoxelFx.MakeCube(root, Vector3.zero, Vector3.one * 0.34f, Rock[1], FxBlend.Opaque);
                VoxelFx.MakeCube(root, new Vector3(0.13f, 0.1f, 0.05f), Vector3.one * 0.18f, Rock[0], FxBlend.Opaque);
                VoxelFx.MakeCube(root, new Vector3(-0.14f, -0.08f, -0.04f), Vector3.one * 0.2f, Rock[2], FxBlend.Opaque);
                return true;
            }

            return false;
        }

        public static bool TryTrail(SpellKind kind, Vector3 position)
        {
            if (kind == SpellKind.GaleBlade)
            {
                VoxelFx.Burst(position, Wind, 1, 0.5f, 0.06f, 0.2f, 0f, FxBlend.Opaque, Vector3.zero);
                return true;
            }

            if (kind == SpellKind.RockBullet)
            {
                VoxelFx.Burst(position, Rock, 1, 0.6f, 0.11f, 0.35f, 4f, FxBlend.Opaque, Vector3.zero);
                return true;
            }

            return false;
        }

        public static bool TryImpact(SpellKind kind, Vector3 point, Vector3 normal)
        {
            Vector3 fx = point + normal * 0.1f;
            if (kind == SpellKind.GaleBlade)
            {
                VoxelFx.Burst(fx, Wind, 14, 7f, 0.07f, 0.3f, 1f, FxBlend.Opaque, normal);
                VoxelFx.Pulse(fx, Wind[1], 0.7f, 0.1f);
                return true;
            }

            if (kind == SpellKind.RockBullet)
            {
                VoxelFx.Burst(fx, Rock, 32, 6f, 0.2f, 0.7f, 12f, FxBlend.Opaque, normal);
                VoxelFx.Pulse(fx, Rock[0], 1.8f, 0.18f);
                VoxelFx.Flash(point + normal * 0.3f, new Color(1f, 0.8f, 0.55f), 3f, 7f, 0.15f);
                return true;
            }

            return false;
        }
    }
}
