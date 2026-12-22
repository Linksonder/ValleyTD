using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ValleyTD.ProjectileLab
{
    internal sealed class ProjectileArmorBurst : MonoBehaviour
    {
        const int Chips = 9;
        const int Sparks = 5;
        ParticleSystem particles;
        Material material, ringMaterial;
        Mesh chip;
        LineRenderer ring;
        float ringRadius;
        float age, duration;
        ProjectileGroundFlash strikeFlash;

        public static void Spawn(Transform parent, ProjectilePreset preset, Vector3 point, Vector3 normal)
        {
            SpawnBurst(parent, preset, point, normal, false);
        }

        public static void SpawnGround(Transform parent, ProjectilePreset preset, Vector3 point)
        {
            SpawnBurst(parent, preset, point, Vector3.up, true);
        }

        static void SpawnBurst(Transform parent, ProjectilePreset preset, Vector3 point, Vector3 normal, bool ground)
        {
            var root = new GameObject(ground ? "Javelin ground strike" : "Armor chips", typeof(ParticleSystem));
            root.transform.SetParent(parent, false);
            root.transform.position = point;
            root.AddComponent<ProjectileArmorBurst>().Initialize(preset,
                normal.sqrMagnitude > .001f ? normal.normalized : Vector3.up, ground);
        }

        void Initialize(ProjectilePreset preset, Vector3 normal, bool ground)
        {
            duration = ground ? .55f : Mathf.Max(.05f, preset.impactDuration);
            float radius = ground ? Mathf.Max(.25f, preset.javelinShockwaveRadius * .58f) : preset.impactRadius;
            if (preset.javelinPressureWave)
            {
                if (ground) radius *= 1.32f;
                strikeFlash = ProjectileGroundFlash.TryCreate(transform, new Color(1f, .74f, .33f),
                    radius, ground ? 1.65f : 1.25f, ground ? .17f : .095f);
            }
            particles = GetComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = Chips + Sparks;
            main.gravityModifier = .72f;
            main.startSize3D = true;
            main.startRotation3D = true;
            var emission = particles.emission;
            emission.enabled = false;
            var shape = particles.shape;
            shape.enabled = false;
            var spin = particles.rotationOverLifetime;
            spin.enabled = true;
            spin.separateAxes = true;
            spin.x = new ParticleSystem.MinMaxCurve(-11f, 11f);
            spin.y = new ParticleSystem.MinMaxCurve(-10f, 10f);
            spin.z = new ParticleSystem.MinMaxCurve(-8f, 8f);
            var fade = particles.colorOverLifetime;
            fade.enabled = true;
            fade.color = new Gradient
            {
                colorKeys = new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                alphaKeys = new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, .35f), new GradientAlphaKey(0f, 1f) }
            };
            chip = BuildChip();
            material = ProjectileLabMaterials.Transparent(new Color(1.33f, 1.33f, 1.33f), preset.impactOpacity);
            var renderer = GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.enableGPUInstancing = false;
            renderer.mesh = chip;
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.SetActiveVertexStreams(new List<ParticleSystemVertexStream>
            {
                ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Normal,
                ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV
            });
            particles.useAutoRandomSeed = false;
            particles.randomSeed = 941;
            particles.Simulate(0f, false, true, false);

            Vector3 axis = Mathf.Abs(Vector3.Dot(normal, Vector3.up)) > .95f ? Vector3.right : Vector3.up;
            Vector3 side = Vector3.Cross(normal, axis).normalized;
            Vector3 other = Vector3.Cross(normal, side);
            for (int i = 0; i < Chips + Sparks; i++)
            {
                bool spark = i >= Chips;
                float angle = i * 2.39996f;
                Vector3 radial = side * Mathf.Cos(angle) + other * Mathf.Sin(angle);
                Vector3 direction = (normal * (.45f + .12f * (i % 4)) + radial * .72f + Vector3.up * .22f).normalized;
                float size = radius * (.16f + .04f * (i % 3));
                Color fragments = ground
                    ? Color.Lerp(new Color(.29f, .19f, .12f), new Color(.76f, .61f, .43f), (i % 4) / 3f)
                    : Color.Lerp(new Color(.37f, .47f, .56f), new Color(.89f, .94f, 1f), (i % 4) / 3f);
                Color heat = Color.Lerp(new Color(1f, .64f, .25f), Color.white, (i % 3) * .28f);
                particles.Emit(new ParticleSystem.EmitParams
                {
                    position = transform.position + normal * .025f + radial * radius * .12f,
                    velocity = direction * (radius / duration) * (spark ? 3.7f : 2.0f + .4f * (i % 3)),
                    startSize3D = spark ? new Vector3(.45f, .45f, 1.9f) * size : Vector3.one * size,
                    startColor = spark ? heat : fragments,
                    rotation3D = spark ? Quaternion.LookRotation(direction).eulerAngles : new Vector3(i * 56f, i * 97f, i * 29f),
                    startLifetime = duration * (spark ? .40f + .08f * (i % 3) : .68f + .11f * (i % 4))
                }, 1);
            }
            if (ground && preset.javelinShockwaveRadius > 0f)
                CreateGroundRing(preset.javelinShockwaveRadius);
        }

        void CreateGroundRing(float radius)
        {
            ringRadius = radius;
            var root = new GameObject("Dust shockwave", typeof(LineRenderer));
            root.transform.SetParent(transform, false);
            root.transform.SetPositionAndRotation(transform.position + Vector3.up * .02f, Quaternion.Euler(90f, 0f, 0f));
            ring = root.GetComponent<LineRenderer>();
            ring.useWorldSpace = false;
            ring.alignment = LineAlignment.TransformZ;
            ring.loop = true;
            ring.positionCount = 40;
            ring.shadowCastingMode = ShadowCastingMode.Off;
            ring.receiveShadows = false;
            ringMaterial = ProjectileLabMaterials.Transparent(new Color(.82f, .72f, .58f), .76f, softEdges: true);
            ring.sharedMaterial = ringMaterial;
            for (int i = 0; i < ring.positionCount; i++)
            {
                float angle = i * 2f * Mathf.PI / ring.positionCount;
                float edge = .94f + .045f * Mathf.Sin(angle * 9f) + .025f * Mathf.Cos(angle * 13f);
                ring.SetPosition(i, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * edge);
            }
            UpdateRing();
        }

        void UpdateRing()
        {
            if (ring == null) return;
            float t = Mathf.Clamp01(age / .38f);
            ring.enabled = t < 1f;
            if (!ring.enabled) return;
            float fade = 1f - t;
            ring.transform.localScale = Vector3.one * (ringRadius * Mathf.Lerp(.12f, 1f, 1f - fade * fade * fade));
            ring.widthMultiplier = ringRadius * Mathf.Lerp(.08f, .15f, t);
            ProjectileLabMaterials.Opacity(ringMaterial, .76f * fade * fade);
        }

        static Mesh BuildChip()
        {
            var mesh = new Mesh { name = "Armor shard", hideFlags = HideFlags.HideAndDontSave };
            mesh.vertices = new[] { new Vector3(0f, 0f, .58f), new Vector3(-.43f, 0f, -.33f),
                new Vector3(.45f, 0f, -.18f), new Vector3(.04f, .32f, -.13f) };
            var white = new Color32(255, 255, 255, 255);
            mesh.colors32 = new[] { white, white, white, white };
            mesh.triangles = new[] { 0, 1, 2, 0, 3, 1, 1, 3, 2, 2, 3, 0 };
            mesh.RecalculateNormals();
            return mesh;
        }

        void Update() { Tick(Time.deltaTime); }

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f) return;
            age += deltaTime;
            if (strikeFlash != null && !strikeFlash.Tick(age)) strikeFlash = null;
            if (age >= duration)
            {
                ProjectileLabLifetime.Release(gameObject);
                return;
            }
            particles.Simulate(deltaTime, false, false, false);
            UpdateRing();
        }

        void OnDestroy()
        {
            ProjectileLabLifetime.Release(chip);
            strikeFlash?.Dispose();
            ProjectileLabLifetime.Release(material);
            ProjectileLabLifetime.Release(ringMaterial);
        }
    }
}
