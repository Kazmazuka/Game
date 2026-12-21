using KazGame.Core;
using KazGame.Food;
using KazGame.Forge;
using KazGame.GameLoop;
using KazGame.Magic;
using KazGame.UI;
using UnityEngine;

namespace KazGame.Player
{
    /// <summary>ステップ中のドット調スピードライン（IMGUIオーバーレイ、追加パッケージ不要）。</summary>
    public sealed class StepSpeedLines : MonoBehaviour
    {
        const float FadeTime = 0.14f;
        const float MaxAlpha = 0.34f;   // 強すぎる場合はここを下げる
        const int Count = 34;

        PlayerController player;
        float nextFind;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoCreate()
        {
            if (FindAnyObjectByType<StepSpeedLines>() != null) return;
            GameObject go = new GameObject("[StepSpeedLines]");
            DontDestroyOnLoad(go);
            go.AddComponent<StepSpeedLines>();
        }

        void Update()
        {
            if (player == null && Time.unscaledTime >= nextFind)
            {
                nextFind = Time.unscaledTime + 1f;
                player = FindAnyObjectByType<PlayerController>();
            }
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || player == null) return;
            float t = player.StepElapsed;
            float duration = player.stepDuration;
            if (t >= duration + FadeTime) return;
            if (Cursor.lockState != CursorLockMode.Locked || InventoryUI.IsOpen || SpellWheel.IsOpen
                || ForgeUI.IsOpen || FoodCraftPanel.IsOpen || DungeonSelectMenu.IsOpen) return;

            float fade = t < duration ? Mathf.Clamp01(t / 0.03f) : 1f - (t - duration) / FadeTime;
            Vector2 dir = player.StepLocalDirection;
            GUI.depth = 100; // 他のUIより奥
            float w = Screen.width, h = Screen.height;
            float px = Mathf.Max(2f, Mathf.Round(h / 270f));
            // 消失点を移動方向へ寄せる。後退時は線が中心へ流れる
            Vector2 focus = new Vector2(w * 0.5f + dir.x * w * 0.3f, h * 0.5f);
            float flow = dir.y < -0.5f ? -1f : 1f;
            float reach = Mathf.Sqrt(w * w + h * h) * 0.5f;

            for (int i = 0; i < Count; i++)
            {
                float angle = (i + Hash(i)) / Count * Mathf.PI * 2f;
                Vector2 v = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                // 横ステップは線を水平寄りにする
                v.y *= 1f - 0.75f * Mathf.Abs(dir.x);
                v.Normalize();
                float phase = Mathf.Repeat(Hash(i + 71) + flow * Time.unscaledTime * 3.5f, 1f);
                float start = reach * (0.62f + 0.35f * phase);
                float length = reach * (0.12f + 0.14f * Hash(i + 13));
                Color c = new Color(0.9f, 0.95f, 1f, MaxAlpha * fade * (0.5f + 0.5f * Hash(i + 29)));
                int blocks = Mathf.CeilToInt(length / (px * 2f));
                for (int b = 0; b < blocks; b++)
                {
                    Vector2 p = focus + v * (start + b * px * 2f);
                    if (p.x < 0f || p.y < 0f || p.x > w || p.y > h) continue;
                    // 画面中央は常に空けておく
                    if (Mathf.Abs(p.x - w * 0.5f) < w * 0.18f && Mathf.Abs(p.y - h * 0.5f) < h * 0.2f) continue;
                    PixelGui.Fill(Mathf.Floor(p.x / px) * px, Mathf.Floor(p.y / px) * px, px * 2f, px, c);
                }
            }
        }

        static float Hash(int n)
        {
            return Mathf.Repeat(Mathf.Sin(n * 12.9898f) * 43758.547f, 1f);
        }
    }
}
