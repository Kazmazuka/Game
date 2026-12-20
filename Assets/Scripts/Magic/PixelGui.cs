using System.Collections.Generic;
using UnityEngine;

namespace KazGame.Magic
{
    /// <summary>
    /// OnGUI 用のドット調描画ヘルパー。矩形・ドット絵・5x5ビットマップフォント（英数字のみ）。
    /// 外部アセット・フォント不要。OnGUI の Repaint 内でのみ呼ぶこと。
    /// </summary>
    public static class PixelGui
    {
        private static readonly Dictionary<char, string[]> Glyphs = BuildGlyphs();

        /// <summary>1ドットの大きさ（px）。画面高さに応じた整数。</summary>
        public static int Px
        {
            get { return Mathf.Max(2, Mathf.RoundToInt(Screen.height / Mathf.Max(1f, MagicSettings.UiPixelBase))); }
        }

        public static void Fill(float x, float y, float w, float h, Color color)
        {
            if (color.a <= 0f || w <= 0f || h <= 0f)
            {
                return;
            }

            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
            GUI.color = previous;
        }

        public static void Tex(Rect rect, Texture texture, Color color)
        {
            if (texture == null || color.a <= 0f)
            {
                return;
            }

            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, texture);
            GUI.color = previous;
        }

        /// <summary>'#' を塗るドット絵を描く。scale は1ドットの px 数。</summary>
        public static void Sprite(string[] rows, float x, float y, float scale, Color color)
        {
            if (rows == null)
            {
                return;
            }

            for (int r = 0; r < rows.Length; r++)
            {
                string row = rows[r];
                int c = 0;
                while (c < row.Length)
                {
                    if (row[c] == '#')
                    {
                        int start = c;
                        while (c < row.Length && row[c] == '#')
                        {
                            c++;
                        }

                        Fill(x + start * scale, y + r * scale, (c - start) * scale, scale, color);
                    }
                    else
                    {
                        c++;
                    }
                }
            }
        }

        public static float TextWidth(string text, int scale)
        {
            if (string.IsNullOrEmpty(text))
            {
                return 0f;
            }

            float width = 0f;
            for (int i = 0; i < text.Length; i++)
            {
                width += text[i] == ' ' ? 4 * scale : 6 * scale;
            }

            return width - scale;
        }

        public static void Text(string text, float x, float y, int scale, Color color, bool shadow)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            if (shadow)
            {
                DrawString(text, x + scale, y + scale, scale, new Color(0f, 0f, 0f, color.a * 0.75f));
            }

            DrawString(text, x, y, scale, color);
        }

        private static void DrawString(string text, float x, float y, int scale, Color color)
        {
            float cursor = x;
            for (int i = 0; i < text.Length; i++)
            {
                char ch = char.ToUpperInvariant(text[i]);
                if (ch == ' ')
                {
                    cursor += 4 * scale;
                    continue;
                }

                string[] rows;
                if (Glyphs.TryGetValue(ch, out rows))
                {
                    Sprite(rows, cursor, y, scale, color);
                }

                cursor += 6 * scale;
            }
        }

        private static Dictionary<char, string[]> BuildGlyphs()
        {
            Dictionary<char, string[]> d = new Dictionary<char, string[]>();
            d['0'] = new string[] { "#####", "#...#", "#...#", "#...#", "#####" };
            d['1'] = new string[] { "..#..", ".##..", "..#..", "..#..", ".###." };
            d['2'] = new string[] { "####.", "....#", ".###.", "#....", "#####" };
            d['3'] = new string[] { "####.", "....#", ".###.", "....#", "####." };
            d['4'] = new string[] { "#...#", "#...#", "#####", "....#", "....#" };
            d['5'] = new string[] { "#####", "#....", "####.", "....#", "####." };
            d['6'] = new string[] { ".####", "#....", "####.", "#...#", ".###." };
            d['7'] = new string[] { "#####", "....#", "...#.", "..#..", "..#.." };
            d['8'] = new string[] { ".###.", "#...#", ".###.", "#...#", ".###." };
            d['9'] = new string[] { ".###.", "#...#", ".####", "....#", "####." };
            d['/'] = new string[] { "....#", "...#.", "..#..", ".#...", "#...." };
            d['-'] = new string[] { ".....", ".....", ".###.", ".....", "....." };
            d['+'] = new string[] { ".....", "..#..", ".###.", "..#..", "....." };
            d[':'] = new string[] { ".....", "..#..", ".....", "..#..", "....." };
            d['.'] = new string[] { ".....", ".....", ".....", ".....", "..#.." };
            d['A'] = new string[] { ".###.", "#...#", "#####", "#...#", "#...#" };
            d['B'] = new string[] { "####.", "#...#", "####.", "#...#", "####." };
            d['C'] = new string[] { ".####", "#....", "#....", "#....", ".####" };
            d['D'] = new string[] { "####.", "#...#", "#...#", "#...#", "####." };
            d['E'] = new string[] { "#####", "#....", "####.", "#....", "#####" };
            d['F'] = new string[] { "#####", "#....", "####.", "#....", "#...." };
            d['G'] = new string[] { ".####", "#....", "#..##", "#...#", ".###." };
            d['H'] = new string[] { "#...#", "#...#", "#####", "#...#", "#...#" };
            d['I'] = new string[] { "#####", "..#..", "..#..", "..#..", "#####" };
            d['J'] = new string[] { "..###", "...#.", "...#.", "#..#.", ".##.." };
            d['K'] = new string[] { "#...#", "#..#.", "###..", "#..#.", "#...#" };
            d['L'] = new string[] { "#....", "#....", "#....", "#....", "#####" };
            d['M'] = new string[] { "#...#", "##.##", "#.#.#", "#...#", "#...#" };
            d['N'] = new string[] { "#...#", "##..#", "#.#.#", "#..##", "#...#" };
            d['O'] = new string[] { ".###.", "#...#", "#...#", "#...#", ".###." };
            d['P'] = new string[] { "####.", "#...#", "####.", "#....", "#...." };
            d['Q'] = new string[] { ".###.", "#...#", "#.#.#", "#..#.", ".##.#" };
            d['R'] = new string[] { "####.", "#...#", "####.", "#..#.", "#...#" };
            d['S'] = new string[] { ".####", "#....", ".###.", "....#", "####." };
            d['T'] = new string[] { "#####", "..#..", "..#..", "..#..", "..#.." };
            d['U'] = new string[] { "#...#", "#...#", "#...#", "#...#", ".###." };
            d['V'] = new string[] { "#...#", "#...#", "#...#", ".#.#.", "..#.." };
            d['W'] = new string[] { "#...#", "#...#", "#.#.#", "##.##", "#...#" };
            d['X'] = new string[] { "#...#", ".#.#.", "..#..", ".#.#.", "#...#" };
            d['Y'] = new string[] { "#...#", ".#.#.", "..#..", "..#..", "..#.." };
            d['Z'] = new string[] { "#####", "...#.", "..#..", ".#...", "#####" };
            return d;
        }
    }
}
