using UnityEngine;

namespace ValleyTD.ProjectileLab
{
    [DisallowMultipleComponent]
    public sealed class ProjectileLauncher : MonoBehaviour
    {
        public ProjectilePreset preset;
        public Transform muzzle;

        public Transform Muzzle => muzzle != null ? muzzle : transform;

        // Gameplay callers supply the resolved aim position and own targeting and damage.
        public void LaunchVisuals(Transform effectsParent, Vector3 aim)
        {
            if (isActiveAndEnabled && preset != null)
                ProjectileLabShot.LaunchVolley(effectsParent, preset, Muzzle.position, aim);
        }
    }
}
