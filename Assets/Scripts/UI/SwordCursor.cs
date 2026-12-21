using UnityEngine;

namespace KazGame.UI
{
    /// <summary>インベントリ専用のドット剣カーソル。剣先（左上の1ドット）がマウス位置。</summary>
    internal static class SwordCursor
    {
        static readonly string[] Art =
        {
            "KK..........",
            "KWK.........",
            "KWSK........",
            ".KWSK.......",
            "..KWSK......",
            "...KWSK.K...",
            "....KWSKGK..",
            ".....KWGK...",
            "......GGK...",
            ".....KGKBK..",
            "......K.KBK.",
            ".........KGK",
        };

        static Texture2D texture;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { texture = null; }

        public static void Draw(Vector2 guiPosition)
        {
            if (texture == null) texture = Build();
            float scale = Mathf.Max(2f, Mathf.Round(Screen.height / 360f));
            GUI.DrawTexture(new Rect(Mathf.Round(guiPosition.x), Mathf.Round(guiPosition.y),
                Art[0].Length * scale, Art.Length * scale), texture);
        }

        static Texture2D Build()
        {
            int w = Art[0].Length, h = Art.Length;
            Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.filterMode = FilterMode.Point;
            t.wrapMode = TextureWrapMode.Clamp;
            t.hideFlags = HideFlags.HideAndDontSave;
            Color32[] px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    Color32 c;
                    switch (Art[y][x])
                    {
                        case 'K': c = new Color32(20, 16, 28, 255); break;
                        case 'W': c = new Color32(240, 246, 255, 255); break;
                        case 'S': c = new Color32(150, 165, 190, 255); break;
                        case 'G': c = new Color32(232, 180, 60, 255); break;
                        case 'B': c = new Color32(130, 80, 45, 255); break;
                        default: c = new Color32(0, 0, 0, 0); break;
                    }
                    px[(h - 1 - y) * w + x] = c;
                }
            t.SetPixels32(px);
            t.Apply(false, false);
            return t;
        }
    }
}
