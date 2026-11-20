using UnityEngine;

/// <summary>Cosmetic droplets and Blender spore bolts; never applies combat damage.</summary>
[DisallowMultipleComponent]
public sealed class SporebornEffects : MonoBehaviour
{
    [SerializeField] private Transform emitter;
    [SerializeField] private Transform[] droplets;
    [SerializeField] private Renderer[] glowRenderers;
    [SerializeField] private ParticleSystem ambientSpores,ruptureSpores,attackSpores,impactSpores;
    [SerializeField] private float cycleSeconds=3.6f,fallDistance=.38f;
    private float clock;
    private float[] previous;
    private MaterialPropertyBlock properties;
    private (Renderer renderer,int slot,Color color)[] emissionSlots;
    public int RuptureCount { get; private set; }
    public int AttackCount { get; private set; }
    public int ImpactCount { get; private set; }
    private void OnEnable()
    {
        clock=0;RuptureCount=AttackCount=ImpactCount=0;
        if(droplets==null)droplets=System.Array.Empty<Transform>();
        if(glowRenderers==null)glowRenderers=System.Array.Empty<Renderer>();
        if(emissionSlots==null)
        {
            var slots=new System.Collections.Generic.List<(Renderer,int,Color)>();
            foreach(var renderer in glowRenderers)if(renderer!=null)
            {
                var mats=renderer.sharedMaterials;for(int i=0;i<mats.Length;i++)if(mats[i]!=null&&mats[i].IsKeywordEnabled("_EMISSION"))slots.Add((renderer,i,mats[i].GetColor("_EmissionColor")));
            }
            emissionSlots=slots.ToArray();
        }
        previous=new float[droplets.Length];for(int i=0;i<previous.Length;i++)previous[i]=-1;
        foreach(var system in new[]{ambientSpores,ruptureSpores})if(system!=null)system.Play();
        // Keep old prefab references compatible, but suppress the replaced volley and impact.
        foreach(var system in new[]{attackSpores,impactSpores})if(system!=null)system.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
    }
    private void Update()
    {
        if(emitter==null)return;clock+=Time.deltaTime;
        for(int i=0;i<droplets.Length;i++)
        {
            float phase=Mathf.Repeat(clock/cycleSeconds+i*.31f,1);
            float growth=Mathf.SmoothStep(.05f,1,Mathf.Clamp01(phase/.57f));
            float stretch=1+Mathf.SmoothStep(0,.65f,Mathf.InverseLerp(.48f,.69f,phase));
            float fall=Mathf.InverseLerp(.69f,.86f,phase);fall=fall*fall*fallDistance;
            var drop=droplets[i];drop.gameObject.SetActive(phase<.86f);
            drop.localScale=new Vector3(.74f*growth/stretch,.74f*growth*stretch,.74f*growth/stretch);
            Vector3 offset=transform.TransformVector(new Vector3((i-1)*.14f,0,i==1?-.015f:.015f));
            drop.position=emitter.position+offset-transform.up*(.15f*drop.localScale.y+fall);
            if(previous[i]>=0&&previous[i]<.86f&&phase>=.86f){Burst(drop.position,14);RuptureCount++;}
            previous[i]=phase;
        }
        if(properties==null)properties=new MaterialPropertyBlock();
        float pulse=.85f+.25f*Mathf.Sin(clock*2.2f);
        foreach(var slot in emissionSlots)
        {
            if(slot.renderer==null)continue;
            slot.renderer.GetPropertyBlock(properties,slot.slot);properties.SetColor("_EmissionColor",slot.color*pulse);slot.renderer.SetPropertyBlock(properties,slot.slot);
        }
    }
    private void Burst(Vector3 position,int count)
    {
        if(ruptureSpores==null)return;
        var p=new ParticleSystem.EmitParams{position=position};ruptureSpores.Emit(p,count);
    }
    public void PlayAttack(Vector3 target,float? duration=null,float age=0f)=>Launch(target,null,duration,age);
    public void PlayAttack(Transform target,float? duration=null,float age=0f){if(target!=null)Launch(target.position,target,duration,age);}
    private void Launch(Vector3 target,Transform follow,float? duration,float age)
    {
        if(!isActiveAndEnabled||emitter==null)return;
        var weapon=GetComponent<TowerWeaponView>();
        if(weapon!=null){weapon.Aim(target);weapon.Step(1f);}
        SporeBoltVisual.Launch(transform,emitter.position,target,follow,()=>ImpactCount++,duration,age);
        AttackCount++;
    }
    private void OnDisable()
    {
        foreach(var system in new[]{ambientSpores,ruptureSpores,attackSpores,impactSpores})if(system!=null)system.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        if(droplets!=null)foreach(var drop in droplets)if(drop!=null)drop.gameObject.SetActive(false);
        if(glowRenderers!=null)foreach(var renderer in glowRenderers)if(renderer!=null)renderer.SetPropertyBlock(null);
        foreach(var bolt in GetComponentsInChildren<SporeBoltVisual>(true))Destroy(bolt.gameObject);
    }
}

