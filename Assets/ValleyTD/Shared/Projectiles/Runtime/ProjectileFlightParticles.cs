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

        LineRenderer muzzleWave, tipWave;
        Material air;
        ProjectileOrbFlare muzzleFlash;
        float ground, age;
        Vector3 lateral;

        public static ProjectileFlightParticles Create(Transform source, MeshFilter visual, ProjectilePreset preset, float groundHeight, Vector3 destination, float flightAge)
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
            effect.mesh = effect.streaks || preset.javelinPressureWave ? SporeMortarVisual.FacetedSphere() : Instantiate(visual.sharedMesh);
            Color tint = effect.streaks ? Color.Lerp(preset.color, Color.white, .4f) * 1.45f : preset.color;
            if (preset.javelinPressureWave)
            {
                effect.size = new Vector3(1.35f, .75f, 1f) * particleSize;
                tint = new Color(.78f, .63f, .43f);
                effect.ground = groundHeight;
                Vector3 travel = destination - source.position;
                effect.lateral = Vector3.Cross(Vector3.up, travel).normalized;
                effect.air = ProjectileLabMaterials.Transparent(new Color(.87f,.96f,1f), .55f, softEdges:true);
                effect.muzzleWave = effect.Wave("Bow release", source.position, travel);
                effect.tipWave = effect.Wave("Bolt pressure", source.position, travel);
            }
            if (preset.cannonMuzzleBlast) tint = preset.muzzleSmokeColor;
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
            if (preset.cannonMuzzleBlast && flightAge < .12f)
                effect.FireCannon(source.position, destination, flightAge, preset.muzzleFlashColor);
            return effect;
        }

        void FireCannon(Vector3 origin, Vector3 destination, float flightAge, Color flashColor)
        {
            // Leave the blast at the barrel while the shell and recoil move away.
            Vector3 forward = Vector3.ProjectOnPlane(destination - origin, Vector3.up).normalized;
            if (forward.sqrMagnitude < .001f) return;
            forward = (forward + Vector3.up * .32f).normalized;
            age = flightAge;
            air = ProjectileLabMaterials.Transparent(Color.Lerp(flashColor, Color.white, .5f), .46f, softEdges:true);
            muzzleWave = Wave("Cannon discharge", origin + forward * .14f, forward);
            muzzleFlash = ProjectileOrbFlare.TryCreate(muzzleWave.transform, flashColor,
                2.8f, 3f, 0f, .08f, .35f);
            system.Simulate(0f, false, true, false);
            for (int i = 0; i < 9; i++)
            {
                float angle = i * 2.39996f;
                Vector3 radial = muzzleWave.transform.right * Mathf.Cos(angle) + muzzleWave.transform.up * Mathf.Sin(angle);
                system.Emit(new ParticleSystem.EmitParams {
                    position = origin + forward * .12f + radial * .065f,
                    velocity = forward * Range(.85f, 2.1f) + radial * Range(.55f, 1.35f) + Vector3.up * .65f,
                    startSize3D = Vector3.one * Range(.18f, .35f),
                    startLifetime = Range(.22f, .4f),
                    startColor = Color.white
                }, 1);
            }
        }

        LineRenderer Wave(string label, Vector3 origin, Vector3 direction)
        {
            var line = new GameObject(label, typeof(LineRenderer)).GetComponent<LineRenderer>();
            line.transform.SetParent(transform,false);
            line.transform.SetPositionAndRotation(origin,Quaternion.LookRotation(direction));
            line.sharedMaterial = air;
            line.useWorldSpace = false;
            line.loop = true;
            line.positionCount = 32;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            for(int i=0;i<32;i++)
            {
                float a=i*Mathf.PI/16f;
                line.SetPosition(i,new Vector3(Mathf.Cos(a),Mathf.Sin(a),0f));
            }
            line.enabled = false;
            return line;
        }

        public void StopEmitting()
        {
            if(tipWave!=null)tipWave.enabled=false;
            source = null;
        }

        // LateUpdate observes the position after the projectile has advanced.
        void LateUpdate() { Tick(Time.deltaTime); }
        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f || system == null) return;
            system.Simulate(deltaTime, false, false, false);
            if (air != null)
            {
                age += deltaTime;
                float fade = 1f - Mathf.Clamp01(age / .16f);
                muzzleWave.enabled = fade > 0;
                muzzleWave.transform.localScale = Vector3.one * (.13f + .62f * (1f - fade * fade));
                muzzleWave.widthMultiplier = .085f * fade;
                if (muzzleFlash != null)
                {
                    float heat = Mathf.Clamp01(1f - age / .12f);
                    muzzleFlash.SetIntensity(3f * heat * heat);
                    if (heat <= 0f) { muzzleFlash.Dispose(); muzzleFlash = null; }
                }
                if (tipWave != null) tipWave.enabled = source != null;
                if (tipWave != null && source != null)
                {
                    tipWave.transform.SetPositionAndRotation(source.position - source.forward * .19f, source.rotation);
                    tipWave.transform.localScale = Vector3.one * .23f;
                    tipWave.widthMultiplier = .035f;
                }
            }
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
                    if (tipWave != null)
                    {
                        Vector3 point = Vector3.Lerp(previous,position,along);
                        if (point.y > ground + 1.15f) continue;
                        point.y = ground + .055f;
                        for(int side=-1;side<=1;side+=2)
                        {
                            Vector3 outwardDust = lateral * side;
                            system.Emit(new ParticleSystem.EmitParams {
                                position = point + outwardDust * .095f,
                                velocity = outwardDust * speed * Range(.75f,1.3f) + Vector3.up * Range(.45f,1.05f),
                                startSize3D = size * Range(.65f,1.2f),
                                startLifetime = lifetime * Range(.7f,1f),
                                startColor = Color.white
                            },1);
                        }
                        continue;
                    }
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
            else if (system.particleCount == 0 && (air == null || age >= .16f)) ProjectileLabLifetime.Release(gameObject);
        }

        float Range(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());
        void OnDestroy()
        {
            if (mesh != null) ProjectileLabLifetime.Release(mesh);
            if (material != null) ProjectileLabLifetime.Release(material);
            if (air != null) ProjectileLabLifetime.Release(air);
            muzzleFlash?.Dispose();
        }
    }
}
