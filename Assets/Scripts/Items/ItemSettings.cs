using UnityEngine;

namespace KazGame.Items
{
    /// <summary>
    /// ドロップ/インベントリ全体の調整値。Inspector ではなくここを直接編集する（MagicSettings と同じ流儀）。
    /// </summary>
    public static class ItemSettings
    {
        // ---- ドロップ ----
        /// <summary>武器になる確率（残りは素材）。</summary>
        public static float WeaponDropChance = 0.45f;
        /// <summary>2個目もドロップする確率（1個目は必ず出る）。</summary>
        public static float ExtraDropChance = 0.25f;
        /// <summary>1ドットの一辺 (m)。16x16アイコンなら 16 * この値 の大きさになる。</summary>
        public static float PixelSize = 0.03f;
        /// <summary>メッシュの厚み (m)。</summary>
        public static float Thickness = 0.07f;
        /// <summary>床から浮遊の中心までの高さ (m)。</summary>
        public static float HoverHeight = 0.6f;
        public static float BobAmplitude = 0.08f;
        public static float BobSpeed = 2.2f;
        /// <summary>回転速度 (度/秒)。</summary>
        public static float SpinSpeed = 55f;

        // ---- 拾う ----
        /// <summary>照準レイの長さ (m)。</summary>
        public static float PickupDistance = 3f;
        /// <summary>照準レイの太さ (m)。大きいほど当てやすい。</summary>
        public static float AimRadius = 0.15f;
        /// <summary>この距離以内のドロップ品に常時ラベル（名前＋★）を出す (m)。</summary>
        public static float LabelRange = 9f;

        // ---- インベントリ ----
        public static int InventoryCapacity = 40;
        /// <summary>true にすると、インベントリを開いている間ゲーム時間を止める。</summary>
        public static bool PauseWhileInventoryOpen = false;

        // ---- 表示 ----
        /// <summary>false にすると名前・UI文言が英語になる（日本語フォントが出ない環境用）。</summary>
        public static bool UseJapanese = true;

        public static string T(string ja, string en)
        {
            return UseJapanese ? ja : en;
        }
    }
}
