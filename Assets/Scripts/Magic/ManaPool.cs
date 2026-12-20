using UnityEngine;

namespace KazGame.Magic
{
    /// <summary>
    /// プレイヤー共有のMP。自然回復なし（将来の食事システムが Restore を呼ぶ想定）。
    /// MagicBootstrap が自動生成する。ManaPool.Instance からどこでも参照できる。
    /// </summary>
    public sealed class ManaPool : MonoBehaviour
    {
        private const float FlashDuration = 0.6f;

        public static ManaPool Instance { get; private set; }

        public float Max { get; private set; }
        public float Current { get; private set; }

        /// <summary>MP不足でバーを赤く点滅させる残り秒数。</summary>
        public float InsufficientFlash { get; private set; }

        /// <summary>(現在値, 最大値)。値が変わるたびに呼ばれる。</summary>
        public event System.Action<float, float> Changed;

        internal static void ResetStatics()
        {
            Instance = null;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            Max = Mathf.Max(1f, MagicSettings.MaxMana);
            Current = Max;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            if (InsufficientFlash > 0f)
            {
                InsufficientFlash = Mathf.Max(0f, InsufficientFlash - Time.unscaledDeltaTime);
            }
        }

        public bool Has(float cost)
        {
            return Current + 0.0001f >= cost;
        }

        /// <summary>足りていれば消費して true。足りなければ何もせず false。</summary>
        public bool TrySpend(float cost)
        {
            if (cost <= 0f)
            {
                return true;
            }

            if (!Has(cost))
            {
                return false;
            }

            Current = Mathf.Max(0f, Current - cost);
            RaiseChanged();
            return true;
        }

        /// <summary>回復（将来の食事システム用）。</summary>
        public void Restore(float amount)
        {
            if (amount <= 0f)
            {
                return;
            }

            float next = Mathf.Min(Max, Current + amount);
            if (!Mathf.Approximately(next, Current))
            {
                Current = next;
                RaiseChanged();
            }
        }

        public void Refill()
        {
            Restore(Max - Current);
        }

        public void SetMax(float newMax, bool fill)
        {
            Max = Mathf.Max(1f, newMax);
            Current = fill ? Max : Mathf.Min(Current, Max);
            RaiseChanged();
        }

        /// <summary>MP不足フィードバック（HUDの赤点滅）を開始する。</summary>
        public void NotifyInsufficient()
        {
            InsufficientFlash = FlashDuration;
        }

        private void RaiseChanged()
        {
            if (Changed != null)
            {
                Changed(Current, Max);
            }
        }
    }
}
