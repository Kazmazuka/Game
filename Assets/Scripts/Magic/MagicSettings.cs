using UnityEngine;

namespace KazGame.Magic
{
    /// <summary>
    /// 魔法システム全体の調整値。シーン編集なしで動かすため、Inspector ではなくここを直接編集する。
    /// 魔法ごとの数値（消費MP・ダメージ・速度）は SpellDefinition.cs の SpellLibrary を編集。
    /// </summary>
    public static class MagicSettings
    {
        // ---- MP ----
        public static float MaxMana = 100f;

        // ---- スペルホイール ----
        public static bool WheelUseQKey = true;
        public static bool WheelUseRightMouse = false; // 右クリックではホイールを開かない（Q長押しのみ）
        /// <summary>押してからホイールが表示されるまでの秒数。これより短い押下は「キャンセル扱い」。</summary>
        public static float WheelHoldDelay = 0.12f;
        /// <summary>仮想ポインタの最大半径（マウス移動量の累積、px）。</summary>
        public static float WheelPointerRadius = 120f;
        /// <summary>この距離未満は「選択なし（現在の魔法のまま）」。</summary>
        public static float WheelDeadZone = 35f;
        public static float WheelSensitivity = 1f;

        // ---- 発動 ----
        /// <summary>剣を振り始めてから魔法を撃つまでの遅延（秒）。0 で同時。</summary>
        public static float CastDelay = 0f;
        public static float AimMaxDistance = 100f;
        /// <summary>弾・雷の発射口（カメラのローカル座標。右下手前）。</summary>
        public static Vector3 MuzzleOffset = new Vector3(0.2f, -0.14f, 0.5f);

        // ---- UI ----
        /// <summary>画面高さをこの値で割った整数が「1ドット」の大きさ（px）。小さくするとUIが大きくなる。</summary>
        public static float UiPixelBase = 270f;
        /// <summary>ホイール中央に日本語の魔法名も出す（OSフォールバックで文字化けする場合は false）。</summary>
        public static bool ShowJapaneseNames = true;

        // ---- デバッグ ----
        /// <summary>F9: 練習用ダミーを前方に出す / F10: MP全回復。</summary>
        public static bool DebugKeys = true;
    }
}
