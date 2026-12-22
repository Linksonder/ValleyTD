using System.Collections.Generic;
using UnityEngine;

namespace ValleyTD.ProjectileLab
{
    // Procedural, faceted shapes: no imported art required for the first look pass.
    public sealed class SporeMortarVisual : MonoBehaviour
    {
        public bool IsImpact { get; private set; }
        readonly List<Transform> pieces = new List<Transform>();
        readonly List<Vector3> positions = new List<Vector3>();
        readonly List<Vector3> scales = new List<Vector3>();
        Material material;
        Mesh mesh;
        float age, duration, radius, opacity;
        int lobes;

        public void Initialize(ProjectilePreset preset, bool impact)
        {
            IsImpact = impact;
            duration = Mathf.Max(.1f, preset.cloudDuration);
            radius = Mathf.Max(.05f, preset.impactRadius);
            mesh = FacetedSphere();
            opacity = preset.impactOpacity;
            material = impact ? ProjectileLabMaterials.Transparent(preset.color, opacity, true)
                : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", preset.color);
            if (!impact)
            {
                material.SetFloat("_Smoothness", .05f);
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", preset.color * .2f);
            }
            var random = new System.Random(1729);
            if (!impact)
            {
                Add("Spore core", Vector3.zero, Vector3.one * preset.size);
                return;
            }
            // Flattened splash disc, with low bubbles and airborne droplets above it.
            Add("Ground splash", Vector3.up * .015f, new Vector3(radius * 2f, .04f, radius * 2f));
            lobes = Mathf.Clamp(preset.cloudLobes, 4, 40);
            for (int i = 0; i < lobes; i++)
            {
                float angle = i * 2.39996f;
                float distance = Mathf.Sqrt((i + .5f) / lobes) * radius * .8f;
                float size = radius * (.32f + (float)random.NextDouble() * .38f);
                float height = preset.cloudHeight * (1f - distance / radius) * (.65f + (float)random.NextDouble() * .5f);
                Add("Cloud lobe", new Vector3(Mathf.Cos(angle) * distance, height * .4f, Mathf.Sin(angle) * distance),
                    new Vector3(size * 1.5f, height, size * 1.5f));
            }
            for (int i = 0; i < Mathf.Clamp(preset.satelliteCount, 0, 24); i++)
            {
                float angle = i * 2.39996f;
                Add("Splash droplet", new Vector3(Mathf.Cos(angle) * radius, preset.cloudHeight * (1f + (float)random.NextDouble()), Mathf.Sin(angle) * radius),
                    Vector3.one * radius * .12f);
            }
            AnimateImpact(0f);
        }

        void Add(string label, Vector3 position, Vector3 scale)
        {
            var piece = new GameObject(label, typeof(MeshFilter), typeof(MeshRenderer));
            piece.transform.SetParent(transform, false);
            piece.transform.localPosition = position;
            piece.transform.localScale = scale;
            piece.GetComponent<MeshFilter>().sharedMesh = mesh;
            piece.GetComponent<MeshRenderer>().sharedMaterial = material;
            pieces.Add(piece.transform); positions.Add(position); scales.Add(scale);
        }

        void Update() { Tick(Time.deltaTime); }
        public void Tick(float deltaTime)
        {
            age += deltaTime;
            if (IsImpact)
            {
                AnimateImpact(Mathf.Clamp01(age / duration));
                if (age >= duration) ProjectileLabLifetime.Release(gameObject);
            }
        }

        void AnimateImpact(float t)
        {
            ProjectileLabMaterials.Opacity(material, opacity * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.35f, 1f, t))));
            float grow = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / .18f));
            float settle = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.4f, 1f, t));
            for (int i = 0; i < pieces.Count; i++)
            {
                bool droplet = i > lobes;
                float flight = Mathf.Clamp01(t / (.46f + .035f * (i % 5)));
                float height = droplet ? 4f * flight * (1f - flight) : grow * settle;
                var p = positions[i];
                float spread = droplet ? flight : .4f + .6f * grow;
                pieces[i].localPosition = new Vector3(p.x * spread, p.y * height, p.z * spread);
                var s = scales[i] * (droplet ? 1f - flight * flight : grow * settle);
                if (!droplet) s.y *= settle;
                pieces[i].localScale = s;
            }
        }

        public static Mesh FacetedSphere(int subdivisions = 1)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            Vector3[] ring = { Vector3.forward, Vector3.right, Vector3.back, Vector3.left };
            for (int i = 0; i < 4; i++)
            {
                Subdivide(Vector3.up, ring[i], ring[(i + 1) % 4], subdivisions, vertices, triangles);
                Subdivide(Vector3.down, ring[(i + 1) % 4], ring[i], subdivisions, vertices, triangles);
            }
            var result = new Mesh { name = "Spore faceted sphere" };
            // Mesh particles consume packed vertex colors. Float32 colors get
            // interpreted as bytes by the particle path (white becomes dark blue).
            var colors = new Color32[vertices.Count];
            for (int i = 0; i < colors.Length; i++) colors[i] = new Color32(255, 255, 255, 255);
            result.SetVertices(vertices); result.colors32 = colors;
            result.SetTriangles(triangles, 0); result.RecalculateNormals(); result.RecalculateBounds();
            return result;
        }
        static void Subdivide(Vector3 a, Vector3 b, Vector3 c, int remaining, List<Vector3> v, List<int> indices)
        {
            if (remaining <= 0)
            {
                Triangle(a, b, c, v, indices);
                return;
            }
            Vector3 ab = (a + b).normalized, bc = (b + c).normalized, ca = (c + a).normalized;
            Subdivide(a, ab, ca, remaining - 1, v, indices);
            Subdivide(ab, b, bc, remaining - 1, v, indices);
            Subdivide(ca, bc, c, remaining - 1, v, indices);
            Subdivide(ab, bc, ca, remaining - 1, v, indices);
        }
        static void Triangle(Vector3 a, Vector3 b, Vector3 c, List<Vector3> v, List<int> indices)
        {
            int n = v.Count;
            v.Add(a * .5f); v.Add(b * .5f); v.Add(c * .5f);
            indices.Add(n); indices.Add(n + 1); indices.Add(n + 2);
        }
        void OnDestroy()
        {
            if (material != null) ProjectileLabLifetime.Release(material);
            if (mesh != null) ProjectileLabLifetime.Release(mesh);
        }
    }
}
