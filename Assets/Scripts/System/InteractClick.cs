using UnityEngine;

namespace KazGame.Core
{
    /// <summary>
    /// 左クリック＝インタラクト。拾う／宝箱／鍛冶がクリックを使ったフレームを記録し、
    /// WeaponViewmodel が同じクリックで振らないようにする共有ゲート。
    /// インタラクタ側は DefaultExecutionOrder で振りより先に Update する。
    /// </summary>
    public static class InteractClick
    {
        private static int consumedFrame = -1;

        public static bool ConsumedThisFrame
        {
            get { return consumedFrame == Time.frameCount; }
        }

        public static void Consume()
        {
            consumedFrame = Time.frameCount;
        }
    }
}
