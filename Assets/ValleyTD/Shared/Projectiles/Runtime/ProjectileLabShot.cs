using UnityEngine;
using UnityEngine.Rendering;

namespace ValleyTD.ProjectileLab
{
    // Projectile presentation for both the lab and match.
    public sealed class ProjectileLabShot : MonoBehaviour
    {
        static readonly int WakeSpread = Shader.PropertyToID("_WakeSpread");
        ProjectilePreset preset;
        Vector3 start, destination, hit;
        float elapsed, duration, hitFraction;
        float groundArc, impactGroundHeight;
        bool impacted, groundFinish;
        Material material;
        Material trailMaterial;
        LineRenderer beam;
        TowerLaserBeam arcBeam;
        Transform beamSource;
        Transform customVisual;
        Transform orbBody;
        ProjectileOrbFlare orbFlare;
        ProjectileFlightParticles flightParticles;
        TrailRenderer trail;
        TrailRenderer leftWake, rightWake;
        MaterialPropertyBlock wakeProperties;
        Vector3 muzzleForward;
        float tailWakeWidth, shoulderWakeWidth, wakeFadeIn;
        bool usesArrowMesh, usesHeavyArrowMesh;
        Transform contactTarget;
        Vector3 hitNormal;
        Vector3 contactLocalPoint, contactLocalNormal;
        Quaternion landingRotation, contactLocalRotation;
        float landingAge, landingDuration, stickTime;
        bool landed, requiresTargetContact;

        public static void LaunchVolley(Transform parent, ProjectilePreset preset, Vector3 origin, Vector3 aim,
            Transform target = null, Transform beamSource = null)
        {
            int count = Mathf.Clamp(preset.volleyCount, 1, 20);
            Vector3 direction = aim - origin;
            Collider targetCollider = UsesSurfaceHit(preset) && target != null
                ? target.GetComponentInChildren<Collider>() : null;
            for (int i = 0; i < count; i++)
            {
                float angle = count == 1 ? 0f : ((float)i / (count - 1) - .5f) * preset.spreadDegrees;
                Vector3 path = Quaternion.AngleAxis(angle, Vector3.up) * direction;
                Vector3 endpoint = origin + path;
                Transform contact = null;
                Vector3 normal = Vector3.zero;
                if (!UseGroundFinish(preset) && TrySurfaceHit(targetCollider, origin, endpoint, out var surface))
                {
                    endpoint = surface.point;
                    normal = surface.normal;
                    if (ShouldStick(preset) || preset.targetMarkDuration > 0f || UsesArcBeam(preset))
                        contact = targetCollider.transform;
                }
                Launch(parent, preset, origin, endpoint, contact, normal, targetCollider, beamSource: beamSource);
            }
        }

        static bool ShouldStick(ProjectilePreset preset) =>
            preset.shape == ProjectilePreset.Shape.Arrow && preset.arrowStickTime > 0f && preset.continueDistance <= 0f;

        static bool UseGroundFinish(ProjectilePreset preset) => preset.shape == ProjectilePreset.Shape.Arrow &&
            preset.heavyArrow && preset.javelinGroundFinish && preset.continueDistance > 0f;

        static bool UsesSurfaceHit(ProjectilePreset preset) => !preset.groundImpact &&
            (ShouldStick(preset) || UsesArcBeam(preset) || preset.targetMarkDuration > 0f || preset.impactStyle == ProjectilePreset.ImpactStyle.EnergyPop ||
                preset.impactStyle == ProjectilePreset.ImpactStyle.ArmorChips);

        static bool UsesArcBeam(ProjectilePreset preset) => preset.shape == ProjectilePreset.Shape.Beam && preset.beamArcEffects;

        static bool TrySurfaceHit(Collider collider, Vector3 origin, Vector3 endpoint, out RaycastHit hit)
        {
            hit = default;
            Vector3 path = endpoint - origin;
            return collider != null && path.sqrMagnitude > .0001f &&
                collider.Raycast(new Ray(origin, path.normalized), out hit, path.magnitude);
        }

        public static Vector3 PreviewImpactPoint(ProjectilePreset preset, Transform target, Transform muzzle, out Vector3 normal)
        {
            Vector3 point = target.position;
            normal = muzzle != null ? (muzzle.position - point).normalized : Vector3.up;
            if (preset.groundImpact) point.y = preset.groundHeight;
            else if (muzzle != null && UsesSurfaceHit(preset) &&
                TrySurfaceHit(target.GetComponentInChildren<Collider>(), muzzle.position, point, out var hit))
            {
                point = hit.point;
                normal = hit.normal;
            }
            if (preset.groundImpact) normal = Vector3.up;
            return point;
        }

        public static void Launch(Transform parent, ProjectilePreset preset, Vector3 start, Vector3 hit,
            Transform contact = null, Vector3 hitNormal = default, Collider targetCollider = null,
            bool endpointResolved = false, float? groundHeight = null, float? flightDuration = null, float flightAge = 0f,
            bool stickToContactOnly = false, Transform beamSource = null)
        {
            var root = new GameObject("Preview " + preset.name);
            root.transform.SetParent(parent, false);
            var shot = root.AddComponent<ProjectileLabShot>();
            shot.preset = preset;
            shot.start = start;
            shot.hit = hit;
            shot.hitNormal = hitNormal;
            shot.contactTarget = contact;
            shot.requiresTargetContact = stickToContactOnly || (targetCollider != null && ShouldStick(preset));
            if (contact != null)
            {
                shot.contactLocalPoint = contact.InverseTransformPoint(hit);
                shot.contactLocalNormal = contact.InverseTransformDirection(hitNormal);
            }
            float continuation = endpointResolved ? 0f : preset.continueDistance;
            shot.impactGroundHeight = groundHeight ?? preset.groundHeight;
            shot.destination = hit + (hit - start).normalized * continuation;
            shot.groundFinish = UseGroundFinish(preset);
            if (shot.groundFinish)
            {
                Vector3 flatPath = Vector3.ProjectOnPlane(hit - start, Vector3.up);
                shot.destination = hit + flatPath.normalized * continuation;
                shot.destination.y = shot.impactGroundHeight - .065f;
                float initialRise = .42f + 4f * preset.arcHeight;
                // Match piercing bolts descend early and skim the line of enemies.
                shot.groundArc = endpointResolved ? -.82f * Mathf.Max(0f, start.y - hit.y) :
                    initialRise + start.y - shot.destination.y;
                shot.hitFraction = endpointResolved ? 1f : flatPath.magnitude / (flatPath.magnitude + continuation);
                shot.hit = shot.Position(shot.hitFraction);
                if (endpointResolved)
                    shot.impacted = true;
                else if (targetCollider != null)
                    shot.impacted = !shot.FindHitOnGroundArc(targetCollider, flatPath.normalized);
            }
            else
            {
                shot.hitFraction = Vector3.Distance(start, hit) /
                    Mathf.Max(.001f, Vector3.Distance(start, shot.destination));
            }
            shot.duration = flightDuration ?? Vector3.Distance(start, shot.destination) / Mathf.Max(.1f, preset.speed);
            shot.elapsed = Mathf.Clamp(flightAge, 0f, shot.duration);
            root.transform.position = start;
            if (UsesArcBeam(preset))
            {
                shot.beamSource = beamSource;
                shot.arcBeam = new TowerLaserBeam(root.transform, preset.size, preset.color,
                    preset.beamIntensity, preset.beamSpread);
                shot.arcBeam.Show(start, shot.destination, 0f);
                return;
            }
            var arrowShader = preset.shape == ProjectilePreset.Shape.Arrow && preset.visualPrefab == null
                ? Resources.Load<Shader>("ProjectileArrow") : null;
            shot.usesArrowMesh = arrowShader != null && arrowShader.isSupported;
            shot.usesHeavyArrowMesh = shot.usesArrowMesh && preset.heavyArrow;
            shot.material = shot.usesArrowMesh
                ? new Material(arrowShader)
                : new Material(Resources.Load<Material>("GameplayUnlit"));
            shot.material.SetColor("_BaseColor", preset.color);
            if (preset.shape == ProjectilePreset.Shape.Beam)
            {
                shot.beamSource = beamSource;
                shot.beam = root.AddComponent<LineRenderer>();
                shot.beam.sharedMaterial = shot.material;
                shot.beam.positionCount = 2;
                shot.beam.startWidth = shot.beam.endWidth = preset.size;
                shot.beam.SetPosition(0, start);
                shot.beam.SetPosition(1, shot.destination);
                shot.beam.shadowCastingMode = ShadowCastingMode.Off;
                shot.Impact();
                return;
            }
            shot.FaceFlight(0f);
            shot.muzzleForward = root.transform.forward;
            if (preset.shape == ProjectilePreset.Shape.Arrow && preset.heavyArrow)
                shot.wakeFadeIn = Mathf.Max(0f, preset.javelinWakeFadeInDistance);
            if (shot.usesArrowMesh)
            {
                var visual = new GameObject(shot.usesHeavyArrowMesh ? "Ballista javelin" : "Low-poly arrow",
                    typeof(MeshFilter), typeof(MeshRenderer));
                visual.transform.SetParent(root.transform, false);
                visual.transform.localScale = Vector3.one * preset.size;
                visual.GetComponent<MeshFilter>().sharedMesh = ProjectileArrowMesh.Acquire(shot.usesHeavyArrowMesh);
                var renderer = visual.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = shot.material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
            else if (preset.shape == ProjectilePreset.Shape.SporeMortar && preset.visualPrefab == null)
                root.AddComponent<SporeMortarVisual>().Initialize(preset, false);
            else if (preset.visualPrefab != null)
            {
                var visual = Instantiate(preset.visualPrefab, root.transform);
                shot.customVisual = visual.transform;
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localRotation = Quaternion.identity;
                visual.transform.localScale *= preset.size;
            }
            else
            {
                var visual = GameObject.CreatePrimitive(preset.shape == ProjectilePreset.Shape.Arrow
                    ? PrimitiveType.Cube : PrimitiveType.Sphere);
                ProjectileLabLifetime.Release(visual.GetComponent<Collider>());
                visual.transform.SetParent(root.transform, false);
                visual.transform.localScale = preset.shape == ProjectilePreset.Shape.Arrow
                    ? new Vector3(preset.size * .2f, preset.size * .2f, preset.size * 3f)
                    : Vector3.one * preset.size;
                if (preset.shape == ProjectilePreset.Shape.Orb) shot.orbBody = visual.transform;
                visual.GetComponent<Renderer>().sharedMaterial = shot.material;
            }
            if (preset.trailTime > 0f && preset.trailWidth > 0f)
            {
                var trailRoot = root;
                if (shot.usesArrowMesh)
                {
                    trailRoot = new GameObject("Arrow tail trail");
                    trailRoot.transform.SetParent(root.transform, false);
                    trailRoot.transform.localPosition = Vector3.forward * (ProjectileArrowMesh.TailZ(shot.usesHeavyArrowMesh) * preset.size);
                }
                var trail = shot.trail = trailRoot.AddComponent<TrailRenderer>();
                Color trailColor = preset.trailVapor ? new Color(.76f, .86f, .94f) : preset.color;
                shot.trailMaterial = ProjectileLabMaterials.Transparent(trailColor, preset.trailOpacity, softEdges: true);
                shot.trailMaterial.SetFloat("_TrailVapor", preset.trailVapor ? (preset.trailSplitWake ? 2f : 1f) : 0f);
                shot.trailMaterial.SetFloat("_TrailHotCore", Mathf.Max(0f, preset.trailHotCore));
                trail.sharedMaterial = shot.trailMaterial;
                trail.colorGradient = new Gradient
                {
                    colorKeys = new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                    alphaKeys = preset.trailHotCore > 0f
                        ? new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(.85f, .34f),
                            new GradientAlphaKey(.40f, .73f), new GradientAlphaKey(0f, 1f) }
                        : new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) }
                };
                trail.time = preset.trailTime;
                float width = preset.size * preset.trailWidth;
                if (preset.trailHotCore > 0f)
                {
                    trail.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(.32f, .48f),
                        new Keyframe(.78f, .20f), new Keyframe(1f, 0f));
                    trail.widthMultiplier = width;
                }
                else if (preset.trailVapor)
                {
                    trail.widthCurve = new AnimationCurve(new Keyframe(0f, .28f), new Keyframe(.25f, .72f),
                        new Keyframe(.76f, 1f), new Keyframe(1f, .62f));
                    trail.widthMultiplier = width;
                }
                else
                {
                    trail.widthCurve = new AnimationCurve(new Keyframe(0f, 1f),
                        new Keyframe(.24f, .82f, -1.3f, -1.3f), new Keyframe(1f, 0f));
                    trail.widthMultiplier = width;
                }
                trail.minVertexDistance = .04f;
                trail.shadowCastingMode = ShadowCastingMode.Off;
                shot.tailWakeWidth = trail.widthMultiplier;
                if (shot.usesHeavyArrowMesh && preset.javelinTipWake)
                {
                    shot.leftWake = shot.CreateTipWake(-1f, width, preset.trailTime);
                    shot.rightWake = shot.CreateTipWake(1f, width, preset.trailTime);
                    shot.shoulderWakeWidth = shot.leftWake.widthMultiplier;
                    shot.wakeProperties = new MaterialPropertyBlock();
                    shot.UpdateTipWakeSpread();
                }
                shot.UpdateFlightTrails();
            }
            if (preset.flightParticles)
            {
                var sourceMesh = root.GetComponentInChildren<MeshFilter>();
                if (sourceMesh != null || preset.flightParticleStreaks)
                    shot.flightParticles = ProjectileFlightParticles.Create(root.transform, sourceMesh, preset, shot.impactGroundHeight, shot.destination, shot.elapsed);
            }
            if (preset.shape == ProjectilePreset.Shape.Orb)
                shot.orbFlare = ProjectileOrbFlare.TryCreate(root.transform, preset);
        }

        TrailRenderer CreateTipWake(float side, float tailWidth, float trailTime)
        {
            var root = new GameObject(side < 0f ? "Left shoulder wake" : "Right shoulder wake", typeof(TrailRenderer));
            root.layer = gameObject.layer;
            root.transform.SetParent(transform, false);
            Vector3 shoulder = ProjectileArrowMesh.JavelinShoulder;
            shoulder.x *= side;
            root.transform.localPosition = shoulder * preset.size;
            var wake = root.GetComponent<TrailRenderer>();
            wake.sharedMaterial = trailMaterial;
            wake.colorGradient = new Gradient
            {
                colorKeys = new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                alphaKeys = new[] { new GradientAlphaKey(.82f, 0f), new GradientAlphaKey(.60f, .42f),
                    new GradientAlphaKey(0f, 1f) }
            };
            wake.time = trailTime * .62f;
            wake.textureMode = LineTextureMode.Stretch;
            wake.widthCurve = new AnimationCurve(new Keyframe(0f, .12f), new Keyframe(.3f, .68f),
                new Keyframe(.75f, 1f), new Keyframe(1f, .36f));
            wake.widthMultiplier = tailWidth * .62f;
            wake.minVertexDistance = .065f;
            wake.shadowCastingMode = ShadowCastingMode.Off;
            return wake;
        }

        void UpdateTipWakeSpread()
        {
            if (wakeProperties == null) return;
            Vector3 spread = transform.right * (1.25f * preset.size);
            wakeProperties.SetVector(WakeSpread, -spread);
            leftWake.SetPropertyBlock(wakeProperties);
            wakeProperties.SetVector(WakeSpread, spread);
            rightWake.SetPropertyBlock(wakeProperties);
        }

        bool FindHitOnGroundArc(Collider target, Vector3 direction)
        {
            float span = Vector3.ProjectOnPlane(destination - start, Vector3.up).magnitude;
            if (span <= .001f) return false;

            // Only sample near the intended target. The flight path remains fixed.
            Bounds bounds = target.bounds;
            float center = Vector3.Dot(bounds.center - start, direction);
            float half = Mathf.Abs(direction.x) * bounds.extents.x + Mathf.Abs(direction.z) * bounds.extents.z;
            float from = Mathf.Clamp01((center - half - .02f) / span);
            float to = Mathf.Clamp01((center + half + .02f) / span);
            Vector3 previous = Position(from);
            const int samples = 8;
            for (int i = 1; i <= samples; i++)
            {
                float nextTime = Mathf.Lerp(from, to, i / (float)samples);
                Vector3 next = Position(nextTime);
                if (TrySurfaceHit(target, previous, next, out var surface))
                {
                    float step = (to - from) / samples;
                    hitFraction = nextTime - step * (1f - surface.distance / Vector3.Distance(previous, next));
                    hit = surface.point;
                    hitNormal = surface.normal;
                    return true;
                }
                previous = next;
            }
            return false;
        }

        float ArcCoefficient => groundFinish ? groundArc : 4f * preset.arcHeight;
        Vector3 Position(float t) => Vector3.Lerp(start, destination, t) +
            Vector3.up * (ArcCoefficient * t * (1f - t));

        void FaceFlight(float t)
        {
            Vector3 direction = destination - start + Vector3.up * (ArcCoefficient * (1f - 2f * t));
            if (direction.sqrMagnitude > .00001f) transform.rotation = Quaternion.LookRotation(direction);
            if(customVisual!=null)customVisual.localRotation=Quaternion.AngleAxis(elapsed*preset.visualSpinSpeed,Vector3.forward);
        }

        void Update() { Tick(Time.deltaTime); }
        public void Tick(float deltaTime)
        {
            if (landed)
            {
                TickLanding(deltaTime);
                return;
            }
            elapsed += deltaTime;
            orbFlare?.Tick(elapsed);
            if (arcBeam != null)
            {
                float activeTime = Mathf.Max(.02f, preset.beamDuration);
                if (elapsed < activeTime)
                {
                    if (contactTarget != null && contactTarget.gameObject.activeInHierarchy)
                        destination = contactTarget.TransformPoint(contactLocalPoint);
                    arcBeam.Show(beamSource != null ? beamSource.position : start, destination, deltaTime);
                }
                else if (elapsed < activeTime + .3f)
                    arcBeam.ReleaseSparks(deltaTime);
                else ProjectileLabLifetime.Release(gameObject);
                return;
            }
            if (beam != null)
            {
                if (elapsed >= Mathf.Max(.02f, preset.beamDuration)) ProjectileLabLifetime.Release(gameObject);
                else
                {
                    if (beamSource != null) beam.SetPosition(0, beamSource.position);
                    float phase = elapsed / Mathf.Max(.02f, preset.beamDuration);
                    float width = preset.size * (1.08f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.25f, 1f, phase)));
                    beam.startWidth = width;
                    beam.endWidth = width * .8f;
                }
                return;
            }
            if (contactTarget != null && !contactTarget.gameObject.activeInHierarchy) contactTarget = null;
            if (contactTarget != null)
            {
                hit = destination = contactTarget.TransformPoint(contactLocalPoint);
                hitNormal = contactTarget.TransformDirection(contactLocalNormal);
            }
            float t = Mathf.Clamp01(elapsed / Mathf.Max(.01f, duration));
            if(!impacted&&t>=hitFraction&&GuardianBubbleVisual.Covers(hit,gameObject.scene)){ProjectileLabLifetime.Release(gameObject);return;}
            FaceFlight(t);
            transform.position = Position(t);
            if (orbBody != null)
            {
                float stretch = .18f * Mathf.Sin(Mathf.PI * t);
                float radial = 1f / Mathf.Sqrt(1f + stretch);
                orbBody.localScale = new Vector3(radial, radial, 1f + stretch) * preset.size;
            }
            UpdateTipWakeSpread();
            UpdateFlightTrails();
            if (t >= 1f && (ShouldStick(preset) || preset.impactStyle == ProjectilePreset.ImpactStyle.EnergyPop ||
                (preset.shape == ProjectilePreset.Shape.Arrow && preset.heavyArrow)))
            {
                BeginLanding();
                return;
            }
            if (!impacted && t >= hitFraction) Impact();
            if (t >= 1f) ProjectileLabLifetime.Release(gameObject);
        }

        void UpdateFlightTrails()
        {
            UpdateFlightTrail(trail, tailWakeWidth);
            UpdateFlightTrail(leftWake, shoulderWakeWidth);
            UpdateFlightTrail(rightWake, shoulderWakeWidth);
        }

        void UpdateFlightTrail(TrailRenderer ribbon, float fullWidth)
        {
            if (ribbon == null) return;
            if (wakeFadeIn > 0f)
            {
                // Gate each emitter at the muzzle plane, not the projectile tip.
                float clear = Vector3.Dot(ribbon.transform.position - start, muzzleForward);
                float fade = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(clear / wakeFadeIn));
                ribbon.widthMultiplier = fullWidth * fade;
                ribbon.emitting = fade > 0f;
            }
            if (!Application.isPlaying && ribbon.emitting) ribbon.AddPosition(ribbon.transform.position);
        }

        void BeginLanding()
        {
            landed = true;
            bool canStick = groundFinish || (ShouldStick(preset) && (!requiresTargetContact || contactTarget != null));
            stickTime = canStick ? preset.arrowStickTime : 0f;
            landingRotation = transform.rotation;
            if (contactTarget != null) contactLocalRotation = Quaternion.Inverse(contactTarget.rotation) * landingRotation;
            if (!impacted && (!requiresTargetContact || contactTarget != null)) Impact();
            if (groundFinish)
            {
                var ground = new Vector3(destination.x, impactGroundHeight, destination.z);
                ProjectileArmorBurst.SpawnGround(transform.parent, preset, ground);
            }
            if (flightParticles != null) flightParticles.StopEmitting();
            if (trail != null) trail.emitting = false;
            if (leftWake != null) leftWake.emitting = false;
            if (rightWake != null) rightWake.emitting = false;
            if (stickTime <= 0f) HideBody();
            landingDuration = Mathf.Max(stickTime, trail != null ? preset.trailTime : 0f);
            if (landingDuration <= 0f) ProjectileLabLifetime.Release(gameObject);
        }

        void TickLanding(float deltaTime)
        {
            landingAge += deltaTime;
            if (landingAge >= landingDuration)
            {
                ProjectileLabLifetime.Release(gameObject);
                return;
            }
            if (stickTime > 0f && landingAge < stickTime)
            {
                if (requiresTargetContact && (contactTarget == null || !contactTarget.gameObject.activeInHierarchy))
                {
                    HideBody();
                    stickTime = 0f;
                    return;
                }
                if (contactTarget != null)
                {
                    transform.position = contactTarget.TransformPoint(contactLocalPoint);
                    landingRotation = contactTarget.rotation * contactLocalRotation;
                }
                float envelope = Mathf.Exp(-13f * landingAge) * (1f - landingAge / stickTime);
                float angle = preset.arrowImpactWobble * Mathf.Sin(landingAge * 90f) * envelope;
                transform.rotation = landingRotation * Quaternion.AngleAxis(angle, Vector3.up);
            }
            else if (stickTime > 0f)
            {
                HideBody();
                stickTime = 0f;
            }
            if (trail != null)
                ProjectileLabMaterials.Opacity(trailMaterial,
                    preset.trailOpacity * (1f - Mathf.Clamp01(landingAge / Mathf.Max(.01f, preset.trailTime))));
        }

        void HideBody()
        {
            foreach (var renderer in GetComponentsInChildren<Renderer>())
                if (renderer != trail && renderer != leftWake && renderer != rightWake) renderer.enabled = false;
        }

        void Impact()
        {
            impacted = true;
            Vector3 normal = preset.groundImpact ? Vector3.up :
                hitNormal.sqrMagnitude > .001f ? hitNormal : -transform.forward;
            if (preset.targetMarkDuration > 0f && contactTarget != null)
                ProjectileContactMark.Spawn(transform.parent, contactTarget, hit, normal, preset.color,
                    preset.size * 1.5f, preset.targetMarkDuration);
            CreateImpact(transform.parent, preset, hit, normal);
        }

        public static void CreateImpact(Transform parent, ProjectilePreset preset, Vector3 hit, Vector3 normal = default)
        {
            if (preset.impactRadius <= 0f) return;
            if (preset.impactStyle == ProjectilePreset.ImpactStyle.StylizedExplosion)
            {
                StylizedExplosionVisual.Spawn(parent, preset, hit);
                return;
            }
            if (preset.impactStyle == ProjectilePreset.ImpactStyle.EnergyPop)
            {
                ProjectileLabImpact.CreateEnergyPop(parent, preset, hit);
                return;
            }
            if (preset.impactStyle == ProjectilePreset.ImpactStyle.ArmorChips)
            {
                ProjectileArmorBurst.Spawn(parent, preset, hit, normal);
                return;
            }
            if (preset.shape == ProjectilePreset.Shape.SporeMortar)
            {
                var cloud = new GameObject("Spore splash and settling cloud");
                cloud.transform.SetParent(parent, false);
                cloud.transform.position = hit;
                cloud.AddComponent<SporeMortarVisual>().Initialize(preset, true);
                return;
            }
            var pulse = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ProjectileLabLifetime.Release(pulse.GetComponent<Collider>());
            pulse.name = "Impact preview";
            pulse.transform.SetParent(parent, false);
            pulse.transform.position = hit;
            pulse.AddComponent<ProjectileLabImpact>().Initialize(preset);
        }

        void OnDestroy()
        {
            arcBeam?.Dispose();
            orbFlare?.Dispose();
            if (usesArrowMesh) ProjectileArrowMesh.Release(usesHeavyArrowMesh);
            if (material != null) ProjectileLabLifetime.Release(material);
            if (trailMaterial != null) ProjectileLabLifetime.Release(trailMaterial);
        }
    }

    internal sealed class ProjectileContactMark : MonoBehaviour
    {
        Transform target;
        Vector3 localPoint, localNormal;
        Material material;
        float duration, age;

        public static void Spawn(Transform parent, Transform target, Vector3 hit, Vector3 normal,
            Color color, float size, float duration)
        {
            var root = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            root.name = "Attached spore mark";
            var collider = root.GetComponent<Collider>();
            collider.enabled = false;
            ProjectileLabLifetime.Release(collider);
            root.transform.SetParent(parent, false);
            root.transform.localScale = new Vector3(size, size * .74f, size * .14f);
            var mark = root.AddComponent<ProjectileContactMark>();
            mark.target = target;
            mark.localPoint = target.InverseTransformPoint(hit);
            mark.localNormal = target.InverseTransformDirection(normal.normalized);
            mark.duration = duration;
            mark.material = ProjectileLabMaterials.Transparent(color, .8f);
            var renderer = root.GetComponent<Renderer>();
            renderer.sharedMaterial = mark.material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            mark.Tick(0f);
        }

        void LateUpdate() => Tick(Time.deltaTime);

        internal void Tick(float dt)
        {
            age += dt;
            if (age >= duration || target == null || !target.gameObject.activeInHierarchy)
            {
                ProjectileLabLifetime.Release(gameObject);
                return;
            }
            Vector3 normal = target.TransformDirection(localNormal);
            transform.SetPositionAndRotation(target.TransformPoint(localPoint) + normal * .012f,
                Quaternion.LookRotation(normal));
            ProjectileLabMaterials.Opacity(material, .8f * (1f - Mathf.SmoothStep(0f, 1f, age / duration)));
        }

        void OnDestroy() => ProjectileLabLifetime.Release(material);
    }

    internal sealed class ProjectileLabImpact : MonoBehaviour
    {
        static Mesh popMesh;
        static int activePops;
        bool energyPop;
        float elapsed, duration, radius, opacity;
        Color tint;
        Material material;
        ProjectileOrbFlare popFlash;

        public static void CreateEnergyPop(Transform parent, ProjectilePreset preset, Vector3 point)
        {
            var root = new GameObject("Energy pop", typeof(MeshFilter), typeof(MeshRenderer));
            root.transform.SetParent(parent, false);
            root.transform.position = point;
            var renderer = root.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            if (popMesh == null) popMesh = BuildPopMesh();
            root.GetComponent<MeshFilter>().sharedMesh = popMesh;
            var impact = root.AddComponent<ProjectileLabImpact>();
            impact.energyPop = true;
            activePops++;
            impact.Initialize(preset);
            impact.popFlash = ProjectileOrbFlare.TryCreate(root.transform, preset.color, 2.6f, 1.5f, 0f, .035f,
                preset.orbFlareStar * .55f);
        }

        static Mesh BuildPopMesh()
        {
            var vertices = new System.Collections.Generic.List<Vector3>();
            var colors = new System.Collections.Generic.List<Color32>();
            void Triangle(Vector3 a, Vector3 b, Vector3 c, Color32 color)
            {
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
                colors.Add(color); colors.Add(color); colors.Add(color);
            }

            var axis = new[] { Vector3.right, Vector3.forward, Vector3.left, Vector3.back };
            Color32 white = new Color32(255, 255, 255, 255);
            for (int i = 0; i < axis.Length; i++)
            {
                Vector3 a = axis[i] * .43f, b = axis[(i + 1) % axis.Length] * .43f;
                Triangle(Vector3.up * .43f, a, b, white);
                Triangle(Vector3.down * .43f, b, a, white);
            }
            const int rays = 17;
            for (int i = 0; i < rays; i++)
            {
                float y = 1f - 2f * (i + .5f) / rays;
                float angle = i * 2.39996f;
                float horizontal = Mathf.Sqrt(1f - y * y);
                var outward = new Vector3(Mathf.Cos(angle) * horizontal, y, Mathf.Sin(angle) * horizontal);
                Vector3 offset = Vector3.Cross(outward, Vector3.up).normalized * (.022f + .016f * (i % 3));
                Vector3 near = outward * (.32f + .10f * (i % 4)), far = outward * (.73f + .13f * (i % 4));
                Vector3 middle = Vector3.Lerp(near, far, .32f);
                Triangle(near, middle + offset, far, white);
                Triangle(near, far, middle - offset, white);
                Vector3 side = Vector3.Cross(outward, offset);
                Triangle(near, middle + side, far, white);
                Triangle(near, far, middle - side, white);
            }

            var result = new Mesh { name = "Energy pop", hideFlags = HideFlags.HideAndDontSave };
            var indices = new int[vertices.Count];
            for (int i = 0; i < indices.Length; i++) indices[i] = i;
            result.SetVertices(vertices);
            result.SetColors(colors);
            result.SetTriangles(indices, 0);
            result.RecalculateNormals();
            return result;
        }

        public void Initialize(ProjectilePreset preset)
        {
            duration = Mathf.Max(.05f, preset.impactDuration);
            radius = preset.impactRadius;
            opacity = preset.impactOpacity;
            tint = preset.color;
            material = ProjectileLabMaterials.Transparent(energyPop ? Color.Lerp(tint, Color.white, .7f) : tint, opacity);
            GetComponent<Renderer>().sharedMaterial = material;
            transform.localScale = Vector3.one * .01f;
        }
        void Update() { Tick(Time.deltaTime); }
        public void Tick(float deltaTime)
        {
            elapsed += deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            if (energyPop)
            {
                float fade = 1f - t;
                Color flash = Color.Lerp(Color.Lerp(tint, Color.white, .7f), tint, t);
                flash.a = opacity * fade;
                material.SetColor("_BaseColor", flash);
                transform.localScale = Vector3.one * (radius * Mathf.Lerp(.25f, 1f, 1f - fade * fade * fade));
                popFlash?.SetIntensity(1.5f * fade * fade * fade);
            }
            else
            {
                ProjectileLabMaterials.Opacity(material, opacity * (1f - t));
                transform.localScale = Vector3.one * (2f * radius * Mathf.Sin(t * Mathf.PI));
            }
            if (t >= 1f) ProjectileLabLifetime.Release(gameObject);
        }
        void OnDestroy()
        {
            ProjectileLabLifetime.Release(material);
            popFlash?.Dispose();
            if (!energyPop || --activePops != 0) return;
            ProjectileLabLifetime.Release(popMesh);
            popMesh = null;
        }
    }
}
