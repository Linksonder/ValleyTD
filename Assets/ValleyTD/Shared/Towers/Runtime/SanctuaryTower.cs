using UnityEngine;
using ValleyTD.Towers.Behaviors;

[DisallowMultipleComponent]
public sealed class SanctuaryTower : TowerInfluenceSource
{
    public override ITowerInfluence Behavior=>SanctuaryBehavior.Instance;
}
