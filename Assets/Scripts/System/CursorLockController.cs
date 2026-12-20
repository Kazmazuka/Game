using UnityEngine;

namespace KazGame.Core
{
    /// <summary>
    /// カーソルロック管理。画面クリックでロック、Escで解除。
    /// </summary>
    public class CursorLockController : MonoBehaviour
    {
        public bool lockOnStart = true;
        public KeyCode unlockKey = KeyCode.Escape;

        public static bool IsLocked
        {
            get { return Cursor.lockState == CursorLockMode.Locked; }
        }

        public static void Lock()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        public static void Unlock()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void Start()
        {
            if (lockOnStart)
            {
                Lock();
            }
        }

        private void Update()
        {
            if (Input.GetKeyDown(unlockKey))
            {
                Unlock();
            }
            else if (!IsLocked && Input.GetMouseButtonDown(0))
            {
                Lock();
            }
        }

        private void OnDestroy()
        {
            Unlock();
        }
    }
}
