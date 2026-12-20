using UnityEngine;
using UnityEngine.InputSystem;

namespace KazGame.Core
{
    /// <summary>
    /// カーソルロック管理。画面クリックでロック、Escで解除。
    /// </summary>
    public class CursorLockController : MonoBehaviour
    {
        public bool lockOnStart = true;
        public KeyCode unlockKey = KeyCode.Escape;

        private KeyCode resolvedUnlockKeyCode = KeyCode.None;
        private Key resolvedUnlockKey = Key.None;
        private bool unlockKeyValid;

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
            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;

            if (keyboard != null && WasUnlockKeyPressed(keyboard))
            {
                Unlock();
            }
            else if (!IsLocked && mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                Lock();
            }
        }

        // unlockKey (KeyCode) を新Input Systemの Key に名前一致で変換する。変更時のみ再解決。
        private bool WasUnlockKeyPressed(Keyboard keyboard)
        {
            if (resolvedUnlockKeyCode != unlockKey)
            {
                resolvedUnlockKeyCode = unlockKey;
                Key parsed;
                unlockKeyValid = System.Enum.TryParse(unlockKey.ToString(), out parsed)
                    && parsed != Key.None
                    && System.Enum.IsDefined(typeof(Key), parsed);
                resolvedUnlockKey = unlockKeyValid ? parsed : Key.None;
            }

            return unlockKeyValid && keyboard[resolvedUnlockKey].wasPressedThisFrame;
        }

        private void OnDestroy()
        {
            Unlock();
        }
    }
}
