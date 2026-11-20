using UnityEngine;
using ValleyTD.Match;

[DisallowMultipleComponent]
public sealed class TowerIdentity : MonoBehaviour
{
    [SerializeField] private TowerKind kind;
    public TowerKind Kind=>kind;
    public static TowerKind Read(ModularTower tower)=>tower!=null&&tower.TryGetComponent<TowerIdentity>(out var identity)?identity.Kind:TowerKind.Paladin;
}
