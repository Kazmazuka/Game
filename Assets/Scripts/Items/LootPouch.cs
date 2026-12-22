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
            PixelGui.Fill(x, y, 5f * u, 5f * u, new Color(1f, 0.8f, 0.2f));
            PixelGui.Fill(x + 2 * u, y + u, u, 3f * u, new Color(0.65f, 0.45f, 0.05f));
            PixelGui.Text("COIN " + Coins, x + 8 * u, y, u, Color.white, true);
            int wait = Mathf.CeilToInt(readyAt - Time.time);
            string s = "1:" + Potions[0] + "  2:" + Potions[1] + "  3:" + Potions[2] + (wait > 0 ? "  WAIT " + wait : "");
            PixelGui.Text(s, x, y + 10 * u, u, wait > 0 ? Color.gray : Color.white, true);
        }
    }
}
