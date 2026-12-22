using UnityEngine;
using UnityEngine.InputSystem;

namespace KazGame.Player
{
    /// <summary>
    /// CharacterController を使った FPS 移動（WASD / ジャンプ / 重力）。ダッシュ操作は無し。
    /// 原点（pivot）は足元。カメラの回転は PlayerLook 側が担当する。
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Speed")]
        [Min(0f)] public float walkSpeed = 5.8f;
        [Tooltip("地上での加減速 (m/s^2)")]
        [Min(0f)] public float groundAcceleration = 60f;
        [Tooltip("空中での加減速 (m/s^2)。小さいほど空中で曲がりにくい")]
        [Min(0f)] public float airAcceleration = 15f;

        [Header("Jump / Gravity")]
        [Tooltip("ジャンプで到達する高さ (m)")]
        [Min(0f)] public float jumpHeight = 1.2f;
        [Tooltip("重力加速度 (m/s^2、正の値)")]
        [Min(0f)] public float gravity = 20f;
        [Min(0f)] public float maxFallSpeed = 50f;
        [Tooltip("足場から離れた直後でもジャンプできる猶予 (秒)")]
        [Min(0f)] public float coyoteTime = 0.1f;
        [Tooltip("着地直前のジャンプ入力を受け付ける猶予 (秒)")]
        [Min(0f)] public float jumpBufferTime = 0.1f;
        [Tooltip("接地中に地面へ押し付ける速度 (m/s)。接地判定の安定用")]
        [Min(0f)] public float groundStickSpeed = 2f;

        [Header("Step (Shift)")]
        [Min(0f)] public float stepDistance = 3f;
        [Min(0.05f)] public float stepDuration = 0.18f;
        [Min(0f)] public float stepCooldown = 0.65f;

        [Header("Plunge (落下突き)")]
        [Tooltip("落下前に空中で溜める秒数")]
        [Min(0f)] public float plungeHang = 0.12f;
        [Min(0f)] public float plungeHopSpeed = 2f;
        [Min(1f)] public float plungeFallSpeed = 24f;
        [Tooltip("着地後に動けない秒数")]
        [Min(0f)] public float plungeLandingLock = 0.6f;

        [Header("Input")]
        [Tooltip("ONの間は、カーソルがロックされているときだけ操作を受け付ける")]
        public bool requireCursorLock = true;

        [Header("Capsule (CharacterController)")]
        [Min(0.5f)] public float height = 1.8f;
        [Min(0.1f)] public float radius = 0.48f;
        [Min(0f)] public float stepOffset = 0.3f;
        [Range(0f, 89f)] public float slopeLimit = 45f;
        [Min(0.0001f)] public float skinWidth = 0.03f;

        [Header("Safety")]
        [Tooltip("このY座標より下に落ちたらスポーン位置へ戻す")]
        public float respawnBelowY = -20f;

        private CharacterController controller;
        private Vector3 horizontalVelocity;
        private float verticalVelocity;
        private float coyoteTimer;
        private float jumpBufferTimer;
        // --- デバッグ入力上書き（Museブリッジのdebug_action用） ---
        /// <summary>デバッグ移動入力 (x:左右, y:前後)。DebugMoveUntil まで有効。</summary>
        public static Vector2 DebugMoveInput;
        /// <summary>デバッグ移動の終了時刻（Time.unscaledTime基準）。</summary>
        public static float DebugMoveUntil;
        /// <summary>trueにすると次のUpdateでジャンプ入力として消費される。</summary>
        public static bool DebugJumpQueued;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetDebugInput()
        {
            DebugMoveInput = Vector2.zero;
            DebugMoveUntil = 0f;
            DebugJumpQueued = false;
        }

        private bool stepping;
        private float stepTime;
        private float stepCooldownTimer;
        private Vector3 stepDirection;
        private float plungeTimer;
        private float lockTimer;

        /// <summary>直近のステップ開始からの秒数（カメラ演出用）。</summary>
        public float StepElapsed { get; private set; } = 999f;
        /// <summary>直近のステップ方向（x:右, y:前）。</summary>
        public Vector2 StepLocalDirection { get; private set; }
        /// <summary>ステップ移動の最中。</summary>
        public bool IsStepping { get { return stepping; } }
        public bool IsPlunging { get; private set; }
        /// <summary>直近の落下突きが着地で終わったら true。</summary>
        public bool PlungeLanded { get; private set; }
        public bool IsActionLocked { get { return lockTimer > 0f; } }
        public bool IsAirborne
        {
            get { return controller != null && !controller.isGrounded && coyoteTimer <= 0f; }
        }

        public void BeginPlunge()
        {
            IsPlunging = true;
            PlungeLanded = false;
            plungeTimer = 0f;
            stepping = false;
            jumpBufferTimer = 0f;
        }

        public void CancelActions()
        {
            IsPlunging = false;
            stepping = false;
            lockTimer = 0f;
        }

        private Vector3 spawnPosition;
        private Quaternion spawnRotation;

        public bool IsGrounded
        {
            get { return controller != null && controller.isGrounded; }
        }

        public bool IsDashing { get { return false; } }

        /// <summary>水平方向の現在速度 (m/s)。画面揺れ等の演出用。</summary>
        public float HorizontalSpeed
        {
            get { return new Vector2(horizontalVelocity.x, horizontalVelocity.z).magnitude; }
        }

        public Vector3 Velocity
        {
            get { return horizontalVelocity + Vector3.up * verticalVelocity; }
        }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            ApplyCapsule();
        }

        private void Start()
        {
            spawnPosition = transform.position;
            spawnRotation = transform.rotation;
        }

        /// <summary>Inspectorで変更したカプセル設定を CharacterController に反映する。</summary>
        public void ApplyCapsule()
        {
            if (controller == null)
            {
                controller = GetComponent<CharacterController>();
            }

            controller.height = height;
            controller.radius = radius;
            controller.center = new Vector3(0f, height * 0.5f, 0f);
            controller.stepOffset = stepOffset;
            controller.slopeLimit = slopeLimit;
            controller.skinWidth = skinWidth;
            controller.minMoveDistance = 0f;
        }

        /// <summary>CharacterController を一度無効化して安全に位置を移す。</summary>
        public void Teleport(Vector3 position, Quaternion rotation)
        {
            controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            controller.enabled = true;
            horizontalVelocity = Vector3.zero;
            verticalVelocity = 0f;
            CancelActions();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            bool canControl = !requireCursorLock || Cursor.lockState == CursorLockMode.Locked;

            jumpBufferTimer = Mathf.Max(0f, jumpBufferTimer - dt);

            Vector2 moveInput = Vector2.zero;
            Keyboard keyboard = Keyboard.current;
            if (canControl && keyboard != null)
            {
                float moveX = 0f;
                float moveY = 0f;
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) { moveX += 1f; }
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) { moveX -= 1f; }
                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) { moveY += 1f; }
                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) { moveY -= 1f; }
                moveInput = Vector2.ClampMagnitude(new Vector2(moveX, moveY), 1f);
                if (keyboard.spaceKey.wasPressedThisFrame)
                {
                    jumpBufferTimer = jumpBufferTime;
                }
            }

            // デバッグ入力上書き（カーソルロック状態によらず効く）
            if (Time.unscaledTime < DebugMoveUntil)
            {
                moveInput = Vector2.ClampMagnitude(DebugMoveInput, 1f);
            }
            if (DebugJumpQueued)
            {
                DebugJumpQueued = false;
                jumpBufferTimer = jumpBufferTime;
            }

            // --- 接地判定 ---
            bool grounded = controller.isGrounded;
            if (grounded)
            {
                coyoteTimer = coyoteTime;
                if (verticalVelocity < 0f)
                {
                    verticalVelocity = -groundStickSpeed;
                }
            }
            else
            {
                coyoteTimer -= dt;
            }

            lockTimer = Mathf.Max(0f, lockTimer - dt);
            stepCooldownTimer = Mathf.Max(0f, stepCooldownTimer - dt);
            StepElapsed += dt;
            if (PlayerHealth.IsDead) CancelActions();
            if (lockTimer > 0f || IsPlunging)
            {
                moveInput = Vector2.zero;
                jumpBufferTimer = 0f;
            }

            // --- ステップ（移動中に Shift） ---
            if (canControl && keyboard != null && !stepping && !IsPlunging && lockTimer <= 0f
                && stepCooldownTimer <= 0f && (grounded || coyoteTimer > 0f) && moveInput.sqrMagnitude > 0.01f
                && (keyboard.leftShiftKey.wasPressedThisFrame || keyboard.rightShiftKey.wasPressedThisFrame))
            {
                Vector2 local = moveInput.normalized;
                stepping = true;
                stepTime = 0f;
                stepCooldownTimer = stepCooldown;
                stepDirection = transform.right * local.x + transform.forward * local.y;
                StepLocalDirection = local;
                StepElapsed = 0f;
            }

            // --- ジャンプ ---
            bool canJump = grounded || coyoteTimer > 0f;
            if (jumpBufferTimer > 0f && canJump)
            {
                verticalVelocity = Mathf.Sqrt(2f * gravity * jumpHeight);
                jumpBufferTimer = 0f;
                coyoteTimer = 0f;
                if (stepping)
                {
                    // ステップの速度を空中へ持ち越さない
                    stepping = false;
                    horizontalVelocity = stepDirection * walkSpeed;
                }
            }

            // --- 水平移動 ---
            Vector3 wishDirection = transform.right * moveInput.x + transform.forward * moveInput.y;
            float targetSpeed = walkSpeed * KazGame.Items.Weight.Speed * KazGame.Blessing.BlessingBuffs.SpeedMultiplier;
            float acceleration = grounded ? groundAcceleration : airAcceleration;
            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, wishDirection * targetSpeed, acceleration * dt);

            if (stepping && dt > 0f)
            {
                float from = Mathf.Clamp01(stepTime / stepDuration);
                stepTime += dt;
                float to = Mathf.Clamp01(stepTime / stepDuration);
                // 出だしが速く、終わりに減速する（合計がちょうど stepDistance）
                float moved = stepDistance * KazGame.Items.Weight.Step * ((to - 0.2f * to * to * to) - (from - 0.2f * from * from * from)) / 0.8f;
                horizontalVelocity = stepDirection * (moved / dt);
            }

            // --- 重力 / 落下突き ---
            if (IsPlunging)
            {
                plungeTimer += dt;
                horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, Vector3.zero, 40f * dt);
                verticalVelocity = plungeTimer < plungeHang
                    ? plungeHopSpeed * (1f - plungeTimer / plungeHang)
                    : -plungeFallSpeed;
            }
            else
            {
                verticalVelocity = Mathf.Max(verticalVelocity - gravity * dt, -maxFallSpeed);
            }

            CollisionFlags flags = controller.Move((horizontalVelocity + Vector3.up * verticalVelocity) * dt);
            if ((flags & CollisionFlags.Above) != 0 && verticalVelocity > 0f)
            {
                verticalVelocity = 0f;
            }

            if (stepping && stepTime >= stepDuration)
            {
                stepping = false;
                horizontalVelocity = stepDirection * walkSpeed;
            }

            if (IsPlunging)
            {
                if (plungeTimer >= plungeHang && (flags & CollisionFlags.Below) != 0)
                {
                    IsPlunging = false;
                    PlungeLanded = true;
                    lockTimer = plungeLandingLock;
                    horizontalVelocity = Vector3.zero;
                    verticalVelocity = -groundStickSpeed;
                }
                else if (plungeTimer > 3f)
                {
                    IsPlunging = false;
                }
            }

            if (transform.position.y < respawnBelowY)
            {
                Teleport(spawnPosition, spawnRotation);
            }
        }
    }
}
