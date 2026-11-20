using UnityEngine;
using UnityEngine.Rendering;

namespace ValleyTD.ProjectileLab
{
    // Bounded, additive floor effect. Each flash costs at most one quad renderer.
    internal sealed class ProjectileGroundFlash
    {
        const int MaxActive = 24;
        static readonly int Tint = Shader.PropertyToID("_Tint");
        static int active;
        static Mesh quad;
        static Material material;

        readonly MeshRenderer renderer;
        readonly MaterialPropertyBlock properties = new MaterialPropertyBlock();
        readonly Color tint;
        readonly float diameter, intensity, duration;
        bool disposed;

        ProjectileGroundFlash(Transform parent, Color tint, float radius, float intensity, float duration)
        {
            this.tint = tint;
            diameter = radius * 2.6f;
            this.intensity = intensity;
            this.duration = duration;
            var root = new GameObject("Ground flash", typeof(MeshFilter), typeof(MeshRenderer));
            root.layer = parent.gameObject.layer;
            root.transform.SetParent(parent, false);
            root.transform.localPosition = Vector3.up * .022f;
            root.GetComponent<MeshFilter>().sharedMesh = quad;
            renderer = root.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            active++;
            Tick(0f);
        }

        public static ProjectileGroundFlash TryCreate(Transform parent, Color color, float radius, float intensity, float duration)
        {
            if (active >= MaxActive || intensity <= 0f) return null;
            if (material == null)
            {
                var shader = Resources.Load<Shader>("ProjectileGroundFlash");
                if (shader == null || !shader.isSupported) return null;
                material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                quad = new Mesh { name = "Ground flash quad", hideFlags = HideFlags.HideAndDontSave };
                quad.vertices = new[] { new Vector3(-.5f, 0f, -.5f), new Vector3(.5f, 0f, -.5f),
                    new Vector3(.5f, 0f, .5f), new Vector3(-.5f, 0f, .5f) };
                quad.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
                quad.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            }
            return new ProjectileGroundFlash(parent, color, radius, intensity, Mathf.Max(.01f, duration));
        }

        public bool Tick(float age)
        {
            if (renderer == null || age >= duration)
            {
                Dispose();
                return false;
            }

            float t = Mathf.Clamp01(age / duration);
            float fade = 1f - t;
            float width = Mathf.Lerp(.55f, 1f, 1f - fade * fade) * diameter;
            renderer.transform.localScale = new Vector3(width, 1f, width);
            Color color = tint;
            color.a = intensity * fade * fade;
            properties.SetColor(Tint, color);
            renderer.SetPropertyBlock(properties);
            return true;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (renderer != null)
            {
                renderer.enabled = false;
                ProjectileLabLifetime.Release(renderer.gameObject);
            }
            if (--active != 0) return;
            ProjectileLabLifetime.Release(quad);
            ProjectileLabLifetime.Release(material);
            quad = null;
            material = null;
        }
    }
}
