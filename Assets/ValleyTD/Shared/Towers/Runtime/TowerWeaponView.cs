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
    public Transform Pivot => weaponPivot;
    public Transform Muzzle => muzzle;
    public float DrawDuration => drawDuration;
    public bool IsAimed => !TryGetYawError(out float yaw) || Mathf.Abs(yaw) <= .5f;
    private Vector3 aimTarget;
    private bool hasTarget;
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
        float settle = Mathf.Clamp01(elapsed / .22f);
        float spring = Mathf.Cos(settle * Mathf.PI * 4f) * Mathf.Pow(1f - settle, 3f);
        SetShotPose(0f, spring);
    }

    public void ResetShotPose() => SetShotPose(0f, 0f);

    void SetShotPose(float tension, float recoil)
    {
        if (bowstring != null)
            bowstring.SetPosition(1, stringRest - Vector3.forward * (drawDistance * tension - .075f * recoil));
        if (recoilBody != null)
        {
            Vector3 axis = recoilBody.localRotation * recoilAxis;
            recoilBody.localPosition = recoilOrigin + axis * (chargeDistance * tension - recoilDistance * recoil);
        }
    }
    public void Aim(Vector3 target)
    {
        aimTarget=target;hasTarget=true;
    }
    public void Step(float dt)
    {
        if (!TryGetYawError(out float yaw)) return;
        float limit = 240f * Mathf.Max(0f, dt);
        weaponPivot.rotation = Quaternion.AngleAxis(Mathf.Clamp(yaw, -limit, limit), Vector3.up) * weaponPivot.rotation;
    }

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
