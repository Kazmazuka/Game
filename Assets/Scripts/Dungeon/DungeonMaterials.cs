using System.Collections.Generic;
using UnityEngine;
using KazGame.Core;

namespace KazGame.Dungeon
{
    /// <summary>ダンジョン用のマテリアル・テクスチャ生成ヘルパ。</summary>
    internal static class DungeonMaterials
    {
        static Material s_floorSource;
        static Shader s_litShader;

        /// <summary>FloorTextureData.CreateMaterial() の結果を1度だけ取得して使い回す（共有物は破棄しない）。</summary>
        public static Material GetFloorSource()
        {
            if (s_floorSource == null) s_floorSource = FloorTextureData.CreateMaterial();
            return s_floorSource;
        }

        public static Shader GetLitShader()
        {
            if (s_litShader != null) return s_litShader;

            Material fm = GetFloorSource();
            if (fm != null && fm.shader != null) s_litShader = fm.shader;
            if (s_litShader == null) s_litShader = Shader.Find("Universal Render Pipeline/Lit");
            if (s_litShader == null) s_litShader = Shader.Find("Standard");
            if (s_litShader == null) s_litShader = Shader.Find("Sprites/Default");
            return s_litShader;
        }

        /// <summary>
        /// ReliefTileMesh（頂点カラー）用マテリアル。テスト部屋の BrickWallPanels と同じ
        /// PixelVertexColorLit を使う（段差側面に陰影が付いて凸凹が見える）。
        /// </summary>
        public static Material CreateReliefMaterial(string name)
        {
            Shader shader = Resources.Load<Shader>("Shaders/PixelVertexColorLit");
            if (shader == null || !shader.isSupported)
                shader = Resources.Load<Shader>("Shaders/PixelVertexColor");
            if (shader == null || !shader.isSupported)
                shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null || !shader.isSupported)
                shader = Shader.Find("Sprites/Default");
            Material m = new Material(shader);
            m.name = name;
            return m;
        }

        public static Material CreateTextured(Texture tex, string name, float smoothness)
        {
            Material m = new Material(GetLitShader());
            m.name = name;
            ApplyTexture(m, tex);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
            if (m.HasProperty("_Color")) m.SetColor("_Color", Color.white);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            return m;
        }

        public static void ApplyTexture(Material m, Texture tex)
        {
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
        }

        /// <summary>メッシュ側のUVでタイリングを決めるため、マテリアルのタイリングを1,1に戻す。</summary>
        public static void ResetTiling(Material m)
        {
            if (m.HasProperty("_BaseMap"))
            {
                m.SetTextureScale("_BaseMap", Vector2.one);
                m.SetTextureOffset("_BaseMap", Vector2.zero);
            }
            if (m.HasProperty("_MainTex"))
            {
                m.SetTextureScale("_MainTex", Vector2.one);
                m.SetTextureOffset("_MainTex", Vector2.zero);
            }
        }

        /// <summary>
        /// BrickTextureData.Create() の固定壁テクスチャ（256x64）を取得し、Pointフィルタ＋Repeatにして返す。
        /// 戻り値の型が Texture でも Material でも動くよう object で受ける。
        /// 既存側の共有テクスチャを書き換えないよう、読み取り可能ならコピーを作る（コピーは owned に登録）。
        /// </summary>
        public static Texture CreateBrickTexture(List<Object> owned)
        {
            object created = BrickTextureData.Create();
            Texture tex = created as Texture;
            if (tex == null)
            {
                Material bm = created as Material;
                if (bm != null) tex = bm.mainTexture;
            }

            if (tex == null)
            {
                Texture2D fb = CreateFallbackBrick();
                owned.Add(fb);
                return fb;
            }

            Texture2D t2 = tex as Texture2D;
            if (t2 != null && t2.isReadable)
            {
                try
                {
                    Texture2D copy = new Texture2D(t2.width, t2.height, TextureFormat.RGBA32, true);
                    copy.SetPixels32(t2.GetPixels32());
                    copy.Apply(true);
                    copy.name = "DungeonBrick";
                    copy.filterMode = FilterMode.Point;
                    copy.wrapMode = TextureWrapMode.Repeat;
                    owned.Add(copy);
                    return copy;
                }
                catch (System.Exception)
                {
                    // 圧縮形式などでコピーできない場合は元テクスチャをそのまま使う
                }
            }

            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Repeat;
            return tex;
        }

        /// <summary>Create() が想定外の値を返した場合の保険用ドットレンガ（32x16）。</summary>
        static Texture2D CreateFallbackBrick()
        {
            const int W = 32;
            const int H = 16;
            Texture2D tex = new Texture2D(W, H, TextureFormat.RGBA32, true);
            Color32[] px = new Color32[W * H];
            Color32 mortar = new Color32(72, 66, 62, 255);

            for (int y = 0; y < H; y++)
            {
                int row = y / 4;
                int off = (row % 2 == 0) ? 0 : 8;
                for (int x = 0; x < W; x++)
                {
                    int bx = (x + off) % 16;
                    bool isMortar = (y % 4) == 3 || bx == 15;
                    if (isMortar)
                    {
                        px[y * W + x] = mortar;
                    }
                    else
                    {
                        int shade = ((row * 7 + ((x + off) / 16) * 13) % 5) * 6;
                        px[y * W + x] = new Color32((byte)(146 + shade), (byte)(70 + shade / 2), 56, 255);
                    }
                }
            }
            tex.SetPixels32(px);
            tex.Apply(true);
            tex.name = "DungeonBrickFallback";
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Repeat;
            return tex;
        }
    }
}
