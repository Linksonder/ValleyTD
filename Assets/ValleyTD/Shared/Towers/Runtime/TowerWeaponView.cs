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
    private bool overheated;
    private ParticleSystem overheatSmoke;
    private Material overheatMaterial;
    private Mesh overheatMesh;
    private float smokeTimer;
    [SerializeField, Range(0f, 1f)] private float shotVolume = .22f;
    private AudioSource shotAudio;
    private AudioClip shotClip;
    private float nextShotSound;

    public void PlayShotSound(float elapsed)
    {
        // Skip replayed history and limit rapid-fire weapons to avoid a wall of sound.
        // Match presentation drives this component manually while it is disabled.
        if (elapsed > .75f || !gameObject.activeInHierarchy || Time.unscaledTime < nextShotSound) return;
        if (shotClip == null)
            shotClip = Resources.Load<AudioClip>("Audio/TowerShots/" +
                (heavyRecoil ? "impactPlate_heavy_000" : bowstring != null ? "impactWood_light_000" : "impactGeneric_light_000"));
        if (shotClip == null) return;
        if (shotAudio == null)
        {
            shotAudio = gameObject.AddComponent<AudioSource>();
            shotAudio.playOnAwake = false;
            // Orthographic camera distance should not mute the watched board.
            shotAudio.spatialBlend = 0f;
            shotAudio.rolloffMode = AudioRolloffMode.Linear;
            shotAudio.minDistance = 25f;
            shotAudio.maxDistance = 120f;
            shotAudio.dopplerLevel = 0f;
        }
        nextShotSound = Time.unscaledTime + .1f;
        shotAudio.volume=GameSoundSettings.TowerShots;
        shotAudio.PlayOneShot(shotClip, shotVolume);
    }
    public void SetOverheated(bool value)
    {
        overheated=value;
        if(value)yawVelocity=0;
    }
    private void StepOverheatSmoke(float dt)
    {
        if(overheated&&overheatSmoke==null)
        {
            var root=new GameObject("Overheated weapon smoke");root.transform.SetParent(transform,false);
            overheatSmoke=root.AddComponent<ParticleSystem>();overheatSmoke.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=overheatSmoke.main;main.playOnAwake=false;main.simulationSpace=ParticleSystemSimulationSpace.World;main.maxParticles=24;
            var emission=overheatSmoke.emission;emission.enabled=false;
            var shape=overheatSmoke.shape;shape.enabled=false;
            var size=overheatSmoke.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,.35f,1,1));
            var fade=overheatSmoke.colorOverLifetime;fade.enabled=true;
            fade.color=new Gradient{colorKeys=new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},alphaKeys=new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(.6f,.15f),new GradientAlphaKey(0,1)}};
            overheatMaterial=ValleyTD.ProjectileLab.ProjectileLabMaterials.Transparent(new Color(.45f,.42f,.38f),.6f,true);
            overheatMesh=ValleyTD.ProjectileLab.SporeMortarVisual.FacetedSphere();
            var renderer=root.GetComponent<ParticleSystemRenderer>();renderer.renderMode=ParticleSystemRenderMode.Mesh;renderer.mesh=overheatMesh;renderer.sharedMaterial=overheatMaterial;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
        }
        if(overheatSmoke==null)return;
        if(dt>0)overheatSmoke.Simulate(dt,true,false);
        if(!overheated){smokeTimer=0;return;}
        smokeTimer+=dt;
        while(smokeTimer>=.16f)
        {
            smokeTimer-=.16f;
            var origin=muzzle!=null?muzzle.position:weaponPivot!=null?weaponPivot.position:transform.position+Vector3.up;
            overheatSmoke.Emit(new ParticleSystem.EmitParams{position=origin+Vector3.up*.08f,velocity=new Vector3(.06f,.48f,.02f),startLifetime=.95f,startSize=.22f,startColor=Color.white},1);
        }
    }
    private void OnDestroy()
    {
        if(overheatMaterial!=null)Destroy(overheatMaterial);
        if(overheatMesh!=null)Destroy(overheatMesh);
    }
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
            float kickTime = Mathf.Min(.035f, recoveryDuration * .25f);
            float returnTime = Mathf.InverseLerp(kickTime, recoveryDuration, elapsed);
            // A small rebound as the barrel settles back onto its stop.
            float kick = elapsed < kickTime ? Mathf.SmoothStep(0f, 1f, elapsed / kickTime) :
                Mathf.Cos(returnTime * Mathf.PI * .83f) * (1f - Mathf.SmoothStep(0f, 1f, returnTime));
            float stringTime = Mathf.Clamp01(elapsed / .18f);
            SetShotPose(0f, kick, Mathf.Cos(stringTime * Mathf.PI * 5f) * (1f - stringTime) * (1f - stringTime));
            return;
        }
        float settle = Mathf.Clamp01(elapsed / .22f);
        float spring = Mathf.Cos(settle * Mathf.PI * 3f) * Mathf.Pow(1f - settle, 3f);
        float vibration = Mathf.Cos(settle * Mathf.PI * 5f) * Mathf.Pow(1f - settle, 3f);
        SetShotPose(0f, spring, vibration);
    }

    public void PlayShot(float elapsed = 0f)
    {
        PlayShotSound(elapsed);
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

    void SetShotPose(float tension, float recoil, float vibration = 0f)
    {
        if (bowstring != null)
        {
            bowstring.SetPosition(1, stringRest - Vector3.forward * (drawDistance * tension - .075f * vibration));
        }
        if (recoilBody != null)
        {
            if (!capturedRecoilRotation) { recoilRestRotation = recoilBody.localRotation; capturedRecoilRotation = true; }
            // The Spore Mortar aims and recoils on the same transform. Preserve its live aim.
            Vector3 axis = (recoilBody == weaponPivot ? recoilBody.localRotation : recoilRestRotation) * recoilAxis;
            recoilBody.localPosition = recoilOrigin + axis * (chargeDistance * tension - recoilDistance * recoil);
            if (heavyRecoil && recoilBody != weaponPivot) recoilBody.localRotation = recoilRestRotation * Quaternion.Euler(-recoilPitch * recoil, 0f, 0f);
        }
    }
    public void Aim(Vector3 target)
    {
        aimTarget=target;hasTarget=true;
    }
    public void Step(float dt)
    {
        dt = Mathf.Max(0f, dt);
        StepOverheatSmoke(dt);
        if (shotAge >= 0f)
        {
            shotAge += dt;
            Recover(shotAge);
            if (shotAge >= RecoveryDuration) shotAge = -1f;
        }
        if (overheated || !TryGetYawError(out float yaw)) return;
        float turn = aimSmoothTime > 0f
            ? Mathf.SmoothDampAngle(0f, yaw, ref yawVelocity, aimSmoothTime, turnSpeed, dt)
            : Mathf.Clamp(yaw, -turnSpeed * dt, turnSpeed * dt);
        weaponPivot.rotation = Quaternion.AngleAxis(turn, Vector3.up) * weaponPivot.rotation;
    }

    private void OnDisable()
    {
        if (shotAudio != null) shotAudio.Stop();
        nextShotSound = 0f;
        ResetShotPose();overheated=false;smokeTimer=0;
        if(overheatSmoke!=null)overheatSmoke.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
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
