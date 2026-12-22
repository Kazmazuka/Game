using UnityEngine;

namespace KazGame.Items
{
    /// <summary>槍の固有値（重量と手持ち表示）。近接性能は WeaponClasses.Spear。</summary>
    public static class SpearSpec
    {
        public const string IconKind = "spear";
        public const float Weight = 4f;

        // 手持ち表示: 剣の姿勢(SwordMeshのTransform)はそのまま、メッシュの大きさと握る位置だけ変える
        public const float ViewScale = 1.25f;
        public static readonly Vector2 ViewPivot = new Vector2(0.2f, 0.2f);
    }
}
