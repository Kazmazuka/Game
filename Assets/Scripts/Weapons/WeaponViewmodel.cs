using KazGame.Core;
using KazGame.Items;
using KazGame.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KazGame.Weapons
{
    /// <summary>
    /// 剣のビューモデル。ドット絵を押し出したメッシュをカメラの子として右下に表示し、
    /// 左クリックで振る。再生開始時に自動生成されるのでシーン編集は不要。
    /// ヘッドボブはカメラ側（PlayerLook）が付けるため、ここでは足さない（二重防止）。
    /// 待機中の呼吸揺れと、視点移動に対する遅れ（スウェイ）のみ付ける。
    /// </summary>
    public class WeaponViewmodel : MonoBehaviour
    {
        private const string ShaderResourcePath = "Shaders/PixelVertexColorViewmodel";
        private const float AlphaThreshold = 0.5f;

        private static WeaponViewmodel instance;

        [Header("Mesh")]
        [Tooltip("空なら仮の剣テクスチャを生成して使う。差し替え時は Read/Write 有効のテクスチャを指定")]
        public Texture2D textureOverride;
        [Min(0.001f)] public float pixelSize = 0.0154f;
        [Min(0.001f)] public float thickness = 0.018f;
        [Tooltip("メッシュの原点（画像に対する 0～1）。手で握る位置に合わせる。振りの回転中心になる")]
        public Vector2 pivot = new Vector2(0.16f, 0.16f);
        [Range(0f, 1f)] public float sideBrightness = 0.85f;

        [Header("Rest Pose (カメラのローカル座標)")]
        public Vector3 restPosition = new Vector3(0.38f, -0.34f, 0.55f);
        [Tooltip("度。刃が上向きの状態からの傾き。X:前方へ倒す / Y:内側へ向ける / Z:左へ倒す")]
        public Vector3 restEuler = new Vector3(0f, 0f, 0f);
        [Tooltip("剣の長軸（柄から刃先）まわりの回転（度）。刃の平らな面の向き")]
        public float bladeRoll = 0f;

        [Header("Swing")]
        [Tooltip("振りの速さ倍率。2 で倍速")]
        [Min(0.1f)] public float swingSpeed = 1f;
        [Tooltip("振りかぶり・振り下ろし・戻りの各秒数（swingSpeed 1 のとき）")]
        [Min(0.01f)] public float windupTime = 0.14f;
        [Min(0.01f)] public float strikeTime = 0.10f;
        [Min(0.01f)] public float recoverTime = 0.26f;
        [Tooltip("振りかぶり時の回転（度、カメラ軸基準）。X:手前へ倒す / Z:右へ倒す")]
        public Vector3 windupEuler = new Vector3(-25f, 0f, -35f);
        public Vector3 windupOffset = new Vector3(0.08f, 0.06f, -0.04f);
        [Tooltip("振り下ろし終点の回転（度、カメラ軸基準）。X:前方・下へ振る / Z:左へ振る")]
        public Vector3 strikeEuler = new Vector3(70f, -10f, 30f);
        public Vector3 strikeOffset = new Vector3(-0.14f, -0.10f, 0.12f);

        [Header("Combo (剣のみ。1段目は上の Swing の値)")]
        public ComboStage stage2 = new ComboStage(0.11f, 0.09f, 0.24f,
            new Vector3(-5f, -20f, 50f), new Vector3(-0.22f, -0.02f, 0.02f),
            new Vector3(45f, 20f, -60f), new Vector3(0.10f, -0.08f, 0.12f), 1f);
        public ComboStage stage3 = new ComboStage(0.20f, 0.09f, 0.60f,
            new Vector3(-60f, 0f, -5f), new Vector3(-0.06f, 0.14f, -0.06f),
            new Vector3(95f, -5f, 5f), new Vector3(-0.16f, -0.16f, 0.16f), 1f);
        [Tooltip("振り終わった後、次の段を受け付ける秒数")]
        [Min(0f)] public float comboGrace = 0.5f;
        [Tooltip("先行入力があるとき、戻りのどこで次の段へ移るか")]
        [Range(0f, 1f)] public float chainAt = 0.3f;
        [Tooltip("1段目ジャンプ切りの威力倍率")]
        [Min(0f)] public float jumpSlashMultiplier = 1.3f;

        [Header("Plunge (ジャンプ中の3段目)")]
        [Min(0f)] public float plungeDamageMultiplier = 1.8f;
        [Min(0f)] public float plungeRadius = 3.5f;
        [Min(0.05f)] public float plungeRiseTime = 0.25f;
        [Tooltip("落下突き中の剣の拡大率")]
        [Min(0.1f)] public float plungeScale = 1.35f;

        [Header("Step Attack (ステップ中の攻撃)")]
        public float thrustDamageMultiplier = 1.25f;
        public float thrustReachBonus = 0.8f;
        [Tooltip("突きの当たり角度（片側、度）")]
        public float thrustHalfAngle = 22f;
        public float heavyDamageMultiplier = 2.2f;
        public float heavyReachBonus = 0.6f;
        [Tooltip("強攻撃の着弾で剣が止まる秒数")]
        public float heavyHitStop = 0.07f;
        [Tooltip("ステップ終了直後もステップ攻撃を受け付ける秒数")]
        public float stepAttackGrace = 0.08f;

        private enum AttackKind { Normal, Thrust, Heavy }
        private AttackKind attackKind;
        private bool bufferedStep;
        private float hitStopTimer;
        private bool hitStopDone;

        /// <summary>剣の振りに合わせた視点の揺れ（PlayerLook が合成する。振っていなければ0に戻る）。</summary>
        public Vector3 ViewKickEuler { get; private set; }
        public Vector3 ViewKickOffset { get; private set; }

        [Header("Idle")]
        [Min(0f)] public float breatheSpeed = 1.6f;
        [Min(0f)] public float breatheAmplitude = 0.004f;
        [Tooltip("呼吸に合わせた傾き（度）")]
        [Min(0f)] public float breatheRoll = 0.6f;

        [Header("Sway (視点移動に対する遅れ)")]
        [Tooltip("視点移動速度(px/秒)あたりの傾き（度）")]
        [Min(0f)] public float swayRotation = 0f;
        [Tooltip("視点移動速度(px/秒)あたりのずれ（m）")]
        [Min(0f)] public float swayPosition = 0f;
        [Min(0f)] public float swayMaxAngle = 5f;
        [Min(0f)] public float swayMaxOffset = 0.03f;
        [Tooltip("大きいほど素早く追従（遅れが小さい）")]
        [Min(0.1f)] public float swaySmoothing = 12f;

        private Mesh mesh;
        private Material material;
        private MeshFilter meshFilter;
        // 現在表示中の武器（null = 未装備時の協力者剣）。装備変更で作り直す。
        private ItemData shownWeapon;
        private string shownKey;
        private bool attached;
        private bool lockedLastFrame;

        private bool swinging;
        private float swingTimer;
        // 壁に向かって振ったとき: 振り下ろしの途中で弾かれて戻りに入る（敵への判定は振り始めに済んでいるので影響しない）
        private bool wallBlocked, wallBounced;
        private Vector3 wallPoint, wallNormal, bounceEuler, bounceOffset;
        // 振り始めた時点の武器種の速度倍率（振り途中で持ち替えても変えない）
        private float classSpeed = 1f;
        private SlashTrail slashTrail;

        private ComboStage current;
        private int stageIndex;       // 今振っている段 0～2
        private int nextStage;        // 次に出る段
        private float comboTimer;
        private bool buffered;
        private bool comboActive;     // 今の振りがコンボ対象（剣）か
        private Vector3 startEuler;
        private Vector3 startOffset;

        private PlayerController player;
        private int plungePhase;      // 0:なし 1:落下 2:突き刺し 3:引き抜き
        private float plungeTime;
        private float plungeDamage;
        private Vector3 plungeFromPos, plungeToPos;
        private Quaternion plungeFromRot, plungeToRot;
        // トレイルに最後に記録した振り下ろし進行度（-1 = 未記録）
        private float lastTrailK = -1f;

        /// <summary>振り下ろし進行度 0～1（振り下ろし中以外は -1）。斬撃トレイル等の同期用。</summary>
        public float StrikeProgress { get; private set; } = -1f;
        /// <summary>戻り進行度 0～1（戻り中以外は -1）。</summary>
        public float RecoverProgress { get; private set; } = -1f;
        private Vector3 swingEuler;
        private Vector3 swingOffset;

        private Vector2 swayAngle;   // x: pitch, y: yaw（度）
        private Vector2 swayOffset;  // x, y（m）

        public bool IsSwinging
        {
            get { return swinging || plungePhase != 0; }
        }

        public static WeaponViewmodel Instance { get { return instance; } }

        /// <summary>デバッグ用: 左クリックと同じ振りを開始する。振れたらtrue。</summary>
        public bool DebugSwing()
        {
            if (IsSwinging) return false;
            StartAttack(false);
            return IsSwinging;
        }

        /// <summary>振り始めたときに1回呼ばれる（将来の攻撃判定などの接続用）。</summary>
        public static event System.Action SwingStarted;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (instance != null)
            {
                return;
            }

            GameObject viewmodelObject = new GameObject("WeaponViewmodel");
            viewmodelObject.AddComponent<WeaponViewmodel>();
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            PlayerInventory.Changed += OnInventoryChanged;
            if (Camera.main != null)
            {
                Camera.main.nearClipPlane = 0.01f;
            }
            BuildVisual();
        }

        private void OnDestroy()
        {
            PlayerInventory.Changed -= OnInventoryChanged;
            if (instance == this)
            {
                instance = null;
            }

            if (mesh != null)
            {
                Destroy(mesh);
            }
            if (material != null)
            {
                Destroy(material);
            }
        }

        private void BuildVisual()
        {
            Texture2D generated = null;
            Texture2D source = textureOverride;
            if (source == null)
            {
                generated = SwordTextureData.Create();
                source = generated;
            }

            mesh = PixelExtrudeMesh.Build(source, pixelSize, thickness, pivot, AlphaThreshold, sideBrightness);
                if (mesh != null) mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 20f);
            if (mesh == null && generated == null)
            {
                // textureOverride が使えなかった場合は仮テクスチャで作り直す
                generated = SwordTextureData.Create();
                mesh = PixelExtrudeMesh.Build(generated, pixelSize, thickness, pivot, AlphaThreshold, sideBrightness);
                if (mesh != null) mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 20f);
            }

            if (generated != null)
            {
                Destroy(generated);
            }

            material = CreateMaterial();
            if (mesh == null || material == null)
            {
                Debug.LogWarning("WeaponViewmodel: メッシュまたはマテリアルを作れませんでした。無効化します。");
                enabled = false;
                return;
            }

            GameObject meshObject = new GameObject("SwordMesh");
            meshObject.transform.SetParent(transform, false);
            // ユーザーが実機で調整した剣メッシュの姿勢（柄は画面外）
            meshObject.transform.localPosition = new Vector3(-0.13f, 0.08f, -0.22f);
            meshObject.transform.localRotation = Quaternion.Euler(-10.847f, -106.752f, 39.322f);
            meshObject.transform.localScale = new Vector3(0.6f, 0.6f, 1.25f);
            meshFilter = meshObject.AddComponent<MeshFilter>();
            MeshRenderer meshRenderer = meshObject.AddComponent<MeshRenderer>();
            meshFilter.sharedMesh = mesh;
            meshRenderer.sharedMaterial = material;
            meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
            meshRenderer.allowOcclusionWhenDynamic = false;
            meshRenderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            meshRenderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            RefreshEquippedVisual();
        }

        private void OnInventoryChanged()
        {
            RefreshEquippedVisual();
        }

        /// <summary>
        /// 装備中の武器に合わせて手元の見た目を作り直す。
        /// 未装備なら協力者の剣、装備中ならその武器のアイコン（種類×★で色・形が変わる）を
        /// 押し出したメッシュ。姿勢（SwordMeshのTransform）は一切触らない。
        /// </summary>
        private void RefreshEquippedVisual()
        {
            if (meshFilter == null)
            {
                return;
            }
            PlayerInventory inventory = PlayerInventory.Instance;
            ItemData equipped = inventory != null ? inventory.EquippedWeapon : null;
            string key = equipped == null ? null
                : equipped.Id + "|" + equipped.IconKind + "|" + equipped.Rarity;
            if (equipped == shownWeapon && key == shownKey)
            {
                return;
            }
            comboTimer = 0f;
            nextStage = 0;
            buffered = false;

            Mesh newMesh;
            if (equipped == null)
            {
                Texture2D sword = SwordTextureData.Create();
                newMesh = PixelExtrudeMesh.Build(sword, pixelSize, thickness, pivot, AlphaThreshold, sideBrightness);
                if (sword != null) Destroy(sword);
            }
            else
            {
                Texture2D icon = ItemIconFactory.GetTexture(equipped);
                // アイコン解像度に合わせてピクセルサイズを調整し、同じ実寸にする
                float iconPixelSize = pixelSize * 32f / Mathf.Max(1, icon != null ? icon.width : 16);
                bool spearShape = equipped.IconKind == SpearSpec.IconKind;
                newMesh = PixelExtrudeMesh.Build(icon, spearShape ? iconPixelSize * SpearSpec.ViewScale : iconPixelSize, thickness,
                    spearShape ? SpearSpec.ViewPivot : pivot, AlphaThreshold, sideBrightness);
            }
            if (newMesh == null)
            {
                return; // 失敗時は今の見た目を維持
            }
            newMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 20f);
            Mesh old = mesh;
            mesh = newMesh;
            meshFilter.sharedMesh = mesh;
            if (old != null) Destroy(old);
            shownWeapon = equipped;
            shownKey = key;
        }

        private static Material CreateMaterial()
        {
            Shader shader = Resources.Load<Shader>(ShaderResourcePath);
            if (shader == null || !shader.isSupported)
            {
                // 頂点カラーを使える代替（見た目が変わる可能性あり）
                shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            }
            if (shader == null || !shader.isSupported)
            {
                shader = Shader.Find("Sprites/Default");
            }
            if (shader == null)
            {
                return null;
            }
            return new Material(shader);
        }

        /// <summary>Main Camera が見つかるまで待ち、見つかったら子として取り付ける。</summary>
        private bool AttachToCamera()
        {
            if (attached)
            {
                return true;
            }

            Camera cameraToUse = Camera.main;
            if (cameraToUse == null)
            {
                return false;
            }

            transform.SetParent(cameraToUse.transform, false);
            player = cameraToUse.GetComponentInParent<PlayerController>();
            ApplyPose();
            attached = true;
            return true;
        }

        private void Update()
        {
            RefreshEquippedVisual();
            if (!AttachToCamera())
            {
                return;
            }

            float dt = Time.deltaTime;
            bool locked = Cursor.lockState == CursorLockMode.Locked;
            Mouse mouse = Mouse.current;

            // ロックした当日のクリック（ロックするためのクリック）では振らない
            bool clicked = locked && lockedLastFrame && !KazGame.Magic.SpellWheel.IsHolding
                && mouse != null && mouse.leftButton.wasPressedThisFrame;
            if (clicked && plungePhase == 0)
            {
                bool stepNow = player != null && !player.IsAirborne
                    && (player.IsStepping || player.StepElapsed <= player.stepDuration + stepAttackGrace);
                if (!swinging)
                {
                    StartAttack(stepNow);
                }
                else if (comboActive && stageIndex < 2 && (swingTimer >= current.windup || stepNow))
                {
                    buffered = true; // 入力受付窓: 振り下ろし開始～戻り終了（ステップ攻撃は振りかぶり中も）
                    bufferedStep = stepNow;
                }
            }

            Vector2 lookDelta = Vector2.zero;
            if (locked && mouse != null)
            {
                lookDelta = mouse.delta.ReadValue();
            }

            UpdateSway(lookDelta, dt);
            if (!swinging && comboTimer > 0f)
            {
                comboTimer -= dt;
                if (comboTimer <= 0f) nextStage = 0;
            }
            UpdateSwing(dt);
            UpdatePlunge(dt);
            UpdateViewKick(dt);
            ApplyPose();

            lockedLastFrame = locked;
        }

        private ComboStage StageData(int index)
        {
            if (index == 1) return stage2;
            if (index == 2) return stage3;
            return new ComboStage(windupTime, strikeTime, recoverTime,
                windupEuler, windupOffset, strikeEuler, strikeOffset, 1f);
        }

        private void StartAttack(bool stepAttack)
        {
            if (player != null && (player.IsActionLocked || player.IsPlunging)) return;

            bool sword = KazGame.Magic.WeaponSpellResolver.CurrentClass == WeaponClasses.Sword;
            int index = sword && (swinging || comboTimer > 0f) ? nextStage : 0;
            bool airborne = player != null && player.IsAirborne;

            if (sword && index == 2 && airborne)
            {
                StartPlunge();
                return;
            }

            AttackKind kind = !stepAttack || airborne ? AttackKind.Normal
                : sword && index == 2 ? AttackKind.Heavy : AttackKind.Thrust;
            ComboStage data = kind == AttackKind.Thrust ? ThrustStage()
                : kind == AttackKind.Heavy ? HeavyStage() : StageData(index);
            float multiplier = data.damageMultiplier;
            if (sword && index == 0 && airborne) multiplier *= jumpSlashMultiplier;
            float reachBonus = kind == AttackKind.Thrust ? thrustReachBonus : kind == AttackKind.Heavy ? heavyReachBonus : 0f;
            float halfAngle = kind == AttackKind.Thrust ? thrustHalfAngle : 0f;
            // 槍は通常攻撃も突きの動き。威力・リーチ・角度は上で決めた通常攻撃の値のまま
            if (kind == AttackKind.Normal && KazGame.Magic.WeaponSpellResolver.CurrentClass == WeaponClasses.Spear)
            {
                kind = AttackKind.Thrust;
                data = ThrustStage();
            }

            // 敵の当たり判定と魔法は SwingStarted で処理される（各段で1回）
            if (!KazGame.Magic.WeaponSpellResolver.TryBeginSwing(multiplier, reachBonus, halfAngle))
            {
                ResetCombo();
                return;
            }

            startEuler = swingEuler;
            startOffset = swingOffset;
            current = data;
            attackKind = kind;
            hitStopTimer = 0f;
            hitStopDone = false;
            bufferedStep = false;
            stageIndex = index;
            comboActive = sword;
            nextStage = sword && index < 2 ? index + 1 : 0;
            comboTimer = 0f;
            buffered = false;
            swinging = true;
            swingTimer = 0f;
            classSpeed = KazGame.Magic.WeaponSpellResolver.CurrentClass.SwingSpeed;
            ClearSlashTrail();
            wallBounced = false;
            wallBlocked = WallAhead();
            if (SwingStarted != null)
            {
                SwingStarted();
            }
        }

        /// <summary>射程内の最初の障害物が壁（ダメージを受けない物）なら true。敵が先にあれば false。</summary>
        private bool WallAhead()
        {
            Camera cam = Camera.main;
            if (cam == null) return false;
            RaycastHit hit;
            if (!Physics.Raycast(cam.transform.position, cam.transform.forward, out hit,
                    KazGame.Magic.WeaponSpellResolver.SwingReach + 0.2f, ~0, QueryTriggerInteraction.Ignore)) return false;
            if (hit.collider.GetComponentInParent<KazGame.Core.IDamageable>() != null || hit.collider.transform.root == cam.transform.root) return false;
            wallPoint = hit.point; wallNormal = hit.normal;
            return true;
        }

        private static readonly Color[] WallSparks = { new Color(1f, 0.9f, 0.5f), Color.white, new Color(0.7f, 0.7f, 0.75f) };

        /// <summary>
        /// 突き刺し姿勢は静止姿勢の値を読み取って計算する（静止姿勢そのものは変えない）。
        /// </summary>
        private ComboStage ThrustStage()
        {
            Quaternion rest = Quaternion.Euler(restEuler) * Quaternion.AngleAxis(bladeRoll, Vector3.up);
            Transform child = meshFilter.transform;
            Vector3 gripLocal = child.localPosition + child.localRotation
                * Vector3.Scale(child.localScale, new Vector3(-0.05f, -0.05f, 0f));
            Vector3 blade = child.localRotation * Vector3.Scale(child.localScale, new Vector3(0.415f, 0.415f, 0f));
            Quaternion aim = Quaternion.FromToRotation((rest * blade).normalized, new Vector3(-0.12f, 0.06f, 1f).normalized);
            Vector3 e = aim.eulerAngles;
            Vector3 euler = new Vector3(Mathf.DeltaAngle(0f, e.x), Mathf.DeltaAngle(0f, e.y), Mathf.DeltaAngle(0f, e.z));

            Vector3 restGrip = restPosition + rest * gripLocal;
            Vector3 windupGrip = restGrip + new Vector3(0.01f, 0.03f, -0.07f);
            Vector3 strikeGrip = new Vector3(0.14f, -0.16f, 0.74f);
            Vector3 aimedGrip = aim * rest * gripLocal;
            return new ComboStage(0.08f, 0.22f, 0.24f,
                euler, windupGrip - restPosition - aimedGrip,
                euler, strikeGrip - restPosition - aimedGrip, thrustDamageMultiplier);
        }

        private ComboStage HeavyStage()
        {
            return new ComboStage(0.24f, 0.09f, 0.66f,
                new Vector3(-75f, -10f, -20f), new Vector3(-0.02f, 0.18f, -0.08f),
                new Vector3(100f, -5f, 20f), new Vector3(-0.2f, -0.2f, 0.2f), heavyDamageMultiplier);
        }

        private void UpdateViewKick(float dt)
        {
            Vector3 euler = Vector3.zero, offset = Vector3.zero;
            if (swinging)
            {
                // w: 振りかぶりで少し逆へ、振り下ろしでピーク、戻りで0
                float w;
                if (swingTimer < current.windup) w = -0.35f * Mathf.Clamp01(swingTimer / current.windup);
                else if (swingTimer < current.windup + current.strike)
                    w = Mathf.Lerp(-0.35f, 1f, (swingTimer - current.windup) / current.strike);
                else w = 1f - Mathf.SmoothStep(0f, 1f, (swingTimer - current.windup - current.strike) / current.recover);
                if (hitStopTimer > 0f) w = 1f;

                Vector3 peak, move = Vector3.zero; // (pitch 下+, yaw 右+, roll)
                if (attackKind == AttackKind.Thrust) { peak = new Vector3(0.5f, 0f, 0f); move = new Vector3(0f, -0.03f, 0.08f); }
                else if (attackKind == AttackKind.Heavy) { peak = new Vector3(2.4f, 0f, 0.6f); move = new Vector3(0f, -0.05f, 0.04f); }
                else if (stageIndex == 1) peak = new Vector3(0.5f, 0.8f, -1.1f);
                else if (stageIndex == 2) peak = new Vector3(1.6f, 0f, 0.3f);
                else peak = new Vector3(0.7f, -0.7f, 0.9f);
                euler = peak * w;
                offset = move * w;
            }

            float blend = 1f - Mathf.Exp(-30f * dt);
            ViewKickEuler = Vector3.Lerp(ViewKickEuler, euler, blend);
            ViewKickOffset = Vector3.Lerp(ViewKickOffset, offset, blend);
            if (!swinging && ViewKickEuler.sqrMagnitude < 0.0004f && ViewKickOffset.sqrMagnitude < 0.000004f)
            {
                ViewKickEuler = Vector3.zero;
                ViewKickOffset = Vector3.zero;
            }
        }

        private void ResetCombo()
        {
            swinging = false;
            buffered = false;
            nextStage = 0;
            comboTimer = 0f;
        }

        private void StartPlunge()
        {
            float damage = KazGame.Magic.WeaponSpellResolver.MeleeDamage * plungeDamageMultiplier * KazGame.Blessing.BlessingBuffs.AttackMultiplier;
            // 開始時は近接ダメージ0（扇形判定を出さない）。魔法と耐久消費はここで通常どおり
            if (!KazGame.Magic.WeaponSpellResolver.TryBeginSwing(0f))
            {
                ResetCombo();
                return;
            }
            plungeDamage = damage;
            ResetCombo();
            swingEuler = Vector3.zero;
            swingOffset = Vector3.zero;
            ClearSlashTrail();

            plungePhase = 1;
            plungeTime = 0f;
            SetPlungeTarget(new Vector3(0.05f, 0.06f, 0.55f)); // 逆手に構え上げる
            player.BeginPlunge();
            if (SwingStarted != null)
            {
                SwingStarted();
            }
        }

        /// <summary>刃を下に向け、柄を grip（カメラ空間）に置く姿勢を目標にする。</summary>
        private void SetPlungeTarget(Vector3 grip)
        {
            plungeFromPos = transform.localPosition;
            plungeFromRot = transform.localRotation;
            Transform child = meshFilter.transform;
            Vector3 gripLocal = child.localPosition + child.localRotation
                * Vector3.Scale(child.localScale, new Vector3(-0.05f, -0.05f, 0f));
            Vector3 blade = child.localRotation * Vector3.Scale(child.localScale, new Vector3(0.415f, 0.415f, 0f));
            plungeToRot = Quaternion.FromToRotation(blade.normalized, new Vector3(0f, -1f, 0.25f).normalized);
            plungeToPos = grip - plungeToRot * gripLocal;
        }

        private void UpdatePlunge(float dt)
        {
            if (plungePhase == 0) return;
            plungeTime += dt;

            if (KazGame.Player.PlayerHealth.IsDead || player == null)
            {
                plungePhase = 0;
                return;
            }

            if (plungePhase == 1 && !player.IsPlunging)
            {
                if (!player.PlungeLanded)
                {
                    plungePhase = 0;
                    return;
                }
                plungePhase = 2;
                plungeTime = 0f;
                SetPlungeTarget(new Vector3(0.05f, -0.12f, 0.62f)); // 床へ突き刺す
                PlungeImpact.Hit(player, plungeDamage, plungeRadius);
            }
            else if (plungePhase == 2 && !player.IsActionLocked)
            {
                plungePhase = 3;
                plungeTime = 0f;
                plungeFromPos = transform.localPosition;
                plungeFromRot = transform.localRotation;
                plungeToPos = restPosition;
                plungeToRot = Quaternion.Euler(restEuler) * Quaternion.AngleAxis(bladeRoll, Vector3.up);
            }
            else if (plungePhase == 3 && plungeTime >= plungeRiseTime)
            {
                plungePhase = 0;
            }
        }

        private void UpdateSwing(float dt)
        {
            if (!swinging)
            {
                swingEuler = Vector3.zero;
                swingOffset = Vector3.zero;
                StrikeProgress = -1f;
                RecoverProgress = -1f;
                ClearSlashTrail();
                return;
            }

            float windup = Mathf.Max(current.windup, 0.01f);
            float strike = Mathf.Max(current.strike, 0.01f);
            float recover = Mathf.Max(current.recover, 0.01f);

            // ヒットストップ: 剣だけを一瞬止める（Time.timeScale は触らない）
            if (hitStopTimer > 0f)
            {
                hitStopTimer -= dt;
                return;
            }

            swingTimer += dt * Mathf.Max(swingSpeed * classSpeed, 0.1f);

            if (attackKind == AttackKind.Heavy && !hitStopDone && swingTimer >= windup + strike)
            {
                hitStopDone = true;
                hitStopTimer = heavyHitStop;
                swingTimer = windup + strike;
                swingEuler = current.strikeEuler;
                swingOffset = current.strikeOffset;
                StrikeProgress = 1f;
                RecordSlashTrail(1f, 1f);
                PlayerLook look = player != null ? player.GetComponent<PlayerLook>() : null;
                if (look != null) look.AddImpact(0.55f);
                return;
            }

            if (swingTimer < windup)
            {
                // 振りかぶり：素早く入ってゆるやかに止まる
                float t = swingTimer / windup;
                float k = 1f - (1f - t) * (1f - t);
                swingEuler = Vector3.Lerp(startEuler, current.windupEuler, k);
                swingOffset = Vector3.Lerp(startOffset, current.windupOffset, k);
                StrikeProgress = -1f;
                RecoverProgress = -1f;
                ClearSlashTrail(); // 振りかぶり中は出さない
            }
            else if (swingTimer < windup + strike)
            {
                // 振り下ろし：加速しながら
                float t = (swingTimer - windup) / strike;
                float k = t * t;
                swingEuler = Vector3.Lerp(current.windupEuler, current.strikeEuler, k);
                swingOffset = Vector3.Lerp(current.windupOffset, current.strikeOffset, k);
                StrikeProgress = k;
                RecoverProgress = -1f;
                // 振っている最中に、実際の刃の位置を記録して軌跡にする
                // 突きは横に薙がないので軌跡を出さない
                if (attackKind != AttackKind.Thrust)
                {
                    RecordSlashTrail(k, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.3f)));
                }
                if (wallBlocked && !wallBounced && t >= 0.7f)
                {
                    // 壁に当たった: 火花を出して、今の姿勢から戻りへ入る（壁を貫通して振り切らない）
                    wallBounced = true;
                    hitStopDone = true;
                    bounceEuler = swingEuler; bounceOffset = swingOffset;
                    swingTimer = windup + strike;
                    hitStopTimer = 0.05f;
                    KazGame.Magic.VoxelFx.Burst(wallPoint + wallNormal * 0.05f, WallSparks, 14, 5f, 0.06f, 0.45f, 6f,
                        KazGame.Magic.FxBlend.Opaque, wallNormal);
                    PlayerLook wallLook = player != null ? player.GetComponent<PlayerLook>() : null;
                    if (wallLook != null) wallLook.AddImpact(0.3f);
                }
            }
            else if (swingTimer < windup + strike + recover)
            {
                // 戻り
                float t = (swingTimer - windup - strike) / recover;
                if (buffered && t >= chainAt)
                {
                    StartAttack(bufferedStep); // 先行入力で次の段へ（今の姿勢からつなぐ）
                    return;
                }
                float k = Mathf.SmoothStep(0f, 1f, t);
                swingEuler = Vector3.Lerp(wallBounced ? bounceEuler : current.strikeEuler, Vector3.zero, k);
                swingOffset = Vector3.Lerp(wallBounced ? bounceOffset : current.strikeOffset, Vector3.zero, k);
                StrikeProgress = -1f;
                RecoverProgress = t;
                // 振り終わった軌跡は飛ばず、その場で戻りの前半に消える
                if (slashTrail != null)
                {
                    slashTrail.SetAlpha(1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.45f)));
                }
            }
            else
            {
                swinging = false;
                if (buffered)
                {
                    buffered = false;
                    comboTimer = comboGrace;
                    swingEuler = Vector3.zero;
                    swingOffset = Vector3.zero;
                    StartAttack(bufferedStep);
                    return;
                }
                comboTimer = nextStage > 0 ? comboGrace : 0f;
                swingEuler = Vector3.zero;
                swingOffset = Vector3.zero;
                StrikeProgress = -1f;
                RecoverProgress = -1f;
                ClearSlashTrail();
            }
        }

        private bool EnsureSlashTrail()
        {
            if (slashTrail != null)
            {
                return true;
            }
            if (transform.parent == null)
            {
                return false;
            }
            var go = new GameObject("SlashTrail");
            go.transform.SetParent(transform.parent, false);
            slashTrail = go.AddComponent<SlashTrail>();
            return true;
        }

        private void ClearSlashTrail()
        {
            lastTrailK = -1f;
            if (slashTrail != null)
            {
                slashTrail.ClearTrail();
            }
        }

        /// <summary>
        /// 振り下ろし進行度 k における刃の内側・刃先のカメラ空間座標。
        /// 姿勢計算（ApplyPose）と同じ式で求めるので、トレイルが刃から離れない。
        /// 実際の掃き方: 振りかぶりで刃先は画面右中段へ寄り、振り下ろしで
        /// 右→中央→やや左下へ、奥へ進みながら反時計回りに掃く。
        /// </summary>
        private void BladeSegmentAt(float k, out Vector3 inner, out Vector3 tip)
        {
            Vector3 euler = Vector3.Lerp(current.windupEuler, current.strikeEuler, k);
            Vector3 offset = Vector3.Lerp(current.windupOffset, current.strikeOffset, k);
            Quaternion rot = Quaternion.Euler(euler) * Quaternion.Euler(restEuler)
                * Quaternion.AngleAxis(bladeRoll, Vector3.up);
            Vector3 origin = restPosition + offset;

            // SwordMesh 子の実Transformを使う（ユーザーが調整した姿勢をそのまま反映）
            Transform child = meshFilter.transform;
            // メッシュ座標: 柄はピボット付近、刃先は対角の先（32px画像・pixelSize換算で約0.37m）
            Vector3 gripMesh = new Vector3(-0.05f, -0.05f, 0f);
            Vector3 tipMesh = new Vector3(0.365f, 0.365f, 0f);
            Vector3 grip = origin + rot * (child.localPosition
                + child.localRotation * Vector3.Scale(child.localScale, gripMesh));
            tip = origin + rot * (child.localPosition
                + child.localRotation * Vector3.Scale(child.localScale, tipMesh));
            // トレイルの内縁は刃の中ほどから（柄まで引くと帯が太くなりすぎる）
            inner = Vector3.Lerp(grip, tip, 0.4f);
        }

        /// <summary>
        /// 振り下ろし中、刃の位置を細かく刻んでトレイルに記録する。
        /// strike は0.10秒と短いので、フレーム間を補間して滑らかな帯にする。
        /// </summary>
        private void RecordSlashTrail(float k, float alpha)
        {
            if (meshFilter == null || !EnsureSlashTrail())
            {
                return;
            }
            float from = lastTrailK < 0f ? 0f : lastTrailK;
            int steps = Mathf.Max(1, Mathf.CeilToInt((k - from) / 0.04f));
            for (int i = lastTrailK < 0f ? 0 : 1; i <= steps; i++)
            {
                float sampleK = Mathf.Lerp(from, k, (float)i / steps);
                Vector3 inner;
                Vector3 tip;
                BladeSegmentAt(sampleK, out inner, out tip);
                slashTrail.AddSample(inner, tip);
            }
            lastTrailK = k;
            slashTrail.SetAlpha(alpha);
        }

        private void UpdateSway(Vector2 lookDelta, float dt)
        {
            Vector2 lookRate = lookDelta / Mathf.Max(dt, 0.001f); // px/秒

            // 視点が右へ動く → 武器は左へ遅れる。視点が上へ → 武器は下へ遅れる。
            Vector2 targetAngle = new Vector2(lookRate.y * swayRotation, -lookRate.x * swayRotation);
            targetAngle = Vector2.ClampMagnitude(targetAngle, swayMaxAngle);

            Vector2 targetOffset = new Vector2(-lookRate.x * swayPosition, -lookRate.y * swayPosition);
            targetOffset = Vector2.ClampMagnitude(targetOffset, swayMaxOffset);

            float blend = 1f - Mathf.Exp(-swaySmoothing * dt);
            swayAngle = Vector2.Lerp(swayAngle, targetAngle, blend);
            swayOffset = Vector2.Lerp(swayOffset, targetOffset, blend);
        }

        private void ApplyPose()
        {
            if (plungePhase != 0)
            {
                float length = plungePhase == 1 ? 0.14f : plungePhase == 2 ? 0.07f : plungeRiseTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(plungeTime / length));
                transform.localPosition = Vector3.Lerp(plungeFromPos, plungeToPos, k);
                transform.localRotation = Quaternion.Slerp(plungeFromRot, plungeToRot, k);
                transform.localScale = Vector3.one * plungeScale;
                return;
            }

            transform.localScale = Vector3.one;
            float breath = Mathf.Sin(Time.time * breatheSpeed);

            Vector3 deltaEuler = swingEuler + new Vector3(swayAngle.x, swayAngle.y, breath * breatheRoll);
            transform.localRotation = Quaternion.Euler(deltaEuler) * Quaternion.Euler(restEuler) * Quaternion.AngleAxis(bladeRoll, Vector3.up);

            Vector3 position = restPosition + swingOffset;
            position.x += swayOffset.x;
            position.y += swayOffset.y + breath * breatheAmplitude;
            transform.localPosition = position;
        }
    }

    /// <summary>コンボ1段ぶんの時間と姿勢。</summary>
    [System.Serializable]
    public struct ComboStage
    {
        public float windup, strike, recover;
        public Vector3 windupEuler, windupOffset, strikeEuler, strikeOffset;
        public float damageMultiplier;

        public ComboStage(float windup, float strike, float recover, Vector3 windupEuler, Vector3 windupOffset,
            Vector3 strikeEuler, Vector3 strikeOffset, float damageMultiplier)
        {
            this.windup = windup;
            this.strike = strike;
            this.recover = recover;
            this.windupEuler = windupEuler;
            this.windupOffset = windupOffset;
            this.strikeEuler = strikeEuler;
            this.strikeOffset = strikeOffset;
            this.damageMultiplier = damageMultiplier;
        }
    }

    /// <summary>
    /// 振っている最中だけ出る斬撃トレイル（カメラ空間）。
    /// 固定の弧ではなく、WeaponViewmodel が記録した実際の刃の位置履歴
    /// （内縁＝刃の中ほど、外縁＝刃先）を帯状につないだもの。
    /// そのため発生位置・掃く向き・角度は刃の動きと必ず一致する。
    /// 振り終わったら飛ばずにその場で消える。
    /// </summary>
    public class SlashTrail : MonoBehaviour
    {
        private const int MaxSamples = 48;

        private Mesh mesh;
        private MeshRenderer meshRenderer;
        private Material material;
        private readonly System.Collections.Generic.List<Vector3> inners =
            new System.Collections.Generic.List<Vector3>();
        private readonly System.Collections.Generic.List<Vector3> tips =
            new System.Collections.Generic.List<Vector3>();
        private float overallAlpha;

        private void Awake()
        {
            mesh = new Mesh { name = "SlashTrail" };
            mesh.MarkDynamic();
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 20f);
            var filter = gameObject.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            meshRenderer = gameObject.AddComponent<MeshRenderer>();
            material = new Material(Shader.Find("Sprites/Default")) { renderQueue = 4000 };
            meshRenderer.sharedMaterial = material;
            meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
            meshRenderer.allowOcclusionWhenDynamic = false;
            meshRenderer.enabled = false;
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
        }

        private void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
            if (material != null) Destroy(material);
        }

        public void ClearTrail()
        {
            inners.Clear();
            tips.Clear();
            overallAlpha = 0f;
            if (meshRenderer != null)
            {
                meshRenderer.enabled = false;
            }
        }

        /// <summary>刃の位置を1点記録する（古い順に呼ばれる）。</summary>
        public void AddSample(Vector3 inner, Vector3 tip)
        {
            inners.Add(inner);
            tips.Add(tip);
            if (inners.Count > MaxSamples)
            {
                inners.RemoveAt(0);
                tips.RemoveAt(0);
            }
        }

        /// <summary>全体の濃さ 0～1 を設定し、帯メッシュを作り直す。</summary>
        public void SetAlpha(float alpha)
        {
            overallAlpha = Mathf.Clamp01(alpha);
            Rebuild();
        }

        private void Rebuild()
        {
            if (meshRenderer == null)
            {
                return;
            }
            int count = inners.Count;
            if (count < 2 || overallAlpha <= 0.001f)
            {
                meshRenderer.enabled = false;
                return;
            }
            meshRenderer.enabled = true;

            var vertices = new Vector3[count * 2];
            var colors = new Color[count * 2];
            var triangles = new int[(count - 1) * 6];
            for (int i = 0; i < count; i++)
            {
                float f = (float)i / (count - 1); // 0=掃き始め(古い) 1=刃先側(新しい)
                // 尾（古い端）は内縁を刃先へ寄せて尖らせ、三日月らしくする
                float taper = Mathf.Sin(Mathf.Clamp01(f * 1.3f) * Mathf.PI * 0.5f);
                vertices[i * 2] = Vector3.Lerp(tips[i], inners[i], taper);
                vertices[i * 2 + 1] = tips[i];
                float a = Mathf.Pow(f, 1.5f) * 0.55f * overallAlpha;
                colors[i * 2] = new Color(0.8f, 0.92f, 1f, a * 0.35f);
                colors[i * 2 + 1] = new Color(0.8f, 0.92f, 1f, a);
            }
            for (int i = 0; i < count - 1; i++)
            {
                int v = i * 2;
                int t = i * 6;
                triangles[t] = v; triangles[t + 1] = v + 2; triangles[t + 2] = v + 1;
                triangles[t + 3] = v + 1; triangles[t + 4] = v + 2; triangles[t + 5] = v + 3;
            }
            mesh.Clear();
            mesh.vertices = vertices;
            mesh.colors = colors;
            mesh.triangles = triangles;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 20f);
        }
    }
}
