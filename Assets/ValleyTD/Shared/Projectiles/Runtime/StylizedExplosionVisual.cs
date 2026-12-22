using UnityEngine;

namespace ValleyTD.ProjectileLab
{
    /// <summary>
    /// First-pass explosion kept in one script while the look is being developed.
    /// Four layers: flash, expanding ground ring, staggered rising puffs, ballistic sparks.
    /// Tick is the only clock: native Particle Systems are manually simulated so the lab
    /// can play exactly the same effect outside Play Mode. No damage or status effects.
    /// See docs/PROJECTILE_EFFECT_REUSE_NOTES.md before extracting a shared framework.
    /// </summary>
    public sealed class StylizedExplosionVisual : MonoBehaviour
    {
        ParticleSystem flash, smoke, sparks;
        LineRenderer ring;
        ProjectileGroundFlash groundFlash;
        Mesh mesh, smokeMesh;
        Material flashMaterial, hotMaterial, smokeMaterial, ringMaterial;
        float age, duration, radius, opacity;
        float flashDuration, coreLight;
        Color coreColor;
        bool smokeEmitted;
        int emittedPuffs;
        System.Random smokeRandom;
        ProjectilePreset settings;

        public static void Spawn(Transform parent, ProjectilePreset preset, Vector3 position)
        {
            var root = new GameObject("Stylized explosion - flash, smoke, sparks, ring");
            root.transform.SetParent(parent, false);
            root.transform.position = position;
            root.AddComponent<StylizedExplosionVisual>().Initialize(preset);
        }

        void Initialize(ProjectilePreset preset)
        {
            // Own a copy: this effect can outlive both a shot and a preset edit.
            settings = Instantiate(preset);
            settings.hideFlags = HideFlags.HideAndDontSave;
            duration = Mathf.Max(.1f, preset.explosionDuration);
            radius = Mathf.Max(.01f, preset.impactRadius);
            opacity = preset.impactOpacity;
            mesh = SporeMortarVisual.FacetedSphere();
            if (preset.explosionSmoke) smokeMesh = SporeMortarVisual.FacetedSphere(2);
            smokeRandom = new System.Random(871);
            smokeEmitted = !preset.explosionSmoke;
            flashDuration = Mathf.Max(.01f, preset.explosionFlashDuration);
            coreLight = preset.explosionFlash && preset.explosionSmoke ? Mathf.Max(0f, preset.explosionCoreLight) : 0f;
            coreColor = Color.Lerp(preset.explosionHotColor, Color.white, .22f);
            flashMaterial = ProjectileLabMaterials.Transparent(new Color(1.45f, 1.45f, 1.45f), opacity);
            hotMaterial = ProjectileLabMaterials.Transparent(Color.white, opacity);
            smokeMaterial = ProjectileLabMaterials.Transparent(Color.white, opacity, true);
            if (coreLight > 0f)
            {
                smokeMaterial.EnableKeyword("_SMOKE_CORE_LIGHT");
                smokeMaterial.SetColor("_CoreLightColor", preset.explosionHotColor);
                UpdateCoreLight();
            }
            if (preset.explosionErosion > 0f)
            {
                smokeMaterial.EnableKeyword("_SMOKE_EROSION");
                smokeMaterial.SetFloat("_ErosionAmount", Mathf.Clamp01(preset.explosionErosion));
                smokeMaterial.SetFloat("_ErosionSpeed", Mathf.Max(.1f, preset.explosionErosionSpeed));
                smokeMaterial.SetFloat("_NoiseScale", Mathf.Max(.1f, preset.explosionNoiseScale));
                Vector3 origin = transform.position;
                smokeMaterial.SetVector("_ErosionOrigin", new Vector4(origin.x, origin.y, origin.z, 0f));
            }
            ringMaterial = ProjectileLabMaterials.Transparent(preset.explosionHotColor, opacity);
            flash = System("Flash", flashMaterial, .01f, coreColor, preset.explosionHotColor);
            smoke = System("Smoke puffs", smokeMaterial, 0f,
                Color.Lerp(preset.explosionSmokeColor, preset.explosionHotColor, .24f), preset.explosionSmokeColor,
                erosion: preset.explosionErosion > 0f);
            if (smokeMesh != null) smoke.GetComponent<ParticleSystemRenderer>().mesh = smokeMesh;
            sparks = System("Sparks", hotMaterial, .45f, Color.white, preset.explosionHotColor);
            var flashSize = flash.sizeOverLifetime;
            flashSize.size = Curve(new Keyframe(0f, .52f), new Keyframe(.12f, 1.14f),
                new Keyframe(.36f, 1f), new Keyframe(1f, .32f));
            var flashColor = flash.colorOverLifetime;
            flashColor.color = new Gradient
            {
                colorKeys = new[] { new GradientColorKey(Color.Lerp(coreColor, Color.white, .55f), 0f),
                    new GradientColorKey(coreColor, .16f), new GradientColorKey(preset.explosionHotColor, .45f),
                    new GradientColorKey(preset.explosionHotColor * .55f, 1f) },
                alphaKeys = new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(.95f, .22f),
                    new GradientAlphaKey(.4f, .65f), new GradientAlphaKey(0f, 1f) }
            };
            var smokeSize = smoke.sizeOverLifetime;
            smokeSize.size = Curve(new Keyframe(0f, .35f), new Keyframe(.12f, 1f), new Keyframe(.5f, 1.25f), new Keyframe(1f, .8f));
            if (preset.explosionFlash)
            {
                if (preset.groundImpact)
                    groundFlash = ProjectileGroundFlash.TryCreate(transform, preset.explosionHotColor,
                        radius, preset.explosionGroundFlash * 1.3f, flashDuration * 1.6f);
                Emit(flash, Vector3.up * radius * .32f, Vector3.up * radius * .75f,
                    radius * 1.02f, flashDuration * 2.6f, Color.white);
                // Keep the hot lobes close enough for smoke to frame and partially cover them.
                for (int i = 0; i < 8; i++)
                {
                    float angle = i * 2.39996f;
                    var radial = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    float height = .20f + .12f * (i % 4);
                    Emit(flash, radius * (.28f * radial + height * Vector3.up),
                        radius * (.61f * radial + .85f * Vector3.up), radius * (.46f + .12f * (i % 3)),
                        flashDuration * (1.9f + .3f * (i % 3)), Color.white);
                }
            }
            // Low, fast skirt of dust ahead of the slower rising smoke.
            if (preset.groundImpact && preset.explosionSmoke && preset.explosionShockwave)
            {
                for (int i = 0; i < 10; i++)
                {
                    float angle = i * 2.39996f;
                    var radial = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    float life = .23f + .035f * (i % 4);
                    Emit(smoke, radial * (.24f * radius) + Vector3.up * .05f,
                        radial * (radius / life) + Vector3.up * (.35f + .13f * (i % 3)),
                        radius * (.26f + .06f * (i % 3)), life, new Color(1f, .94f, .84f, .72f));
                }
            }
            // Fast initial spray, then let the embers slow down close to the impact.
            var velocity = sparks.velocityOverLifetime;
            velocity.enabled = true;
            velocity.speedModifier = Curve(new Keyframe(0f, 1.2f), new Keyframe(.32f, .48f), new Keyframe(1f, .16f));
            var random = new System.Random(518);
            for (int i = 0; i < (preset.explosionSparkBurst ? Mathf.Clamp(preset.explosionSparks, 0, 512) : 0); i++)
            {
                float angle = (float)random.NextDouble() * Mathf.PI * 2f;
                float lift = (i % 4 == 0 ? 1.15f : .16f) + (float)random.NextDouble() * .6f;
                Vector3 direction = new Vector3(Mathf.Cos(angle), lift, Mathf.Sin(angle)).normalized;
                Emit(sparks, direction * radius * .35f + Vector3.up * .2f, direction * Mathf.Max(0f, preset.explosionSparkSpeed) * (.9f + (float)random.NextDouble() * .9f),
                    radius * (.045f + (float)random.NextDouble() * .06f),
                    Mathf.Max(.01f, preset.explosionSparkLifetime) * (.65f + (float)random.NextDouble() * .35f), Color.white);
            }
            var ringRoot = new GameObject("Ground shockwave", typeof(LineRenderer));
            ringRoot.transform.SetParent(transform, false);
            ring = ringRoot.GetComponent<LineRenderer>();
            ring.sharedMaterial = ringMaterial;
            ring.useWorldSpace = false;
            ring.loop = true;
            ring.positionCount = 48;
            ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            UpdateRing();
        }

        ParticleSystem System(string label, Material material, float gravity, Color start, Color end, bool erosion = false)
        {
            var root = new GameObject(label, typeof(ParticleSystem));
            root.transform.SetParent(transform, false);
            var ps = root.GetComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 512;
            main.gravityModifier = gravity;
            var emission = ps.emission; emission.enabled = false;
            var shape = ps.shape; shape.enabled = false;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = Curve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
            var color = ps.colorOverLifetime;
            color.enabled = true;
            color.color = new Gradient
            {
                colorKeys = new[] { new GradientColorKey(start, 0f), new GradientColorKey(start, .2f), new GradientColorKey(end, .65f), new GradientColorKey(end, 1f) },
                alphaKeys = new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(.85f, .45f), new GradientAlphaKey(0f, 1f) }
            };
            var renderer = root.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            // Our lightweight shader uses ordinary vertex streams, not Unity's
            // procedural particle-instancing buffer.
            renderer.enableGPUInstancing = false;
            var streams = new System.Collections.Generic.List<ParticleSystemVertexStream>
            {
                ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Normal,
                ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV
            };
            // Unity packs normalized particle age after UV in TEXCOORD0.z.
            if (erosion) streams.Add(ParticleSystemVertexStream.AgePercent);
            renderer.SetActiveVertexStreams(streams);
            renderer.mesh = mesh;
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.useAutoRandomSeed = false;
            ps.randomSeed = 518;
            // Initialize native simulation before manual Emit. The first Simulate
            // otherwise resets the freshly emitted flash and spark burst in Edit Mode.
            ps.Simulate(0f, false, true, false);
            return ps;
        }

        static ParticleSystem.MinMaxCurve Curve(params Keyframe[] keys) => new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(keys));
        static void Emit(ParticleSystem ps, Vector3 position, Vector3 velocity, float size, float lifetime, Color color)
        {
            ps.Emit(new ParticleSystem.EmitParams { position = position, velocity = velocity,
                startSize = size, startLifetime = lifetime, startColor = color }, 1);
        }

        void EmitSmoke()
        {
            int count = Mathf.Clamp(settings.explosionPuffs, 1, 128);
            // Start with the low outward burst, then build the rising center.
            float birthWindow = Mathf.Min(.38f, duration * .20f);
            int desired = Mathf.Min(count, 1 + Mathf.FloorToInt(count * Mathf.Clamp01(
                (age - Mathf.Max(0f, settings.explosionSmokeDelay)) / birthWindow)));
            for (int i = emittedPuffs; i < desired; i++)
            {
                float crown = (i + .5f) / count;
                float angle = i * 2.39996f;
                float distance = Mathf.Sqrt(1f - crown);
                Vector3 outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                float scale = .4f + (float)smokeRandom.NextDouble() * .63f;
                Color tint = Color.Lerp(Color.white, new Color(.48f, .30f, .20f), (float)smokeRandom.NextDouble());
                // Erosion is driven by each particle's normalized age. A longer
                // lifetime lets the rising center hold its shape after the base breaks up.
                float lifetime = duration * (Mathf.Lerp(.51f, .95f, crown) + (float)smokeRandom.NextDouble() * .12f);
                Emit(smoke, outward * distance * radius * .56f + Vector3.up * radius * (.10f + crown * .65f),
                    outward * radius * (.22f + .42f * distance) + Vector3.up * settings.explosionRise * (.25f + crown * 1.5f),
                    radius * scale, lifetime, tint);
            }
            emittedPuffs = desired;
            smokeEmitted = emittedPuffs >= count;
        }

        void Update() { Tick(Time.deltaTime); }
        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f) return;
            age += deltaTime;
            if (coreLight > 0f) UpdateCoreLight();
            if (groundFlash != null && !groundFlash.Tick(age)) groundFlash = null;
            if (!smokeEmitted && age >= Mathf.Max(0f, settings.explosionSmokeDelay)) EmitSmoke();
            flash.Simulate(deltaTime, false, false, false);
            smoke.Simulate(deltaTime, false, false, false);
            sparks.Simulate(deltaTime, false, false, false);
            UpdateRing();
            // Let all layers finish even when a user types a long spark/flash lifetime.
            if (smokeEmitted && !ring.enabled && groundFlash == null && flash.particleCount == 0 &&
                smoke.particleCount == 0 && sparks.particleCount == 0)
                ProjectileLabLifetime.Release(gameObject);
        }

        void UpdateCoreLight()
        {
            float t = Mathf.Clamp01(age / (flashDuration * 2.6f));
            float pulse = Mathf.SmoothStep(.65f, 1f, Mathf.Clamp01(t * 6f)) *
                (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.2f, 1f, t)));
            Vector3 center = transform.TransformPoint(Vector3.up * radius * (.32f + .3f * t));
            smokeMaterial.SetVector("_CoreLightPosition", new Vector4(center.x, center.y, center.z, 1f / radius));
            smokeMaterial.SetFloat("_CoreLightIntensity", coreLight * pulse);
        }

        void UpdateRing()
        {
            float t = Mathf.Clamp01(age / Mathf.Max(.01f, settings.explosionShockwaveDuration));
            ring.enabled = settings.explosionShockwave && t < 1f;
            if (!ring.enabled) return;
            float remaining = 1f - t;
            float front = radius * Mathf.Lerp(.25f, 1.5f, 1f - remaining * remaining * remaining);
            ring.startWidth = ring.endWidth = radius * .14f * remaining * remaining;
            ProjectileLabMaterials.Opacity(ringMaterial, opacity * (1f - Mathf.SmoothStep(0f, 1f, t)));
            for (int i = 0; i < ring.positionCount; i++)
            {
                float angle = i * Mathf.PI * 2f / ring.positionCount;
                float r = front * (i % 2 == 0 ? 1f : 1f - .04f * remaining);
                ring.SetPosition(i, new Vector3(Mathf.Cos(angle) * r, .04f, Mathf.Sin(angle) * r));
            }
        }

        void OnDestroy()
        {
            groundFlash?.Dispose();
            ProjectileLabLifetime.Release(mesh);
            ProjectileLabLifetime.Release(smokeMesh);
            ProjectileLabLifetime.Release(flashMaterial);
            ProjectileLabLifetime.Release(hotMaterial);
            ProjectileLabLifetime.Release(smokeMaterial);
            ProjectileLabLifetime.Release(ringMaterial);
            ProjectileLabLifetime.Release(settings);
        }
    }
}
