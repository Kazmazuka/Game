using System;
using UnityEngine;

namespace KazGame.Core
{
    public static class FloorTextureData
    {
        private const string PngBase64 = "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";

        public static Texture2D CreateReliefTexture()
        {
            Texture2D src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            src.LoadImage(Convert.FromBase64String(PngBase64));
            int repeat = 10;
            Texture2D tex = new Texture2D(src.width * repeat, src.height * repeat, TextureFormat.RGBA32, false);
            for (int y = 0; y < tex.height; y++)
            {
                for (int x = 0; x < tex.width; x++)
                {
                    tex.SetPixel(x, y, src.GetPixel(x % src.width, y % src.height));
                }
            }
            tex.Apply();
            tex.filterMode = FilterMode.Point;
            return tex;
        }

        /// <summary>床テクスチャ（32x32）そのもの。凸凹メッシュ生成などに使う。</summary>
        public static Texture2D CreateTexture()
        {
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.LoadImage(Convert.FromBase64String(PngBase64));
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Repeat;
            return tex;
        }

        public static Material CreateMaterial()
        {
            Texture2D tex = CreateTexture();
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            Material mat = new Material(shader);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
            mat.mainTextureScale = new Vector2(1f, 1f);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0f);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
            return mat;
        }
    }
}
