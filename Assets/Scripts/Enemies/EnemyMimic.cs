using System.Collections;
using KazGame.Dungeon;
using KazGame.Items;
using KazGame.Magic;
using KazGame.Player;
using UnityEngine;

namespace KazGame.Enemies
{
    /// <summary>正体を現したミミック。跳ねて近づき、口を大きく開けてから噛みつく。</summary>
    public sealed class EnemyMimic : EnemyBase
    {
        public const float Hp = EnemySkeleton.Hp * 1.5f;
        public const float Speed = 2.4f;
        public const float AttackRange = 1.8f;
        public static float Damage { get { return 18f * KazGame.Difficulty.DifficultySettings.DamageMultiplier; } }
        public const float Windup = 0.7f;
        public const float Recover = 0.6f;
        const float RevealTime = 0.35f; // 変身で蓋が開く秒数

        static readonly Color Tooth = new Color(0.95f, 0.93f, 0.82f);
        static readonly Color Tongue = new Color(0.82f, 0.22f, 0.34f);
        static readonly Color Mouth = new Color(0.16f, 0.02f, 0.05f);
        static readonly Color Pupil = new Color(0.08f, 0.02f, 0.02f);
        static readonly Color Eye = new Color(1f, 0.8f, 0.15f);
        static readonly Color[] Palette = { new Color(0.45f, 0.28f, 0.12f), new Color(0.85f, 0.65f, 0.2f), Tongue };

        static Mesh cube;

        protected override float MaxHp { get { return Hp * KazGame.Difficulty.DifficultySettings.HpMultiplier; } }
        protected override float Radius { get { return 0.5f; } }
        protected override float Height { get { return 1f; } }
        protected override float DetectRange { get { return 14f; } }
        protected override Color[] DeathPalette { get { return Palette; } }

        Transform lid, tongue;
        float attackT = -1f, age, hop;
        bool struck;

        protected override void Awake()
        {
            base.Awake();
            VoxelFx.Burst(Center, Palette, 14, 3f, 0.08f, 0.5f, 9f, FxBlend.Opaque, Vector3.up);
            StartCoroutine(GuardFirstFrame());
        }

        // 変身させた魔法の爆風が、同じフレームにもう一度当たらないようにする
        IEnumerator GuardFirstFrame()
        {
            Collider body = GetComponent<Collider>();
            body.enabled = false;
            yield return null;
            if (!dead) body.enabled = true;
        }

        protected override void BuildModel(Transform root)
        {
            Material wood = ChestTextureData.GetWoodMaterial();
            Material gold = ChestTextureData.GetLockMaterial();

            // 寸法は TreasureChest と同じ（前面が +Z）
            Part(root, wood, new Vector3(0f, 0.25f, 0f), new Vector3(1.2f, 0.5f, 0.8f));
            lid = Pivot("Lid", root, new Vector3(0f, 0.5f, -0.4f));
            Part(lid, wood, new Vector3(0f, 0.125f, 0.4f), new Vector3(1.2f, 0.25f, 0.8f));
            Part(lid, gold, new Vector3(0f, 0.02f, 0.83f), new Vector3(0.2f, 0.26f, 0.06f));

            Box(root, 0f, 0.505f, 0.02f, 1.08f, 0.02f, 0.7f, Mouth);
            Box(lid, 0f, -0.005f, 0.4f, 1.08f, 0.02f, 0.7f, Mouth);

            tongue = Pivot("Tongue", root, new Vector3(0f, 0.53f, -0.1f));
            Box(tongue, 0f, 0f, 0.22f, 0.36f, 0.06f, 0.6f, Tongue);
            Box(tongue, 0f, -0.08f, 0.56f, 0.28f, 0.14f, 0.08f, Tongue);

            for (int i = 0; i < 6; i++)
            {
                float x = -0.5f + i * 0.2f;
                float h = i == 0 || i == 5 ? 0.2f : 0.13f; // 両端は牙
                Box(root, x, 0.5f + h * 0.5f, 0.36f, 0.09f, h, 0.06f, Tooth);
                Box(lid, x + (i < 3 ? 0.07f : -0.07f), -h * 0.5f, 0.75f, 0.09f, h, 0.06f, Tooth);
            }

            for (int s = -1; s <= 1; s += 2)
            {
                GlowBox(lid, s * 0.3f, 0.15f, 0.81f, 0.18f, 0.13f, 0.02f, Eye);
                Box(lid, s * 0.28f, 0.14f, 0.825f, 0.05f, 0.11f, 0.02f, Pupil);
            }
        }

        static void Part(Transform parent, Material mat, Vector3 pos, Vector3 size)
        {
            if (cube == null)
            {
                GameObject tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube = tmp.GetComponent<MeshFilter>().sharedMesh;
                tmp.SetActive(false);
                Destroy(tmp);
            }
            Transform t = Pivot("Part", parent, pos);
            t.localScale = size;
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = cube;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }

        protected override void ResetCombat() { attackT = -1f; }

        protected override void Combat(float dt)
        {
            if (age < RevealTime) return;
            if (attackT >= 0f)
            {
                attackT += dt;
                if (attackT < Windup * 0.7f) Face(lastSeen, 240f, dt); // 後半は向き固定＝避けられる
                if (!struck && attackT >= Windup)
                {
                    struck = true;
                    Vector3 to = Flat(PlayerCenter - transform.position);
                    if (to.magnitude <= AttackRange + 0.25f && Vector3.Angle(transform.forward, to) <= 60f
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
            age += dt;
            hop = moving ? hop + dt * 9f : 0f;

            float open = 28f + Mathf.Sin(age * 6f) * 8f;
            float lean = 0f;
            if (attackT >= 0f)
            {
                if (attackT < Windup)
                {
                    float k = Mathf.Clamp01(attackT / (Windup * 0.6f));
                    open = Mathf.Lerp(28f, 95f, k); // 予兆: 大口を開けてのけぞる
                    lean = -18f * k;
                }
                else
                {
                    float k = Mathf.Clamp01((attackT - Windup) / 0.1f);
                    open = Mathf.Lerp(95f, 0f, k);
                    lean = Mathf.Lerp(-18f, 20f, k) * (1f - Mathf.Clamp01((attackT - Windup - 0.2f) / (Recover - 0.2f)));
                }
            }
            if (age < RevealTime) open *= age / RevealTime;

            lid.localRotation = Quaternion.Euler(-open, 0f, 0f);
            tongue.localRotation = Quaternion.Euler(8f + Mathf.Sin(age * 5f) * 6f, Mathf.Sin(age * 3f) * 10f, 0f);
            visual.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(hop)) * 0.18f, 0f);
            visual.localRotation = Quaternion.Euler(lean, 0f, 0f);
        }

        /// <summary>通常の敵ドロップの代わり。コイン多め＋アイテム1個（武器の確率は宝箱と同じ、外れたら素材）。</summary>
        protected override void SpawnLoot(Vector3 ground)
        {
            CoinDrop.Spawn(ground, Random.Range(40, 61)); // ダンジョンの報酬倍率は CoinDrop 側で掛かる
            bool weapon = Random.value < 0.30f * DungeonTheme.RewardFactor * FrozenTheme.Reward;
            DropSystem.SpawnItem(weapon ? ItemDatabase.RollWeapon() : ItemDatabase.RollMaterial(), ground);
        }
    }
}
