// =============================================================================
//  BossGolem.cs  (Round 7 / 新規ファイル)
//  ボス「石の守護者」。コード生成のキューブで組み立てたドット/ボクセル調ゴーレム。
//   - HP600 / IDamageable 実装 + WeaponViewmodel.SwingStarted 購読
//   - 叩きつけ(予兆リング0.8秒→半径4m/25dmg) と 岩投げ(放物線→半径2m/15dmg)
//   - HP50%以下で怒り状態（移動・攻撃間隔UP、目が赤く発光）
//   - 画面上部中央にHPバー(OnGUI)、撃破でドロップ＋崩壊演出
//  入力は使用しない。外部アセット不使用。
//  このファイルには MonoBehaviour は BossGolem のみ。演出は同ファイル内の BossFx (plain class) が担当し、
//  BossGolem.Update / BossBootstrap.Update のどちらかが毎フレーム1回だけ Tick する。
// =============================================================================
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using KazGame.Core;
using KazGame.Dungeon;
using KazGame.Items;
using KazGame.Player;
using KazGame.Weapons;

namespace KazGame.Enemies
{
    [DisallowMultipleComponent]
    public partial class BossGolem : MonoBehaviour, IDamageable
    {
        // ------------------------------------------------------------ 仕様数値
        public static string BossName { get { if (KazGame.Dungeon.FrozenTheme.IsFrozen) return "氷結の守護者"; return KazGame.Dungeon.DungeonTheme.IsLava ? "溶岩の守護者" : KazGame.Dungeon.DungeonTheme.IsDrowned ? "水没の守護者" : "石の守護者"; } }
        public static float MaxHp { get { return 600f * KazGame.Difficulty.DifficultySettings.HpMultiplier * KazGame.Dungeon.DungeonTheme.BossExtra * KazGame.Dungeon.FrozenTheme.BossHp; } }

        public const float AggroRange = 18f;          // この距離にプレイヤーが入ると戦闘開始
        public const float LoseRange = 45f;           // これ以上離れたらリセット
        public const float MoveSpeed = 1.6f;          // m/s
        public const float RageSpeedMul = 1.5f;
        public const float StopDistance = 2.6f;       // 近づきすぎない距離

        public const float SlamTriggerRange = 4.5f;   // 叩きつけを使う距離
        public const float SlamRadius = 4f;
        public static float SlamDamage { get { return 25f * KazGame.Difficulty.DifficultySettings.DamageMultiplier * KazGame.Dungeon.DungeonTheme.BossExtra * KazGame.Dungeon.FrozenTheme.BossDamage; } }
        public const float SlamTelegraph = 0.8f;      // 予兆リング表示時間
        public const float SlamForwardOffset = 1.2f;  // 衝撃中心は正面1.2m（拳が叩きつける位置）

        public const float RockMinRange = 6f;
        public const float RockMaxRange = 32f;
        public const float RockRadius = 2f;
        public static float RockDamage { get { return 15f * KazGame.Difficulty.DifficultySettings.DamageMultiplier * KazGame.Dungeon.DungeonTheme.BossExtra * KazGame.Dungeon.FrozenTheme.BossDamage; } }

        public const float SwingRange = 4.6f;         // スライム(3.2m)より少し広い
        public const float SwingAngle = 60f;
        public const float SwingDamage = 34f;         // スライムと同じ剣ダメージ

        public const float CooldownNormal = 2.8f;
        public const float CooldownRage = 1.6f;

        const float FlashDuration = 0.14f;

        // ------------------------------------------------------------ 公開状態
        public bool IsDead { get; private set; }
        public bool IsEnraged { get { return enraged; } }
        public bool IsEngaged { get { return state == State.Chase || state == State.Attack; } }
        /// <summary>出現前（見えない・当たらない・感知しない）。</summary>
        public bool IsHidden { get { return state == State.Hidden; } }
        /// <summary>登場演出中（無敵・攻撃しない）。</summary>
        public bool IsIntroPlaying { get { return state == State.Intro; } }
        public float Hp { get { return hp; } }
        public event System.Action Died;

        // ------------------------------------------------------------ 内部
        enum State { Dormant, Chase, Attack, Dying, Hidden, Intro }
        bool arenaControlled; // BossArena が出現を管理する
        State state = State.Dormant;

        float hp = MaxHp;
        bool enraged;
        float attackCd;
        float flashT;
        float groundY;
        Vector3 home;
        Quaternion homeRot;

        // 見た目
        sealed class MatEntry { public Material mat; public Color baseCol; public Color emis; }
        readonly List<MatEntry> matEntries = new List<MatEntry>();
        readonly Dictionary<string, MatEntry> matByKey = new Dictionary<string, MatEntry>();
        readonly List<Collider> colliders = new List<Collider>();
        MatEntry eyeEntry;
        Transform upper, armPivotL, armPivotR, legPivotL, legPivotR, handR;
        float armAngleL, armAngleR;
        float lean;                       // 上半身の前傾(度)。腰を軸に回す
        float legSwing, walkPhase, bobPhase;
        bool moving;
        GameObject heldRock;

        // UI
        float shownFrac = 1f;
        float hitHold;
        static Texture2D whiteTex;
        static Font jpFont;
        static bool jpFontTried;
        GUIStyle nameStyle;

        // 共有
        static Transform cachedPlayer;
        static float nextFindTime;
        static readonly RaycastHit[] castBuf = new RaycastHit[16];

        // ============================================================ 生成
        public static BossGolem Spawn(Vector3 roomCenter)
        {
            float gy;
            if (!TryFindGround(roomCenter, out gy))
            {
                gy = roomCenter.y;
                Debug.LogWarning("[BossGolem] 床が見つからないため DeepestRoomCenter の Y をそのまま使います: " + gy);
            }

            GameObject go = new GameObject("BossGolem_StoneGuardian");
            go.transform.position = new Vector3(roomCenter.x, gy, roomCenter.z);

            Vector3 toStart = DungeonBootstrap.StartRoomCenter - roomCenter;
            toStart.y = 0f;
            if (toStart.sqrMagnitude > 0.01f) go.transform.rotation = Quaternion.LookRotation(toStart.normalized);

            return go.AddComponent<BossGolem>();
        }

        internal static void ResetStatics()
        {
            cachedPlayer = null;
            nextFindTime = 0f;
            whiteTex = null;
            jpFont = null;
            jpFontTried = false;
        }

        internal static Transform GetPlayer()
        {
            Transform t = DungeonBootstrap.PlayerTransform;
            if (t != null) return t;
            if (cachedPlayer != null) return cachedPlayer;
            if (Time.unscaledTime < nextFindTime) return null;
            nextFindTime = Time.unscaledTime + 1f;
            GameObject go = GameObject.Find("Player");
            if (go != null) cachedPlayer = go.transform;
            return cachedPlayer;
        }

        static bool IsIgnoredForGround(Collider c)
        {
            if (c.GetComponentInParent<IDamageable>() != null) return true;
            if (c.GetComponentInParent<CharacterController>() != null) return true;
            return false;
        }

        internal static bool TryFindGround(Vector3 around, out float y)
        {
            Physics.SyncTransforms();
            RaycastHit[] hits = Physics.RaycastAll(around + Vector3.up * 0.5f, Vector3.down, 12f, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            for (int i = 0; i < hits.Length; i++)
            {
                if (IsIgnoredForGround(hits[i].collider)) continue;
                y = hits[i].point.y;
                return true;
            }
            y = around.y;
            return false;
        }

        // ============================================================ ライフサイクル
        void Awake()
        {
            hp = MaxHp;
            home = transform.position;
            homeRot = transform.rotation;
            groundY = home.y;

            Rigidbody rb = gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            BuildBody();
            SetEye(false, 0.4f);   // 休止中は目が弱く光る
        }

        void OnEnable()
        {
            WeaponViewmodel.SwingStarted += OnPlayerSwing;
        }

        void OnDisable()
        {
            WeaponViewmodel.SwingStarted -= OnPlayerSwing;
        }

        void OnDestroy()
        {
            WeaponViewmodel.SwingStarted -= OnPlayerSwing;
            // 崩壊中の破片がマテリアルを参照しているので、撃破済みの場合は破棄しない（極小のリーク）
            if (!IsDead)
            {
                for (int i = 0; i < matEntries.Count; i++)
                    if (matEntries[i].mat != null) Destroy(matEntries[i].mat);
            }
        }

        // ============================================================ 見た目の組み立て
        MatEntry GetMat(Color c, Color emis)
        {
            BossVariant.Remap(ref c, ref emis);
            string key = c.r.ToString("F2") + "_" + c.g.ToString("F2") + "_" + c.b.ToString("F2") + "_" + emis.r.ToString("F2") + emis.g.ToString("F2") + emis.b.ToString("F2");
            MatEntry e;
            if (matByKey.TryGetValue(key, out e)) return e;
            e = new MatEntry();
            e.baseCol = c;
            e.emis = emis;
            e.mat = BossFx.NewMaterial(c, emis);
            matByKey[key] = e;
            matEntries.Add(e);
            return e;
        }

        MatEntry GetMat(Color c) { return GetMat(c, Color.black); }

        Transform Pivot(string n, Transform parent, Vector3 lp)
        {
            Transform t = new GameObject(n).transform;
            t.SetParent(parent, false);
            t.localPosition = lp;
            return t;
        }

        Transform Box(Transform parent, Vector3 lp, Vector3 size, MatEntry m, bool collider, string n)
        {
            GameObject go = BossFx.CreateCube(parent, n, lp, size, m.mat, collider);
            if (collider)
            {
                Collider c = go.GetComponent<Collider>();
                if (c != null) colliders.Add(c);
            }
            return go.transform;
        }

        static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }

        void BuildBody()
        {
            MatEntry stoneA = GetMat(new Color(0.47f, 0.47f, 0.51f));
            MatEntry stoneB = GetMat(new Color(0.37f, 0.38f, 0.42f));
            MatEntry stoneC = GetMat(new Color(0.58f, 0.58f, 0.60f));
            MatEntry dark = GetMat(new Color(0.25f, 0.26f, 0.29f));
            MatEntry moss = GetMat(new Color(0.26f, 0.47f, 0.19f));
            MatEntry moss2 = GetMat(new Color(0.38f, 0.58f, 0.27f));
            Color eyeCol = new Color(0.35f, 0.95f, 1f);
            eyeEntry = GetMat(eyeCol, eyeCol * 0.4f);

            upper = Pivot("Upper", transform, Vector3.zero);

            // --- 腰
            Box(transform, V(0f, 1.05f, 0f), V(1.3f, 0.3f, 0.9f), dark, true, "Hips");
            Box(transform, V(0.25f, 1.22f, 0.15f), V(0.45f, 0.08f, 0.35f), moss, false, "Moss");

            // --- 脚
            for (int s = -1; s <= 1; s += 2)
            {
                Transform p = Pivot(s < 0 ? "LegL" : "LegR", transform, V(s * 0.5f, 0.9f, 0f));
                if (s < 0) legPivotL = p; else legPivotR = p;
                Box(p, V(0f, -0.42f, 0f), V(0.6f, 0.84f, 0.7f), stoneB, true, "Leg");
                Box(p, V(0f, -0.79f, 0.12f), V(0.72f, 0.22f, 0.95f), dark, false, "Foot");
                Box(p, V(s * 0.15f, -0.25f, 0.36f), V(0.26f, 0.22f, 0.06f), moss, false, "Moss");
            }

            // --- 胴
            Box(upper, V(0f, 1.75f, 0f), V(1.6f, 1.1f, 1.0f), stoneA, true, "Torso");
            Box(upper, V(0f, 1.8f, 0.52f), V(1.2f, 0.7f, 0.1f), stoneC, false, "ChestPlate");
            Box(upper, V(0f, 1.85f, 0.58f), V(0.22f, 0.22f, 0.05f), eyeEntry, false, "Rune");
            Box(upper, V(-0.35f, 2.33f, 0.1f), V(0.6f, 0.1f, 0.5f), moss, false, "Moss");
            Box(upper, V(0.4f, 2.32f, -0.15f), V(0.4f, 0.08f, 0.4f), moss2, false, "Moss");
            Box(upper, V(0f, 1.2f, 0.45f), V(1.0f, 0.1f, 0.2f), moss, false, "Moss");

            // ボクセルっぽい凹凸（疑似乱数・固定シード）
            System.Random rng = new System.Random(1337);
            MatEntry[] pebbleMats = new MatEntry[] { stoneC, dark, moss, stoneB, moss2 };
            for (int i = 0; i < 16; i++)
            {
                int face = rng.Next(4);
                float u = (float)rng.NextDouble() * 2f - 1f;
                float v = (float)rng.NextDouble() * 2f - 1f;
                float sz = 0.14f + (float)rng.NextDouble() * 0.18f;
                Vector3 pos;
                if (face == 0) pos = V(u * 0.7f, 1.75f + v * 0.45f, 0.52f);
                else if (face == 1) pos = V(u * 0.7f, 1.75f + v * 0.45f, -0.52f);
                else if (face == 2) pos = V(-0.82f, 1.75f + v * 0.45f, u * 0.4f);
                else pos = V(0.82f, 1.75f + v * 0.45f, u * 0.4f);
                Box(upper, pos, V(sz, sz, sz), pebbleMats[rng.Next(pebbleMats.Length)], false, "Pebble");
            }

            // --- 肩・腕
            for (int s = -1; s <= 1; s += 2)
            {
                Box(upper, V(s * 1.05f, 2.22f, 0f), V(0.65f, 0.5f, 0.85f), stoneB, true, "Shoulder");
                Box(upper, V(s * 1.1f, 2.5f, 0.05f), V(0.5f, 0.1f, 0.55f), moss2, false, "Moss");

                Transform arm = Pivot(s < 0 ? "ArmL" : "ArmR", upper, V(s * 1.1f, 2.2f, 0f));
                Box(arm, V(0f, -0.42f, 0f), V(0.5f, 0.84f, 0.5f), stoneB, false, "UpperArm");
                Box(arm, V(0f, -1.2f, 0.05f), V(0.78f, 0.8f, 0.78f), stoneA, false, "Fist");
                Box(arm, V(0f, -1.58f, 0.12f), V(0.8f, 0.12f, 0.5f), dark, false, "Knuckle");
                Box(arm, V(s * 0.22f, -0.05f, 0f), V(0.3f, 0.1f, 0.4f), moss, false, "Moss");
                Box(arm, V(s * 0.3f, -1.0f, 0.1f), V(0.22f, 0.2f, 0.4f), moss2, false, "Moss");

                if (s < 0) armPivotL = arm;
                else { armPivotR = arm; handR = Pivot("HandR", arm, V(0f, -1.45f, 0.35f)); }
            }

            // --- 頭
            Box(upper, V(0f, 2.7f, 0.05f), V(0.85f, 0.75f, 0.85f), stoneA, true, "Head");
            Box(upper, V(0f, 2.9f, 0.5f), V(0.95f, 0.14f, 0.18f), dark, false, "Brow");
            Box(upper, V(0f, 2.4f, 0.3f), V(0.6f, 0.16f, 0.5f), dark, false, "Jaw");
            Box(upper, V(-0.2f, 2.72f, 0.48f), V(0.2f, 0.1f, 0.06f), eyeEntry, false, "EyeL");
            Box(upper, V(0.2f, 2.72f, 0.48f), V(0.2f, 0.1f, 0.06f), eyeEntry, false, "EyeR");
            Box(upper, V(-0.15f, 3.1f, 0f), V(0.55f, 0.1f, 0.5f), moss, false, "Moss");
            Box(upper, V(0.25f, 3.14f, -0.1f), V(0.25f, 0.08f, 0.3f), moss2, false, "Moss");
            AddVariantDecor();

            ApplyColors(0f);
        }

        // ============================================================ 色（被弾フラッシュ/目）
        void SetEye(bool angry, float intensity)
        {
            if (eyeEntry == null) return;
            Color c = angry ? new Color(1f, 0.12f, 0.08f) : BossVariant.CalmEye();
            eyeEntry.baseCol = c;
            eyeEntry.emis = c * intensity;
            ApplyColors(flashT > 0f ? Mathf.Clamp01(flashT / FlashDuration) : 0f);
        }

        void ApplyColors(float flash)
        {
            for (int i = 0; i < matEntries.Count; i++)
            {
                MatEntry e = matEntries[i];
                if (e.mat == null) continue;
                Color b = Color.Lerp(e.baseCol, Color.white, flash * 0.75f);
                Color em = e.emis + Color.white * (flash * 0.9f);
                BossFx.SetMaterialColors(e.mat, b, em);
            }
        }

        // ============================================================ 更新
        void Update()
        {
            BossFx.TickOnce();
            if (state == State.Dying || state == State.Hidden) return;

            float dt = Time.deltaTime;
            moving = false;

            Transform pl = GetPlayer();
            bool playerAlive = !PlayerHealth.IsDead;

            switch (state)
            {
                case State.Dormant:
                    if (pl != null && playerAlive)
                    {
                        Vector3 d = pl.position - transform.position;
                        float dy = Mathf.Abs(d.y);
                        d.y = 0f;
                        if (d.magnitude <= AggroRange && dy <= 8f && HasLineOfSight(pl)) Engage();
                    }
                    break;

                case State.Chase:
                    if (!playerAlive)
                    {
                        ResetEncounter();
                    }
                    else if (pl != null)
                    {
                        Vector3 d = pl.position - transform.position;
                        d.y = 0f;
                        if (d.magnitude > LoseRange) ResetEncounter();
                        else UpdateChase(pl, dt);
                    }
                    break;

                case State.Attack:
                    if (!playerAlive) ResetEncounter();
                    break;
            }

            AnimateBody(dt);

            // 被弾フラッシュ
            if (flashT > 0f)
            {
                flashT -= dt;
                ApplyColors(Mathf.Clamp01(flashT / FlashDuration));
            }

            // HPバーの残像
            float target = hp / MaxHp;
            if (hitHold > 0f) hitHold -= dt;
            else shownFrac = Mathf.MoveTowards(shownFrac, target, 0.6f * dt);
            if (shownFrac < target) shownFrac = target;
        }

        void Engage()
        {
            if (state != State.Dormant) return;
            state = State.Chase;
            attackCd = 1.0f;
            SetEye(enraged, enraged ? 3.2f : 2.2f);
        }

        void ResetEncounter()
        {
            StopAllCoroutines();
            if (heldRock != null) { Destroy(heldRock); heldRock = null; }
            state = State.Dormant;
            hp = MaxHp;
            shownFrac = 1f;
            enraged = false;
            flashT = 0f;
            transform.SetPositionAndRotation(home, homeRot);
            armAngleL = 0f;
            armAngleR = 0f;
            lean = 0f;
            SetEye(false, 0.4f);
            if (arenaControlled) { state = State.Hidden; SetVisible(false); }
        }

        // ============================================================ 登場演出
        public void HideForIntro()
        {
            if (state == State.Dying) return;
            arenaControlled = true;
            ResetEncounter();
        }

        public void PlayIntro()
        {
            if (state != State.Hidden) return;
            state = State.Intro;
            StartCoroutine(IntroRoutine());
        }

        void SetVisible(bool visible)
        {
            MeshRenderer[] rends = GetComponentsInChildren<MeshRenderer>(true);
            for (int i = 0; i < rends.Length; i++) rends[i].enabled = visible;
            SetColliders(visible);
        }

        void SetColliders(bool on)
        {
            for (int i = 0; i < colliders.Count; i++)
                if (colliders[i] != null) colliders[i].enabled = on;
        }

        IEnumerator IntroRoutine()
        {
            Transform pl = GetPlayer();
            if (pl != null) SnapFace(pl.position);
            BossFx.SpawnRing(home, 2.2f, 0.9f, groundY);   // 落下地点の予告
            yield return new WaitForSeconds(0.35f);

            // 落下（当たり判定は着地まで無効）
            transform.position = home + Vector3.up * 10f;
            SetVisible(true);
            SetColliders(false);
            SetArms(-120f, -120f);
            float t = 0f;
            const float fall = 0.55f;
            while (t < fall)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / fall);
                transform.position = home + Vector3.up * (10f * (1f - k * k));
                yield return null;
            }

            // 着地: プレイヤーが真下にいたら外へ押し出してから当たり判定を戻す
            transform.position = home;
            pl = GetPlayer();
            if (pl != null)
            {
                Vector3 away = pl.position - home;
                away.y = 0f;
                if (away.magnitude < 2.4f)
                {
                    Vector3 dir = away.sqrMagnitude > 0.01f ? away.normalized : transform.forward;
                    PlayerHealth.TeleportPlayer(new Vector3(home.x + dir.x * 2.6f, pl.position.y, home.z + dir.z * 2.6f));
                }
                PlayerLook look = pl.GetComponent<PlayerLook>();
                if (look != null) look.AddImpact(1f);
            }
            SetColliders(true);
            BossFx.SpawnDust(home, 3.5f, 26, groundY);
            BossFx.SpawnDebris(home + Vector3.up * 0.2f, 16, 7f, 0.12f, 0.3f, groundY, 1.0f, 1.8f);

            // 起き上がって構える
            SetEye(false, 2.5f);
            t = 0f;
            const float roar = 1.1f;
            while (t < roar)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / roar);
                float a = Mathf.Lerp(-30f, -150f, Mathf.Sin(k * Mathf.PI));
                SetArms(a, a);
                lean = Mathf.Lerp(30f, 0f, Mathf.Clamp01(k * 2.5f)) - 12f * Mathf.Sin(k * Mathf.PI);
                yield return null;
            }
            lean = 0f;
            state = State.Dormant;
            Engage();
        }

        void UpdateChase(Transform pl, float dt)
        {
            Vector3 to = pl.position - transform.position;
            to.y = 0f;
            float dist = to.magnitude;

            float spd = MoveSpeed * (enraged ? RageSpeedMul : 1f);
            FaceToward(pl.position, enraged ? 170f : 110f, dt);

            if (dist > StopDistance)
            {
                Vector3 dir = to / dist;
                TryMove(dir * (spd * dt));
                moving = true;
                walkPhase += dt * spd * 3.2f;
            }

            attackCd -= dt;
            if (attackCd <= 0f && HasLineOfSight(pl))
            {
                if (TryStartSpecial(dist)) { }
                else if (dist <= SlamTriggerRange)
                {
                    state = State.Attack;
                    StartCoroutine(SlamRoutine());
                }
                else if (dist >= RockMinRange && dist <= RockMaxRange)
                {
                    state = State.Attack;
                    StartCoroutine(RockRoutine());
                }
            }
        }

        void FaceToward(Vector3 targetPos, float degPerSec, float dt)
        {
            Vector3 d = targetPos - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), degPerSec * dt);
        }

        void SnapFace(Vector3 targetPos)
        {
            Vector3 d = targetPos - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.LookRotation(d);
        }

        // 壁などに食い込まないよう、球キャストで簡易衝突判定（NavMesh不使用）
        bool IsBlocked(Vector3 dir, float dist)
        {
            Vector3 origin = transform.position + Vector3.up * 1.2f;
            int n = Physics.SphereCastNonAlloc(origin, 0.8f, dir, castBuf, dist + 0.1f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                Collider c = castBuf[i].collider;
                if (c == null) continue;
                if (c.transform.IsChildOf(transform)) continue;
                if (c.GetComponentInParent<IDamageable>() != null) continue;
                if (c.GetComponentInParent<CharacterController>() != null) continue;
                return true;
            }
            return false;
        }

        void TryMove(Vector3 delta)
        {
            float len = delta.magnitude;
            if (len < 0.00001f) return;
            Vector3 dir = delta / len;

            Vector3 step = Vector3.zero;
            if (!IsBlocked(dir, len)) step = delta;
            else
            {
                // 壁沿いにスライド
                Vector3 dx = new Vector3(delta.x, 0f, 0f);
                Vector3 dz = new Vector3(0f, 0f, delta.z);
                if (dx.sqrMagnitude > 0.000001f && !IsBlocked(dx.normalized, dx.magnitude)) step = dx;
                else if (dz.sqrMagnitude > 0.000001f && !IsBlocked(dz.normalized, dz.magnitude)) step = dz;
            }

            Vector3 p = transform.position + step;
            p.y = groundY;
            transform.position = p;
        }

        void AnimateBody(float dt)
        {
            bobPhase += dt * (state == State.Dormant ? 1.2f : (moving ? 5f : 2f));
            float bobAmp = moving ? 0.06f : 0.025f;
            if (state != State.Attack && state != State.Intro) lean = Mathf.Lerp(lean, 0f, Mathf.Clamp01(10f * dt));
            if (upper != null)
            {
                Quaternion lr = Quaternion.Euler(lean, 0f, 0f);
                Vector3 hip = new Vector3(0f, 1.0f, 0f);   // 腰を軸に前傾
                upper.localRotation = lr;
                upper.localPosition = hip - lr * hip + new Vector3(0f, Mathf.Sin(bobPhase) * bobAmp, 0f);
            }

            float legTarget = moving ? Mathf.Sin(walkPhase) * 28f : 0f;
            legSwing = Mathf.Lerp(legSwing, legTarget, Mathf.Clamp01(10f * dt));
            if (legPivotL != null) legPivotL.localRotation = Quaternion.Euler(legSwing, 0f, 0f);
            if (legPivotR != null) legPivotR.localRotation = Quaternion.Euler(-legSwing, 0f, 0f);

            if (state != State.Attack && state != State.Intro)
            {
                float swing = moving ? -Mathf.Sin(walkPhase) * 14f : 0f;
                float k = Mathf.Clamp01(10f * dt);
                armAngleL = Mathf.Lerp(armAngleL, swing - 3f, k);
                armAngleR = Mathf.Lerp(armAngleR, -swing - 3f, k);
            }
            if (armPivotL != null) armPivotL.localRotation = Quaternion.Euler(armAngleL, 0f, 0f);
            if (armPivotR != null) armPivotR.localRotation = Quaternion.Euler(armAngleR, 0f, 0f);
        }

        Vector3 BodyCenter { get { return transform.position + Vector3.up * 1.6f; } }

        // 壁越し攻撃防止: ボス中心→プレイヤー中心の間に壁等があれば見えていない扱い。
        // 自分・プレイヤー・他の敵(IDamageable)は遮蔽物に数えない。
        bool HasLineOfSight(Transform pl)
        {
            if (pl == null) return false;
            Vector3 from = BodyCenter;
            Vector3 to = pl.position + Vector3.up * 1.0f;
            Vector3 seg = to - from;
            float len = seg.magnitude;
            if (len < 0.01f) return true;
            int n = Physics.RaycastNonAlloc(from, seg / len, castBuf, len - 0.3f,
                ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                Collider c = castBuf[i].collider;
                if (c == null) continue;
                if (c.transform.IsChildOf(transform)) continue;
                if (c.transform.IsChildOf(pl)) continue;
                if (c.GetComponentInParent<IDamageable>() != null) continue;
                if (c.GetComponentInParent<CharacterController>() != null) continue;
                return false;
            }
            return true;
        }

        // ============================================================ ダメージ
        public void RescaleHp(float ratio) { hp *= ratio; shownFrac = Mathf.Clamp01(hp / MaxHp); }

        public void TakeDamage(DamageInfo info)
        {
            Vector3 p = info.Point;
            if (p == Vector3.zero) p = BodyCenter;
            ApplyDamage(info.Amount, p, info.Type, info.Direction);
        }

        void OnPlayerSwing()
        {
            if (state == State.Dying || state == State.Hidden || state == State.Intro || IsDead) return;

            Camera cam = Camera.main;
            Transform ct = cam != null ? cam.transform : GetPlayer();
            if (ct == null) return;

            Vector3 flat = transform.position - ct.position;
            flat.y = 0f;
            // ボスは体が大きいぶん間合いが広い。武器種の差分だけ足し引きする
            float range = SwingRange + KazGame.Magic.WeaponSpellResolver.SwingReach - KazGame.Items.WeaponClasses.BaseReach;
            float angle = SwingAngle + KazGame.Magic.WeaponSpellResolver.SwingHalfAngle - KazGame.Items.WeaponClasses.BaseHalfAngle;
            if (flat.magnitude > range) return;

            Vector3 to = BodyCenter - ct.position;
            if (Mathf.Abs(to.y) > 3.5f) return;
            if (Vector3.Angle(ct.forward, to) > angle) return;

            Vector3 hitPoint = BodyCenter - to.normalized * 0.9f;
            ApplyDamage(KazGame.Magic.WeaponSpellResolver.SwingMeleeDamage, hitPoint,
                DamageType.Physical, to.normalized); KazGame.Items.LootPouch.Wear();
        }

        void ApplyDamage(float amount, Vector3 point, DamageType type, Vector3 direction)
        {
            if (state == State.Dying || state == State.Hidden || state == State.Intro || IsDead || amount <= 0f) return;

            if (state == State.Dormant) Engage();

            hp = Mathf.Max(0f, hp - amount);
            flashT = FlashDuration;
            hitHold = 0.4f;
            ApplyColors(1f);

            BossFx.SpawnDebris(point, 5, 3.5f, 0.07f, 0.16f, groundY, 0.5f, 1.0f);
            KazGame.Magic.CombatFx.ShowHit(point, amount, type, direction);

            if (hp <= 0f) { Die(); return; }
            if (!enraged && hp <= MaxHp * 0.5f) EnterRage();
        }

        void EnterRage()
        {
            enraged = true;
            SetEye(true, 3.2f);
            BossFx.SpawnDust(new Vector3(transform.position.x, groundY, transform.position.z), 3.5f, 14, groundY);
            Debug.Log("[BossGolem] 怒り状態に移行");
        }

        // ============================================================ 攻撃: 叩きつけ
        void SetArms(float l, float r) { armAngleL = l; armAngleR = r; }

        IEnumerator SlamRoutine()
        {
            state = State.Attack;
            Transform pl = GetPlayer();
            if (pl == null || !HasLineOfSight(pl))
            {
                // 壁越しでは予兆リングも出さない
                attackCd = 0.5f;
                state = State.Chase;
                yield break;
            }
            SnapFace(pl.position);

            Vector3 center = transform.position + transform.forward * SlamForwardOffset;
            center.y = groundY;
            BossFx.SpawnRing(center, SlamRadius, SlamTelegraph, groundY);

            float t = 0f;
            while (t < SlamTelegraph)
            {
                t += Time.deltaTime;
                float a;
                if (t < 0.65f)
                {
                    float k = Mathf.SmoothStep(0f, 1f, t / 0.65f);
                    a = Mathf.Lerp(0f, -165f, k);
                    lean = Mathf.Lerp(0f, -10f, k);            // 振りかぶりで少しのけぞる
                }
                else
                {
                    float k = Mathf.Clamp01((t - 0.65f) / 0.15f);
                    a = Mathf.Lerp(-165f, -35f, k);
                    lean = Mathf.Lerp(-10f, 35f, k);           // 叩きつけで前傾
                }
                SetArms(a, a);
                yield return null;
            }
            SetArms(-35f, -35f);
            lean = 35f;

            // 着弾
            BossFx.SpawnDust(center, SlamRadius, 20, groundY);
            BossFx.SpawnDebris(center + Vector3.up * 0.2f, 12, 7f, 0.12f, 0.32f, groundY, 1.0f, 1.8f);
            Transform p2 = GetPlayer();
            if (p2 != null && !PlayerHealth.IsDead)
            {
                Vector3 d = p2.position - center;
                float dy = d.y;
                d.y = 0f;
                if (d.magnitude <= SlamRadius && Mathf.Abs(dy) <= 3.5f && HasLineOfSight(p2)) PlayerHealth.DamagePlayer(SlamDamage);
            }

            yield return new WaitForSeconds(0.4f);

            // 腕を戻す
            float r = 0f;
            while (r < 0.5f)
            {
                r += Time.deltaTime;
                float k = Mathf.Clamp01(r / 0.5f);
                float a = Mathf.Lerp(-35f, -3f, k);
                SetArms(a, a);
                lean = Mathf.Lerp(35f, 0f, k);
                yield return null;
            }
            lean = 0f;

            attackCd = enraged ? CooldownRage : CooldownNormal;
            state = State.Chase;
        }

        // ============================================================ 攻撃: 岩投げ
        IEnumerator RockRoutine()
        {
            state = State.Attack;
            int count = enraged ? 2 : 1;

            for (int i = 0; i < count; i++)
            {
                float wind = (i == 0) ? (enraged ? 0.7f : 1.0f) : 0.45f;

                heldRock = BossFx.CreateRock(handR);
                heldRock.transform.localScale = Vector3.one * 0.3f;

                float t = 0f;
                while (t < wind)
                {
                    t += Time.deltaTime;
                    float k = Mathf.Clamp01(t / wind);
                    Transform pl = GetPlayer();
                    if (pl != null) FaceToward(pl.position, 120f, Time.deltaTime);
                    SetArms(Mathf.Lerp(armAngleL, -35f, Mathf.Clamp01(8f * Time.deltaTime)), Mathf.Lerp(0f, -160f, Mathf.SmoothStep(0f, 1f, k)));
                    lean = Mathf.Lerp(0f, -8f, Mathf.SmoothStep(0f, 1f, k));
                    if (heldRock != null) heldRock.transform.localScale = Vector3.one * Mathf.Lerp(0.3f, 1f, k);
                    yield return null;
                }

                // 投擲スイング
                bool released = false;
                float st = 0f;
                const float swing = 0.16f;
                while (st < swing)
                {
                    st += Time.deltaTime;
                    float sk = Mathf.SmoothStep(0f, 1f, st / swing);
                    SetArms(armAngleL, Mathf.Lerp(-160f, -35f, sk));
                    lean = Mathf.Lerp(-8f, 12f, sk);
                    if (!released && st >= 0.08f) { ThrowRock(i); released = true; }
                    yield return null;
                }
                if (!released) ThrowRock(i);

                yield return new WaitForSeconds(0.25f);
            }

            // 腕を戻す
            float r = 0f;
            float startR = armAngleR;
            float startL = armAngleL;
            float startLean = lean;
            while (r < 0.5f)
            {
                r += Time.deltaTime;
                float k = Mathf.Clamp01(r / 0.5f);
                SetArms(Mathf.Lerp(startL, -3f, k), Mathf.Lerp(startR, -3f, k));
                lean = Mathf.Lerp(startLean, 0f, k);
                yield return null;
            }
            lean = 0f;

            attackCd = enraged ? CooldownRage : CooldownNormal;
            state = State.Chase;
        }

        void ThrowRock(int index)
        {
            if (heldRock == null) return;
            Transform rock = heldRock.transform;
            heldRock = null;
            rock.SetParent(null, true);
            rock.localScale = Vector3.one;

            Transform pl = GetPlayer();
            if (pl == null || !HasLineOfSight(pl))
            {
                // 壁越しでは着弾リングを出さず、岩も投げない
                Destroy(rock.gameObject);
                return;
            }
            Vector3 target = pl.position;
            if (index > 0)
            {
                Vector2 off = Random.insideUnitCircle * 2.5f;
                target += new Vector3(off.x, 0f, off.y);
            }
            target.y = groundY + 0.35f;

            Vector3 start = rock.position;
            Vector3 flat = target - start;
            flat.y = 0f;
            float dist = flat.magnitude;
            float T = Mathf.Clamp(dist / (enraged ? 18f : 14f), 0.8f, 1.8f);

            Vector3 d = target - start;
            Vector3 v0 = new Vector3(d.x / T, (d.y + 0.5f * 9.81f * T * T) / T, d.z / T);

            BossFx.SpawnRing(new Vector3(target.x, groundY, target.z), RockRadius, T, groundY);
            BossFx.LaunchRock(rock, v0, groundY, transform);
        }

        // ============================================================ 撃破
        void Die()
        {
            if (state == State.Dying) return;
            state = State.Dying;
            IsDead = true;
            flashT = 0f;
            StopAllCoroutines();
            StartCoroutine(DeathRoutine());
        }

        IEnumerator DeathRoutine()
        {
            for (int i = 0; i < colliders.Count; i++)
                if (colliders[i] != null) colliders[i].enabled = false;
            if (heldRock != null) { Destroy(heldRock); heldRock = null; }

            DropLoot();
            if (KazGame.Magic.ManaPool.Instance != null)
                KazGame.Magic.ManaPool.Instance.Restore(40f); // ボス撃破でMP回復
            if (Died != null) Died();

            SetEye(true, 0.6f);
            Vector3 basePos = transform.position;
            float t = 0f;
            const float dur = 0.9f;
            float nextDust = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float amp = 0.08f * (t / dur + 0.3f);
                transform.position = basePos + new Vector3(Random.Range(-amp, amp), 0f, Random.Range(-amp, amp));
                if (t >= nextDust)
                {
                    nextDust += 0.15f;
                    Vector3 dp = new Vector3(basePos.x + Random.Range(-1.2f, 1.2f), groundY, basePos.z + Random.Range(-1.2f, 1.2f));
                    BossFx.SpawnDust(dp, 0.8f, 3, groundY);
                }
                yield return null;
            }
            transform.position = basePos;

            Collapse();
            BossFx.SpawnDust(new Vector3(basePos.x, groundY, basePos.z), 3.5f, 24, groundY);

            yield return new WaitForSeconds(3.2f);   // 破片の寿命(最長2.6秒)より長く待ってから消える
            Destroy(gameObject);
        }

        void Collapse()
        {
            MeshRenderer[] rends = GetComponentsInChildren<MeshRenderer>();
            Vector3 c = transform.position + Vector3.up * 1.5f;
            for (int i = 0; i < rends.Length; i++)
            {
                Transform p = rends[i].transform;
                Vector3 outward = p.position - c;
                outward.y = 0f;
                outward = outward.sqrMagnitude > 0.0001f ? outward.normalized : Random.insideUnitSphere;
                outward.y = 0f;

                p.SetParent(null, true);

                ParticleTask task = new ParticleTask();
                task.t = p;
                task.vel = outward * Random.Range(0.5f, 2.2f) + Vector3.up * Random.Range(0f, 2.5f);
                task.gravity = 18f;
                task.life = Random.Range(1.6f, 2.6f);
                task.floorY = groundY;
                task.halfHeight = Mathf.Max(0.05f, p.localScale.y * 0.5f);
                task.spin = new Vector3(Random.Range(-180f, 180f), Random.Range(-180f, 180f), Random.Range(-180f, 180f));
                task.startScale = p.localScale;
                task.shrinkFrom = 0.65f;
                task.bounce = 0.25f;
                BossFx.Add(task);
            }
        }

        void DropLoot()
        {
            try
            {
                Vector3 c = transform.position;
                KazGame.Items.CoinDrop.Spawn(transform.position, Random.Range(40, 61));
                int materialCount = Random.Range(2, 4);   // 3〜5個
                int total = 1 + materialCount;
                float baseAngle = Random.Range(0f, 360f);

                for (int i = 0; i < total; i++)
                {
                    float ang = (baseAngle + i * (360f / total)) * Mathf.Deg2Rad;
                    float rad = Random.Range(1.8f, 2.6f);
                    Vector3 pos = new Vector3(c.x + Mathf.Cos(ang) * rad, groundY + 0.6f, c.z + Mathf.Sin(ang) * rad);

                    if (i == 0)
                    {
                        var weapon = ItemDatabase.RollWeapon();
                        if ((object)weapon != null) DropSystem.SpawnItem(weapon, pos);
                    }
                    else
                    {
                        var mat = ItemDatabase.RollMaterial();
                        if ((object)mat != null) DropSystem.SpawnItem(mat, pos);
                    }
                }
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
            }
        }

        // ============================================================ UI (OnGUI)
        static Texture2D White
        {
            get
            {
                if (whiteTex == null)
                {
                    whiteTex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                    whiteTex.SetPixel(0, 0, Color.white);
                    whiteTex.Apply();
                    whiteTex.filterMode = FilterMode.Point;
                    whiteTex.hideFlags = HideFlags.HideAndDontSave;
                }
                return whiteTex;
            }
        }

        static void Fill(float x, float y, float w, float h, Color c)
        {
            GUI.color = c;
            GUI.DrawTexture(new Rect(Mathf.Round(x), Mathf.Round(y), Mathf.Round(w), Mathf.Round(h)), White);
            GUI.color = Color.white;
        }

        static Font JpFont
        {
            get
            {
                if (!jpFontTried)
                {
                    jpFontTried = true;
                    try
                    {
                        jpFont = Font.CreateDynamicFontFromOSFont(
                            new string[] { "Yu Gothic UI", "Meiryo UI", "Meiryo", "MS Gothic", "Noto Sans CJK JP", "Arial" }, 32);
                    }
                    catch (System.Exception e)
                    {
                        Debug.LogWarning("[BossGolem] OSフォントの生成に失敗: " + e.Message);
                    }
                }
                return jpFont;
            }
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            if (state != State.Chase && state != State.Attack) return;

            float u = Mathf.Max(1f, Mathf.Round(Screen.height / 360f));
            const int segments = 40;
            float barW = Mathf.Min(Screen.width * 0.6f, 200f * u);
            float barH = 6f * u;
            float x = (Screen.width - barW) * 0.5f;
            float y = 18f * u;
            float pad = 2f * u;

            // 名前
            if (nameStyle == null)
            {
                nameStyle = new GUIStyle(GUI.skin.label);
                nameStyle.fontStyle = FontStyle.Bold;
                nameStyle.alignment = TextAnchor.LowerCenter;
                Font f = JpFont;
                if (f != null) nameStyle.font = f;
            }
            nameStyle.fontSize = Mathf.RoundToInt(8f * u);
            Rect nr = new Rect(x, y - pad - 12f * u, barW, 12f * u);
            nameStyle.normal.textColor = new Color(0f, 0f, 0f, 1f);
            GUI.Label(new Rect(nr.x + u * 0.7f, nr.y + u * 0.7f, nr.width, nr.height), BossName, nameStyle);
            nameStyle.normal.textColor = enraged ? new Color(1f, 0.55f, 0.45f, 1f) : new Color(0.95f, 0.93f, 0.85f, 1f);
            GUI.Label(nr, BossName, nameStyle);

            // 枠
            Fill(x - pad, y - pad, barW + pad * 2f, barH + pad * 2f, new Color(0.04f, 0.03f, 0.05f, 0.95f));
            Fill(x - pad + u, y - pad + u, barW + pad * 2f - 2f * u, barH + pad * 2f - 2f * u, new Color(0.30f, 0.28f, 0.26f, 1f));
            Fill(x, y, barW, barH, new Color(0.12f, 0.04f, 0.05f, 1f));

            float frac = Mathf.Clamp01(hp / MaxHp);
            float trail = Mathf.Clamp01(shownFrac);
            Fill(x, y, barW * trail, barH, new Color(0.98f, 0.92f, 0.72f, 0.9f));

            Color fill = enraged
                ? Color.Lerp(new Color(0.9f, 0.18f, 0.1f), new Color(1f, 0.5f, 0.15f), 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f))
                : new Color(0.78f, 0.2f, 0.2f);
            Fill(x, y, barW * frac, barH, fill);
            Fill(x, y, barW * frac, u, Color.Lerp(fill, Color.white, 0.4f));                 // ハイライト
            Fill(x, y + barH - u, barW * frac, u, Color.Lerp(fill, Color.black, 0.35f));     // シェード

            // ドット調のセグメント区切り
            float sepW = Mathf.Max(1f, u * 0.5f);
            for (int i = 1; i < segments; i++)
            {
                float sx = x + barW * i / segments;
                Fill(sx - sepW * 0.5f, y, sepW, barH, new Color(0.06f, 0.03f, 0.04f, 0.9f));
            }
        }
    }

    // =====================================================================
    //  演出（plain class）。MonoBehaviour を増やさないため、毎フレーム TickOnce() で駆動する。
    // =====================================================================
    internal interface IFxTask
    {
        bool Tick(float dt);   // false を返したら終了
    }

    internal sealed class ParticleTask : IFxTask
    {
        public Transform t;
        public Vector3 vel;
        public float gravity;
        public float drag;
        public float life = 1f;
        public float floorY;
        public float halfHeight = 0.1f;
        public Vector3 spin;
        public Vector3 startScale = Vector3.one;
        public float shrinkFrom = 0.5f;
        public float bounce = 0.3f;
        float age;
        bool grounded;

        public bool Tick(float dt)
        {
            if (t == null) return false;
            age += dt;
            if (age >= life)
            {
                Object.Destroy(t.gameObject);
                return false;
            }

            if (!grounded)
            {
                vel.y -= gravity * dt;
                if (drag > 0f) vel -= vel * Mathf.Min(1f, drag * dt);
                Vector3 p = t.position + vel * dt;
                float minY = floorY + halfHeight;
                if (gravity > 0f && p.y < minY)
                {
                    p.y = minY;
                    if (Mathf.Abs(vel.y) > 1.2f && bounce > 0f)
                    {
                        vel.y = -vel.y * bounce;
                        vel.x *= 0.6f;
                        vel.z *= 0.6f;
                    }
                    else
                    {
                        vel = Vector3.zero;
                        grounded = true;
                    }
                }
                t.position = p;
                if (!grounded) t.Rotate(spin * dt, Space.Self);
            }

            float k = age / life;
            if (k > shrinkFrom)
            {
                float s = 1f - (k - shrinkFrom) / (1f - shrinkFrom);
                t.localScale = startScale * Mathf.Max(0.01f, s);
            }
            return true;
        }
    }

    internal sealed class RingTask : IFxTask
    {
        public GameObject root;
        public Transform[] outer;
        public Transform[] inner;
        public Vector3[] dirs;
        public Vector3 center;
        public float radius;
        public float duration;
        float age;

        public bool Tick(float dt)
        {
            if (root == null) return false;
            age += dt;
            if (age >= duration)
            {
                Object.Destroy(root);
                return false;
            }
            float k = age / duration;
            float r = radius * k;
            for (int i = 0; i < inner.Length; i++)
            {
                if (inner[i] != null) inner[i].position = center + dirs[i] * r + Vector3.up * 0.07f;
            }
            // 外周リングは点滅して危険を知らせる
            float pulse = 0.34f * (1f + 0.25f * Mathf.Sin(age * 28f));
            for (int i = 0; i < outer.Length; i++)
            {
                if (outer[i] != null) outer[i].localScale = new Vector3(pulse, 0.06f, pulse);
            }
            return true;
        }
    }

    internal sealed class RockTask : IFxTask
    {
        public Transform t;
        public Vector3 vel;
        public float groundY;
        public Transform owner;
        public Vector3 spin;
        float age;
        static readonly RaycastHit[] buf = new RaycastHit[8];

        public bool Tick(float dt)
        {
            if (t == null) return false;
            age += dt;
            if (age > 6f) { Object.Destroy(t.gameObject); return false; }

            Vector3 prev = t.position;
            vel.y -= 9.81f * dt;
            Vector3 next = prev + vel * dt;

            // 壁・床・プレイヤーとの衝突（ボス自身は無視）
            Vector3 seg = next - prev;
            float len = seg.magnitude;
            if (len > 0.0001f)
            {
                int n = Physics.RaycastNonAlloc(prev, seg / len, buf, len + 0.3f, ~0, QueryTriggerInteraction.Ignore);
                float best = float.MaxValue;
                Vector3 bestPoint = Vector3.zero;
                bool found = false;
                for (int i = 0; i < n; i++)
                {
                    Collider c = buf[i].collider;
                    if (c == null) continue;
                    if (owner != null && c.transform.IsChildOf(owner)) continue;
                    if (buf[i].distance < best)
                    {
                        best = buf[i].distance;
                        bestPoint = buf[i].point;
                        found = true;
                    }
                }
                if (found) return Impact(bestPoint);
            }

            if (next.y <= groundY + 0.3f)
            {
                return Impact(new Vector3(next.x, groundY, next.z));
            }

            t.position = next;
            t.Rotate(spin * dt, Space.Self);
            return true;
        }

        bool Impact(Vector3 point)
        {
            BossFx.RockImpact(point, groundY);
            Object.Destroy(t.gameObject);
            return false;
        }
    }

    internal static class BossFx
    {
        static readonly List<IFxTask> tasks = new List<IFxTask>();
        static int lastTickFrame = -1;
        static Mesh cubeMesh;
        static Shader shader;
        static readonly Dictionary<string, Material> matCache = new Dictionary<string, Material>();

        internal static void ResetStatics()
        {
            tasks.Clear();
            lastTickFrame = -1;
            cubeMesh = null;
            shader = null;
            matCache.Clear();
        }

        public static void Add(IFxTask task) { tasks.Add(task); }

        public static void TickOnce()
        {
            if (lastTickFrame == Time.frameCount) return;
            lastTickFrame = Time.frameCount;
            float dt = Time.deltaTime;
            for (int i = tasks.Count - 1; i >= 0; i--)
            {
                if (i >= tasks.Count) continue;
                bool alive;
                try { alive = tasks[i].Tick(dt); }
                catch (System.Exception e) { Debug.LogException(e); alive = false; }
                if (!alive && i < tasks.Count) tasks.RemoveAt(i);
            }
        }

        // ------------------------------------------------ マテリアル / メッシュ
        static Shader GetShader()
        {
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Universal Render Pipeline/Simple Lit");
                if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
                if (shader == null) shader = Shader.Find("Standard");
                if (shader == null) shader = Shader.Find("Sprites/Default");
            }
            return shader;
        }

        public static void SetMaterialColors(Material m, Color baseCol, Color emission)
        {
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", baseCol);
            if (m.HasProperty("_Color")) m.SetColor("_Color", baseCol);
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", emission);
        }

        public static Material NewMaterial(Color c, Color emission)
        {
            Material m = new Material(GetShader());
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.05f);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            SetMaterialColors(m, c, emission);
            return m;
        }

        static Material Shared(string key, Color c, Color emission)
        {
            Material m;
            if (matCache.TryGetValue(key, out m) && m != null) return m;
            m = NewMaterial(c, emission);
            matCache[key] = m;
            return m;
        }

        static Mesh CubeMesh()
        {
            if (cubeMesh == null)
            {
                GameObject tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cubeMesh = tmp.GetComponent<MeshFilter>().sharedMesh;
                Object.Destroy(tmp);
            }
            return cubeMesh;
        }

        public static GameObject CreateCube(Transform parent, string name, Vector3 localPos, Vector3 size, Material mat, bool collider)
        {
            GameObject go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = size;
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = CubeMesh();
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            if (collider) go.AddComponent<BoxCollider>();
            return go;
        }

        // ------------------------------------------------ 粒子
        public static void SpawnDust(Vector3 center, float spread, int count, float groundY)
        {
            Material mat = Shared("dust", new Color(0.55f, 0.50f, 0.44f), Color.black);
            for (int i = 0; i < count; i++)
            {
                float ang = Random.Range(0f, Mathf.PI * 2f);
                Vector3 dir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                float r = Random.Range(0.2f, spread);
                float size = Random.Range(0.3f, 0.8f);
                GameObject go = CreateCube(null, "Dust", center + dir * r + Vector3.up * 0.15f, Vector3.one * size, mat, false);
                go.transform.rotation = Random.rotation;

                ParticleTask p = new ParticleTask();
                p.t = go.transform;
                p.vel = dir * Random.Range(1.5f, 4f) + Vector3.up * Random.Range(0.8f, 2.2f);
                p.gravity = 0f;
                p.drag = 2.2f;
                p.life = Random.Range(0.7f, 1.2f);
                p.startScale = go.transform.localScale;
                p.shrinkFrom = 0.3f;
                p.floorY = groundY;
                Add(p);
            }
        }

        public static void SpawnDebris(Vector3 pos, int count, float speed, float minSize, float maxSize, float floorY, float lifeMin, float lifeMax)
        {
            Material a = Shared("debrisA", new Color(0.47f, 0.47f, 0.51f), Color.black);
            Material b = Shared("debrisB", new Color(0.30f, 0.31f, 0.34f), Color.black);
            Material c = Shared("debrisC", new Color(0.30f, 0.52f, 0.22f), Color.black);
            for (int i = 0; i < count; i++)
            {
                float roll = Random.value;
                Material m = roll < 0.45f ? a : (roll < 0.8f ? b : c);
                float size = Random.Range(minSize, maxSize);
                GameObject go = CreateCube(null, "Debris", pos, Vector3.one * size, m, false);
                go.transform.rotation = Random.rotation;

                Vector3 dir = Random.onUnitSphere;
                dir.y = Mathf.Abs(dir.y) * 0.8f + 0.2f;

                ParticleTask p = new ParticleTask();
                p.t = go.transform;
                p.vel = dir.normalized * Random.Range(speed * 0.4f, speed);
                p.gravity = 16f;
                p.life = Random.Range(lifeMin, lifeMax);
                p.floorY = floorY;
                p.halfHeight = size * 0.5f;
                p.spin = new Vector3(Random.Range(-360f, 360f), Random.Range(-360f, 360f), Random.Range(-360f, 360f));
                p.startScale = go.transform.localScale;
                p.shrinkFrom = 0.55f;
                p.bounce = 0.3f;
                Add(p);
            }
        }

        // ------------------------------------------------ 予兆リング（ドット調: 小キューブを円周に並べる）
        public static void SpawnRing(Vector3 center, float radius, float duration, float groundY)
        {
            Material outerMat = Shared("ringOuter", new Color(1f, 0.15f, 0.1f), new Color(2.2f, 0.3f, 0.2f));
            Material innerMat = Shared("ringInner", new Color(1f, 0.6f, 0.15f), new Color(2.5f, 1.2f, 0.2f));

            int n = Mathf.Max(12, Mathf.CeilToInt(2f * Mathf.PI * radius / 0.6f));
            GameObject root = new GameObject("BossTelegraph");
            RingTask task = new RingTask();
            task.root = root;
            task.center = new Vector3(center.x, groundY, center.z);
            task.radius = radius;
            task.duration = duration;
            task.outer = new Transform[n];
            task.inner = new Transform[n];
            task.dirs = new Vector3[n];

            for (int i = 0; i < n; i++)
            {
                float ang = (float)i / n * Mathf.PI * 2f;
                Vector3 dir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                task.dirs[i] = dir;
                Quaternion rot = Quaternion.LookRotation(new Vector3(-dir.z, 0f, dir.x));

                GameObject o = CreateCube(root.transform, "Edge", Vector3.zero, new Vector3(0.34f, 0.06f, 0.34f), outerMat, false);
                o.transform.position = task.center + dir * radius + Vector3.up * 0.05f;
                o.transform.rotation = rot;
                task.outer[i] = o.transform;

                GameObject f = CreateCube(root.transform, "Fill", Vector3.zero, new Vector3(0.22f, 0.05f, 0.22f), innerMat, false);
                f.transform.position = task.center + Vector3.up * 0.07f;
                f.transform.rotation = rot;
                task.inner[i] = f.transform;
            }
            Add(task);
        }

        // ------------------------------------------------ 岩
        public static GameObject CreateRock(Transform parent)
        {
            Material stone = Shared("rockStone", new Color(0.44f, 0.44f, 0.47f), Color.black);
            Material dark = Shared("rockDark", new Color(0.30f, 0.31f, 0.34f), Color.black);
            Material moss = Shared("rockMoss", new Color(0.28f, 0.48f, 0.20f), Color.black);

            GameObject root = new GameObject("BossRock");
            if (parent != null) root.transform.SetParent(parent, false);
            root.transform.localPosition = Vector3.zero;
            CreateCube(root.transform, "Core", Vector3.zero, new Vector3(0.8f, 0.7f, 0.8f), stone, false);
            CreateCube(root.transform, "Lump", new Vector3(0.3f, 0.25f, 0.2f), new Vector3(0.4f, 0.4f, 0.4f), dark, false);
            CreateCube(root.transform, "Lump", new Vector3(-0.3f, -0.2f, 0.25f), new Vector3(0.35f, 0.35f, 0.35f), stone, false);
            CreateCube(root.transform, "Moss", new Vector3(0f, 0.38f, 0f), new Vector3(0.5f, 0.08f, 0.5f), moss, false);
            return root;
        }

        public static void LaunchRock(Transform rock, Vector3 velocity, float groundY, Transform owner)
        {
            RockTask task = new RockTask();
            task.t = rock;
            task.vel = velocity;
            task.groundY = groundY;
            task.owner = owner;
            task.spin = new Vector3(Random.Range(-300f, 300f), Random.Range(-300f, 300f), Random.Range(-300f, 300f));
            Add(task);
        }

        public static void RockImpact(Vector3 point, float groundY)
        {
            SpawnDust(new Vector3(point.x, groundY, point.z), 2.2f, 10, groundY);
            SpawnDebris(point + Vector3.up * 0.1f, 10, 6f, 0.12f, 0.3f, groundY, 1.0f, 1.8f);

            Transform pl = BossGolem.GetPlayer();
            if (pl != null && !PlayerHealth.IsDead)
            {
                Vector3 d = pl.position - point;
                float dy = d.y;
                d.y = 0f;
                if (d.magnitude <= BossGolem.RockRadius && Mathf.Abs(dy) <= 3.5f)
                    PlayerHealth.DamagePlayer(BossGolem.RockDamage);
            }
        }
    }
}
