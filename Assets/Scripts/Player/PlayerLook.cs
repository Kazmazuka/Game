using UnityEngine;
using UnityEngine.InputSystem;

namespace KazGame.Player
{
    /// <summary>
    /// マウス視点。左右(yaw)はこのGameObject自身、上下(pitch)は cameraTransform を回す。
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

        // 旧 Input Manager の Mouse X/Y（sensitivity 0.1）と同等の感覚にするための係数。
        private const float MouseDeltaScale = 0.1f;

        private float pitch;

        private void Start()
        {
            if (cameraTransform != null)
            {
                cameraTransform.localPosition = new Vector3(0f, eyeHeight, 0f);
                cameraTransform.localRotation = Quaternion.identity;
            }
        }

        private void Update()
        {
            if (cameraTransform == null)
            {
                return;
            }

            if (requireCursorLock && Cursor.lockState != CursorLockMode.Locked)
            {
                return;
            }

            Mouse mouse = Mouse.current;
            if (mouse == null)
            {
                return;
            }

            Vector2 delta = mouse.delta.ReadValue();
            float mouseX = delta.x * MouseDeltaScale * sensitivity;
            float mouseY = delta.y * MouseDeltaScale * sensitivity;

            transform.Rotate(0f, mouseX, 0f, Space.Self);

            pitch += invertY ? mouseY : -mouseY;
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
            cameraTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }
    }
}
