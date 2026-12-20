using System.Collections.Generic;
using UnityEngine;

namespace KazGame.Core
{
    /// <summary>
    /// 単色マテリアルをコードで生成・キャッシュする。URP/Lit を優先し、無ければ代替シェーダーを使う。
    /// </summary>
    public class VoxelMaterialFactory
    {
        private readonly Dictionary<Color, Material> cache = new Dictionary<Color, Material>();
        private Shader shader;
        private bool shaderResolved;

        public Material Get(Color color)
        {
            Material material;
            if (cache.TryGetValue(color, out material))
            {
                return material;
            }

            ResolveShader();
            material = new Material(shader);
            material.name = "Voxel_" + ColorUtility.ToHtmlStringRGB(color);

            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }
            if (material.HasProperty("_Color"))
            {
                material.SetColor("_Color", color);
            }
            if (material.HasProperty("_Smoothness"))
            {
                material.SetFloat("_Smoothness", 0f);
            }
            if (material.HasProperty("_Glossiness"))
            {
                material.SetFloat("_Glossiness", 0f);
            }

            cache.Add(color, material);
            return material;
        }

        public void DestroyAll()
        {
            foreach (KeyValuePair<Color, Material> pair in cache)
            {
                if (pair.Value != null)
                {
                    Object.Destroy(pair.Value);
                }
            }
            cache.Clear();
        }

        private void ResolveShader()
        {
            if (shaderResolved)
            {
                return;
            }

            shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }
            if (shader == null)
            {
                shader = Shader.Find("Sprites/Default");
            }
            if (shader == null)
            {
                Debug.LogWarning("VoxelMaterialFactory: 使用可能なシェーダーが見つかりません。");
            }
            shaderResolved = true;
        }
    }
}
