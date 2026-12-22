using System;
using UnityEngine;
using UnityEngine.Rendering;
using ValleyTD.ProjectileLab;

/// <summary>Cosmetic Blender spore bolt: single orb, radial puff, then settling spores.</summary>
public sealed class SporeBoltVisual : MonoBehaviour
{
    private static Mesh mesh;
    private static Material shell, cloud, spark;
    private static float meshScale;
    private Transform orb, follow;
    private Transform[] puffs, specks;
    private Vector3 start, destination;
    private float elapsed, duration, ground;
    private bool hit;
    private Action impact;
    private MaterialPropertyBlock properties;
    private const float BurstSeconds = 16f / 24f;
    private const float projectileSize = .07f; // Matches the Blender spore bolt model's largest dimension.

    public static void Launch(Transform owner, Vector3 origin, Vector3 target, Transform follow, Action impact,
        float? flightDuration = null, float flightAge = 0f)
    {
        if (mesh == null)
        {
            var source = Resources.Load<GameObject>("Projectiles/SporeBolt");
            if (source == null) { Debug.LogError("Missing Blender SporeBolt model."); return; }
            var filter = source.GetComponentInChildren<MeshFilter>();
            // Render the imported mesh directly: player imports normally discard CPU vertex data.
            mesh = filter.sharedMesh;
            float radius = Mathf.Max(mesh.bounds.extents.x, mesh.bounds.extents.y, mesh.bounds.extents.z);
            meshScale = 1f / Mathf.Max(.00001f, radius);
            shell = MakeMaterial("Pink spore bolt", new Color(.88f, .04f, .44f), false);
            cloud = MakeMaterial("Translucent pink spores", new Color(.8f, .08f, .4f, .26f), true);
            spark = MakeMaterial("Small pink spores", new Color(1f, .22f, .61f), false);
        }
        var go = new GameObject("SporeBolt preview-matched projectile");
        go.transform.SetParent(owner, true);
        var view = go.AddComponent<SporeBoltVisual>();
        view.start = origin; view.destination = target; view.follow = follow; view.impact = impact;
        view.duration = flightDuration ?? Mathf.Clamp(Vector3.Distance(origin, target) / 4f, .2f, 1.2f);
        view.elapsed = Mathf.Clamp(flightAge, 0f, view.duration);
        view.ground = owner.position.y + .025f;
        view.orb = view.Part("Single pink orb", shell);
        view.orb.position = origin; view.orb.localScale = Vector3.one * (projectileSize * meshScale);
    }

    private static Material MakeMaterial(string name, Color color, bool transparent)
    {
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
        material.SetColor("_BaseColor", color); material.SetFloat("_Smoothness", .1f);
        if (transparent)
        {
            material.SetFloat("_Surface", 1); material.SetFloat("_ZWrite", 0);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); material.renderQueue = 3000;
        }
        return material;
    }

    private Transform Part(string name, Material material)
    {
        var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        part.transform.SetParent(transform, false);
        part.GetComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = part.GetComponent<MeshRenderer>();
        var materials = new Material[mesh.subMeshCount];
        for(int i=0;i<materials.Length;i++)materials[i]=material;
        renderer.sharedMaterials = materials;
        renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
        return part.transform;
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        if (!hit)
        {
            if (follow != null && !follow.gameObject.activeInHierarchy) follow = null;
            Vector3 normal = Vector3.ProjectOnPlane(start - destination, Vector3.up).normalized;
            if (normal == Vector3.zero) normal = Vector3.up;
            if (follow != null) destination = follow.position + normal * .09f;
            float flight = Mathf.Clamp01(elapsed / duration);
            float lift = Mathf.Min(.22f, Vector3.Distance(start, destination) * .06f);
            orb.position = Vector3.Lerp(start, destination, flight) + Vector3.up * (4f * lift * flight * (1f - flight));
            if (elapsed < duration) return;
            hit = true; elapsed = 0; orb.gameObject.SetActive(false); impact?.Invoke(); impact = null;
            if (follow != null)
                ProjectileContactMark.Spawn(transform.parent, follow, destination, normal,
                    new Color(.8f, .08f, .4f), .18f, 1.05f);
            puffs = new Transform[8]; specks = new Transform[14]; properties = new MaterialPropertyBlock();
            for (int i = 0; i < puffs.Length; i++) puffs[i] = Part("Translucent settling puff", cloud);
            for (int i = 0; i < specks.Length; i++) specks[i] = Part("Settling spore", spark);
        }
        float t = Mathf.Clamp01(elapsed / BurstSeconds);
        Animate(puffs, t, true); Animate(specks, t, false);
        if (t >= 1) Destroy(gameObject);
    }

    private void Animate(Transform[] parts, float t, bool puff)
    {
        float scatter = 1 - Mathf.Pow(1 - t, 3);
        for (int i = 0; i < parts.Length; i++)
        {
            float angle = i * 2.399963f;
            float radius = (.23f + (i % 4) * .07f) * scatter;
            var direction = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
            var side = new Vector3(-direction.z, 0, direction.x);
            var position = destination + direction * radius + side * (.12f * t * t);
            position.y = Mathf.Lerp(destination.y + .04f, ground, t * t);
            parts[i].position = position;
            float size = puff ? (.11f + (i % 3) * .025f) * Mathf.Sin(t * Mathf.PI) : .025f * (1 - t);
            parts[i].localScale = Vector3.one * (size * meshScale);
            if (puff)
            {
                properties.SetColor("_BaseColor", new Color(.8f, .08f, .4f, .32f * (1 - t)));
                parts[i].GetComponent<Renderer>().SetPropertyBlock(properties);
            }
        }
    }

    private void OnDisable() { Destroy(gameObject); }
}
