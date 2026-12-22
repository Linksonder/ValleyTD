using UnityEngine;

namespace ValleyTD.ProjectileLab
{
    [CreateAssetMenu(menuName = "Tower Defense/Projectile preset")]
    public sealed class ProjectilePreset : ScriptableObject
    {
        public enum Shape { Arrow, Beam, Orb, SporeMortar }
        public enum ImpactStyle { Default, StylizedExplosion, EnergyPop, ArmorChips }
        public bool explosionFlash = true;
        public bool cannonMuzzleBlast;
        public Color muzzleFlashColor = new Color(1f, .58f, .16f);
        public Color muzzleSmokeColor = new Color(.52f, .43f, .34f);
        public bool explosionShockwave = true;
        public bool explosionSmoke = true;
        public bool explosionSparkBurst = true;
        [Min(.01f)] public float explosionFlashDuration = .16f;
        [Tooltip("Additive glow on the lab floor at a grounded impact. Zero disables it.")]
        [Min(0f)] public float explosionGroundFlash = .9f;
        [Min(.01f)] public float explosionShockwaveDuration = .55f;
        [Min(0f)] public float explosionSmokeDelay = .04f;
        [Min(0f)] public float explosionSparkSpeed = 5f;
        [Min(.01f)] public float explosionSparkLifetime = .9f;
        public ImpactStyle impactStyle;
        [ColorUsage(false, true)] public Color explosionHotColor = new Color(1f, .65f, .08f);
        public Color explosionSmokeColor = new Color(.18f, .15f, .13f);
        [Min(.1f)] public float explosionDuration = 2.5f;
        [Min(1)] public int explosionPuffs = 18;
        [Min(0)] public int explosionSparks = 32;
        [Min(0f)] public float explosionRise = 1.5f;
        [Tooltip("How much of each smoke puff breaks away as it ages. Zero uses only the existing fade.")]
        [Range(0f, 1f)] public float explosionErosion = .85f;
        [Tooltip("Noise cells per world unit. Lower values give larger chunks.")]
        [Min(.1f)] public float explosionNoiseScale = 3f;
        [Tooltip("How quickly smoke breaks up. At 1 the puffs keep their shape longer.")]
        [Min(.1f)] public float explosionErosionSpeed = 2.5f;
        [Tooltip("Warm light cast from the fireball onto inward-facing smoke. Zero disables it.")]
        [Min(0f)] public float explosionCoreLight = 1.4f;
        public Shape shape;
        public bool heavyArrow;
        public bool javelinGroundFinish;
        [Min(0f)] public float javelinShockwaveRadius = 1.25f;
        public bool javelinTipWake;
        public bool javelinPressureWave;
        [Tooltip("Distance over which the wind trail widens after its emitter clears the muzzle. Zero disables the fade-in.")]
        [Min(0f)] public float javelinWakeFadeInDistance = 1.35f;
        [Tooltip("Optional visual prefab, facing local +Z. Keep gameplay scripts off this prefab.")]
        public GameObject visualPrefab;
        [Tooltip("Spin a custom visual around its forward axis during flight, in degrees per second.")]
        public float visualSpinSpeed;
        [ColorUsage(false, true)] public Color color = new Color(.2f, .8f, 1f);
        [Min(.01f)] public float size = .2f;
        [Min(0f)] public float orbFlareIntensity;
        [Min(.1f)] public float orbFlareScale = 2.6f;
        [Min(0f)] public float orbFlarePulse = 3f;
        [Range(0f, 1f)] public float orbFlareStar;
        [Min(.1f)] public float speed = 8f;
        [Min(0f)] public float arcHeight;
        [Min(0f)] public float trailTime = .15f;
        [Tooltip("Trail width relative to projectile size.")]
        [Min(0f)] public float trailWidth = .4f;
        [Tooltip("Brightness of the narrow streak inside the trail. Zero uses a soft ribbon.")]
        [Min(0f)] public float trailHotCore;
        public bool trailVapor;
        public bool trailSplitWake;
        [Range(0f, 1f)] public float trailOpacity = .45f;
        [Range(0f, 1f)] public float impactOpacity = .55f;
        [Range(0f, 1f)] public float flightParticleOpacity = .8f;
        [Min(.02f)] public float beamDuration = .15f;
        public bool beamArcEffects;
        [Range(0f, 1f)] public float beamIntensity = 1f;
        [Range(.1f, 1f)] public float beamSpread = 1f;
        [Min(.05f)] public float fireInterval = 1f;
        [Range(1, 20)] public int volleyCount = 1;
        [Range(0f, 90f)] public float spreadDegrees = 12f;
        [Min(0f)] public float impactRadius = .4f;
        [Min(.05f)] public float impactDuration = .3f;
        [Tooltip("Time an arrow stays at its landing point. Zero disables sticking.")]
        [Min(0f)] public float arrowStickTime;
        [Tooltip("How long an impact mark stays on the target. Zero disables the mark.")]
        [Min(0f)] public float targetMarkDuration;
        [Min(0f)] public float arrowImpactWobble = 12f;
        [Tooltip("Visual continuation beyond the target; does not apply gameplay cleave damage.")]
        [Min(0f)] public float continueDistance;

        [Range(0, 24)] public int satelliteCount = 7;
        [Range(4, 40)] public int cloudLobes = 18;
        [Min(.05f)] public float cloudHeight = 1f;
        [Min(.05f)] public float cloudDuration = 2.8f;
        [Tooltip("Aim at the floor below the dummy instead of its center.")]
        public bool groundImpact;
        public float groundHeight = .03f;

        public bool flightParticles;
        [Tooltip("Draw the flight particles as small luminous streaks.")]
        public bool flightParticleStreaks;
        [Tooltip("Emission rate along the flight path. The preview supports up to 4096 live particles per shot.")]
        [Min(0f)] public float flightParticleRate = 24f;
        [Tooltip("Particle size relative to the projectile visual's mesh scale.")]
        [Min(.01f)] public float flightParticleSize = .2f;
        [Min(.01f)] public float flightParticleLifetime = .65f;
        [Min(0f)] public float flightParticleSpeed = 1.2f;
        [Tooltip("0 sends particles backward; 1 scatters in every direction.")]
        [Range(0f, 1f)] public float flightParticleSpread = 1f;
        [Tooltip("Fraction of the projectile's flight velocity added to each particle.")]
        [Range(0f, 1f)] public float flightParticleInheritVelocity = .15f;
    }
}
