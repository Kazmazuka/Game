// EnemyBat.cs (Round 10) コウモリ: 周りを飛び回り、ときどき急降下して噛みつく
using UnityEngine;
using KazGame.Player;

namespace KazGame.Enemies
{
    public sealed class EnemyBat : EnemyBase
    {
        public const float Hp = 34f;
        public const float FlySpeed = 3.2f;
        public const float DiveSpeed = 6.5f;
        public const float HoverHeight = 1.9f;
        public const float OrbitRadius = 2.6f;
        public static float Damage { get { return 7f * KazGame.Difficulty.DifficultySettings.DamageMultiplier; } }

        static readonly Color Fur = new Color(0.22f, 0.14f, 0.28f);
        static readonly Color Wing = new Color(0.34f, 0.18f, 0.36f);
        static readonly Color Fang = new Color(0.95f, 0.93f, 0.85f);
        static readonly Color[] Palette = { Fur, Wing };

        protected override float MaxHp { get { return Hp * KazGame.Difficulty.DifficultySettings.HpMultiplier; } }
        protected override float Radius { get { return 0.35f; } }
        protected override float Height { get { return 0.7f; } }
        protected override float DetectRange { get { return 12f; } }
        protected override Color[] DeathPalette { get { return Palette; } }
        protected override bool Flying { get { return true; } }

        enum Mode { Orbit, Ready, Dive, Retreat }
        Mode mode = Mode.Orbit;
        float modeT, orbitTime, flap, orbitAngle, orbitDir;
        Vector3 diveTarget;
        bool bit;
        Transform wingL, wingR;

        protected override void Awake()
        {
            base.Awake();
            orbitDir = Random.value < 0.5f ? -1f : 1f;
            orbitAngle = Random.value * Mathf.PI * 2f;
            orbitTime = Random.Range(1.5f, 2.8f);
        }

        protected override void BuildModel(Transform root)
        {
            Box(root, 0f, 0f, 0f, 0.28f, 0.28f, 0.32f, Fur);
            Box(root, 0f, 0.14f, 0.12f, 0.24f, 0.2f, 0.2f, Fur);
            Box(root, -0.09f, 0.29f, 0.1f, 0.08f, 0.14f, 0.05f, Wing);
            Box(root, 0.09f, 0.29f, 0.1f, 0.08f, 0.14f, 0.05f, Wing);
            GlowBox(root, -0.06f, 0.17f, 0.225f, 0.05f, 0.05f, 0.02f, new Color(1f, 0.15f, 0.15f));
            GlowBox(root, 0.06f, 0.17f, 0.225f, 0.05f, 0.05f, 0.02f, new Color(1f, 0.15f, 0.15f));
            Box(root, -0.05f, 0.05f, 0.22f, 0.03f, 0.07f, 0.02f, Fang);
            Box(root, 0.05f, 0.05f, 0.22f, 0.03f, 0.07f, 0.02f, Fang);
            wingL = BuildWing(root, -1f);
            wingR = BuildWing(root, 1f);
        }

        static Transform BuildWing(Transform root, float s)
        {
            Transform w = Pivot("Wing", root, new Vector3(s * 0.13f, 0.05f, 0f));
            Box(w, s * 0.17f, 0f, 0f, 0.34f, 0.04f, 0.28f, Wing);
            Box(w, s * 0.45f, 0f, 0.04f, 0.24f, 0.04f, 0.2f, Wing);
            Box(w, s * 0.63f, 0f, 0.08f, 0.12f, 0.04f, 0.1f, Fur);
            Box(w, s * 0.31f, 0.02f, 0.14f, 0.6f, 0.04f, 0.04f, Fur);
            return w;
        }

        void SetMode(Mode m) { mode = m; modeT = 0f; }

        protected override void ResetCombat() { SetMode(Mode.Orbit); }

        protected override void Combat(float dt)
        {
            modeT += dt;
            Face(lastSeen, 420f, dt);
            float hover = floorY + HoverHeight;

            switch (mode)
            {
                case Mode.Orbit:
                {
                    orbitAngle += orbitDir * 1.4f * dt;
                    Vector3 goal = canSee
                        ? lastSeen + new Vector3(Mathf.Cos(orbitAngle), 0f, Mathf.Sin(orbitAngle)) * OrbitRadius
                        : lastSeen;
                    FlyToward(goal, FlySpeed, dt);
                    MoveHeight(hover, 2f, dt);
                    if (modeT >= orbitTime && canSee && FlatDistanceToPlayer < 4.5f) SetMode(Mode.Ready);
                    break;
                }
                case Mode.Ready: // 予備動作: 少し浮き上がって激しく羽ばたく
                    MoveHeight(hover + 0.4f, 2f, dt);
                    if (modeT >= 0.4f)
                    {
                        diveTarget = PlayerCenter + Vector3.up * 0.35f;
                        bit = false;
                        SetMode(Mode.Dive);
                    }
                    break;
                case Mode.Dive:
                    FlyToward(diveTarget, DiveSpeed, dt);
                    MoveHeight(diveTarget.y, 4f, dt);
                    if (!bit && PlayerBounds.SqrDistance(transform.position) <= 0.45f * 0.45f
                        && LineClear(transform.position, PlayerCenter))
                    {
                        bit = true;
                        PlayerHealth.DamagePlayer(Damage);
                    }
                    if (bit || modeT >= 0.9f || Flat(diveTarget - transform.position).magnitude < 0.2f)
                        SetMode(Mode.Retreat);
                    break;
                case Mode.Retreat:
                    Move(-Flat(PlayerCenter - transform.position).normalized * (FlySpeed * dt));
                    MoveHeight(hover, 2.5f, dt);
                    if (modeT >= 0.7f)
                    {
                        Vector3 rel = transform.position - PlayerCenter;
                        orbitAngle = Mathf.Atan2(rel.z, rel.x);
                        orbitTime = Random.Range(1.5f, 2.8f);
                        SetMode(Mode.Orbit);
                    }
                    break;
            }
        }

        protected override void Return(float dt)
        {
            Face(home, 360f, dt);
            FlyToward(home, 1.5f, dt);
            MoveHeight(home.y, 1.5f, dt);
        }

        void FlyToward(Vector3 goal, float speed, float dt)
        {
            Vector3 d = Flat(goal - transform.position);
            float len = d.magnitude;
            if (len > 0.05f) Move(d / len * Mathf.Min(speed * dt, len));
        }

        void MoveHeight(float y, float speed, float dt)
        {
            Vector3 p = transform.position;
            p.y = Mathf.MoveTowards(p.y, Mathf.Clamp(y, floorY + 0.6f, floorY + 2.6f), speed * dt);
            transform.position = p;
        }

        protected override void Animate(float dt, bool moving)
        {
            flap += dt * (mode == Mode.Ready ? 30f : 17f);
            float a = Mathf.Sin(flap) * 40f;
            wingL.localRotation = Quaternion.Euler(0f, 0f, -a);
            wingR.localRotation = Quaternion.Euler(0f, 0f, a);
            visual.localPosition = new Vector3(0f, Mathf.Sin(flap * 0.5f) * 0.05f, 0f);
        }
    }
}
