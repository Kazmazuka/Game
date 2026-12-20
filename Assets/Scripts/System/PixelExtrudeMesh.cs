using System.Collections.Generic;
using UnityEngine;

namespace KazGame.Core
{
    /// <summary>
    /// Texture2D の不透明ピクセルのシルエットを押し出して、厚みのあるメッシュを生成する汎用ユーティリティ。
    /// ・前面/背面: ピクセル色そのまま
    /// ・側面: ピクセル色を sideBrightness 倍に暗くした色
    /// ・色は頂点カラーで持つ（テクスチャは貼らない）。頂点カラー対応シェーダーで描画すること。
    /// ・メッシュは XY 平面に置かれ、厚みは Z 方向（-Z 側が前面）。Texture2D は Read/Write 有効が必須。
    /// ・Linear カラースペースのプロジェクトでは、頂点カラーを自動で Linear に変換する。
    /// </summary>
    public static class PixelExtrudeMesh
    {
        private const float DefaultAlphaThreshold = 0.5f;
        private const float DefaultSideBrightness = 0.6f;

        /// <summary>中心をピボットにして生成する簡易版。</summary>
        public static Mesh Build(Texture2D texture, float pixelSize, float thickness)
        {
            return Build(texture, pixelSize, thickness, new Vector2(0.5f, 0.5f), DefaultAlphaThreshold, DefaultSideBrightness);
        }

        /// <param name="texture">元の画像（Read/Write 有効）</param>
        /// <param name="pixelSize">1ピクセルの一辺の長さ（メートル）</param>
        /// <param name="thickness">厚み（メートル）。Z方向に -thickness/2 ～ +thickness/2</param>
        /// <param name="pivot">原点にする位置（画像に対する 0～1 の割合。(0,0)=左下）</param>
        /// <param name="alphaThreshold">この値(0～1)以上のアルファを不透明として扱う</param>
        /// <param name="sideBrightness">側面の明るさ倍率（0～1）</param>
        /// <returns>生成したメッシュ。失敗時は null</returns>
        public static Mesh Build(Texture2D texture, float pixelSize, float thickness, Vector2 pivot, float alphaThreshold, float sideBrightness)
        {
            if (texture == null)
            {
                Debug.LogError("PixelExtrudeMesh: texture が null です。");
                return null;
            }

            if (!texture.isReadable)
            {
                Debug.LogError("PixelExtrudeMesh: テクスチャ '" + texture.name + "' が Read/Write 無効です。");
                return null;
            }

            pixelSize = Mathf.Max(pixelSize, 0.0001f);
            thickness = Mathf.Max(thickness, 0.0001f);
            sideBrightness = Mathf.Clamp01(sideBrightness);

            int width = texture.width;
            int height = texture.height;
            Color32[] pixels = texture.GetPixels32();
            int threshold = Mathf.Clamp(Mathf.RoundToInt(alphaThreshold * 255f), 1, 255);
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;

            float half = thickness * 0.5f;
            float originX = pivot.x * width;
            float originY = pivot.y * height;

            List<Vector3> vertices = new List<Vector3>();
            List<Vector3> normals = new List<Vector3>();
            List<Color> colors = new List<Color>();
            List<int> triangles = new List<int>();

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    Color32 pixel = pixels[y * width + x];
                    if (pixel.a < threshold)
                    {
                        continue;
                    }

                    float x0 = (x - originX) * pixelSize;
                    float x1 = (x + 1 - originX) * pixelSize;
                    float y0 = (y - originY) * pixelSize;
                    float y1 = (y + 1 - originY) * pixelSize;

                    Color faceColor = ToVertexColor(pixel, 1f, linear);
                    Color sideColor = ToVertexColor(pixel, sideBrightness, linear);

                    // 前面（-Z）と背面（+Z）
                    AddQuad(vertices, normals, colors, triangles,
                        new Vector3(x0, y0, -half), new Vector3(x0, y1, -half), new Vector3(x1, y1, -half), new Vector3(x1, y0, -half),
                        Vector3.back, faceColor);
                    AddQuad(vertices, normals, colors, triangles,
                        new Vector3(x0, y0, half), new Vector3(x0, y1, half), new Vector3(x1, y1, half), new Vector3(x1, y0, half),
                        Vector3.forward, faceColor);

                    // 側面：隣が透明（または画像の外）の辺だけ生成
                    if (!IsSolid(pixels, width, height, x - 1, y, threshold))
                    {
                        AddQuad(vertices, normals, colors, triangles,
                            new Vector3(x0, y0, -half), new Vector3(x0, y0, half), new Vector3(x0, y1, half), new Vector3(x0, y1, -half),
                            Vector3.left, sideColor);
                    }
                    if (!IsSolid(pixels, width, height, x + 1, y, threshold))
                    {
                        AddQuad(vertices, normals, colors, triangles,
                            new Vector3(x1, y0, -half), new Vector3(x1, y0, half), new Vector3(x1, y1, half), new Vector3(x1, y1, -half),
                            Vector3.right, sideColor);
                    }
                    if (!IsSolid(pixels, width, height, x, y - 1, threshold))
                    {
                        AddQuad(vertices, normals, colors, triangles,
                            new Vector3(x0, y0, -half), new Vector3(x1, y0, -half), new Vector3(x1, y0, half), new Vector3(x0, y0, half),
                            Vector3.down, sideColor);
                    }
                    if (!IsSolid(pixels, width, height, x, y + 1, threshold))
                    {
                        AddQuad(vertices, normals, colors, triangles,
                            new Vector3(x0, y1, -half), new Vector3(x1, y1, -half), new Vector3(x1, y1, half), new Vector3(x0, y1, half),
                            Vector3.up, sideColor);
                    }
                }
            }

            Mesh mesh = new Mesh();
            mesh.name = "PixelExtrude";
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

        private static bool IsSolid(Color32[] pixels, int width, int height, int x, int y, int threshold)
        {
            if (x < 0 || y < 0 || x >= width || y >= height)
            {
                return false;
            }
            return pixels[y * width + x].a >= threshold;
        }

        private static Color ToVertexColor(Color32 pixel, float brightness, bool linear)
        {
            Color color = new Color(
                pixel.r / 255f * brightness,
                pixel.g / 255f * brightness,
                pixel.b / 255f * brightness,
                1f);
            return linear ? color.linear : color;
        }

        /// <summary>
        /// 四角形を1枚追加する。a,b,c,d は四角形の外周を順に結んだ頂点。
        /// 巻き方向は法線から自動判定する（法線側から見て表になるようにする）。
        /// </summary>
        private static void AddQuad(
            List<Vector3> vertices, List<Vector3> normals, List<Color> colors, List<int> triangles,
            Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, Color color)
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
