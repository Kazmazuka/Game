using KazGame.Core;
using KazGame.Items;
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
        private Vector3 swingEuler;
        private Vector3 swingOffset;

        private Vector2 swayAngle;   // x: pitch, y: yaw（度）
        private Vector2 swayOffset;  // x, y（m）

        public bool IsSwinging
        {
            get { return swinging; }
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
                newMesh = PixelExtrudeMesh.Build(icon, iconPixelSize, thickness, pivot, AlphaThreshold, sideBrightness);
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
            if (locked && lockedLastFrame && !swinging && mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                StartSwing();
            }

            Vector2 lookDelta = Vector2.zero;
            if (locked && mouse != null)
            {
                lookDelta = mouse.delta.ReadValue();
            }

            UpdateSway(lookDelta, dt);
            UpdateSwing(dt);
            ApplyPose();

            lockedLastFrame = locked;
        }

        private void StartSwing()
        {
            if (!KazGame.Magic.WeaponSpellResolver.TryBeginSwing())
            {
                return;
            }

            swinging = true;
            swingTimer = 0f;
            if (SwingStarted != null)
            {
                SwingStarted();
            }
        }

        private void UpdateSwing(float dt)
        {
            if (!swinging)
            {
                swingEuler = Vector3.zero;
                swingOffset = Vector3.zero;
                return;
            }

            float windup = Mathf.Max(windupTime, 0.01f);
            float strike = Mathf.Max(strikeTime, 0.01f);
            float recover = Mathf.Max(recoverTime, 0.01f);

            float prevTimer = swingTimer;
            swingTimer += dt * Mathf.Max(swingSpeed, 0.1f);
            if (prevTimer < windup && swingTimer >= windup)
            {
                SlashArc.Spawn(transform.parent, transform.localPosition);
            }

            if (swingTimer < windup)
            {
                // 振りかぶり：素早く入ってゆるやかに止まる
                float t = swingTimer / windup;
                float k = 1f - (1f - t) * (1f - t);
                swingEuler = Vector3.Lerp(Vector3.zero, windupEuler, k);
                swingOffset = Vector3.Lerp(Vector3.zero, windupOffset, k);
            }
            else if (swingTimer < windup + strike)
            {
                // 振り下ろし：加速しながら
                float t = (swingTimer - windup) / strike;
                float k = t * t;
                swingEuler = Vector3.Lerp(windupEuler, strikeEuler, k);
                swingOffset = Vector3.Lerp(windupOffset, strikeOffset, k);
            }
            else if (swingTimer < windup + strike + recover)
            {
                // 戻り
                float t = (swingTimer - windup - strike) / recover;
                float k = Mathf.SmoothStep(0f, 1f, t);
                swingEuler = Vector3.Lerp(strikeEuler, Vector3.zero, k);
                swingOffset = Vector3.Lerp(strikeOffset, Vector3.zero, k);
            }
            else
            {
                swinging = false;
                swingEuler = Vector3.zero;
                swingOffset = Vector3.zero;
            }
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
            float breath = Mathf.Sin(Time.time * breatheSpeed);

            Vector3 deltaEuler = swingEuler + new Vector3(swayAngle.x, swayAngle.y, breath * breatheRoll);
            transform.localRotation = Quaternion.Euler(deltaEuler) * Quaternion.Euler(restEuler) * Quaternion.AngleAxis(bladeRoll, Vector3.up);

            Vector3 position = restPosition + swingOffset;
            position.x += swayOffset.x;
            position.y += swayOffset.y + breath * breatheAmplitude;
            transform.localPosition = position;
        }
    }

    /// <summary>振り下ろしに合わせて出る斬撃の弧エフェクト（カメラ空間、短命）。</summary>
    public class SlashArc : MonoBehaviour
    {
        private float age;
        private const float Life = 0.38f;
        private const float SlashAngle = 60f; // 斬撃の角度
        private Vector3 basePosition;
        private MeshRenderer meshRenderer;
        private Material material;

        // swordLocalPosition: 剣（ビューモデル）のカメラ空間位置。斬撃は剣の位置から出す
        public static void Spawn(Transform cameraTransform, Vector3 swordLocalPosition)
        {
            if (cameraTransform == null) return;
            var go = new GameObject("SlashArc");
            go.transform.SetParent(cameraTransform, false);
            SlashArc arc = go.AddComponent<SlashArc>();
            // 剣位置と画面中央の中間あたりから発生させる
            Vector3 swordOffset = swordLocalPosition + new Vector3(0.08f, 0.18f, 0.35f);
            arc.basePosition = new Vector3(swordOffset.x * 0.5f, swordOffset.y * 0.5f, swordOffset.z); // 中央と剣位置の中間
            go.transform.localPosition = arc.basePosition;
            go.transform.localRotation = Quaternion.Euler(0f, 0f, SlashAngle);
        }

        private void Awake()
        {
            // 細長い斜めの光の筋。手前から奥へ飛ぶ。
            var mesh = new Mesh { name = "SlashStreak" };
            mesh.vertices = new[]
            {
                new Vector3(-0.4f, -0.025f, 0f), new Vector3(0.4f, -0.025f, 0f),
                new Vector3(-0.4f, 0.025f, 0f), new Vector3(0.4f, 0.025f, 0f)
            };
            mesh.colors = new[]
            {
                new Color(0.8f, 0.92f, 1f, 0f), new Color(0.8f, 0.92f, 1f, 0.45f),
                new Color(0.8f, 0.92f, 1f, 0f), new Color(0.8f, 0.92f, 1f, 0.45f)
            };
            mesh.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 20f);
            var filter = gameObject.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            meshRenderer = gameObject.AddComponent<MeshRenderer>();
            Shader shader = Shader.Find("Sprites/Default");
            material = new Material(shader) { renderQueue = 4000 };
            meshRenderer.sharedMaterial = material;
            meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
            meshRenderer.allowOcclusionWhenDynamic = false;
            // 最初のフレームからいきなり出ないよう、透明・短い状態で開始する
            Color c0 = material.color;
            c0.a = 0f;
            material.color = c0;
            transform.localScale = new Vector3(0.1f, 0.4f, 1f);
        }

        private void Update()
        {
            age += Time.deltaTime;
            float t = age / Life;
            if (t >= 1f)
            {
                Destroy(gameObject);
                return;
            }
            // 出現: 最初の25%でフェードイン、30%までに剣側から長さが伸びる。
            // その後は手前→奥へ飛びながらフェードアウトする。
            float fadeIn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.25f));
            float fadeOut = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.55f) / 0.45f));
            float grow = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.3f), 3f); // ease-out
            float baseScale = 0.85f + 0.2f * t;
            float lengthScale = baseScale * Mathf.Lerp(0.12f, 1f, grow);
            float thicknessScale = baseScale * Mathf.Lerp(0.4f, 1f, fadeIn);
            transform.localScale = new Vector3(lengthScale, thicknessScale, 1f);
            transform.localRotation = Quaternion.Euler(0f, 0f, SlashAngle);
            // 明るい剣側の端（+X端）を固定して、反対側へ伸びるように中心をずらす
            Vector3 dir = transform.localRotation * Vector3.right;
            Vector3 anchorOffset = dir * (0.4f * (baseScale - lengthScale));
            // 剣の位置から手前→奥へ飛ぶ（x,yは剣の位置を維持）
            transform.localPosition = basePosition + anchorOffset
                + new Vector3(0f, 0f, Mathf.Lerp(0f, 1.4f, t * t));
            Color c = material.color;
            c.a = fadeIn * fadeOut;
            material.color = c;
        }
    }
}
