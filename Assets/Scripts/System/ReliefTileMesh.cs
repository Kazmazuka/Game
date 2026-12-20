using System.Collections.Generic;
using UnityEngine;

namespace KazGame.Core
{
    /// <summary>
    /// Texture2D の明るさを高さとして、実際の凸凹形状（ボクセル調の段差）を持つタイルメッシュを生成する。
    /// ・暗いピクセル（目地）= 溝、明るいピクセル（レンガ面）= 高い。明るさは段階（heightLevels）に量子化。
    /// ・頂点カラーはピクセル色そのまま（側面は、その面を持つ高い側のピクセルの色）。
    ///   陰影はシェーダーのライティングで付く想定（PixelVertexColorLit）。
    /// ・メッシュは XY 平面。左下が原点で x:0～tileWidth、y:0～tileHeight。
    ///   凸は -Z 方向（-Z 側から見るのが表）。壁面から 0 ～ (baseHeight + reliefDepth) だけ盛り上がる。
    /// ・wrapEdges が true のとき、タイル端は反対側の端と繋がるものとして側面を作る（継ぎ目なしタイル用）。
    /// ・Texture2D は Read/Write 無効でも、非圧縮でなくても読める（無効時はRenderTexture経由で複製する）。
    /// </summary>
    public static class ReliefTileMesh
    {
        /// <summary>既定値（baseHeight 0.02、3段階、目地しきい値 0.25、端は循環）で生成する簡易版。</summary>
        public static Mesh Build(Texture2D texture, float tileWidth, float tileHeight, float reliefDepth)
        {
            return Build(texture, tileWidth, tileHeight, reliefDepth, 0.02f, 3, 0.25f, true);
        }

        /// <param name="texture">元の画像</param>
        /// <param name="tileWidth">タイル全体のワールド幅（m）</param>
        /// <param name="tileHeight">タイル全体のワールド高さ（m）</param>
        /// <param name="reliefDepth">溝の底から最も高い面までの高さ差（m）</param>
        /// <param name="baseHeight">溝の底の、壁面からの浮き（m）。壁との重なりによるちらつき防止</param>
        /// <param name="heightLevels">目地より上の高さの段階数（1以上）</param>
        /// <param name="grooveThreshold">正規化した明るさ（0～1）がこの値以下なら溝として扱う</param>
        /// <param name="wrapEdges">タイル端を循環させるか</param>
        /// <returns>生成したメッシュ。失敗時は null</returns>
        public static Mesh Build(
            Texture2D texture, float tileWidth, float tileHeight,
            float reliefDepth, float baseHeight, int heightLevels, float grooveThreshold, bool wrapEdges)
        {
            Color32[] pixels;
            int width;
            int height;
            if (!TryReadPixels(texture, out pixels, out width, out height))
            {
                return null;
            }

            Builder builder = new Builder(
                pixels, width, height,
                Mathf.Max(tileWidth, 0.0001f), Mathf.Max(tileHeight, 0.0001f),
                Mathf.Max(reliefDepth, 0f), Mathf.Max(baseHeight, 0f),
                Mathf.Max(heightLevels, 1), Mathf.Clamp(grooveThreshold, 0f, 0.95f),
                wrapEdges);
            return builder.CreateMesh();
        }

        private static bool TryReadPixels(Texture2D texture, out Color32[] pixels, out int width, out int height)
        {
            pixels = null;
            width = 0;
            height = 0;

            if (texture == null)
            {
                Debug.LogError("ReliefTileMesh: texture が null です。");
                return false;
            }

            width = texture.width;
            height = texture.height;

            if (texture.isReadable)
            {
                try
                {
                    pixels = texture.GetPixels32();
                    return true;
                }
                catch (System.Exception)
                {
                    // 圧縮形式などで直接読めない場合は、下の複製経路に進む
                }
            }

            FilterMode previousFilter = texture.filterMode;
            texture.filterMode = FilterMode.Point;

            RenderTexture temporary = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
            RenderTexture previousActive = RenderTexture.active;
            Graphics.Blit(texture, temporary);
            RenderTexture.active = temporary;

            Texture2D copy = new Texture2D(width, height, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            copy.Apply(false, false);

            RenderTexture.active = previousActive;
            RenderTexture.ReleaseTemporary(temporary);
            texture.filterMode = previousFilter;

            pixels = copy.GetPixels32();
            Object.Destroy(copy);
            return true;
        }

        private sealed class Builder
        {
            private readonly Color32[] pixels;
            private readonly int width;
            private readonly int height;
            private readonly float pixelWidth;
            private readonly float pixelHeight;
            private readonly float reliefDepth;
            private readonly float baseHeight;
            private readonly int heightLevels;
            private readonly bool wrapEdges;
            private readonly bool linear;
            private readonly int[] levels;

            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<Vector3> normals = new List<Vector3>();
            private readonly List<Color> colors = new List<Color>();
            private readonly List<int> triangles = new List<int>();

            public Builder(
                Color32[] pixels, int width, int height,
                float tileWidth, float tileHeight,
                float reliefDepth, float baseHeight, int heightLevels, float grooveThreshold,
                bool wrapEdges)
            {
                this.pixels = pixels;
                this.width = width;
                this.height = height;
                this.pixelWidth = tileWidth / width;
                this.pixelHeight = tileHeight / height;
                this.reliefDepth = reliefDepth;
                this.baseHeight = baseHeight;
                this.heightLevels = heightLevels;
                this.wrapEdges = wrapEdges;
                this.linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
                this.levels = ComputeLevels(grooveThreshold);
            }

            public Mesh CreateMesh()
            {
                for (int y = 0; y < height; y++)
                {
                    AddTopFaces(y);
                    AddHorizontalEdgeSides(y, 1);
                    AddHorizontalEdgeSides(y, -1);
                }

                for (int x = 0; x < width; x++)
                {
                    AddVerticalEdgeSides(x, 1);
                    AddVerticalEdgeSides(x, -1);
                }

                Mesh mesh = new Mesh();
                mesh.name = "ReliefTile";
                if (vertices.Count > 65000)
                {
                    mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                }
                mesh.SetVertices(vertices);
                mesh.SetNormals(normals);
                mesh.SetColors(colors);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateBounds();
                return mesh;
            }

            // 明るさ(0.299R+0.587G+0.114B)を画像内の最小～最大で 0～1 に正規化し、段階に変換する。
            // 0 = 溝、1～heightLevels = 面の高さ段階。
            private int[] ComputeLevels(float grooveThreshold)
            {
                float[] luminance = new float[pixels.Length];
                float min = float.MaxValue;
                float max = float.MinValue;
                for (int i = 0; i < pixels.Length; i++)
                {
                    Color32 p = pixels[i];
                    float value = (0.299f * p.r + 0.587f * p.g + 0.114f * p.b) / 255f;
                    luminance[i] = value;
                    if (value < min) { min = value; }
                    if (value > max) { max = value; }
                }

                float range = max - min;
                int[] result = new int[pixels.Length];
                for (int i = 0; i < pixels.Length; i++)
                {
                    float t = range > 0.0001f ? (luminance[i] - min) / range : 1f;
                    if (t <= grooveThreshold)
                    {
                        result[i] = 0;
                    }
                    else
                    {
                        float u = (t - grooveThreshold) / (1f - grooveThreshold);
                        result[i] = 1 + Mathf.Min(heightLevels - 1, Mathf.FloorToInt(u * heightLevels));
                    }
                }
                return result;
            }

            private float LevelHeight(int level)
            {
                if (level < 0)
                {
                    return 0f; // タイルの外（壁面）
                }
                return baseHeight + reliefDepth * level / heightLevels;
            }

            // 隣のピクセルの段階。循環しない端では -1（壁面の高さ）を返す。
            private int NeighborLevel(int x, int y)
            {
                if (x < 0 || x >= width)
                {
                    if (!wrapEdges)
                    {
                        return -1;
                    }
                    x = (x + width) % width;
                }
                if (y < 0 || y >= height)
                {
                    if (!wrapEdges)
                    {
                        return -1;
                    }
                    y = (y + height) % height;
                }
                return levels[y * width + x];
            }

            private static bool SameColor(Color32 a, Color32 b)
            {
                return a.r == b.r && a.g == b.g && a.b == b.b;
            }

            private Color VertexColor(Color32 pixel)
            {
                Color color = new Color(pixel.r / 255f, pixel.g / 255f, pixel.b / 255f, 1f);
                return linear ? color.linear : color;
            }

            // 上面：同じ色・同じ高さが横に続く部分は1枚にまとめる
            private void AddTopFaces(int y)
            {
                int x = 0;
                while (x < width)
                {
                    int index = y * width + x;
                    int run = 1;
                    while (x + run < width
                        && levels[index + run] == levels[index]
                        && SameColor(pixels[index + run], pixels[index]))
                    {
                        run++;
                    }

                    float z = -LevelHeight(levels[index]);
                    float x0 = x * pixelWidth;
                    float x1 = (x + run) * pixelWidth;
                    float y0 = y * pixelHeight;
                    float y1 = (y + 1) * pixelHeight;
                    AddQuad(
                        new Vector3(x0, y0, z), new Vector3(x0, y1, z), new Vector3(x1, y1, z), new Vector3(x1, y0, z),
                        Vector3.back, VertexColor(pixels[index]));
                    x += run;
                }
            }

            // 上下方向の段差の側面（横に同条件が続く部分はまとめる）
            private void AddHorizontalEdgeSides(int y, int direction)
            {
                int x = 0;
                while (x < width)
                {
                    int index = y * width + x;
                    int level = levels[index];
                    int neighborLevel = NeighborLevel(x, y + direction);
                    if (LevelHeight(level) <= LevelHeight(neighborLevel))
                    {
                        x++;
                        continue;
                    }

                    int run = 1;
                    while (x + run < width)
                    {
                        int other = index + run;
                        if (levels[other] != level
                            || NeighborLevel(x + run, y + direction) != neighborLevel
                            || !SameColor(pixels[other], pixels[index]))
                        {
                            break;
                        }
                        run++;
                    }

                    float yEdge = (direction > 0 ? y + 1 : y) * pixelHeight;
                    float zTop = -LevelHeight(level);
                    float zLow = -LevelHeight(neighborLevel);
                    float x0 = x * pixelWidth;
                    float x1 = (x + run) * pixelWidth;
                    AddQuad(
                        new Vector3(x0, yEdge, zTop), new Vector3(x1, yEdge, zTop), new Vector3(x1, yEdge, zLow), new Vector3(x0, yEdge, zLow),
                        direction > 0 ? Vector3.up : Vector3.down, VertexColor(pixels[index]));
                    x += run;
                }
            }

            // 左右方向の段差の側面（縦に同条件が続く部分はまとめる）
            private void AddVerticalEdgeSides(int x, int direction)
            {
                int y = 0;
                while (y < height)
                {
                    int index = y * width + x;
                    int level = levels[index];
                    int neighborLevel = NeighborLevel(x + direction, y);
                    if (LevelHeight(level) <= LevelHeight(neighborLevel))
                    {
                        y++;
                        continue;
                    }

                    int run = 1;
                    while (y + run < height)
                    {
                        int other = (y + run) * width + x;
                        if (levels[other] != level
                            || NeighborLevel(x + direction, y + run) != neighborLevel
                            || !SameColor(pixels[other], pixels[index]))
                        {
                            break;
                        }
                        run++;
                    }

                    float xEdge = (direction > 0 ? x + 1 : x) * pixelWidth;
                    float zTop = -LevelHeight(level);
                    float zLow = -LevelHeight(neighborLevel);
                    float y0 = y * pixelHeight;
                    float y1 = (y + run) * pixelHeight;
                    AddQuad(
                        new Vector3(xEdge, y0, zTop), new Vector3(xEdge, y1, zTop), new Vector3(xEdge, y1, zLow), new Vector3(xEdge, y0, zLow),
                        direction > 0 ? Vector3.right : Vector3.left, VertexColor(pixels[index]));
                    y += run;
                }
            }

            // a,b,c,d は四角形の外周を順に結んだ頂点。巻き方向は法線から自動判定する。
            private void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, Color color)
            {
                int start = vertices.Count;
                vertices.Add(a);
                vertices.Add(b);
                vertices.Add(c);
                vertices.Add(d);
                for (int i = 0; i < 4; i++)
                {
                    normals.Add(normal);
                    colors.Add(color);
                }

                if (Vector3.Dot(Vector3.Cross(b - a, c - a), normal) > 0f)
                {
                    triangles.Add(start);
                    triangles.Add(start + 1);
                    triangles.Add(start + 2);
                    triangles.Add(start);
                    triangles.Add(start + 2);
                    triangles.Add(start + 3);
                }
                else
                {
                    triangles.Add(start);
                    triangles.Add(start + 2);
                    triangles.Add(start + 1);
                    triangles.Add(start);
                    triangles.Add(start + 3);
                    triangles.Add(start + 2);
                }
            }
        }
    }
}
