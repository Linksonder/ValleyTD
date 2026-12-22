using UnityEngine;
using ValleyTD.Match;

namespace ValleyTD.Towers.Behaviors
{
    public enum HexPreviewRole { None, Placement, Support }

    /// <summary>Pure tower-owned rules shared by simulation, prefab components and map previews.</summary>
    public interface ITowerInfluence
    {
        HexPreviewRole PreviewAt(Vector2Int source,Vector2Int hex);
        float AttackSpeedAt(Vector2Int source,Vector2Int target,TowerAttack targetAttack);
        float DamageAt(Vector2Int source,Vector2Int target,TowerAttack targetAttack);
    }

    public static class TowerBehaviors
    {
        public static ITowerInfluence Influence(TowerKind kind)=>kind==TowerKind.SanctuaryOfGrace?SanctuaryBehavior.Instance:null;
        // The range check belongs to the caller because upgrades can extend an aura.
        public static float NativeAura(TowerKind kind,bool speed,float strength)
        {
            if(Influence(kind)!=SanctuaryBehavior.Instance)return 0;
            return (speed?SanctuaryBehavior.AttackSpeedBonus:SanctuaryBehavior.DamageBonus)*(1+strength);
        }
        public static float AttackSpeedBonus(BoardDefinition board,bool[] occupied,TowerKind[] kinds,TowerProgressionSettings progression,int target)
            =>Bonus(board,occupied,kinds,progression,target,false);
        public static float DamageBonus(BoardDefinition board,bool[] occupied,TowerKind[] kinds,TowerProgressionSettings progression,int target)
            =>Bonus(board,occupied,kinds,progression,target,true);
        static float Bonus(BoardDefinition board,bool[] occupied,TowerKind[] kinds,TowerProgressionSettings progression,int target,bool damage)
        {
            if(target<0||target>=occupied.Length||!occupied[target])return 0;
            var t=board.Cells[target];var attack=progression.Find(kinds[target])?.attack??TowerAttack.Arrow;
            float bonus=0;
            for(int source=0;source<occupied.Length;source++)
            {
                if(!occupied[source])continue;
                var behavior=Influence(kinds[source]);if(behavior==null)continue;
                var s=board.Cells[source];
                // Strongest influence wins; permanent upgrades remain separate.
                var sourcePosition=new Vector2Int(s.x,s.y);var targetPosition=new Vector2Int(t.x,t.y);
                bonus=Mathf.Max(bonus,damage?behavior.DamageAt(sourcePosition,targetPosition,attack):behavior.AttackSpeedAt(sourcePosition,targetPosition,attack));
            }
            return bonus;
        }
    }
}
