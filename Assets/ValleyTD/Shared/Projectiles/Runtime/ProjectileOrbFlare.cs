using UnityEngine;
using UnityEngine.Rendering;

namespace ValleyTD.ProjectileLab
{
    internal sealed class ProjectileOrbFlare
    {
        const int MaxActive = 48;
        static readonly int Tint = Shader.PropertyToID("_Tint");
        static readonly int DepthOffset = Shader.PropertyToID("_DepthOffset");
        static readonly int Star = Shader.PropertyToID("_Star");
        static int active;
        static Material material;
        static Mesh quad;

        readonly Transform visual;
        readonly MeshRenderer renderer;
        readonly MaterialPropertyBlock properties = new MaterialPropertyBlock();
        readonly Color tint;
        readonly float diameter, pulseHz;
        bool disposed;

        ProjectileOrbFlare(Transform parent, Color color, float diameter, float intensity, float pulseHz,
            float depthOffset, float star)
        {
            this.diameter = Mathf.Max(.01f, diameter);
            this.pulseHz = Mathf.Max(0f, pulseHz);
            tint = color;
            var root = new GameObject("Orb flare", typeof(MeshFilter), typeof(MeshRenderer));
            root.layer = parent.gameObject.layer;
            visual = root.transform;
            visual.SetParent(parent, false);
            root.GetComponent<MeshFilter>().sharedMesh = quad;
            renderer = root.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            properties.SetFloat(DepthOffset, depthOffset);
            properties.SetFloat(Star, Mathf.Clamp01(star));
            SetIntensity(intensity);
            active++;
            Tick(0f);
        }

        public static ProjectileOrbFlare TryCreate(Transform parent, ProjectilePreset preset) =>
            TryCreate(parent, preset.color, preset.size * preset.orbFlareScale, preset.orbFlareIntensity,
                preset.orbFlarePulse, Mathf.Max(.01f, preset.size) * .51f, preset.orbFlareStar);

        public static ProjectileOrbFlare TryCreate(Transform parent, Color color, float diameter, float intensity,
            float pulseHz, float depthOffset, float star = 0f)
        {
            if (active >= MaxActive || intensity <= 0f) return null;
            if (material == null)
            {
                var shader = Resources.Load<Shader>("ProjectileOrbFlare");
                if (shader == null || !shader.isSupported) return null;
                material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                quad = new Mesh { name = "Orb flare quad", hideFlags = HideFlags.HideAndDontSave };
                quad.vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f),
                    new Vector3(.5f, .5f), new Vector3(-.5f, .5f) };
                quad.triangles = new[] { 0, 1, 2, 0, 2, 3 };
                // A billboard can rotate outside its original mesh plane.
                quad.bounds = new Bounds(Vector3.zero, Vector3.one * 1.42f);
            }
            return new ProjectileOrbFlare(parent, color, diameter, intensity, pulseHz, depthOffset, star);
        }

        public void SetIntensity(float intensity)
        {
            if (renderer == null) return;
            Color color = tint;
            color.a = Mathf.Max(0f, intensity);
            properties.SetColor(Tint, color);
            renderer.SetPropertyBlock(properties);
        }

        public void Tick(float age)
        {
            if (visual == null) return;
            float breath = 1f + .16f * Mathf.Sin(age * pulseHz * 2f * Mathf.PI);
            visual.localScale = Vector3.one * (diameter * breath);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            // The shot owns the renderer and destroys it with its other children.
            if (--active != 0) return;
            ProjectileLabLifetime.Release(quad);
            ProjectileLabLifetime.Release(material);
            quad = null;
            material = null;
        }
    }
}
