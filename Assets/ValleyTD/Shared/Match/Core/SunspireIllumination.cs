using System;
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
            illumination.Advance(dt,source=>Towers[source]&&TowerKinds[source]==TowerKind.SunspireBeacon,PulseIllumination);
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
                if(!Towers[source]||TowerKinds[source]!=TowerKind.SunspireBeacon)continue;
                cooldown[source]-=dt;if(cooldown[source]>.00001f)continue;
                var form=Progression.Find(TowerKinds[source]);
                int cell=SunspireBehavior.ChooseHex(Definition.Cells[source].position,AttackRange(source),illuminationCenters,illuminationCounts,
                    target=>illumination.IsIlluminated(target,source),illumination.TargetFor(source),form?.minimumRange??0);
                if(cell<0){illumination.ClearSource(source);cooldown[source]=0;continue;}
                int damage=AttackDamage(source);
                bool changed=illumination.Select(source,cell,damage);
                if(changed)PulseIllumination(illumination.Patches[illumination.Patches.Count-1]);
                cooldown[source]=AttackInterval(source);
                if(changed){TowerAttacked?.Invoke(source);HexIlluminated?.Invoke(source,cell);}
            }
        }
        void PulseIllumination(IlluminatedHex patch)
        {
            foreach(var enemy in Minions)
                if(enemy.hp>0&&SunspireBehavior.Contains(enemy.position,Definition.Cells[patch.cell].position))
                    Damage(enemy,patch.damage,patch.sourceCell);
        }
        public float IlluminationDamageMultiplier(Vector3 position,int attackingTower)
        {
            foreach(var patch in illumination.Patches)
                if(patch.remaining>0&&SunspireBehavior.Contains(position,Definition.Cells[patch.cell].position))
                    return 1+SunspireBehavior.DamageTakenBonus;
            return 1;
        }
    }
}
