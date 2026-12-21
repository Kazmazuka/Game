using UnityEngine;

namespace KazGame.Core
{
    /// <summary>ダメージの種類。将来の耐性・弱点計算用。</summary>
    public enum DamageType
    {
        Physical,
        Fire,
        Ice,
        Lightning,
        Wind,
        Earth
    }

    /// <summary>1回のダメージ情報。</summary>
    public struct DamageInfo
    {
        public float Amount;
        public DamageType Type;
        /// <summary>着弾点（ワールド座標）。</summary>
        public Vector3 Point;
        /// <summary>攻撃が進んでいた方向（正規化済み）。ノックバック用。</summary>
        public Vector3 Direction;
        /// <summary>攻撃元（プレイヤー等）。null の場合あり。</summary>
        public GameObject Source;

        public DamageInfo(float amount, DamageType type, Vector3 point, Vector3 direction, GameObject source)
        {
            Amount = amount;
            Type = type;
            Point = point;
            Direction = direction;
            Source = source;
        }
    }

    /// <summary>
    /// ダメージを受けられるもの（将来の敵など）が実装する。
    /// 魔法の弾は、当たったコライダーの親方向から IDamageable を探して TakeDamage を呼ぶ。
    /// </summary>
    public interface IDamageable
    {
        void TakeDamage(DamageInfo info);
    }
}
