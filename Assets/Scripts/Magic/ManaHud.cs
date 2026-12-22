using UnityEngine;

namespace KazGame.Magic
{
    /// <summary>
    /// 画面左上のMPバー（HPバーの下）（ドット調、OnGUI）。バーの右にONの魔法アイコンと合計消費を表示する。
    /// MP不足で発動に失敗したときは赤く点滅する。
    /// </summary>
    public sealed class ManaHud : MonoBehaviour
    {
        private const int Segments = 20;       // バーのブロック数
        private const float ManaPerGhostSecond = 0.6f; // ゴースト（減少の残像）の減る速さ（最大MPの割合/秒）

        private float ghost = -1f;
        private float ghostHold;

        private void Update()
        {
            ManaPool mana = ManaPool.Instance;
            if (mana == null)
            {
                return;
            }

            float current = mana.Current;
            if (ghost < 0f || current >= ghost)
            {
                ghost = current;
                ghostHold = 0.35f;
            }
            else if (ghostHold > 0f)
            {
                ghostHold -= Time.unscaledDeltaTime;
            }
            else
            {
                ghost = Mathf.MoveTowards(ghost, current, mana.Max * ManaPerGhostSecond * Time.unscaledDeltaTime);
            }
        }

        private void OnGUI()
        {
            return; // MP表示はCircularHud（円形HUD）へ移行。旧バーは描画しない。
            if (Event.current.type != EventType.Repaint)
            {
                return;
            }

            ManaPool mana = ManaPool.Instance;
            if (mana == null || mana.Max <= 0f)
            {
                return;
            }

            int u = PixelGui.Px;
            float margin = 4f * u;
            float innerW = (1 + Segments * 3) * u;
            float innerH = 6f * u;
            float outerW = innerW + 2f * u;
            float outerH = innerH + 2f * u;
            float x = margin;
            float y = 40f * u; // 左上、HPバー（y=22u・高さ8u）の下にラベル分を空けて配置

            float ratio = Mathf.Clamp01(mana.Current / mana.Max);
            bool flashing = mana.InsufficientFlash > 0f;
            bool blink = flashing && (Mathf.FloorToInt(mana.InsufficientFlash * 16f) % 2 == 0);

            Color border = flashing ? new Color(1f, 0.25f, 0.25f) : new Color(0.03f, 0.04f, 0.1f);
            Color back = blink ? new Color(0.35f, 0.05f, 0.05f) : new Color(0.08f, 0.1f, 0.22f);
            Color main = blink ? new Color(1f, 0.2f, 0.2f) : new Color(0.25f, 0.55f, 1f);
            Color high = blink ? new Color(1f, 0.6f, 0.55f) : new Color(0.6f, 0.82f, 1f);
            Color low = blink ? new Color(0.65f, 0.05f, 0.05f) : new Color(0.1f, 0.28f, 0.7f);
            Color ghostColor = new Color(0.9f, 0.92f, 1f, 0.65f);

            // 上のラベル: "MP" と数値
            Color textColor = flashing && blink ? new Color(1f, 0.45f, 0.4f) : Color.white;
            PixelGui.Text("MP", x, y - 8f * u, u, textColor, true);
            string value = Mathf.CeilToInt(mana.Current) + "/" + Mathf.CeilToInt(mana.Max);
            PixelGui.Text(value, x + outerW - PixelGui.TextWidth(value, u), y - 8f * u, u, textColor, true);

            // 枠と背景
            PixelGui.Fill(x, y, outerW, outerH, border);
            PixelGui.Fill(x + u, y + u, innerW, innerH, back);

            int count = Mathf.CeilToInt(ratio * Segments);
            int ghostCount = Mathf.CeilToInt(Mathf.Clamp01(ghost / mana.Max) * Segments);
            int drawCount = Mathf.Max(count, ghostCount);
            for (int i = 0; i < drawCount; i++)
            {
                float bx = x + u + u + i * 3f * u;
                float by = y + u;
                if (i >= count)
                {
                    PixelGui.Fill(bx, by, 2f * u, innerH, ghostColor);
                    continue;
                }

                PixelGui.Fill(bx, by, 2f * u, innerH, main);
                PixelGui.Fill(bx, by, 2f * u, u, high);
                PixelGui.Fill(bx, by + innerH - u, 2f * u, u, low);
            }

            DrawSelectedSpell(mana, x + outerW + 4f * u, y, u);
        }

        private static void DrawSelectedSpell(ManaPool mana, float x, float y, int u)
        {
            var spells = SpellWheel.EnabledSpells;
            float totalCost = SpellWheel.EnabledTotalCost;
            bool affordable = mana.Has(totalCost);

            if (spells.Count == 0)
            {
                PixelGui.Text("MAGIC OFF", x, y + u, u, new Color(0.6f, 0.6f, 0.65f), true);
                return;
            }

            // ONの魔法アイコンを横に並べる
            for (int i = 0; i < spells.Count; i++)
            {
                SpellDefinition spell = spells[i];
                Color tint = affordable ? spell.Color : new Color(0.55f, 0.55f, 0.6f);
                float ix = x + i * 10f * u;
                PixelGui.Fill(ix, y - u, 9f * u, 9f * u, new Color(0.03f, 0.04f, 0.1f));
                PixelGui.Fill(ix + u, y, 7f * u, 7f * u, new Color(0.1f, 0.12f, 0.22f));
                PixelGui.Sprite(spell.Icon, ix + u, y, u, tint);
            }

            string label = spells.Count == 1
                ? spells[0].EnglishName + " -" + Mathf.RoundToInt(totalCost)
                : "x" + spells.Count + " -" + Mathf.RoundToInt(totalCost);
            Color labelColor = affordable ? Color.white : new Color(0.55f, 0.55f, 0.6f);
            PixelGui.Text(label, x + spells.Count * 10f * u + u, y + u, u, labelColor, true);
        }
    }
}
