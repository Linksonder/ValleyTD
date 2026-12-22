using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Sizes a visual unit and optionally applies the shared monster palette.</summary>
public static class MonsterVisualPreparation
{
    public static void AddRunnerTrails(Transform root, float height)
    {
        var localHeight = height / Mathf.Max(.001f, root.lossyScale.y);
        for (int side = -1; side <= 1; side += 2)
        {
            var go = new GameObject("Runner air slipstream");
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(side * .24f, side < 0 ? .55f : .69f, -.10f) * localHeight;
            var trail = go.AddComponent<TrailRenderer>();
            trail.sharedMaterial = RunnerWake.Material;
            trail.shadowCastingMode = ShadowCastingMode.Off;
            trail.receiveShadows = false;
            trail.time = side < 0 ? .21f : .155f;
            trail.minVertexDistance = .035f;
            trail.widthMultiplier = Mathf.Clamp(height * .085f, .024f, .05f);
            trail.widthCurve = new AnimationCurve(new Keyframe(0, .15f), new Keyframe(.22f, 1), new Keyframe(1, 0));
            trail.startColor = new Color(.83f,.97f,1f,.76f);
            trail.endColor = new Color(.46f,.84f,1f,0f);
            go.AddComponent<RunnerWake>();
        }
    }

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

// Pooled runners must never draw a streak from their last exit to the new spawn.
internal sealed class RunnerWake : MonoBehaviour
{
    static Material material;
    static int users;
    public static Material Material => material != null ? material :
        (material = ValleyTD.ProjectileLab.ProjectileLabMaterials.Transparent(Color.white, 1f, softEdges:true));
    TrailRenderer trail;
    void Awake() { users++; trail = GetComponent<TrailRenderer>(); }
    void OnEnable() { trail.emitting = false; trail.Clear(); }
    void LateUpdate() { if (!trail.emitting) { trail.Clear(); trail.emitting = true; } }
    void OnDestroy() { if (--users == 0) Destroy(material); }
}
