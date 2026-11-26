using UnityEngine;
using ValleyTD.Match;

namespace ValleyTD.Towers.Behaviors
{
    public sealed class SanctuaryBehavior : ITowerInfluence
    {
        public static readonly SanctuaryBehavior Instance=new SanctuaryBehavior();
        public const float AttackSpeedBonus=.2f;
        public const float DamageBonus=.2f;
        public HexPreviewRole PreviewAt(Vector2Int source,Vector2Int hex)=>source==hex?HexPreviewRole.Placement:
            BoardDefinition.AreNeighbours(source,hex)?HexPreviewRole.Support:HexPreviewRole.None;
        public float AttackSpeedAt(Vector2Int source,Vector2Int target,TowerAttack targetAttack)=>
            targetAttack!=TowerAttack.Support&&PreviewAt(source,target)==HexPreviewRole.Support?AttackSpeedBonus:0;
        public float DamageAt(Vector2Int source,Vector2Int target,TowerAttack targetAttack)=>
            targetAttack!=TowerAttack.Support&&PreviewAt(source,target)==HexPreviewRole.Support?DamageBonus:0;
    }
}
