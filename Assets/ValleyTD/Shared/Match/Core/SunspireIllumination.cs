using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using ValleyTD.Towers.Behaviors;

namespace ValleyTD.Match
{
    public sealed partial class BoardSimulation
    {
        readonly HexIlluminationField illumination=new HexIlluminationField();
        Vector3[] illuminationCenters;
        int[] illuminationCounts;
        public IReadOnlyList<IlluminatedHex> IlluminatedHexes=>illumination.Patches;
        public event Action<int,int> HexIlluminated;

        void TickIllumination(float dt)
        {
            illumination.Advance(dt,source=>Towers[source]&&Progression.Find(TowerKinds[source])?.attack==TowerAttack.HexLight,PulseIllumination);
            if(illuminationCenters==null)
            {
                illuminationCenters=new Vector3[Heights.Length];illuminationCounts=new int[Heights.Length];
                for(int cell=0;cell<Heights.Length;cell++)illuminationCenters[cell]=Definition.Cells[cell].position;
            }
            Array.Clear(illuminationCounts,0,illuminationCounts.Length);
            foreach(var enemy in Minions)
            {
                if(enemy.hp<=0)continue;
                for(int cell=0;cell<Heights.Length;cell++)
                    if(SunspireBehavior.Contains(enemy.position,illuminationCenters[cell])){illuminationCounts[cell]++;break;}
            }
            for(int source=0;source<Towers.Length;source++)
            {
                if(!Towers[source]||TowerStunRemaining[source]>0||Progression.Find(TowerKinds[source])?.attack!=TowerAttack.HexLight)continue;
                cooldown[source]-=dt;if(cooldown[source]>.00001f)continue;
                var form=Progression.Find(TowerKinds[source]);
                int cell=SunspireBehavior.ChooseHex(Definition.Cells[source].position,AttackRange(source),illuminationCenters,illuminationCounts,
                    target=>illumination.IsIlluminated(target,source),illumination.TargetFor(source),form?.minimumRange??0);
                if(cell<0){illumination.ClearSource(source);cooldown[source]=0;continue;}
                int damage=AttackDamage(source);
                bool changed=illumination.Select(source,cell,damage,SunspireBehavior.Duration*(1+Modifier(source,UpgradeStat.EffectDuration)),1/(1+Modifier(source,UpgradeStat.TickRate)));
                if(changed)PulseIllumination(illumination.Patches[illumination.Patches.Count-1]);
                cooldown[source]=AttackInterval(source);
                if(changed){TowerAttacked?.Invoke(source);HexIlluminated?.Invoke(source,cell);}
            }
        }
        void PulseIllumination(IlluminatedHex patch)
        {
            if(TowerStunRemaining[patch.sourceCell]>0)return;
            var target=Minions.FirstOrDefault(m=>m.hp>0&&SunspireBehavior.Contains(m.position,Definition.Cells[patch.cell].position));
            if(target==null)return;
            int damage=patch.damage;int magic=PrepareArcaneAttack(patch.sourceCell,target,ref damage,out bool echo);
            for(int cast=0;cast<(echo?2:1);cast++)foreach(var enemy in Minions)
                if(enemy.hp>0&&SunspireBehavior.Contains(enemy.position,Definition.Cells[patch.cell].position))
                    Damage(enemy,damage,patch.sourceCell,null,cast==0?magic:InfusionDamage(patch.sourceCell),true);
        }
        public float IlluminationDamageMultiplier(Vector3 position,int attackingTower)
        {
            foreach(var patch in illumination.Patches)
                if(patch.remaining>0&&SunspireBehavior.Contains(position,Definition.Cells[patch.cell].position))
                    return 1+SunspireBehavior.DamageTakenBonus*(1+Modifier(patch.sourceCell,UpgradeStat.EffectStrength));
            return 1;
        }
    }
}
