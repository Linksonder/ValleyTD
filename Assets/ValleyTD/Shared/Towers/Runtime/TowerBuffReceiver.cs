using UnityEngine;
using ValleyTD.Match;

/// <summary>Standalone attack modifier and presentation; disabled on simulation-controlled views.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(ModularTower))]
public sealed class TowerBuffReceiver : MonoBehaviour
{
    private float stunnedUntil;
    public bool IsStunned=>Time.time<stunnedUntil;
    public void Stun(float seconds)=>stunnedUntil=Mathf.Max(stunnedUntil,Time.time+seconds);
    ModularTower tower;
    TowerBlessingVisual visual;
    HexTile visualTile;
    public float AttackSpeedBonus=>isActiveAndEnabled?TowerInfluenceSource.AttackSpeedFor(tower):0;
    public float DamageBonus=>isActiveAndEnabled?TowerInfluenceSource.DamageFor(tower):0;
    public static TowerBuffReceiver Ensure(GameObject tower)=>tower.TryGetComponent<TowerBuffReceiver>(out var buffs)?buffs:tower.AddComponent<TowerBuffReceiver>();
    void Awake()=>tower=GetComponent<ModularTower>();
    void LateUpdate()
    {
        var tile=GetComponentInParent<HexTile>();
        bool blessed=tile!=null&&AttackSpeedBonus>0;
        if(visual!=null&&visualTile!=tile){visual.Dispose();visual=null;}
        if(blessed&&visual==null)
        {
            visualTile=tile;
            // Keep markers outside the tower hierarchy so their bounds never raise their own anchor.
            visual=new TowerBlessingVisual(new[]{tile},new TowerProgressionSettings(),tile.transform);
        }
        visual?.SetBlessed(0,blessed);visual?.Step(Time.deltaTime);
    }
    void OnDisable()=>visual?.SetBlessed(0,false);
    void OnDestroy()=>visual?.Dispose();
}
