using UnityEngine;

/// <summary>Presentation-only weapon heading, driven by shared match shot events.</summary>
public sealed class TowerWeaponView : MonoBehaviour
{
    [SerializeField] private Transform weaponPivot;
    [SerializeField] private Transform muzzle;
    [SerializeField, Min(0f)] private float drawDuration;
    [SerializeField] private LineRenderer bowstring;
    [SerializeField] private Transform recoilBody;
    [SerializeField] private Vector3 stringRest;
    [SerializeField, Min(0f)] private float drawDistance;
    [SerializeField] private Vector3 recoilOrigin;
    [SerializeField] private Vector3 recoilAxis = Vector3.forward;
    [SerializeField, Min(0f)] private float recoilDistance = .055f;
    [SerializeField, Min(0f)] private float chargeDistance;
    [SerializeField, Min(0f)] private float aimSmoothTime;
    [SerializeField, Min(1f)] private float turnSpeed = 240f;
    [SerializeField, Min(.1f)] private float aimTolerance = .5f;
    [SerializeField] private bool heavyRecoil;
    [SerializeField, Min(.05f)] private float recoveryDuration = .22f;
    [SerializeField, Min(0f)] private float recoilPitch;
    public Transform Pivot => weaponPivot;
    public Transform Muzzle => muzzle;
    public float DrawDuration => drawDuration;
    public float RecoveryDuration => heavyRecoil ? recoveryDuration : .22f;
    public bool UsesSmoothAim => aimSmoothTime > 0f;
    public bool IsAimed => !TryGetYawError(out float yaw) || Mathf.Abs(yaw) <= aimTolerance;
    private Vector3 aimTarget;
    private bool hasTarget;
    private float yawVelocity, shotAge = -1f;
    private Quaternion recoilRestRotation;
    private bool capturedRecoilRotation;
    public void Configure(Transform pivot, Transform barrelMuzzle)
    {
        weaponPivot=pivot;muzzle=barrelMuzzle;
    }
    public void ConfigureBow(LineRenderer line, Transform body, float duration, float distance)
    {
        bowstring = line;
        drawDistance = distance;
        stringRest = line.GetPosition(1);
        ConfigureRecoil(body, Vector3.forward, duration, .055f);
    }

    public void ConfigureRecoil(Transform body, Vector3 localAxis, float duration, float distance, float charge = 0f)
    {
        recoilBody = body;
        recoilOrigin = body.localPosition;
        recoilAxis = localAxis.normalized;
        drawDuration = duration;
        recoilDistance = distance;
        chargeDistance = charge;
    }

    public void Draw(float elapsed)
    {
        float tension = drawDuration > 0f ? Mathf.SmoothStep(0f, 1f, elapsed / drawDuration) : 0f;
        SetShotPose(tension, 0f);
    }

    public void Recover(float elapsed)
    {
        if (heavyRecoil)
        {
            const float kickTime = .035f;
            float kick = elapsed < kickTime ? Mathf.SmoothStep(0f, 1f, elapsed / kickTime) :
                1f - Mathf.SmoothStep(0f, 1f, (elapsed - kickTime) / Mathf.Max(.01f, recoveryDuration - kickTime));
            SetShotPose(0f, kick);
            return;
        }
        float settle = Mathf.Clamp01(elapsed / .22f);
        float spring = Mathf.Cos(settle * Mathf.PI * 4f) * Mathf.Pow(1f - settle, 3f);
        SetShotPose(0f, spring);
    }

    public void PlayShot(float elapsed = 0f)
    {
        shotAge = Mathf.Max(0f, elapsed);
        Recover(shotAge);
    }

    public void ResetShotPose()
    {
        shotAge = -1f;
        yawVelocity = 0f;
        hasTarget = false;
        SetShotPose(0f, 0f);
    }

    void SetShotPose(float tension, float recoil)
    {
        if (bowstring != null)
            bowstring.SetPosition(1, stringRest - Vector3.forward * (drawDistance * tension - .075f * recoil));
        if (recoilBody != null)
        {
            if (!capturedRecoilRotation) { recoilRestRotation = recoilBody.localRotation; capturedRecoilRotation = true; }
            Vector3 axis = recoilRestRotation * recoilAxis;
            recoilBody.localPosition = recoilOrigin + axis * (chargeDistance * tension - recoilDistance * recoil);
            if (heavyRecoil) recoilBody.localRotation = recoilRestRotation * Quaternion.Euler(-recoilPitch * recoil, 0f, 0f);
        }
    }
    public void Aim(Vector3 target)
    {
        aimTarget=target;hasTarget=true;
    }
    public void Step(float dt)
    {
        dt = Mathf.Max(0f, dt);
        if (shotAge >= 0f)
        {
            shotAge += dt;
            Recover(shotAge);
            if (shotAge >= RecoveryDuration) shotAge = -1f;
        }
        if (!TryGetYawError(out float yaw)) return;
        float turn = aimSmoothTime > 0f
            ? Mathf.SmoothDampAngle(0f, yaw, ref yawVelocity, aimSmoothTime, turnSpeed, dt)
            : Mathf.Clamp(yaw, -turnSpeed * dt, turnSpeed * dt);
        weaponPivot.rotation = Quaternion.AngleAxis(turn, Vector3.up) * weaponPivot.rotation;
    }

    private void OnDisable() => ResetShotPose();

    bool TryGetYawError(out float yaw)
    {
        yaw = 0f;
        if (weaponPivot == null || !hasTarget) return false;
        Vector3 direction = Vector3.ProjectOnPlane(aimTarget - weaponPivot.position, Vector3.up);
        if (direction.sqrMagnitude < .00001f) return false;
        Vector3 forward = muzzle != null
            ? Vector3.ProjectOnPlane(muzzle.position - weaponPivot.position, Vector3.up) : Vector3.zero;
        if (forward.sqrMagnitude < .00001f)
            forward = Vector3.ProjectOnPlane(weaponPivot.forward, Vector3.up);
        yaw = Vector3.SignedAngle(forward, direction, Vector3.up);
        return true;
    }
}
