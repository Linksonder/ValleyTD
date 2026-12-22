using System;
using UnityEngine;

/// <summary>Cosmetic motion for named parts in a tower's imported model.</summary>
[DisallowMultipleComponent]
public sealed class TowerIdleMotion : MonoBehaviour
{
    [SerializeField] string[] rotatingParts = Array.Empty<string>();
    [SerializeField] float degreesPerSecond = 24f;
    [SerializeField] Vector3 rotationAxis = Vector3.up;
    [SerializeField] string[] risingRings = Array.Empty<string>();
    [SerializeField, Min(.1f)] float ringPeriod = 2.6f;
    [SerializeField, Min(0f)] float ringRise = .76f;

    sealed class Pose
    {
        public Transform part;
        public Vector3 position, scale, pivot, axis, rise;
        public Quaternion rotation;

        public Pose(Transform part)
        {
            this.part = part;
            position = part.localPosition;
            rotation = part.localRotation;
            scale = part.localScale;
        }

        public void Restore()
        {
            if (part == null) return;
            part.localPosition = position;
            part.localRotation = rotation;
            part.localScale = scale;
        }
    }

    [SerializeField] bool chargeDriven;
    [SerializeField] bool dramaticCharge;
    [SerializeField,Min(0)] float chargeSpinTopSpeed=1000;
    [SerializeField,Min(1)] float chargeSpinMinimum=45;
    [SerializeField,Min(.1f)] float chargeSpinAcceleration=6;
    [SerializeField,Min(.1f)] float chargeSpinDeceleration=18;
    float chargeSpinSpeed;
    [SerializeField,Min(.01f)] float releaseFlashDuration=.16f;
    float releaseFlashLeft;
    void SampleBurstCharge()
    {
        if(!dramaticCharge)return;
        if(chargeHalo==null)
        {
            chargeMaterial=new Material(Resources.Load<Material>("GameplayUnlit")){color=new Color(.4f,1.4f,1.8f)};
            var go=new GameObject("Arcane charge and muzzle flash",typeof(LineRenderer));go.layer=gameObject.layer;go.transform.SetParent(transform,false);
            chargeHalo=go.GetComponent<LineRenderer>();chargeHalo.useWorldSpace=false;chargeHalo.loop=true;chargeHalo.positionCount=40;chargeHalo.sharedMaterial=chargeMaterial;
            chargeHalo.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;chargeHalo.receiveShadows=false;
        }
        bool firing=releaseFlashLeft>0;chargeHalo.gameObject.SetActive(firing||charge>.02f);if(!chargeHalo.gameObject.activeSelf)return;
        float discharge=1-Mathf.Clamp01(releaseFlashLeft/releaseFlashDuration);
        float radius=firing?Mathf.Lerp(.23f,.85f,discharge*(2f-discharge)):Mathf.Lerp(.34f,.23f,charge);
        chargeHalo.startWidth=chargeHalo.endWidth=firing?.09f*(1-discharge):.012f+.04f*charge*charge;
        for(int i=0;i<40;i++){float angle=i*Mathf.PI*2/40;chargeHalo.SetPosition(i,new Vector3(Mathf.Sin(angle)*radius,1.63f,Mathf.Cos(angle)*radius));}
    }
    [SerializeField] bool runeWeaverCharge;
    [SerializeField,Min(.1f)] float chargeRingRadius=.78f;
    LineRenderer chargeHalo,chargeSpiral;Material chargeMaterial;
    void SampleWeaverCharge(float seconds)
    {
        if(!runeWeaverCharge)return;
        if(chargeHalo==null)
        {
            chargeMaterial=new Material(Resources.Load<Material>("GameplayUnlit")){color=new Color(.12f,.85f,1)};
            LineRenderer Line(string name,bool loop,int points)
            {
                var go=new GameObject(name,typeof(LineRenderer));go.layer=gameObject.layer;go.transform.SetParent(transform,false);
                var line=go.GetComponent<LineRenderer>();line.useWorldSpace=false;line.loop=loop;line.positionCount=points;line.sharedMaterial=chargeMaterial;
                line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;line.receiveShadows=false;return line;
            }
            chargeHalo=Line("Weaver Charge Halo",true,40);chargeSpiral=Line("Gathering Arcane Energy",false,48);
        }
        bool visible=charge>.015f;chargeHalo.gameObject.SetActive(visible);chargeSpiral.gameObject.SetActive(visible);if(!visible)return;
        chargeHalo.startWidth=chargeHalo.endWidth=.018f+.045f*charge;
        chargeSpiral.startWidth=.008f+.023f*charge;chargeSpiral.endWidth=.006f;
        float radius=Mathf.Lerp(chargeRingRadius,chargeRingRadius*.45f,charge);
        for(int i=0;i<40;i++){float angle=i*Mathf.PI*2/40;chargeHalo.SetPosition(i,new Vector3(Mathf.Sin(angle)*radius,.17f,Mathf.Cos(angle)*radius));}
        for(int i=0;i<48;i++)
        {
            float t=i/47f,angle=t*Mathf.PI*4-seconds*(2+charge*6);float r=radius*(1-t)*.65f+.08f;
            chargeSpiral.SetPosition(i,new Vector3(Mathf.Cos(angle)*r,.25f+t*1.5f,Mathf.Sin(angle)*r));
        }
    }
    void OnDestroy(){if(chargeMaterial!=null)Destroy(chargeMaterial);}
    float charge,chargeTarget,chargeAngle;int pulse=-1;
    Renderer[] chargeGlow;MaterialPropertyBlock glowBlock;
    public void SetCharge(float value,int sequence)
    {
        if(!chargeDriven)return;
        if(pulse!=sequence){if(dramaticCharge&&pulse>=0&&sequence>pulse)releaseFlashLeft=releaseFlashDuration;charge=Mathf.Clamp01(value);pulse=sequence;}
        chargeTarget=Mathf.Clamp01(value);
    }
    Pose[] spin, rings;
    float enabledAt;
    public bool Paused { get; set; }

    void OnEnable(){enabledAt=Time.unscaledTime;chargeSpinSpeed=chargeSpinMinimum;}
    void Update()
    {
        if(Paused){enabledAt+=Time.unscaledDeltaTime;return;}
        if(chargeDriven)
        {
            charge=Mathf.Lerp(charge,chargeTarget,1-Mathf.Exp(-16*Time.deltaTime));
            releaseFlashLeft=Mathf.Max(0,releaseFlashLeft-Time.deltaTime);
            if(dramaticCharge)
            {
                float targetSpeed=Mathf.Lerp(chargeSpinMinimum,Mathf.Max(chargeSpinMinimum,chargeSpinTopSpeed),charge*charge);
                float response=targetSpeed<chargeSpinSpeed?chargeSpinDeceleration:chargeSpinAcceleration;
                chargeSpinSpeed=Mathf.Lerp(chargeSpinSpeed,targetSpeed,1-Mathf.Exp(-response*Time.deltaTime));
                chargeAngle+=Mathf.Max(chargeSpinMinimum,chargeSpinSpeed)*Time.deltaTime;
            }
            else chargeAngle+=Mathf.Lerp(15,240,charge*charge)*Time.deltaTime;
        }
        Sample(Time.unscaledTime-enabledAt);
    }
    void OnDisable(){Paused=false;charge=chargeTarget=releaseFlashLeft=0;if(chargeHalo!=null)chargeHalo.gameObject.SetActive(false);if(chargeSpiral!=null)chargeSpiral.gameObject.SetActive(false);Restore();}

    public void Sample(float seconds)
    {
        if(spin==null||NeedsRebind(spin)||NeedsRebind(rings)||spin.Length==0&&rotatingParts.Length>0||rings.Length==0&&risingRings.Length>0)
        {Restore();Capture();}
        SampleWeaverCharge(seconds);
        SampleBurstCharge();
        float angle = Mathf.Repeat(chargeDriven?chargeAngle:seconds * degreesPerSecond, 360f);
        if(chargeDriven)
        {
            if(chargeGlow==null)chargeGlow=Array.FindAll(GetComponentsInChildren<Renderer>(true),r=>r.name.Contains("Glow")||r.name.Contains("Orb"));
            if(glowBlock==null)glowBlock=new MaterialPropertyBlock();
            float intensity=dramaticCharge?Mathf.Lerp(.2f,7,charge*charge):Mathf.Lerp(.3f,3.8f,charge);
            if(dramaticCharge&&releaseFlashLeft>0)intensity=Mathf.Lerp(intensity,12,releaseFlashLeft/releaseFlashDuration);
            glowBlock.SetColor("_EmissionColor",new Color(.02f,.8f,1f)*intensity);
            foreach(var renderer in chargeGlow)renderer.SetPropertyBlock(glowBlock);
        }
        foreach (var pose in spin)
        {
            if (pose.part == null) continue;
            var turn = Quaternion.AngleAxis(angle, pose.axis);
            pose.part.localPosition = pose.pivot + turn * (pose.position - pose.pivot);
            pose.part.localRotation = turn * pose.rotation;
        }
        for (int i = 0; i < rings.Length; i++)
        {
            var pose = rings[i];
            if (pose.part == null) continue;
            float phase = Mathf.Repeat(seconds / ringPeriod + i / (float)rings.Length, 1f);
            float diameter = .08f + .92f * Mathf.Sin(phase * Mathf.PI);
            pose.part.localPosition = pose.pivot + pose.rise * Mathf.SmoothStep(0f,1f,phase);
            var scale = pose.scale * diameter;
            pose.part.localScale = scale;
        }
    }

    public void Restore()
    {
        if (spin == null) return;
        foreach (var pose in spin) pose.Restore();
        foreach (var pose in rings) pose.Restore();
        spin = null;
        rings = null;
    }

    void Capture()
    {
        var parts = GetComponentsInChildren<Transform>(true);
        spin = Find(parts, rotatingParts);
        rings = Find(parts, risingRings);
        if (spin.Length > 0)
        {
            Vector3 center = spin[0].part.position;
            foreach (var pose in spin)
            {
                pose.pivot = pose.part.parent.InverseTransformPoint(center);
                pose.axis = pose.part.parent.InverseTransformDirection(transform.TransformDirection(rotationAxis.normalized));
            }
        }
        if (rings.Length == 0) return;
        float bottom = float.MaxValue;
        foreach (var pose in rings)
            bottom = Mathf.Min(bottom, transform.InverseTransformPoint(pose.part.position).y);
        bottom -= .12f;
        foreach (var pose in rings)
        {
            float y = transform.InverseTransformPoint(pose.part.position).y;
            var parent = pose.part.parent;
            pose.pivot = pose.position + parent.InverseTransformVector(transform.TransformVector(Vector3.up * (bottom - y)));
            pose.rise = parent.InverseTransformVector(transform.TransformVector(Vector3.up * ringRise));
        }
    }

    static Pose[] Find(Transform[] parts, string[] names)
    {
        var poses = new System.Collections.Generic.List<Pose>(names.Length);
        foreach (string name in names)
        {
            // Artists can use either the FBX's batched motion meshes or the
            // original Blender hierarchy. Never animate a hidden duplicate.
            var part = Array.Find(parts, candidate => candidate.parent != null && candidate.gameObject.activeInHierarchy && candidate.name == name);
            if(part==null)
                part=Array.Find(parts,candidate=>candidate.parent!=null&&candidate.gameObject.activeInHierarchy&&PartName(candidate.name)==PartName(name));
            if (part != null) poses.Add(new Pose(part));
        }
        return poses.ToArray();
    }
    static string PartName(string name)=>name.Replace("SunspireMotion_","").Replace('_',' ').Trim();
    static bool NeedsRebind(Pose[] poses)=>poses!=null&&Array.Exists(poses,p=>p.part==null||!p.part.gameObject.activeInHierarchy);
}
