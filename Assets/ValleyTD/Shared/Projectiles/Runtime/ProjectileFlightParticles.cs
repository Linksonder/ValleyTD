using UnityEngine;

namespace ValleyTD.ProjectileLab
{
    /// <summary>World-space mesh particles. Copies its resources so sparks outlive the shot.</summary>
    public sealed class ProjectileFlightParticles : MonoBehaviour
    {
        Transform source;
        ParticleSystem system;
        Mesh mesh;
        Material material;
        Vector3 previous, size;
        float rate, lifetime, speed, spread, inherit, pending;
        bool streaks;
        System.Random random;

        public static ProjectileFlightParticles Create(Transform source, MeshFilter visual, ProjectilePreset preset)
        {
            var root = new GameObject("Flight particles");
            root.transform.SetParent(source.parent, false);
            var effect = root.AddComponent<ProjectileFlightParticles>();
            effect.source = source;
            effect.previous = source.position;
            effect.streaks = preset.flightParticleStreaks;
            float particleSize = Mathf.Max(.01f, preset.flightParticleSize);
            effect.size = effect.streaks
                ? new Vector3(.6f, .6f, 2.8f) * (preset.size * particleSize)
                : visual.transform.lossyScale * particleSize;
            effect.rate = Mathf.Max(0f, preset.flightParticleRate);
            effect.lifetime = Mathf.Max(.01f, preset.flightParticleLifetime);
            effect.speed = Mathf.Max(0f, preset.flightParticleSpeed);
            effect.spread = Mathf.Clamp01(preset.flightParticleSpread);
            effect.inherit = Mathf.Clamp01(preset.flightParticleInheritVelocity);
            effect.random = new System.Random(1729);
            effect.mesh = effect.streaks ? SporeMortarVisual.FacetedSphere() : Instantiate(visual.sharedMesh);
            Color tint = effect.streaks ? Color.Lerp(preset.color, Color.white, .4f) * 1.45f : preset.color;
            effect.material = ProjectileLabMaterials.Transparent(tint, preset.flightParticleOpacity, !effect.streaks);
            effect.system = root.AddComponent<ParticleSystem>();
            effect.system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = effect.system.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = effect.streaks ? 32 : 4096;
            main.startSize3D = true;
            main.startRotation3D = true;
            main.gravityModifier = effect.streaks ? 0f : .05f;
            var emission = effect.system.emission; emission.enabled = false;
            var shape = effect.system.shape; shape.enabled = false;
            var shrink = effect.system.sizeOverLifetime;
            shrink.enabled = true;
            shrink.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
            var fade = effect.system.colorOverLifetime;
            fade.enabled = true;
            fade.color = new Gradient
            {
                colorKeys = new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                alphaKeys = new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(.8f, .3f), new GradientAlphaKey(0f, 1f) }
            };
            var renderer = root.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.enableGPUInstancing = false;
            renderer.SetActiveVertexStreams(new System.Collections.Generic.List<ParticleSystemVertexStream>
            {
                ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Normal,
                ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV
            });
            renderer.mesh = effect.mesh;
            renderer.sharedMaterial = effect.material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            effect.system.useAutoRandomSeed = false;
            effect.system.randomSeed = 1729;
            return effect;
        }

        public void StopEmitting() => source = null;

        // LateUpdate observes the position after the projectile has advanced.
        void LateUpdate() { Tick(Time.deltaTime); }
        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f || system == null) return;
            system.Simulate(deltaTime, false, false, false);
            if (source != null)
            {
                Vector3 position = source.position;
                Vector3 velocity = (position - previous) / deltaTime;
                float before = pending;
                pending += rate * deltaTime;
                int count = Mathf.Min(4096, Mathf.FloorToInt(pending));
                pending -= Mathf.Floor(pending);
                for (int i = 0; i < count; i++)
                {
                    float along = rate > 0f ? Mathf.Clamp01((i + 1f - before) / (rate * deltaTime)) : 1f;
                    float z = Range(-1f, 1f), angle = Range(0f, Mathf.PI * 2f);
                    float radial = Mathf.Sqrt(1f - z * z);
                    Vector3 outward = new Vector3(radial * Mathf.Cos(angle), z, radial * Mathf.Sin(angle));
                    Vector3 drift = Vector3.Lerp(-source.forward, outward, spread).normalized * speed * Range(.5f, 1.5f);
                    Vector3 particleVelocity = velocity * inherit + drift;
                    Vector3 rotation = streaks
                        ? Quaternion.LookRotation(particleVelocity.sqrMagnitude > .001f ? particleVelocity : source.forward).eulerAngles
                        : new Vector3(Range(0f, 360f), Range(0f, 360f), Range(0f, 360f));
                    var particle = new ParticleSystem.EmitParams
                    {
                        position = Vector3.Lerp(previous, position, along),
                        velocity = particleVelocity,
                        startSize3D = size * Range(.6f, 1.2f),
                        startLifetime = lifetime * Range(.7f, 1f),
                        rotation3D = rotation,
                        startColor = Color.white
                    };
                    system.Emit(particle, 1);
                }
                previous = position;
            }
            else if (system.particleCount == 0) ProjectileLabLifetime.Release(gameObject);
        }

        float Range(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());
        void OnDestroy()
        {
            if (mesh != null) ProjectileLabLifetime.Release(mesh);
            if (material != null) ProjectileLabLifetime.Release(material);
        }
    }
}
