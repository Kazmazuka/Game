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

            // --- ジャンプ ---
            bool canJump = grounded || coyoteTimer > 0f;
            if (jumpBufferTimer > 0f && canJump)
            {
                verticalVelocity = Mathf.Sqrt(2f * gravity * jumpHeight);
                jumpBufferTimer = 0f;
                coyoteTimer = 0f;
            }

            // --- 水平移動 ---
            Vector3 wishDirection = transform.right * moveInput.x + transform.forward * moveInput.y;
            float targetSpeed = walkSpeed;
            float acceleration = grounded ? groundAcceleration : airAcceleration;
            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, wishDirection * targetSpeed, acceleration * dt);

            // --- 重力 ---
            verticalVelocity = Mathf.Max(verticalVelocity - gravity * dt, -maxFallSpeed);

            CollisionFlags flags = controller.Move((horizontalVelocity + Vector3.up * verticalVelocity) * dt);
            if ((flags & CollisionFlags.Above) != 0 && verticalVelocity > 0f)
            {
                verticalVelocity = 0f;
            }

            if (transform.position.y < respawnBelowY)
            {
                Teleport(spawnPosition, spawnRotation);
            }
        }
    }
}
