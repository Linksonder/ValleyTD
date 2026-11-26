using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValleyTD.Match;
using ValleyTD.Towers.Behaviors;

/// <summary>Prefab adapter for a tower's pure influence rules. Match views disable this component.</summary>
[RequireComponent(typeof(ModularTower))]
public abstract class TowerInfluenceSource : MonoBehaviour
{
    static readonly HashSet<TowerInfluenceSource> active=new HashSet<TowerInfluenceSource>();
    static readonly TowerProgressionSettings definitions=new TowerProgressionSettings();
    HexTile[] coverageTiles;
    TowerBlessingVisual coverage;
    float nextCoverageRefresh;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSources()=>active.Clear();
    public abstract ITowerInfluence Behavior { get; }
    protected virtual void OnEnable()=>active.Add(this);
    protected virtual void OnDisable()
    {
        active.Remove(this);
        if(coverage!=null)for(int i=0;i<coverageTiles.Length;i++)coverage.SetCovered(i,false);
    }
    protected virtual void OnDestroy()=>coverage?.Dispose();
    protected virtual void LateUpdate()
    {
        if(Time.time<nextCoverageRefresh)return;
        nextCoverageRefresh=Time.time+.1f;
        var tiles=FindObjectsByType<HexTile>(FindObjectsSortMode.InstanceID).Where(t=>t.gameObject.scene==gameObject.scene).ToArray();
        if(coverageTiles==null||!coverageTiles.SequenceEqual(tiles))
        {
            coverage?.Dispose();coverageTiles=tiles;
            coverage=new TowerBlessingVisual(tiles,definitions,transform,false);
        }
        var origin=GetComponentInParent<HexTile>();
        for(int i=0;i<tiles.Length;i++)
            coverage.SetCovered(i,Connected(origin,tiles[i])&&Behavior.PreviewAt(origin.GridPosition,tiles[i].GridPosition)==HexPreviewRole.Support);
    }
    static bool Connected(HexTile origin,HexTile tile)
    {
        if(origin==null||tile==null||origin.GetComponentInParent<HexMap>()!=tile.GetComponentInParent<HexMap>())return false;
        var delta=tile.transform.position-origin.transform.position;delta.y=0;
        float scale=Mathf.Max(Mathf.Abs(origin.transform.lossyScale.x),Mathf.Abs(origin.transform.lossyScale.z));
        return delta.sqrMagnitude<=4.1f*scale*scale;
    }

    public static float AttackSpeedFor(ModularTower target)
        =>BonusFor(target,false);
    public static float DamageFor(ModularTower target)
        =>BonusFor(target,true);
    static float BonusFor(ModularTower target,bool damage)
    {
        if(target==null||!target.isActiveAndEnabled)return 0;
        if(target.GetComponent<TowerInfluenceSource>()!=null)return 0;
        var tile=target.GetComponentInParent<HexTile>();if(tile==null)return 0;
        var attack=(target.Stats??definitions.Find(TowerIdentity.Read(target)))?.attack??TowerAttack.Arrow;
        float bonus=0;
        foreach(var source in active)
        {
            if(source==null||!source.isActiveAndEnabled||source.gameObject.scene!=target.gameObject.scene)continue;
            var origin=source.GetComponentInParent<HexTile>();if(origin==null)continue;
            // Repeated lane templates can share grid coordinates. Never influence another board/lane.
            if(!Connected(origin,tile))continue;
            bonus=Mathf.Max(bonus,damage?source.Behavior.DamageAt(origin.GridPosition,tile.GridPosition,attack):source.Behavior.AttackSpeedAt(origin.GridPosition,tile.GridPosition,attack));
        }
        return bonus;
    }
}
