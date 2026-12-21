using UnityEngine;
using UnityEngine.InputSystem;

namespace KazGame.Core
{
    /// <summary>
    /// 右クリックの振り分け。短いタップ（離した瞬間に確定）＝インタラクト（拾う／宝箱／鍛冶）、
    /// 長押し or ドラッグ＝スペルホイール。左クリックは攻撃固定でここでは扱わない。
    /// インタラクタ同士の優先順位（宝箱&gt;ドロップ&gt;鍛冶）は Consume() のフレーム記録で決める。
    /// </summary>
    public static class InteractClick
    {
        public const float TapMaxSeconds = 0.22f;
        public const float DragThresholdPixels = 40f;

        private static int consumedFrame = -1;
        private static int tapFrame = -1;

        /// <summary>このフレームに右タップが確定した（インタラクト実行タイミング）。</summary>
        public static bool TapThisFrame { get { return tapFrame == Time.frameCount; } }

        /// <summary>右長押し/ドラッグでホイールを開くべき状態。</summary>
        public static bool WheelHold { get; internal set; }

        public static bool ConsumedThisFrame { get { return consumedFrame == Time.frameCount; } }

        public static void Consume() { consumedFrame = Time.frameCount; }
        internal static void FireTap() { tapFrame = Time.frameCount; }

        internal static void ResetStatics()
        {
            consumedFrame = -1;
            tapFrame = -1;
            WheelHold = false;
        }
    }

    /// <summary>右ボタンの押下時間とドラッグ量を監視する常駐ルーター（自己生成）。</summary>
    [DefaultExecutionOrder(-1100)]
    public sealed class RightClickRouter : MonoBehaviour
    {
        private float pressTime = -1f;
        private float dragPixels;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { InteractClick.ResetStatics(); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (FindAnyObjectByType<RightClickRouter>() != null) return;
            GameObject go = new GameObject("RightClickRouter");
            DontDestroyOnLoad(go);
            go.AddComponent<RightClickRouter>();
        }

        private void Update()
        {
            Mouse mouse = Mouse.current;
            bool locked = Cursor.lockState == CursorLockMode.Locked;
            if (mouse == null || !locked)
            {
                pressTime = -1f;
                dragPixels = 0f;
                InteractClick.WheelHold = false;
                return;
            }

            if (mouse.rightButton.wasPressedThisFrame)
            {
                pressTime = Time.unscaledTime;
                dragPixels = 0f;
                InteractClick.WheelHold = false;
            }

            if (pressTime >= 0f && mouse.rightButton.isPressed)
            {
                dragPixels += mouse.delta.ReadValue().magnitude;
                if (Time.unscaledTime - pressTime >= InteractClick.TapMaxSeconds
                    || dragPixels >= InteractClick.DragThresholdPixels)
                {
                    InteractClick.WheelHold = true;
                }
            }

            if (mouse.rightButton.wasReleasedThisFrame && pressTime >= 0f)
            {
                bool tap = !InteractClick.WheelHold
                    && Time.unscaledTime - pressTime < InteractClick.TapMaxSeconds
                    && dragPixels < InteractClick.DragThresholdPixels;
                pressTime = -1f;
                dragPixels = 0f;
                InteractClick.WheelHold = false;
                if (tap) InteractClick.FireTap();
            }
        }
    }
}
