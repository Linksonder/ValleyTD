using UnityEngine;
using ValleyTD.Match;

[DisallowMultipleComponent]
public sealed class TowerIdentity : MonoBehaviour
{
    [SerializeField] private TowerKind kind;
    public TowerKind Kind=>GetComponent<ModularTower>()?.Stats?.kind??kind;
    public static TowerKind Read(ModularTower tower)=>tower==null?TowerKind.Paladin:tower.Stats?.kind??(tower.TryGetComponent<TowerIdentity>(out var identity)?identity.Kind:TowerKind.Paladin);
}
