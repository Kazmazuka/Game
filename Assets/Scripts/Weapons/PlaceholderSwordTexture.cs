using UnityEngine;

namespace KazGame.Weapons
{
    /// <summary>
    /// 仮の剣ドット絵（32x32）をコードで生成する。刃を上に向けた縦向きの剣。
    /// 本素材ができたら WeaponViewmodel.textureOverride で差し替える。
    /// </summary>
    public static class PlaceholderSwordTexture
    {
        public const int Size = 32;

        private const int CenterColumn = 15;

        private static readonly Color32 BladeHighlight = new Color32(238, 243, 250, 255);
        private static readonly Color32 BladeLight = new Color32(200, 210, 226, 255);
        private static readonly Color32 BladeMid = new Color32(158, 170, 192, 255);
        private static readonly Color32 BladeEdge = new Color32(68, 76, 98, 255);
        private static readonly Color32 Gold = new Color32(236, 194, 74, 255);
        private static readonly Color32 GoldDark = new Color32(160, 112, 40, 255);
        private static readonly Color32 Gem = new Color32(214, 48, 58, 255);
        private static readonly Color32 GripLight = new Color32(146, 92, 48, 255);
        private static readonly Color32 GripMid = new Color32(116, 72, 38, 255);
        private static readonly Color32 GripDark = new Color32(78, 46, 26, 255);

        public static Texture2D Create()
        {
            Color32[] pixels = new Color32[Size * Size]; // 既定値は全て透明
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    Color32 color;
                    if (TryGetPixel(x, y, out color))
                    {
                        pixels[y * Size + x] = color;
                    }
                }
            }

            Texture2D texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            texture.name = "PlaceholderSword";
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            return texture;
        }

        private static bool TryGetPixel(int x, int y, out Color32 color)
        {
            color = new Color32(0, 0, 0, 0);
            int dx = x - CenterColumn;
            int adx = Mathf.Abs(dx);

            // 柄頭（y=1..3）
            if (y >= 1 && y <= 3)
            {
                int halfWidth = (y == 2) ? 2 : 1;
                if (adx > halfWidth)
                {
                    return false;
                }
                color = (y == 1 || adx == halfWidth) ? GoldDark : Gold;
                return true;
            }

            // 握り（y=4..9）
            if (y >= 4 && y <= 9)
            {
                if (adx > 1)
                {
                    return false;
                }
                color = (y % 2 == 0) ? GripDark : (adx == 0 ? GripLight : GripMid);
                return true;
            }

            // 鍔（y=10..11）
            if (y == 10 || y == 11)
            {
                if (adx > 6)
                {
                    return false;
                }
                if (y == 11 && adx == 0)
                {
                    color = Gem;
                    return true;
                }
                color = (y == 10 || adx >= 6) ? GoldDark : Gold;
                return true;
            }

            // 刃（y=12..28）。先端に向かって細くする
            if (y >= 12 && y <= 28)
            {
                int halfWidth;
                if (y <= 25)
                {
                    halfWidth = 2;
                }
                else if (y <= 27)
                {
                    halfWidth = 1;
                }
                else
                {
                    halfWidth = 0;
                }

                if (adx > halfWidth)
                {
                    return false;
                }

                if (halfWidth == 0)
                {
                    color = BladeLight;
                }
                else if (adx == halfWidth)
                {
                    color = BladeEdge;
                }
                else if (dx < 0)
                {
                    color = BladeLight;
                }
                else if (dx == 0)
                {
                    color = BladeHighlight;
                }
                else
                {
                    color = BladeMid;
                }
                return true;
            }

            return false;
        }
    }
}
