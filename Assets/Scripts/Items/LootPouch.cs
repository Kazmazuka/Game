using UnityEngine;
using UnityEngine.InputSystem;
using KazGame.Magic;
using PlayerHealth = KazGame.Player.PlayerHealth;

namespace KazGame.Items
{
    /// <summary>コイン、回復ポーション3種（1/2/3キー、共通60秒）、命中時の耐久消費。</summary>
    public class LootPouch : MonoBehaviour
    {
        public static int Coins;
        public static readonly int[] Potions = new int[3];
        static readonly float[] Amount = { 30f, 80f, 100000f };
        static float readyAt, lastWear;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create()
        {
            Coins = 0; readyAt = 0f; lastWear = -1f;
            System.Array.Clear(Potions, 0, 3);
            new GameObject("LootPouch").AddComponent<LootPouch>();
        }

        static int popValue; static float popUntil;
        public static void NotifyCoin(int v) { popValue = Time.time < popUntil ? popValue + v : v; popUntil = Time.time + 1.4f; }

        public static void RollEnemyCoins(Vector3 p)
        {
            if (Random.value < 0.25f) CoinDrop.Spawn(p, Random.Range(1, 6));
        }

        public static void Wear()
        {
            if (Time.time - lastWear < 0.15f) return; // 1振りで複数体に当たっても1消費
            var inv = PlayerInventory.Instance;
            var w = inv != null ? inv.EquippedWeapon : null;
            if (w == null || w.Durability <= 0) return;
            lastWear = Time.time;
            w.Durability--;
        }

        void Update()
        {
            var k = Keyboard.current;
            var hp = PlayerHealth.Instance;
            if (k == null || hp == null || PlayerHealth.IsDead || Time.time < readyAt) return;
            int i = k.digit1Key.wasPressedThisFrame ? 0 : k.digit2Key.wasPressedThisFrame ? 1 : k.digit3Key.wasPressedThisFrame ? 2 : -1;
            if (i < 0 || Potions[i] <= 0 || hp.CurrentHp >= hp.MaxHp) return;
            Potions[i]--;
            hp.Heal(Amount[i]);
            readyAt = Time.time + 60f;
        }

        void OnGUI()
        {
            int u = Mathf.Max(1, Mathf.RoundToInt(Screen.height / 360f));
            float x = Screen.width - 120f * u, y = Screen.height - 24f * u;
            int c = u * 2; // コイン表示は2倍の大きさ（位置は従来のまま）
            PixelGui.Fill(x, y + c, 6f * c, 4f * c, new Color(0.65f, 0.45f, 0.05f));
            PixelGui.Fill(x + c, y, 4f * c, 6f * c, new Color(0.65f, 0.45f, 0.05f));
            PixelGui.Fill(x + c, y + c, 4f * c, 4f * c, new Color(1f, 0.82f, 0.22f));
            PixelGui.Fill(x + 2 * c, y + 2 * c, c, 2f * c, new Color(0.65f, 0.45f, 0.05f));
            string coinText = Coins.ToString();
            PixelGui.Text(coinText, x + 8 * c, y + c, c, Color.white, true);
            if (Time.time < popUntil)
                PixelGui.Text("+" + popValue, x + 8 * c + PixelGui.TextWidth(coinText, c) + 2 * c, y + c, c, new Color(1f, 0.9f, 0.3f, Mathf.Clamp01((popUntil - Time.time) * 2f)), true);
            int wait = Mathf.CeilToInt(readyAt - Time.time);
            string s = "1:" + Potions[0] + "  2:" + Potions[1] + "  3:" + Potions[2] + (wait > 0 ? "  WAIT " + wait : "");
            PixelGui.Text(s, x, y + 14 * u, u, wait > 0 ? Color.gray : Color.white, true);
        }
    }
}
