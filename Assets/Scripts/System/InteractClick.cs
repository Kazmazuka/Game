using UnityEngine;
using UnityEngine.InputSystem;

namespace KazGame.Core
{
    /// <summary>
    /// 右クリック＝インタラクト（拾う／宝箱／鍛冶）のみ。押した瞬間に確定する。
    /// スペルホイールはQ長押しのみで、右クリックでは開かない。
    /// 左クリックは攻撃固定でここでは扱わない。
    /// インタラクタ同士の優先順位（宝箱&gt;ドロップ&gt;鍛冶）は Consume() のフレーム記録で決める。
    /// </summary>
    public static class InteractClick
    {
        private static int consumedFrame = -1;
        private static int tapFrame = -1;

        /// <summary>このフレームに右クリックが押された（インタラクト実行タイミング）。</summary>
        public static bool TapThisFrame { get { return tapFrame == Time.frameCount; } }

        public static bool ConsumedThisFrame { get { return consumedFrame == Time.frameCount; } }

        public static void Consume() { consumedFrame = Time.frameCount; }
        internal static void FireTap() { tapFrame = Time.frameCount; }

        internal static void ResetStatics()
        {
            consumedFrame = -1;
            tapFrame = -1;
        }
    }

    /// <summary>右クリック押下を監視する常駐ルーター（自己生成）。</summary>
    [DefaultExecutionOrder(-1100)]
    public sealed class RightClickRouter : MonoBehaviour
    {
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
            if (mouse == null || Cursor.lockState != CursorLockMode.Locked) return;
            if (mouse.rightButton.wasPressedThisFrame)
            {
                InteractClick.FireTap();
            }
        }
    }
}
