using System.Collections.Generic;
using KazGame.Core;
using UnityEngine;

namespace KazGame.Magic
{
    /// <summary>
    /// 敵に当たった時の共通演出: ダメージ数字（ドット文字で浮き上がる）と
    /// 種類別のヒットエフェクト。近接(Physical)は白〜黄の斬撃スパーク、
    /// 魔法は属性色の大きめバースト＋閃光で区別する。
    /// 敵側の TakeDamage から ShowHit を1回呼ぶだけでよい（自己ブートストラップ）。
    /// </summary>
    public sealed class CombatFx : MonoBehaviour
    {
        private struct Popup
        {
            public Vector3 WorldPos;
            public string Text;
            public Color Color;
            public float Age;
            public float DriftX;
        }

        private const float PopupLife = 0.85f;
        private const int MaxPopups = 40;

        private static CombatFx instance;
        private readonly List<Popup> popups = new List<Popup>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            Ensure();
        }

        private static CombatFx Ensure()
        {
            if (instance == null)
            {
                var go = new GameObject("CombatFx");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<CombatFx>();
            }
            return instance;
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        /// <summary>属性色。ダメージ数字と魔法ヒット演出で共通。</summary>
        public static Color TypeColor(DamageType type)
        {
            switch (type)
            {
                case DamageType.Fire: return new Color(1f, 0.55f, 0.15f);
                case DamageType.Ice: return new Color(0.55f, 0.85f, 1f);
                case DamageType.Lightning: return new Color(1f, 0.95f, 0.35f);
                case DamageType.Wind: return new Color(0.55f, 1f, 0.7f);
                case DamageType.Earth: return new Color(0.85f, 0.65f, 0.4f);
                default: return Color.white;
            }
        }

        /// <summary>
        /// ヒット演出＋ダメージ数字。point は着弾点、direction は攻撃の進行方向。
        /// </summary>
        public static void ShowHit(Vector3 point, float amount, DamageType type, Vector3 direction)
        {
            if (amount <= 0f) return;
            Ensure().AddPopup(point, amount, type);
            SpawnHitFx(point, type, direction);
        }

        private void AddPopup(Vector3 point, float amount, DamageType type)
        {
            if (popups.Count >= MaxPopups) popups.RemoveAt(0);
            popups.Add(new Popup
            {
                WorldPos = point + Vector3.up * 0.35f,
                Text = Mathf.Max(1, Mathf.RoundToInt(amount)).ToString(),
                Color = TypeColor(type),
                Age = 0f,
                DriftX = Random.Range(-0.35f, 0.35f),
            });
        }

        private static void SpawnHitFx(Vector3 point, DamageType type, Vector3 direction)
        {
            Vector3 bias = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.up;
            if (type == DamageType.Physical)
            {
                // 剣が当たった: 白〜黄の細かいスパークが斬撃方向へ散る＋小さい閃光
                var palette = new[]
                {
                    Color.white,
                    new Color(1f, 0.9f, 0.55f),
                    new Color(1f, 0.75f, 0.3f),
                };
                VoxelFx.Burst(point, palette, 10, 4.5f, 0.06f, 0.35f, 6f, FxBlend.Additive, bias);
                VoxelFx.Pulse(point, new Color(1f, 0.95f, 0.8f), 0.55f, 0.12f);
            }
            else
            {
                // 魔法が当たった: 属性色の大きめバースト＋閃光＋点光源
                Color c = TypeColor(type);
                var palette = new[]
                {
                    Color.white,
                    c,
                    new Color(c.r * 0.6f, c.g * 0.6f, c.b * 0.6f),
                };
                VoxelFx.Burst(point, palette, 18, 5.5f, 0.1f, 0.5f, 5f, FxBlend.Additive, bias);
                VoxelFx.Pulse(point, c, 0.95f, 0.18f);
                VoxelFx.Flash(point, c, 4f, 6f, 0.2f);
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            for (int i = popups.Count - 1; i >= 0; i--)
            {
                Popup p = popups[i];
                p.Age += dt;
                if (p.Age >= PopupLife)
                {
                    popups.RemoveAt(i);
                    continue;
                }
                p.WorldPos += new Vector3(p.DriftX, 1.1f, 0f) * dt;
                popups[i] = p;
            }
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || popups.Count == 0) return;
            Camera cam = Camera.main;
            if (cam == null) return;

            int u = PixelGui.Px;
            for (int i = 0; i < popups.Count; i++)
            {
                Popup p = popups[i];
                Vector3 sp = cam.WorldToScreenPoint(p.WorldPos);
                if (sp.z <= 0f) continue;

                float t = p.Age / PopupLife;
                float alpha = t < 0.65f ? 1f : 1f - (t - 0.65f) / 0.35f;
                // 出た直後だけ少し大きく（ポップ）
                int scale = Mathf.Max(2, Mathf.RoundToInt(u * (t < 0.15f ? 1.6f : 1.25f)));
                float w = PixelGui.TextWidth(p.Text, scale);
                float x = sp.x - w * 0.5f;
                float y = Screen.height - sp.y - 5f * scale;
                Color c = p.Color;
                c.a = alpha;
                PixelGui.Text(p.Text, Mathf.Round(x), Mathf.Round(y), scale, c, true);
            }
        }
    }
}
