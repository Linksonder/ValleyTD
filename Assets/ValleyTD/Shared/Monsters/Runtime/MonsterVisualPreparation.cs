using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Sizes a visual unit and optionally applies the shared monster palette.</summary>
public static class MonsterVisualPreparation
{
    public static float Prepare(GameObject monster, Material paletteMaterial, float targetHeight, float heightScale = 1f)
    {
        Renderer[] renderers = monster.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return 0f;

        Bounds bounds = renderers[0].bounds;
        foreach (Renderer renderer in renderers)
        {
            bounds.Encapsulate(renderer.bounds);
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = true;
            if (paletteMaterial == null) continue;
            Material[] materials = renderer.sharedMaterials;
            System.Array.Fill(materials, paletteMaterial);
            renderer.sharedMaterials = materials;
        }
        if (bounds.size.y <= Mathf.Epsilon) return 0f;
        float scale = Mathf.Max(0.1f, targetHeight * heightScale) / bounds.size.y;
        monster.transform.localScale *= scale;
        return (monster.transform.position.y - bounds.min.y) * scale;
    }
}
