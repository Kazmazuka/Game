using System.Collections.Generic;
using KazGame.Core;
using UnityEngine;

namespace KazGame.Items
{
    /// <summary>
    /// コードでドット絵アイコン(論理16x16を48x48で描画)を描き、インベントリ用 Texture2D と、
    /// 既存の PixelExtrudeMesh で作る厚み付きメッシュ（ドロップ品用）をキャッシュして返す。
    /// 画像アセット不要。メッシュは頂点カラー方式なので、既存の頂点カラーシェーダーで描画する。
    /// </summary>
    public static class ItemIconFactory
    {
        public const int Size = 16; // 論理座標系
        public const int Resolution = 48; // 実テクスチャ解像度（斜めのギザギザ軽減）

        private static readonly Dictionary<string, Texture2D> Textures = new Dictionary<string, Texture2D>();
        private static readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>();
        private static Material material;
        private static bool materialResolved;

        private static readonly Color32 Outline = new Color32(28, 24, 34, 255);
        private static readonly Color32 Wood = new Color32(139, 94, 52, 255);
        private static readonly Color32 WoodDark = new Color32(100, 66, 36, 255);
        private static readonly Color32 Gold = new Color32(222, 176, 64, 255);

        public static void ResetStatics()
        {
            Textures.Clear();
            Meshes.Clear();
            material = null;
            materialResolved = false;
        }

        private static string Key(ItemData item)
        {
            return item.IconKind + "_" + item.Rarity;
        }

        public static Texture2D GetTexture(ItemData item)
        {
            string key = Key(item);
            Texture2D tex;
            if (!Textures.TryGetValue(key, out tex) || tex == null)
            {
                tex = Draw(item);
                Textures[key] = tex;
            }
            return tex;
        }

        public static Mesh GetMesh(ItemData item)
        {
            string key = Key(item);
            Mesh mesh;
            if (!Meshes.TryGetValue(key, out mesh) || mesh == null)
            {
                mesh = PixelExtrudeMesh.Build(GetTexture(item), ItemSettings.PixelSize * Size / Resolution, ItemSettings.Thickness);
                Meshes[key] = mesh;
            }
            return mesh;
        }

        /// <summary>頂点カラーをそのまま出す既存シェーダー（Resources/Shaders/PixelVertexColor）を使う。</summary>
        public static Material GetMaterial()
        {
            if (materialResolved && material != null)
            {
                return material;
            }

            Shader shader = Resources.Load<Shader>("Shaders/PixelVertexColor");
            if (shader == null || !shader.isSupported)
            {
                shader = Resources.Load<Shader>("Shaders/PixelVertexColorLit");
            }
            if (shader == null || !shader.isSupported)
            {
                shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            }
            if (shader == null || !shader.isSupported)
            {
                shader = Shader.Find("Sprites/Default");
            }

            material = shader != null ? new Material(shader) : null;
            if (material != null)
            {
                material.name = "DropItemVertexColor";
            }
            materialResolved = true;
            return material;
        }

        // ------------------------------------------------------------------
        // 描画
        // ------------------------------------------------------------------

        private static Color32 BladeColor(int rarity)
        {
            switch (Mathf.Clamp(rarity, 1, 5))
            {
                case 1: return new Color32(150, 132, 120, 255);
                case 2: return new Color32(205, 210, 222, 255);
                case 3: return new Color32(130, 225, 155, 255);
                case 4: return new Color32(190, 140, 255, 255);
                default: return new Color32(255, 215, 90, 255);
            }
        }

        private static Color32 Shade(Color32 c, float f)
        {
            return new Color32(
                (byte)Mathf.Clamp(Mathf.RoundToInt(c.r * f), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(c.g * f), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(c.b * f), 0, 255),
                255);
        }

        private static Texture2D Draw(ItemData item)
        {
            PixelCanvas c = new PixelCanvas();
            Color32 blade = BladeColor(item.Rarity);
            Color32 bladeDark = Shade(blade, 0.72f);
            Color rc = ItemData.RarityColor(item.Rarity);
            Color32 rarity = new Color32((byte)(rc.r * 255), (byte)(rc.g * 255), (byte)(rc.b * 255), 255);

            switch (item.IconKind)
            {
                case "sword":
                    c.Line(6, 6, 13, 13, blade);
                    c.Line(7, 6, 13, 12, bladeDark);
                    c.Set(14, 14, blade);
                    c.Line(3, 7, 7, 3, Gold);
                    c.Line(4, 7, 7, 4, Gold);
                    c.Line(2, 2, 4, 4, Wood);
                    c.Set(1, 1, Gold);
                    break;

                case "dagger":
                    c.Line(8, 8, 13, 13, blade);
                    c.Line(9, 8, 13, 12, bladeDark);
                    c.Set(14, 14, blade);
                    c.Line(6, 10, 10, 6, Gold);
                    c.Line(5, 5, 7, 7, Wood);
                    c.Set(4, 4, Gold);
                    break;

                case "axe":
                    c.Line(3, 3, 12, 12, Wood);
                    c.Line(4, 3, 12, 11, WoodDark);
                    c.Disc(10.5f, 11f, 3.4f, blade);
                    c.Disc(12.2f, 12.6f, 1.6f, new Color32(0, 0, 0, 0));
                    c.Line(8, 9, 9, 8, bladeDark);
                    break;

                case "mace":
                    c.Line(3, 3, 10, 10, Wood);
                    c.Line(4, 3, 10, 9, WoodDark);
                    c.Disc(11.5f, 11.5f, 3f, blade);
                    c.Set(11, 11, Shade(blade, 1.1f));
                    c.Set(14, 11, bladeDark);
                    c.Set(11, 14, bladeDark);
                    c.Set(9, 13, bladeDark);
                    c.Set(13, 9, bladeDark);
                    break;

                case "staff":
                    c.Line(2, 2, 10, 10, Wood);
                    c.Line(3, 2, 10, 9, WoodDark);
                    c.Disc(12f, 12f, 2.7f, rarity);
                    c.Set(11, 13, new Color32(255, 255, 255, 255));
                    break;

                case "jelly":
                    c.Disc(7.5f, 7.5f, 5.3f, new Color32(96, 222, 110, 255));
                    c.ClearBelow(3);
                    c.Line(4, 3, 11, 3, new Color32(60, 170, 78, 255));
                    c.Set(5, 10, new Color32(190, 255, 200, 255));
                    c.Set(6, 10, new Color32(190, 255, 200, 255));
                    c.Set(5, 9, new Color32(190, 255, 200, 255));
                    c.Set(6, 7, Outline);
                    c.Set(9, 7, Outline);
                    break;

                case "goo":
                    c.Disc(8f, 6f, 4.3f, new Color32(130, 232, 140, 255));
                    for (int y = 8; y <= 14; y++)
                    {
                        int hw = Mathf.RoundToInt((14 - y) * 0.6f);
                        for (int x = 8 - hw; x <= 8 + hw; x++)
                        {
                            c.Set(x, y, new Color32(130, 232, 140, 255));
                        }
                    }
                    c.Set(6, 6, new Color32(210, 255, 215, 255));
                    c.Set(6, 7, new Color32(210, 255, 215, 255));
                    c.Set(7, 8, new Color32(210, 255, 215, 255));
                    break;

                case "gear":
                    {
                        Color32 g = new Color32(150, 152, 162, 255);
                        c.Disc(7.5f, 7.5f, 4f, g);
                        for (int i = 0; i < 8; i++)
                        {
                            float a = i * Mathf.PI / 4f;
                            c.Disc(7.5f + Mathf.Cos(a) * 5.2f, 7.5f + Mathf.Sin(a) * 5.2f, 1.2f, g);
                        }
                        c.Disc(7.5f, 7.5f, 1.8f, new Color32(0, 0, 0, 0));
                        c.Set(5, 10, new Color32(205, 207, 215, 255));
                        c.Set(6, 10, new Color32(205, 207, 215, 255));
                    }
                    break;

                case "crystal":
                    for (int y = 0; y < Size; y++)
                    {
                        for (int x = 0; x < Size; x++)
                        {
                            if (Mathf.Abs(x - 7.5f) + Mathf.Abs(y - 7.5f) * 0.95f <= 6f)
                            {
                                Color32 col = new Color32(70, 140, 235, 255);
                                if (x < 7.5f) col = new Color32(110, 180, 255, 255);
                                if (x < 7.5f && y > 7.5f) col = new Color32(190, 225, 255, 255);
                                c.Set(x, y, col);
                            }
                        }
                    }
                    break;

                case "feather":
                    c.Line(3, 2, 12, 13, new Color32(120, 230, 160, 255));
                    c.Line(4, 2, 13, 13, new Color32(190, 255, 215, 255));
                    c.Line(6, 5, 11, 5, new Color32(120, 230, 160, 255));
                    c.Line(8, 8, 13, 8, new Color32(120, 230, 160, 255));
                    c.Line(5, 4, 5, 9, new Color32(80, 190, 130, 255));
                    c.Line(8, 7, 8, 12, new Color32(80, 190, 130, 255));
                    break;

                case "earth":
                    c.Disc(7.5f, 7.5f, 5.5f, new Color32(120, 85, 50, 255));
                    c.Disc(7.5f, 7.5f, 3.6f, new Color32(170, 125, 75, 255));
                    c.Set(6, 9, new Color32(230, 195, 140, 255));
                    c.Set(9, 6, new Color32(90, 62, 36, 255));
                    break;

                case "core":
                default:
                    c.Disc(7.5f, 7.5f, 5.5f, Shade(rarity, 0.8f));
                    c.Disc(7.5f, 7.5f, 3.4f, rarity);
                    c.Disc(6f, 9f, 1.1f, new Color32(255, 255, 255, 255));
                    break;
            }

            c.AddOutline(Outline);
            return c.ToTexture("Icon_" + item.IconKind + "_" + item.Rarity);
        }

        private sealed class PixelCanvas
        {
            private const int Scale = Resolution / Size; // 3
            private readonly Color32[] px = new Color32[Resolution * Resolution];

            private void SetHi(int x, int y, Color32 color)
            {
                if (x < 0 || y < 0 || x >= Resolution || y >= Resolution) return;
                px[y * Resolution + x] = color;
            }

            public void Set(int x, int y, Color32 color)
            {
                for (int dy = 0; dy < Scale; dy++)
                    for (int dx = 0; dx < Scale; dx++)
                        SetHi(x * Scale + dx, y * Scale + dy, color);
            }

            // 線分からの距離で塗る（斜めでも1px刻みの滑らかな縁になる）
            public void Line(int x0, int y0, int x1, int y1, Color32 color)
            {
                float ax = (x0 + 0.5f) * Scale, ay = (y0 + 0.5f) * Scale;
                float bx = (x1 + 0.5f) * Scale, by = (y1 + 0.5f) * Scale;
                float radius = Scale * 0.5f;
                int minX = Mathf.FloorToInt(Mathf.Min(ax, bx) - radius - 1);
                int maxX = Mathf.CeilToInt(Mathf.Max(ax, bx) + radius + 1);
                int minY = Mathf.FloorToInt(Mathf.Min(ay, by) - radius - 1);
                int maxY = Mathf.CeilToInt(Mathf.Max(ay, by) + radius + 1);
                float vx = bx - ax, vy = by - ay;
                float len2 = vx * vx + vy * vy;
                for (int y = minY; y <= maxY; y++)
                {
                    for (int x = minX; x <= maxX; x++)
                    {
                        float t = len2 > 0f ? Mathf.Clamp01(((x + 0.5f - ax) * vx + (y + 0.5f - ay) * vy) / len2) : 0f;
                        float dx = x + 0.5f - (ax + vx * t);
                        float dy = y + 0.5f - (ay + vy * t);
                        if (dx * dx + dy * dy <= radius * radius) SetHi(x, y, color);
                    }
                }
            }

            public void Disc(float cx, float cy, float r, Color32 color)
            {
                float hx = (cx + 0.5f) * Scale, hy = (cy + 0.5f) * Scale, hr = r * Scale;
                for (int y = 0; y < Resolution; y++)
                {
                    for (int x = 0; x < Resolution; x++)
                    {
                        float dx = x + 0.5f - hx;
                        float dy = y + 0.5f - hy;
                        if (dx * dx + dy * dy <= hr * hr) px[y * Resolution + x] = color;
                    }
                }
            }

            /// <summary>y がこの値未満の行を透明にする。</summary>
            public void ClearBelow(int yLimit)
            {
                int hi = Mathf.Min(yLimit * Scale, Resolution);
                for (int y = 0; y < hi; y++)
                    for (int x = 0; x < Resolution; x++)
                        px[y * Resolution + x] = new Color32(0, 0, 0, 0);
            }

            // 輪郭は実解像度で1px（従来の1/3の太さ）にして黒いギザギザを抑える
            public void AddOutline(Color32 color)
            {
                Color32[] src = (Color32[])px.Clone();
                for (int y = 0; y < Resolution; y++)
                {
                    for (int x = 0; x < Resolution; x++)
                    {
                        if (src[y * Resolution + x].a != 0) continue;
                        bool near =
                            (x > 0 && src[y * Resolution + x - 1].a != 0) ||
                            (x < Resolution - 1 && src[y * Resolution + x + 1].a != 0) ||
                            (y > 0 && src[(y - 1) * Resolution + x].a != 0) ||
                            (y < Resolution - 1 && src[(y + 1) * Resolution + x].a != 0) ||
                            (x > 0 && y > 0 && src[(y - 1) * Resolution + x - 1].a != 0) ||
                            (x < Resolution - 1 && y > 0 && src[(y - 1) * Resolution + x + 1].a != 0) ||
                            (x > 0 && y < Resolution - 1 && src[(y + 1) * Resolution + x - 1].a != 0) ||
                            (x < Resolution - 1 && y < Resolution - 1 && src[(y + 1) * Resolution + x + 1].a != 0);
                        if (near) px[y * Resolution + x] = color;
                    }
                }
            }

            public Texture2D ToTexture(string name)
            {
                Texture2D tex = new Texture2D(Resolution, Resolution, TextureFormat.RGBA32, false);
                tex.name = name;
                tex.filterMode = FilterMode.Point;
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.SetPixels32(px);
                tex.Apply(false, false); // Read/Write を維持（PixelExtrudeMesh が読む）
                return tex;
            }
        }
    }
}
