using UnityEngine;

namespace ValleyTD.ProjectileLab
{
    public static class ProjectileLabLifetime
    {
        public static void Release(Object value)
        {
            if (value == null) return;
            if (Application.isPlaying) Object.Destroy(value);
            else Object.DestroyImmediate(value);
        }

        public static void TickPreview(Transform root, float deltaTime)
        {
            // Capture first: impacts created during a step start advancing on the next step.
            var visuals = root.GetComponentsInChildren<SporeMortarVisual>();
            var impacts = root.GetComponentsInChildren<ProjectileLabImpact>();
            var armorBursts = root.GetComponentsInChildren<ProjectileArmorBurst>();
            var shots = root.GetComponentsInChildren<ProjectileLabShot>();
            var particles = root.GetComponentsInChildren<ProjectileFlightParticles>();
            var explosions = root.GetComponentsInChildren<StylizedExplosionVisual>();
            var marks = root.GetComponentsInChildren<ProjectileContactMark>();
            foreach (var visual in visuals) if (visual != null) visual.Tick(deltaTime);
            foreach (var impact in impacts) if (impact != null) impact.Tick(deltaTime);
            foreach (var burst in armorBursts) if (burst != null) burst.Tick(deltaTime);
            foreach (var shot in shots) if (shot != null) shot.Tick(deltaTime);
            foreach (var particle in particles) if (particle != null) particle.Tick(deltaTime);
            foreach (var explosion in explosions) if (explosion != null) explosion.Tick(deltaTime);
            foreach (var mark in marks) if (mark != null) mark.Tick(deltaTime);
        }
    }
}
