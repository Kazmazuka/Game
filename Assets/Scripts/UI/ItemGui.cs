using KazGame.Items;
using UnityEngine;

namespace KazGame.UI
{
    /// <summary>
    /// ドロップ表示・インベントリ共通の OnGUI 描画ヘルパー。
    /// ★はフォントに頼らずドット絵テクスチャで描く（フォントに★が無い環境でも崩れない）。
    /// OnGUI の Repaint 内でのみ呼ぶこと。
    /// </summary>
    public static class ItemGui
    {
        private static readonly string[] StarRows =
        {
            "...#...",
            "...#...",
            "#######",
            ".#####.",
            "..###..",
            ".##.##.",
            ".#...#."
        };

        private static GUIStyle style;
        private static Texture2D starTexture;

        public static readonly Color StarFilled = new Color(1f, 0.85f, 0.25f, 1f);
        public static readonly Color StarEmpty = new Color(0.35f, 0.35f, 0.42f, 0.9f);

        public static void ResetStatics()
        {
            style = null;
            starTexture = null;
        }

        /// <summary>基準フォントサイズ（画面高さに比例）。</summary>
        public static int FontSize
        {
            get { return Mathf.Max(12, Mathf.RoundToInt(Screen.height / 40f)); }
        }

        public static int StarScale(int fontSize)
        {
            return Mathf.Max(1, Mathf.RoundToInt(fontSize / 9f));
        }

        public static float StarsWidth(int scale, int count)
        {
            if (count <= 0)
            {
                return 0f;
            }
            return count * 7 * scale + (count - 1) * 2 * scale;
        }

        public static float StarSize(int scale)
        {
            return 7 * scale;
        }

        private static GUIStyle Style()
        {
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label);
                style.wordWrap = false;
                style.clipping = TextClipping.Overflow;
                style.fontStyle = FontStyle.Bold;
                style.richText = false;
            }
            return style;
        }

        private static Texture2D Star()
        {
            if (starTexture == null)
            {
                starTexture = new Texture2D(7, 7, TextureFormat.RGBA32, false);
                starTexture.name = "ItemStar";
                starTexture.filterMode = FilterMode.Point;
                starTexture.wrapMode = TextureWrapMode.Clamp;
                Color32[] px = new Color32[49];
                for (int row = 0; row < 7; row++)
                {
                    int y = 6 - row; // 文字列の1行目が上
                    for (int x = 0; x < 7; x++)
                    {
                        px[y * 7 + x] = StarRows[row][x] == '#' ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
                    }
                }
                starTexture.SetPixels32(px);
                starTexture.Apply(false, false);
            }
            return starTexture;
        }

        public static Vector2 Measure(string text, int fontSize)
        {
            GUIStyle s = Style();
            s.fontSize = fontSize;
            return s.CalcSize(new GUIContent(text));
        }

        public static void Fill(Rect rect, Color color)
        {
            if (color.a <= 0f)
            {
                return;
            }
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        public static void Frame(Rect rect, float thickness, Color color)
        {
            Fill(new Rect(rect.x, rect.y, rect.width, thickness), color);
            Fill(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), color);
            Fill(new Rect(rect.x, rect.y, thickness, rect.height), color);
            Fill(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), color);
        }

        public static void Text(Rect rect, string text, int fontSize, Color color, TextAnchor anchor)
        {
            GUIStyle s = Style();
            s.fontSize = fontSize;
            s.alignment = anchor;

            float o = Mathf.Max(1f, Mathf.Round(fontSize / 14f));
            s.normal.textColor = new Color(0f, 0f, 0f, color.a * 0.85f);
            GUI.Label(new Rect(rect.x + o, rect.y + o, rect.width, rect.height), text, s);
            s.normal.textColor = color;
            GUI.Label(rect, text, s);
        }

        public static void Icon(Rect rect, Texture2D texture, float alpha)
        {
            if (texture == null)
            {
                return;
            }
            Color previous = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(rect, texture, ScaleMode.StretchToFill, true);
            GUI.color = previous;
        }

        /// <summary>★を左上 (x,y) から横に並べる。showEmpty なら5個分（空は暗く）。幅を返す。</summary>
        public static float Stars(float x, float y, int scale, int rarity, bool showEmpty, float alpha)
        {
            int total = showEmpty ? 5 : rarity;
            float size = StarSize(scale);
            float step = size + 2 * scale;
            Texture2D tex = Star();
            Color previous = GUI.color;
            for (int i = 0; i < total; i++)
            {
                Rect r = new Rect(x + i * step, y, size, size);
                GUI.color = new Color(0f, 0f, 0f, 0.7f * alpha);
                GUI.DrawTexture(new Rect(r.x + scale, r.y + scale, r.width, r.height), tex);
                Color c = i < rarity ? StarFilled : StarEmpty;
                c.a *= alpha;
                GUI.color = c;
                GUI.DrawTexture(r, tex);
            }
            GUI.color = previous;
            return StarsWidth(scale, total);
        }
    }
}
