using UnityEngine;
using KazGame.Items;
using KazGame.Magic;
using KazGame.Player;

namespace KazGame.UI
{
    /// <summary>
    /// 円形HP/MP一体HUD（左上、116x103ドット、整数倍相当で拡大）。
    /// 外側赤HPリング／内側青MPリング、空きと円下部90度は黒、中央にHP/MP数値（同サイズ）、
    /// 右に魔法ON/OFF縦列（5枠16x16）、下に重量バー。旧HPバー・MPバーの置換。
    /// </summary>
    public sealed class CircularHud : MonoBehaviour
    {
        const int W = 116, H = 103;
        const float Cx = 45f, Cy = 45f;          // 円中心（真円）
        const float Sweep = 270f;                // ゲージ範囲（下90度は黒）
        const float StartDeg = 225f;             // 上から時計回りで左下開始

        Texture2D tex;
        int lastKey = int.MinValue;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create()
        {
            if (FindAnyObjectByType<CircularHud>() == null)
                DontDestroyOnLoad(new GameObject("CircularHud").AddComponent<CircularHud>().gameObject);
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            var hp = PlayerHealth.Instance;
            var mana = ManaPool.Instance;
            if (hp == null || mana == null) return;

            float hpFrac = hp.MaxHp > 0f ? Mathf.Clamp01(hp.CurrentHp / hp.MaxHp) : 0f;
            float mpFrac = mana.Max > 0f ? Mathf.Clamp01(mana.Current / mana.Max) : 0f;
            float weight = Weight.TotalWeight;
            float wFrac = Mathf.Clamp01(weight / Weight.MaxWeight);
            bool blink = mana.InsufficientFlash > 0f && (Mathf.FloorToInt(mana.InsufficientFlash * 16f) % 2 == 0);

            int key = Mathf.RoundToInt(hpFrac * 270f) * 1000000 + Mathf.RoundToInt(mpFrac * 270f) * 1000
                    + Mathf.RoundToInt(wFrac * 70f) + (blink ? 100000000 : 0);
            if (tex == null || key != lastKey)
            {
                lastKey = key;
                BuildTexture(hpFrac, mpFrac, wFrac, blink);
            }

            float scale = Mathf.Max(1.5f, Screen.height / 720f * 1.5f); // ホットバーと同倍率
            float ox = 8f * scale, oy = 8f * scale;
            GUI.DrawTexture(new Rect(ox, oy, W * scale, H * scale), tex);

            int ts = Mathf.Max(1, Mathf.RoundToInt(scale)); // 文字ドット倍率（HP/MP同サイズ）
            // 中央: HP / 数値 / MP / 数値
            CenterText("HP", ox, oy, 30f, scale, ts, new Color(1f, 0.35f, 0.3f));
            CenterText(Mathf.CeilToInt(hp.CurrentHp) + "/" + Mathf.CeilToInt(hp.MaxHp), ox, oy, 37f, scale, ts, Color.white);
            CenterText("MP", ox, oy, 47f, scale, ts, blink ? new Color(1f, 0.45f, 0.4f) : new Color(0.45f, 0.7f, 1f));
            CenterText(Mathf.CeilToInt(mana.Current) + "/" + Mathf.CeilToInt(mana.Max), ox, oy, 54f, scale, ts,
                blink ? new Color(1f, 0.45f, 0.4f) : Color.white);

            DrawSpellColumn(ox, oy, scale, ts);

            // 重量数値（バー右端）
            string wtxt = Mathf.RoundToInt(weight) + "/" + Mathf.RoundToInt(Weight.MaxWeight);
            PixelGui.Text(wtxt, ox + (92f - PixelGui.TextWidth(wtxt, ts) / scale - 2f) * scale,
                oy + 90f * scale, ts, Color.white, true);
        }

        static void CenterText(string s, float ox, float oy, float dotY, float scale, int ts, Color c)
        {
            float w = PixelGui.TextWidth(s, ts);
            PixelGui.Text(s, ox + Cx * scale - w * 0.5f, oy + dotY * scale, ts, c, true);
        }

        static void DrawSpellColumn(float ox, float oy, float scale, int ts)
        {
            var spells = WeaponSpellResolver.AvailableSpells;
            for (int i = 0; i < 5; i++)
            {
                float x = ox + 97f * scale;
                float y = oy + (5f + i * 19f) * scale;
                float size = 16f * scale;
                bool has = i < spells.Count;
                bool on = has && SpellWheel.IsEnabled(spells[i]);
                Color border = on ? spells[i].Color : new Color(0.32f, 0.34f, 0.4f);
                PixelGui.Fill(x, y, size, size, border);
                PixelGui.Fill(x + scale, y + scale, size - 2f * scale, size - 2f * scale,
                    on ? new Color(0.08f, 0.1f, 0.16f) : new Color(0.05f, 0.06f, 0.09f));
                if (has)
                {
                    Color tint = on ? spells[i].Color : new Color(0.4f, 0.42f, 0.48f);
                    // 7x7アイコンを枠中央へ（2倍=14ドット）
                    PixelGui.Sprite(spells[i].Icon, x + scale, y + scale, scale * 2f, tint);
                }
            }
        }

        void BuildTexture(float hpFrac, float mpFrac, float wFrac, bool blink)
        {
            if (tex == null)
            {
                tex = new Texture2D(W, H, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Point,
                    hideFlags = HideFlags.HideAndDontSave,
                };
            }
            var px = new Color32[W * H];
            var bg = new Color32(4, 6, 16, 235);
            var edge = new Color32(70, 78, 96, 255);
            var disc = new Color32(17, 23, 30, 255);
            var black = new Color32(0, 0, 0, 255);

            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                Color32 c = bg;
                if (x == 0 || y == 0 || x == W - 1 || y == H - 1) c = edge;

                float dx = x - Cx, dy = y - Cy;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                if (r <= 44.5f)
                {
                    // 上から時計回りの角度 0..360
                    float deg = Mathf.Atan2(dx, -dy) * Mathf.Rad2Deg;
                    if (deg < 0f) deg += 360f;
                    float along = deg - StartDeg;
                    if (along < 0f) along += 360f;
                    bool inSweep = along <= Sweep;

                    if (r > 42.5f) c = edge;                                   // 外枠
                    else if (r > 36.5f)                                        // HPリング
                        c = inSweep && along <= hpFrac * Sweep
                            ? Shade(new Color32(240, 40, 35, 255), dy) : black;
                    else if (r > 35.5f) c = black;                             // 溝
                    else if (r > 29.5f)                                        // MPリング
                        c = inSweep && along <= mpFrac * Sweep
                            ? Shade(blink ? new Color32(240, 60, 50, 255) : new Color32(35, 110, 230, 255), dy)
                            : black;
                    else if (r > 28.5f) c = edge;                              // 内枠
                    else c = disc;
                }

                // 右パネル背景
                if (x >= 94 && x <= 115 && y >= 2 && y <= 100)
                    c = (x == 94 || x == 115 || y == 2 || y == 100) ? edge : new Color32(8, 10, 18, 235);

                // 重量バー x17-92, y87-102（枠1px、袋アイコン域+黄緑フィル）
                if (x >= 17 && x <= 92 && y >= 87 && y <= 102)
                {
                    if (x == 17 || x == 92 || y == 87 || y == 102) c = edge;
                    else if (x <= 30) c = BagPixel(x - 18, y - 88) ? new Color32(190, 150, 90, 255) : disc;
                    else
                    {
                        float f = (x - 31) / 60f;
                        c = f <= wFrac ? Shade(new Color32(150, 200, 40, 255), y - 94.5f)
                                       : new Color32(20, 26, 14, 255);
                    }
                }
                px[(H - 1 - y) * W + x] = c; // Texture2Dは下原点
            }
            tex.SetPixels32(px);
            tex.Apply();
        }

        static Color32 Shade(Color32 c, float dy)
        {
            float k = dy < -20f ? 1.15f : dy > 20f ? 0.7f : 1f; // 上明・下暗のドット調陰影
            return new Color32(
                (byte)Mathf.Min(255, c.r * k), (byte)Mathf.Min(255, c.g * k),
                (byte)Mathf.Min(255, c.b * k), 255);
        }

        static bool BagPixel(int x, int y) // 12x13の袋アイコン
        {
            string[] rows =
            {
                "....####....",
                "...#....#...",
                "..########..",
                ".#........#.",
                "#..........#",
                "#..######..#",
                "#..........#",
                "#..........#",
                ".#........#.",
                ".#........#.",
                "..########..",
                "............",
                "............",
            };
            return y >= 0 && y < rows.Length && x >= 0 && x < 12 && rows[y][x] == '#';
        }
    }
}
