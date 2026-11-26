using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ValleyTD.ProjectileLab;

[InitializeOnLoad]
public static class ProjectileLabPreview
{
    static GameObject root;
    static ProjectilePreset snapshot;
    static ProjectileLabController owner;
    static double lastTime;
    static float elapsed;
    static bool loop;
    static bool pendingShot;
    static float drawAge;
    static TowerWeaponView weapon;
    static Quaternion restRotation;
    static Transform movingTarget;
    static TowerIdleMotion[] idleMotion = System.Array.Empty<TowerIdleMotion>();
    static Vector3 targetHome;
    static float targetAge;
    public static bool IsRunning => root != null;
    public static Vector3 TargetCenter(Transform target) =>
        target == movingTarget ? targetHome : target.position;

    public static void Impact(ProjectileLabController lab)
    {
        Stop();
        if (Application.isPlaying || lab == null || !lab.CanPreview || lab.CurrentPreset == null || lab.target == null) return;
        owner = lab;
        root = new GameObject("Impact editor preview") { hideFlags = HideFlags.HideAndDontSave };
        snapshot = Object.Instantiate(lab.CurrentPreset);
        snapshot.hideFlags = HideFlags.HideAndDontSave;
        Vector3 point = ProjectileLabShot.PreviewImpactPoint(snapshot, lab.target, lab.CurrentMuzzle, out var normal);
        ProjectileLabShot.CreateImpact(root.transform, snapshot, point, normal);
        HideTemporaryObjects();
        elapsed = 0f;
        lastTime = EditorApplication.timeSinceStartup;
        SceneView.RepaintAll();
    }

    static ProjectileLabPreview()
    {
        EditorApplication.update += Update;
        AssemblyReloadEvents.beforeAssemblyReload += Stop;
        EditorApplication.playModeStateChanged += _ => Stop();
        EditorSceneManager.sceneClosing += (_, __) => Stop();
        EditorSceneManager.sceneSaving += (_, __) => Stop();
        EditorApplication.quitting += Stop;
    }

    public static void Fire(ProjectileLabController lab, bool repeat, bool continueTargetMotion = false)
    {
        bool keepMotion = continueTargetMotion && lab != null && movingTarget != null && movingTarget == lab.target;
        float previousTargetAge = keepMotion ? targetAge : 0f;
        Stop();
        if (Application.isPlaying || lab == null || !lab.CanPreview || lab.target == null) return;
        bool canFire = lab.CurrentPreset != null && lab.CurrentMuzzle != null;
        if (!canFire && (!repeat || !lab.moveTarget)) return;
        owner = lab;
        loop = repeat;
        movingTarget = lab.target;
        if (lab.towerGroup != null) idleMotion = lab.towerGroup.GetComponentsInChildren<TowerIdleMotion>();
        targetHome = movingTarget.position;
        targetAge = previousTargetAge;
        if (keepMotion) movingTarget.position = targetHome + lab.TargetOffset(targetAge);
        root = new GameObject("Projectile Lab editor preview") { hideFlags = HideFlags.HideAndDontSave };
        elapsed = 0f;
        lastTime = EditorApplication.timeSinceStartup;
        if (!canFire) return;
        snapshot = Object.Instantiate(lab.CurrentPreset);
        snapshot.hideFlags = HideFlags.HideAndDontSave;
        weapon = lab.CurrentWeapon;
        if (weapon != null && weapon.Pivot != null)
        {
            restRotation = weapon.Pivot.localRotation;
            pendingShot = true;
        }
        else LaunchVolley();
        SceneView.RepaintAll();
    }

    static void Update()
    {
        if (root == null) return;
        if (owner == null || !owner.isActiveAndEnabled || !owner.CanPreview || owner.target == null ||
            (movingTarget != null && owner.target != movingTarget) || Application.isPlaying) { Stop(); return; }
        double now = EditorApplication.timeSinceStartup;
        float dt = Mathf.Clamp((float)(now - lastTime), 0f, .05f);
        lastTime = now;
        if (movingTarget != null)
        {
            targetAge += dt;
            movingTarget.position = targetHome + owner.TargetOffset(targetAge);
            foreach (var motion in idleMotion)
                if (motion != null && motion.isActiveAndEnabled) motion.Sample(targetAge);
        }
        if (snapshot == null)
        {
            if (owner.moveTarget) Repaint();
            else Stop();
            return;
        }
        if (weapon != null)
        {
            weapon.Aim(owner.target.position);
            weapon.Step(dt);
        }
        if (pendingShot)
        {
            if (owner.CurrentMuzzle == null) { Stop(); return; }
            drawAge += dt;
            if (weapon != null) weapon.Draw(drawAge);
            if (weapon == null || (weapon.IsAimed && drawAge >= weapon.DrawDuration)) LaunchVolley();
            Repaint();
            return;
        }
        elapsed += dt;
        if (weapon != null && elapsed <= weapon.RecoveryDuration + .05f) weapon.Recover(elapsed);
        ProjectileLabLifetime.TickPreview(root.transform, dt);
        HideTemporaryObjects();
        Repaint();
        if (root.transform.childCount == 0 && elapsed >= Mathf.Max(.05f, snapshot.fireInterval))
        {
            if (loop && owner.CurrentPreset != null && owner.CurrentMuzzle != null)
            {
                Object.DestroyImmediate(snapshot);
                snapshot = Object.Instantiate(owner.CurrentPreset);
                snapshot.hideFlags = HideFlags.HideAndDontSave;
                drawAge = 0f;
                pendingShot = true;
            }
            else Stop();
        }
    }

    static void LaunchVolley()
    {
        var origin = owner.CurrentMuzzle;
        Vector3 aim = owner.target.position;
        if (snapshot.groundImpact) aim.y = snapshot.groundHeight;
        if (owner.moveTarget) Physics.SyncTransforms();
        ProjectileLabShot.LaunchVolley(root.transform, snapshot, origin.position, aim, owner.target, beamSource: origin);
        if (weapon != null) weapon.Recover(0f);
        pendingShot = false;
        elapsed = 0f;
        HideTemporaryObjects();
    }

    static void Repaint()
    {
        UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
        EditorApplication.QueuePlayerLoopUpdate();
    }

    static void HideTemporaryObjects()
    {
        foreach (var component in root.GetComponentsInChildren<Component>(true))
        {
            component.gameObject.hideFlags = HideFlags.HideAndDontSave;
            component.hideFlags = HideFlags.HideAndDontSave;
        }
    }

    public static void Stop()
    {
        if (root != null) Object.DestroyImmediate(root);
        if (snapshot != null) Object.DestroyImmediate(snapshot);
        if (weapon != null)
        {
            if (weapon.Pivot != null) weapon.Pivot.localRotation = restRotation;
            weapon.ResetShotPose();
        }
        root = null;
        snapshot = null;
        owner = null;
        loop = false;
        pendingShot = false;
        drawAge = 0f;
        weapon = null;
        if (movingTarget != null && movingTarget.position != targetHome) movingTarget.position = targetHome;
        foreach (var motion in idleMotion)
            if (motion != null) motion.Restore();
        idleMotion = System.Array.Empty<TowerIdleMotion>();
        movingTarget = null;
        targetAge = 0f;
        UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
    }
}
