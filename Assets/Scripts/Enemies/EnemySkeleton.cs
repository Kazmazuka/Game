// EnemySkeleton.cs (Round 10) 骨スケルトン: 剣を振りかぶる予備動作つきの近接攻撃
using UnityEngine;
using KazGame.Player;

namespace KazGame.Enemies
{
    public sealed class EnemySkeleton : EnemyBase
    {
        public const float Hp = 100f;
        public const float Speed = 2.8f;
        public const float AttackRange = 2.0f;
        public static float Damage { get { return 14f * KazGame.Difficulty.DifficultySettings.DamageMultiplier; } }
        public const float Windup = 0.32f;
        public const float Recover = 0.45f;

        static readonly Color Bone = new Color(0.86f, 0.83f, 0.70f);
        static readonly Color BoneDark = new Color(0.62f, 0.58f, 0.46f);
        static readonly Color Hole = new Color(0.08f, 0.06f, 0.06f);
        static readonly Color Rust = new Color(0.50f, 0.32f, 0.22f);
        static readonly Color[] Palette = { Bone, BoneDark };

        protected override float MaxHp { get { return Hp * KazGame.Difficulty.DifficultySettings.HpMultiplier; } }
        protected override float Radius { get { return 0.35f; } }
        protected override float Height { get { return 1.8f; } }
        protected override float DetectRange { get { return 14f; } }
        protected override Color[] DeathPalette { get { return Palette; } }

        Transform armL, armR, legL, legR;
        float attackT = -1f;   // 0以上なら攻撃中
        bool struck;
        float walk;

        protected override void BuildModel(Transform root)
        {
            legL = Pivot("LegL", root, new Vector3(-0.14f, 0.8f, 0f));
            legR = Pivot("LegR", root, new Vector3(0.14f, 0.8f, 0f));
            foreach (Transform leg in new[] { legL, legR })
            {
                Box(leg, 0f, -0.38f, 0f, 0.11f, 0.72f, 0.11f, Bone);
                Box(leg, 0f, -0.40f, 0f, 0.15f, 0.10f, 0.15f, BoneDark);
                Box(leg, 0f, -0.76f, 0.07f, 0.17f, 0.08f, 0.28f, BoneDark);
            }
            Box(root, 0f, 0.84f, 0f, 0.42f, 0.14f, 0.2f, BoneDark);      // 骨盤
            Box(root, 0f, 1.10f, -0.03f, 0.10f, 0.45f, 0.10f, Bone);     // 背骨
            for (int i = 0; i < 3; i++)
                Box(root, 0f, 1.08f + i * 0.13f, 0.02f, 0.44f - (2 - i) * 0.05f, 0.07f, 0.24f, Bone); // 肋骨
            Box(root, 0f, 1.45f, 0f, 0.56f, 0.09f, 0.16f, BoneDark);     // 肩

            Box(root, 0f, 1.71f, 0f, 0.38f, 0.32f, 0.34f, Bone);         // 頭蓋
            Box(root, 0f, 1.52f, 0.04f, 0.28f, 0.08f, 0.26f, BoneDark);  // 顎
            Box(root, -0.09f, 1.73f, 0.17f, 0.11f, 0.10f, 0.02f, Hole);
            Box(root, 0.09f, 1.73f, 0.17f, 0.11f, 0.10f, 0.02f, Hole);
            GlowBox(root, -0.09f, 1.72f, 0.185f, 0.04f, 0.04f, 0.01f, new Color(1f, 0.2f, 0.1f));
            GlowBox(root, 0.09f, 1.72f, 0.185f, 0.04f, 0.04f, 0.01f, new Color(1f, 0.2f, 0.1f));
            Box(root, 0f, 1.62f, 0.175f, 0.05f, 0.05f, 0.01f, Hole);

            armL = Pivot("ArmL", root, new Vector3(-0.34f, 1.42f, 0f));
            armR = Pivot("ArmR", root, new Vector3(0.34f, 1.42f, 0f));
            foreach (Transform arm in new[] { armL, armR })
            {
                Box(arm, 0f, -0.28f, 0f, 0.09f, 0.56f, 0.09f, Bone);
                Box(arm, 0f, -0.60f, 0f, 0.13f, 0.12f, 0.13f, BoneDark);
            }
            Box(armR, 0f, -0.62f, 0.14f, 0.07f, 0.07f, 0.14f, Hole);     // 柄
            Box(armR, 0f, -0.62f, 0.23f, 0.24f, 0.06f, 0.05f, BoneDark); // 鍔
            Box(armR, 0f, -0.62f, 0.56f, 0.05f, 0.11f, 0.62f, Rust);     // 刃
        }

        protected override void ResetCombat() { attackT = -1f; }

        protected override void Combat(float dt)
        {
            if (attackT >= 0f)
            {
                attackT += dt;
                if (attackT < Windup * 0.7f) Face(lastSeen, 240f, dt); // 後半は向き固定＝避けられる
                if (!struck && attackT >= Windup)
                {
                    struck = true;
                    Vector3 to = Flat(PlayerCenter - transform.position);
                    if (to.magnitude <= AttackRange + 0.25f && Vector3.Angle(transform.forward, to) <= 65f
                        && Mathf.Abs(PlayerCenter.y - Center.y) < 1.8f && LineClear(Center, PlayerCenter))
                        PlayerHealth.DamagePlayer(Damage);
                }
                if (attackT >= Windup + Recover) attackT = -1f;
                return;
            }

            Face(lastSeen, 300f, dt);
            if (canSee && FlatDistanceToPlayer <= AttackRange)
            {
                attackT = 0f;
                struck = false;
                return;
            }
            Vector3 dir = Flat(lastSeen - transform.position);
            if (dir.magnitude > 0.5f) Move(dir.normalized * (Speed * dt));
        }

        protected override void Animate(float dt, bool moving)
        {
            walk += dt * 7f;
            float swing = moving ? Mathf.Sin(walk) * 30f : 0f;
            legL.localRotation = Quaternion.Euler(swing, 0f, 0f);
            legR.localRotation = Quaternion.Euler(-swing, 0f, 0f);
            armL.localRotation = Quaternion.Euler(-swing * 0.6f, 0f, 0f);

            float a = -15f + swing * 0.4f;
            if (attackT >= 0f)
            {
                if (attackT < Windup) a = Mathf.Lerp(-15f, -165f, attackT / (Windup * 0.8f));
                else if (attackT < Windup + 0.15f) a = Mathf.Lerp(-165f, -30f, (attackT - Windup) / 0.15f);
                else a = Mathf.Lerp(-30f, -15f, (attackT - Windup - 0.15f) / (Recover - 0.15f));
            }
            armR.localRotation = Quaternion.Euler(a, 0f, 0f);
        }
    }
}
