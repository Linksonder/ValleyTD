using UnityEngine;

namespace ValleyTD.ProjectileLab
{
    public sealed class ProjectileLabController : MonoBehaviour
    {
        public ProjectilePreset preset;
        public Transform muzzle, target, turretPivot;
        public enum ComparisonSlot { Default, A, B, Tower }
        public ComparisonSlot comparisonSlot;
        public ProjectileLauncher turretA, turretB;
        public ModularTower sceneTower;
        public Transform towerGroup;
        public Camera previewCamera;
        public bool UsesSceneTower => comparisonSlot == ComparisonSlot.Tower;
        public TowerWeaponView CurrentWeapon => UsesSceneTower && sceneTower != null
            ? sceneTower.GetComponent<TowerWeaponView>() : null;
        public ProjectileLauncher SelectedTurret => comparisonSlot == ComparisonSlot.A ? turretA :
            comparisonSlot == ComparisonSlot.B ? turretB : null;
        public ProjectilePreset CurrentPreset => UsesSceneTower ? (sceneTower != null ? sceneTower.ProjectilePreset : null) :
            comparisonSlot == ComparisonSlot.Default ? preset : (SelectedTurret != null ? SelectedTurret.preset : null);
        public Transform CurrentMuzzle
        {
            get
            {
                if (!UsesSceneTower)
                    return comparisonSlot == ComparisonSlot.Default ? muzzle : SelectedTurret != null ? SelectedTurret.Muzzle : null;
                if (sceneTower == null) return null;
                if (CurrentPreset != null && CurrentPreset.shape == ProjectilePreset.Shape.Beam &&
                    sceneTower.TryGetComponent<FloatingCrystal>(out var crystal) && crystal.Crystal != null)
                    return crystal.Crystal;
                return sceneTower.ProjectileMuzzle;
            }
        }
        public bool CanPreview => UsesSceneTower ? sceneTower != null && sceneTower.gameObject.activeInHierarchy :
            comparisonSlot == ComparisonSlot.Default || (SelectedTurret != null && SelectedTurret.isActiveAndEnabled);
        public bool autoFire = true;
        public bool loopPreview = true;
        public bool moveTarget = true;
        [Min(0f)] public float movementWidth = 2f;
        [Min(0f)] public float movementSpeed = 1f;
        Vector3 targetHome;
        bool targetWasMoving;
        float timer;
        TowerWeaponView activeWeapon;
        bool shotQueued;
        float drawAge, recoveryAge = 1f;

        public Vector3 TargetOffset(float elapsed)
        {
            if (!moveTarget) return Vector3.zero;
            float phase = Mathf.Repeat(elapsed * movementSpeed, 4f);
            float offset = Mathf.Sin(phase * Mathf.PI) * movementWidth;
            return (phase < 2f ? Vector3.right : Vector3.forward) * offset;
        }

        void Start() { if (target != null) targetHome = target.position; }
        void Update()
        {
            if (target != null && (moveTarget || targetWasMoving))
                target.position = targetHome + TargetOffset(Time.timeSinceLevelLoad);
            targetWasMoving = moveTarget;
            if (target == null || CurrentMuzzle == null || !CanPreview)
            {
                SelectWeapon(null);
                return;
            }
            if (comparisonSlot == ComparisonSlot.Default && turretPivot != null)
            {
                Vector3 direction = target.position - turretPivot.position;
                direction.y = 0f;
                if (direction.sqrMagnitude > .001f) turretPivot.rotation = Quaternion.LookRotation(direction);
            }
            var weapon = CurrentWeapon;
            SelectWeapon(weapon);
            if (weapon != null)
            {
                weapon.Aim(target.position);
                weapon.Step(Time.deltaTime);
            }
            timer -= Time.deltaTime;
            if (shotQueued && weapon != null)
            {
                drawAge += Time.deltaTime;
                weapon.Draw(drawAge);
                if (weapon.IsAimed && drawAge >= weapon.DrawDuration)
                {
                    LaunchShot();
                    shotQueued = false;
                    recoveryAge = 0f;
                    weapon.Recover(0f);
                }
            }
            else
            {
                if (weapon != null && recoveryAge < weapon.RecoveryDuration)
                {
                    recoveryAge += Time.deltaTime;
                    weapon.Recover(recoveryAge);
                }
                if (autoFire && timer <= 0f) Fire();
            }
        }

        public void Fire()
        {
            if (!Application.isPlaying || !CanPreview || CurrentPreset == null || CurrentMuzzle == null || target == null) return;
            var weapon = CurrentWeapon;
            SelectWeapon(weapon);
            if (weapon != null)
            {
                if (!shotQueued)
                {
                    shotQueued = true;
                    drawAge = 0f;
                }
                return;
            }
            LaunchShot();
        }

        void LaunchShot()
        {
            var current = CurrentPreset;
            if (current == null) return;
            Vector3 aim = target.position;
            if (current.groundImpact) aim.y = current.groundHeight;
            timer = Mathf.Max(.05f, current.fireInterval);
            if (moveTarget) Physics.SyncTransforms();
            var origin = CurrentMuzzle;
            ProjectileLabShot.LaunchVolley(transform, current, origin.position, aim, target, beamSource: origin);
        }

        void SelectWeapon(TowerWeaponView weapon)
        {
            if (activeWeapon == weapon) return;
            ResetWeapon();
            activeWeapon = weapon;
        }

        void ResetWeapon()
        {
            if (activeWeapon != null) activeWeapon.ResetShotPose();
            shotQueued = false;
            recoveryAge = 1f;
        }

        void OnDisable() => ResetWeapon();

        public void ClearShots()
        {
            if (!Application.isPlaying) return;
            ResetWeapon();
            foreach (var shot in GetComponentsInChildren<ProjectileLabShot>()) Destroy(shot.gameObject);
            foreach (var impact in GetComponentsInChildren<ProjectileLabImpact>()) Destroy(impact.gameObject);
            foreach (var burst in GetComponentsInChildren<ProjectileArmorBurst>()) Destroy(burst.gameObject);
            foreach (var particles in GetComponentsInChildren<ProjectileFlightParticles>()) Destroy(particles.gameObject);
            foreach (var mark in GetComponentsInChildren<ProjectileContactMark>()) Destroy(mark.gameObject);
            foreach (var explosion in GetComponentsInChildren<StylizedExplosionVisual>()) Destroy(explosion.gameObject);
            foreach (var cloud in GetComponentsInChildren<SporeMortarVisual>())
                if (cloud.IsImpact) Destroy(cloud.gameObject);
        }
    }
}
