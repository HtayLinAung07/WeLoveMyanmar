using System.Collections.Generic;
using UnityEngine;

namespace Eldoria
{
    public static class RuntimeMaterial
    {
        private static readonly Dictionary<int, Material> Cache = new Dictionary<int, Material>();
        public static Material Create(Color color, float smoothness = 0.12f)
        {
            int key = color.GetHashCode();
            Material material;
            if (Cache.TryGetValue(key, out material) && material != null) return material;
            Shader shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
            material = new Material(shader);
            material.color = color;
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", smoothness);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            if (material.HasProperty("_Cull")) material.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
            Cache[key] = material;
            return material;
        }
    }
}
