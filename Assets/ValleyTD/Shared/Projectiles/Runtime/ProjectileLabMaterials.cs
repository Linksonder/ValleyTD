using UnityEngine;

namespace ValleyTD.ProjectileLab
{
    public static class ProjectileLabMaterials
    {
        public static Material Transparent(Color color, float opacity, bool faceted = false, bool softEdges = false)
        {
            var material = new Material(Resources.Load<Shader>("ProjectileLabTransparent"));
            material.hideFlags = HideFlags.HideAndDontSave;
            color.a = Mathf.Clamp01(opacity);
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Lighting", faceted ? 1f : 0f);
            material.SetFloat("_SoftEdges", softEdges ? 1f : 0f);
            material.SetFloat("_Cull", faceted ? 2f : 0f);
            return material;
        }

        public static void Opacity(Material material, float opacity)
        {
            Color color = material.GetColor("_BaseColor");
            color.a = Mathf.Clamp01(opacity);
            material.SetColor("_BaseColor", color);
        }
    }
}
