using UnityEngine;
using UnityEngine.InputSystem;

namespace KazGame.Player
{
    /// <summary>
    /// マウス視点。左右(yaw)はこのGameObject自身、上下(pitch)は cameraTransform を回す。
    /// 歩行時の画面揺れ（ヘッドボブ）と着地の沈み込みもここで付ける。
    /// </summary>
    public class PlayerLook : MonoBehaviour
    {
        [Tooltip("上下回転させるカメラ（プレイヤーの子）。ブートストラップが設定する")]
        public Transform cameraTransform;

        [Tooltip("マウス1単位あたりの回転角 (度)")]
        [Min(0f)] public float sensitivity = 2.5f;
        public bool invertY = false;
        [Range(-89f, 0f)] public float minPitch = -85f;
        [Range(0f, 89f)] public float maxPitch = 85f;

        [Tooltip("足元(pivot)からの目の高さ (m)")]
        [Min(0f)] public float eyeHeight = 1.6f;

        [Tooltip("ONの間は、カーソルがロックされているときだけ視点を動かす")]
        public bool requireCursorLock = true;

        [Header("Head Bob")]
        [Tooltip("歩行揺れの全体の強さ。1で標準、0で無効")]
        [Range(0f, 3f)] public float bobStrength = 0.3f;
        [Tooltip("左右の揺れ1周期の距離 (m)。上下はこの半分の周期")]
        [Min(0.1f)] public float strideLength = 3.2f;
        [Tooltip("上下の揺れ幅 (m)")]
        [Min(0f)] public float bobVertical = 0.15f;
        [Tooltip("左右の揺れ幅 (m)")]
        [Min(0f)] public float bobHorizontal = 0.045f;
        [Tooltip("首の傾きの揺れ (度)")]
        [Min(0f)] public float bobRoll = 1.6f;
        [Tooltip("着地で沈む量 (m)")]
        [Min(0f)] public float landingDip = 0.09f;

        [Header("Step / Impact Camera")]
        [Min(0.05f)] public float stepFxDuration = 0.34f;
        [Tooltip("左右ステップ時の傾き（度）")]
        public float stepRoll = 5.5f;
        [Tooltip("前後ステップ時の上下の傾き（度）")]
        public float stepPitch = 2.5f;
        [Min(0f)] public float stepDip = 0.12f;
        [Tooltip("ステップ中の視野角の広がり（度）")]
        public float stepFov = 7f;

        private Camera viewCamera;
        private float baseFov;
        private bool fovChanged;
        private float screenImpact;

        /// <summary>画面を揺らす（0～1）。</summary>
        public void AddImpact(float amount)
        {
            screenImpact = Mathf.Clamp01(screenImpact + amount);
        }

        // 旧 Input Manager の Mouse X/Y（sensitivity 0.1）と同等の感覚にするための係数。
        private const float MouseDeltaScale = 0.1f;

        private float pitch;
        private PlayerController controller;
        private float bobPhase;       // 歩行サイクルの位相 (rad)
        private float bobBlend;       // 揺れの効き具合 0..1（滑らかに出入り）
        private float dipOffset;      // 着地の沈み込み現在値 (m, 負)
        private float dipVelocity;    // 沈み込みのバネ速度
        private bool wasGrounded = true;
        private Vector3 lastPosition;
        private bool hasLastPosition;
        private float lastFallSpeed;

        private void Awake()
        {
            controller = GetComponent<PlayerController>();
        }

        private void Start()
        {
            if (cameraTransform != null)
            {
                cameraTransform.localPosition = new Vector3(0f, eyeHeight, 0f);
                cameraTransform.localRotation = Quaternion.identity;
            }
        }

        /// <summary>デバッグ用: 視点を yaw/pitch 度だけ回す（pitchはクランプ）。</summary>
        public void DebugLook(float yawDegrees, float pitchDegrees)
        {
            transform.Rotate(0f, yawDegrees, 0f, Space.Self);
            pitch = Mathf.Clamp(pitch + pitchDegrees, minPitch, maxPitch);
        }

        /// <summary>デバッグ用: ワールド座標の点を見る向きに視点を合わせる。</summary>
        public void DebugLookAt(Vector3 worldPoint)
        {
            Vector3 eye = cameraTransform != null ? cameraTransform.position
                : transform.position + Vector3.up * eyeHeight;
            Vector3 to = worldPoint - eye;
            if (to.sqrMagnitude < 0.0001f) return;
            float yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            float horizontal = new Vector2(to.x, to.z).magnitude;
            pitch = Mathf.Clamp(-Mathf.Atan2(to.y, horizontal) * Mathf.Rad2Deg, minPitch, maxPitch);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        /// <summary>現在のpitch（度、下向き正）。デバッグ状態取得用。</summary>
        public float DebugPitch { get { return pitch; } }

        private void Update()
        {
            if (cameraTransform == null)
            {
                return;
            }

            float dt = Time.deltaTime;

            if (!requireCursorLock || Cursor.lockState == CursorLockMode.Locked)
            {
                Mouse mouse = Mouse.current;
                if (mouse != null)
                {
                    Vector2 delta = mouse.delta.ReadValue();
                    float mouseX = delta.x * MouseDeltaScale * sensitivity;
                    float mouseY = delta.y * MouseDeltaScale * sensitivity;

                    transform.Rotate(0f, mouseX, 0f, Space.Self);

                    pitch += invertY ? mouseY : -mouseY;
                    pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
                }
            }

            UpdateHeadBob(dt);
        }

        private void UpdateHeadBob(float dt)
        {
            // 速度は自分の位置変化から測る（他コンポーネントの状態に依存しない）
            float speed = 0f;
            if (hasLastPosition && dt > 0f)
            {
                Vector3 delta = transform.position - lastPosition;
                delta.y = 0f;
                speed = delta.magnitude / dt;
            }
            lastPosition = transform.position;
            hasLastPosition = true;
            bool grounded = controller == null || controller.IsGrounded;

            // 着地の検出: 落下速度に応じて沈み込む
            if (controller != null)
            {
                float fallSpeed = -controller.Velocity.y;
                if (!wasGrounded && grounded && lastFallSpeed > 2f)
                {
                    float impact = Mathf.Clamp01((lastFallSpeed - 2f) / 8f);
                    dipVelocity -= landingDip * (2f + 6f * impact);
                }
                lastFallSpeed = fallSpeed;
                wasGrounded = grounded;
            }

            // 沈み込みのバネ（少し跳ねて戻る）
            float spring = 90f;
            float damping = 14f;
            dipVelocity += (-spring * dipOffset - damping * dipVelocity) * dt;
            dipOffset += dipVelocity * dt;
            dipOffset = Mathf.Clamp(dipOffset, -landingDip * 1.6f, landingDip * 0.5f);

            // 歩行中だけ揺れを効かせる（出入りは滑らかに）
            bool stepNow = controller != null && controller.StepElapsed < stepFxDuration;
            float targetBlend = (grounded && !stepNow && speed > 0.3f) ? Mathf.Clamp01(speed / 3f) : 0f;
            bobBlend = Mathf.MoveTowards(bobBlend, targetBlend, dt * (grounded ? 3.5f : 10f));

            if (grounded && !stepNow && speed > 0.01f)
            {
                bobPhase += (speed * dt / strideLength) * Mathf.PI * 2f;
            }

            float strength = bobBlend * bobStrength;
            // 上下は1歩ごとに2回、左右と傾きは1歩に1回
            float bobY = Mathf.Sin(bobPhase * 2f) * bobVertical * strength;
            float bobX = Mathf.Sin(bobPhase) * bobHorizontal * strength;
            float roll = Mathf.Sin(bobPhase) * bobRoll * strength;
            float bobPitch = Mathf.Sin(bobPhase * 2f + 0.6f) * 0.25f * strength;

            // ステップ: 素早く傾いてゆっくり戻る。着地衝撃: 減衰する揺れ
            float env = 0f;
            Vector2 dir = Vector2.zero;
            if (stepNow)
            {
                float t = controller.StepElapsed / stepFxDuration;
                env = Mathf.Sin(Mathf.Pow(t, 0.6f) * Mathf.PI);
                dir = controller.StepLocalDirection;
            }
            float shake = screenImpact * screenImpact;
            float shakeX = Mathf.Sin(Time.time * 67f) * 0.05f * shake;
            float shakeY = Mathf.Sin(Time.time * 53f + 1.7f) * 0.07f * shake;
            float shakeRoll = Mathf.Sin(Time.time * 41f) * 3f * shake;
            screenImpact = Mathf.MoveTowards(screenImpact, 0f, dt * 2.5f);

            // 剣の振りによる揺れを合成（振っていなければ0）
            var weapon = KazGame.Weapons.WeaponViewmodel.Instance;
            Vector3 kick = weapon != null ? weapon.ViewKickEuler : Vector3.zero;
            Vector3 push = weapon != null ? weapon.ViewKickOffset : Vector3.zero;

            cameraTransform.localPosition = new Vector3(bobX + shakeX + push.x,
                eyeHeight + bobY + dipOffset + shakeY - stepDip * env + push.y, push.z);
            cameraTransform.localRotation = Quaternion.Euler(pitch + bobPitch + stepPitch * dir.y * env + kick.x, kick.y,
                roll + shakeRoll - stepRoll * dir.x * env + kick.z);

            if (viewCamera == null)
            {
                viewCamera = cameraTransform.GetComponent<Camera>();
                if (viewCamera != null) baseFov = viewCamera.fieldOfView;
            }
            if (viewCamera != null && (env > 0f || fovChanged))
            {
                viewCamera.fieldOfView = baseFov + 16f * env; // ステップ中の視野拡大
                fovChanged = env > 0f;
            }
        }
    }
}
