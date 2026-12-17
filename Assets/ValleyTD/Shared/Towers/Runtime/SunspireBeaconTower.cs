using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValleyTD.Match;
using ValleyTD.Towers.Behaviors;

/// <summary>Standalone hex illumination; radiant ground visuals follow the shared gameplay state.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(ModularTower))]
public sealed class SunspireBeaconTower : MonoBehaviour
{
    [SerializeField,Min(0)] int damage=4;
    [SerializeField,Min(.1f)] float interval=1f;
    [SerializeField,Min(0)] int range=2;
    [SerializeField,Min(0)] int minimumRange;
    ModularTower tower;
    TowerFormDefinition Definition=>(tower!=null?tower:GetComponent<ModularTower>()).Stats;
    public int MaximumRange=>Definition?.range??range;
    public int MinimumRange=>Mathf.Clamp(Definition?.minimumRange??minimumRange,0,MaximumRange);
    static readonly HashSet<SunspireBeaconTower> active=new HashSet<SunspireBeaconTower>();
    readonly HexIlluminationField field=new HexIlluminationField();
    HexTile[] tiles;
    Vector3[] centers;
    int[] counts;
    TowerBuffReceiver buffs;
    SunspireHexEffect hexEffect;
    float nextCast,nextScan;
    public HexTile TargetHex { get; private set; }
    public IReadOnlyList<IlluminatedHex> IlluminatedHexes=>field.Patches;
    public event Action<HexTile> HexIlluminated;
    public int EffectiveDamage=>Mathf.RoundToInt((Definition?.damage??damage)*(1+(buffs!=null?buffs.DamageBonus:0)));
    public float EffectiveInterval=>Mathf.Max(.01f,Definition?.interval??interval)/(1+(buffs!=null?buffs.AttackSpeedBonus:0));
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSources()=>active.Clear();
    void Awake(){tower=GetComponent<ModularTower>();buffs=TowerBuffReceiver.Ensure(gameObject);}
    void OnEnable(){active.Add(this);nextCast=nextScan=0;}
    void OnDisable(){active.Remove(this);field.Clear();TargetHex=null;hexEffect?.Clear();}
    void OnDestroy()=>hexEffect?.Dispose();
    void LateUpdate()
    {
        if(hexEffect==null&&field.Patches.Count>0)hexEffect=new SunspireHexEffect();
        hexEffect?.Apply(tiles,field.Patches);hexEffect?.Tick(Time.deltaTime);
    }
    static Transform BoardRoot(HexTile tile)
    {var map=tile.GetComponentInParent<HexMap>();return map!=null?map.transform:tile.transform.parent;}
    bool Contains(int cell,EnemyHealth enemy)=>tiles[cell]!=null&&SunspireBehavior.Contains(tiles[cell].transform.InverseTransformPoint(enemy.transform.position),Vector3.zero);
    void Update()
    {
        if(GetComponent<TowerBuffReceiver>()?.IsStunned==true)return;
        var origin=GetComponentInParent<HexTile>();if(origin==null){field.Clear();TargetHex=null;return;}
        if(tiles==null||Time.time>=nextScan)
        {
            var found=FindObjectsByType<HexTile>(FindObjectsSortMode.InstanceID)
                .Where(t=>t.gameObject.scene==gameObject.scene&&BoardRoot(t)==BoardRoot(origin))
                .OrderBy(t=>t.GridPosition.x).ThenBy(t=>t.GridPosition.y).ToArray();
            if(tiles==null||!tiles.SequenceEqual(found))
            {
                field.Clear();TargetHex=null;tiles=found;centers=new Vector3[tiles.Length];counts=new int[tiles.Length];
            }
            nextScan=Time.time+.5f;
        }
        field.Advance(Time.deltaTime,_=>isActiveAndEnabled,Pulse);
        if(Time.time<nextCast)return;
        Array.Clear(counts,0,counts.Length);
        for(int cell=0;cell<tiles.Length;cell++)centers[cell]=origin.transform.InverseTransformPoint(tiles[cell].transform.position);
        foreach(var enemy in EnemyHealth.ActiveEnemies)
        {
            if(!enemy.IsAlive||enemy.gameObject.scene!=gameObject.scene)continue;
            for(int cell=0;cell<tiles.Length;cell++)if(Contains(cell,enemy)){counts[cell]++;break;}
        }
        int source=GetInstanceID();
        int target=SunspireBehavior.ChooseHex(Vector3.zero,MaximumRange,centers,counts,cell=>IsLit(tiles[cell],this),field.TargetFor(source),MinimumRange);
        if(target<0){field.Clear();TargetHex=null;nextCast=Time.time;return;}
        bool changed=field.Select(source,target,EffectiveDamage);
        TargetHex=tiles[target];
        if(changed)Pulse(field.Patches[field.Patches.Count-1]);
        nextCast=Time.time+EffectiveInterval;if(changed)HexIlluminated?.Invoke(TargetHex);
    }
    static bool IsLit(HexTile tile,SunspireBeaconTower except)
    {
        foreach(var beacon in active)
            if(beacon!=except)
            foreach(var patch in beacon.field.Patches)
                if(patch.remaining>0&&beacon.tiles[patch.cell]==tile)return true;
        return false;
    }
    void Pulse(IlluminatedHex patch)
    {
        // Damage can disable an enemy, which removes it from the active registry.
        foreach(var enemy in EnemyHealth.ActiveEnemies.ToArray())
            if(enemy.IsAlive&&enemy.gameObject.scene==gameObject.scene&&Contains(patch.cell,enemy))enemy.TakeDamage(patch.damage,transform);
    }
    public static float DamageMultiplierFor(EnemyHealth enemy,Transform attacker)
    {
        if(attacker==null||attacker.GetComponent<ModularTower>()==null)return 1;
        foreach(var beacon in active)
        {
            if(beacon.gameObject.scene!=enemy.gameObject.scene)continue;
            foreach(var patch in beacon.field.Patches)
                if(patch.remaining>0&&beacon.Contains(patch.cell,enemy))return 1+SunspireBehavior.DamageTakenBonus;
        }
        return 1;
    }
}
