using System.Collections.Generic;
using UnityEngine;

namespace ValleyTD.Match
{
    public sealed partial class BoardSimulation
    {
        // Keep cell order stable: earlier hits and in-flight reservations affect later targets.
        void TickTowerAttacks(float dt)
        {
            for(int cell=0;cell<Towers.Length;cell++)
            {
                if(TowerStunRemaining[cell]>0){BeamTargets[cell]=0;continue;}
                if(!Towers[cell])
                {
                    cooldown[cell]-=dt;
                    ClearBeam(cell);
                    continue;
                }

                var form=Progression.Find(TowerKinds[cell]);
                // Area fields and support effects run before moving projectiles.
                if(form?.attack==TowerAttack.HexLight||form?.attack==TowerAttack.Support)continue;
                if(form?.UsesCharge==true)TickChargedAttack(cell,form,dt);
                else TickDirectAttack(cell,form,dt);
            }
            for(int cell=0;cell<BeamTargets.Length;cell++)
                if(laserLocks[cell]!=null&&laserLocks[cell].hp<=0)ClearBeam(cell);
        }

        void ClearBeam(int cell)
        {
            BeamTargets[cell]=0;
            laserLocks[cell]=null;
        }

        void TickDirectAttack(int cell,TowerFormDefinition form,float dt)
        {
            bool beam=form?.attack==TowerAttack.Beam;
            float previousCooldown=cooldown[cell];
            cooldown[cell]-=dt;
            var resource=ResourceFor(form);
            if(resource?.Ready(UpgradeStates[cell])==false||!beam&&cooldown[cell]>.00001f)return;

            int range=AttackRange(cell);
            var position=Definition.Cells[cell].position;
            var target=FindDirectTarget(cell,form,position,range,beam);
            if(target==null)
            {
                ClearBeam(cell);
                cooldown[cell]=0;
                return;
            }
            if(beam)
            {
                if(BeamTargets[cell]==0&&cooldown[cell]<0)cooldown[cell]=0;
                BeamTargets[cell]=target.id;
                BeamEnds[cell]=target.position+Vector3.up*.3f;
                laserLocks[cell]=target;
                if(cooldown[cell]>.00001f)return;
            }

            FireDirectAttack(cell,form,resource,target,position,range);
            // One stack per attack cycle. Extra shots and echoes do not retrigger it.
            var momentum=AppliedUpgrade(cell,"momentum");
            if(momentum!=null)
            {
                var state=UpgradeStates[cell];
                state.momentum=Mathf.Min(momentum.maximum,state.momentum+Modifier(cell,UpgradeStat.Momentum));
                state.momentumRemaining=momentum.duration;
            }
            float interval=AttackInterval(cell);
            bool retainRemainder=beam||InfluenceSpeedBonus(cell)>0&&previousCooldown>0;
            cooldown[cell]=retainRemainder?cooldown[cell]+interval:interval;
            TowerAttacked?.Invoke(cell);
        }

        readonly List<(SimMinion unit, Vector2 offset)> fangTargets = new List<(SimMinion, Vector2)>();

        Vector2 FangAim(int cell, SimMinion unit, float reach)
        {
            var origin = Definition.Cells[cell].position;
            var muzzle = origin + Vector3.up * (Heights[cell] + TowerStats.MuzzleHeight(TowerKind.FangBallista));
            var end = new Vector3(origin.x + reach, unit.position.y + .3f, origin.z);
            float duration = TowerStats.ProjectileFlightTime(TowerKind.FangBallista, TowerAttack.Pierce, muzzle, end);
            var offset = new Vector2(unit.position.x-origin.x, unit.position.z-origin.z);
            var velocity = new Vector2(unit.facingVelocity.x, unit.facingVelocity.z);
            return offset + velocity * (duration * Mathf.Clamp01(offset.magnitude / reach));
        }

        SimMinion FindDirectTarget(int cell,TowerFormDefinition form,Vector3 position,int range,bool beam)
        {
            int minimum=form?.minimumRange??0;
            var filter=form?.targetFilter??TowerTargetFilter.Any;
            var locked=beam?laserLocks[cell]:null;
            if(locked!=null&&locked.id==BeamTargets[cell]&&locked.hp>0&&
                HexRange.Contains(position,locked.position,range,minimum)&&CanTarget(locked,filter))return locked;

            var key=Bucket(position);
            float length=HexRange.WorldReach(range);
            int reach=Mathf.CeilToInt(length/2f);
            bool fang=TowerKinds[cell]==TowerKind.FangBallista && form?.attack==TowerAttack.Pierce;
            if(fang) fangTargets.Clear();
            SimMinion target=null;
            float nearest=float.PositiveInfinity;
            for(int x=-reach;x<=reach;x++)
            for(int y=-reach;y<=reach;y++)
            {
                if(!spatial.TryGetValue(key+new Vector2Int(x,y),out var bucket))continue;
                foreach(var candidate in bucket)
                {
                    if(candidate.hp<=0||!HexRange.Contains(position,candidate.position,range,minimum))continue;
                    if(fang)
                    {
                        if(!CanTarget(candidate,filter))continue;
                        fangTargets.Add((candidate,FangAim(cell,candidate,length)));
                        continue;
                    }
                    float distance=FlatDistanceSquared(position,candidate.position);
                    // Preserve the last matching candidate on equal distances.
                    if(distance>nearest||!CanTarget(candidate,filter))continue;
                    target=candidate;
                    nearest=distance;
                }
            }
            if(fang)
            {
                int best=0;
                foreach(var aim in fangTargets)
                {
                    var dir=aim.offset.normalized;
                    int hits=0;
                    foreach(var other in fangTargets)
                    {
                        float along=Vector2.Dot(dir,other.offset);
                        float across=dir.x*other.offset.y-dir.y*other.offset.x;
                        if(along>0 && along<=length && Mathf.Abs(across)<=FangHitWidth(other.unit))hits++;
                    }
                    float distance=aim.offset.sqrMagnitude;
                    if(hits<best || hits==best && distance>=nearest)continue;
                    target=aim.unit;
                    nearest=distance;
                    best=hits;
                }
                fangTargets.Clear();
            }
            return target;
        }

        void FireDirectAttack(int cell,TowerFormDefinition form,ResourceStrategy resource,SimMinion target,Vector3 position,int range)
        {
            var kind=TowerKinds[cell];
            int damage=Mathf.RoundToInt(AttackDamage(cell)*SpendAttackResource(cell,target.id,form,resource));
            int magic=PrepareArcaneAttack(cell,target,ref damage,out bool echo);
            var attack=TowerStats.ProjectileAttack(kind,form);
            var end=target.position+Vector3.up*.3f;
            if(attack==TowerAttack.Pierce)
            {
                var direction=new Vector2(target.position.x-position.x,target.position.z-position.z).normalized;
                if(direction.sqrMagnitude<.00001f)direction=Vector2.up;
                float reach=HexRange.WorldReach(range);
                if(kind==TowerKind.FangBallista)
                {
                    var aim=FangAim(cell,target,reach);
                    if(aim.sqrMagnitude>.00001f)direction=aim.normalized;
                }
                end=new Vector3(position.x+direction.x*reach,end.y,position.z+direction.y*reach);
            }
            int casts=(random.NextDouble()<Mathf.Clamp01(Modifier(cell,UpgradeStat.DoubleCast))?2:1)+(echo?1:0);
            for(int cast=0;cast<casts;cast++)
            {
                if(cast>0&&!(echo&&cast==casts-1)&&Progression.shardUpgrades.additionalAttacksConsumeResource)
                {
                    if(resource?.Ready(UpgradeStates[cell])==false)break;
                    SpendAttackResource(cell,target.id,form,resource);
                }
                int magicDamage=cast==0?magic:InfusionDamage(cell);
                if(attack==TowerAttack.Beam)Damage(target,damage,cell,form,magicDamage,true);
                else LaunchShot(kind,attack,form,damage,cell,target,
                    position+Vector3.up*(Heights[cell]+TowerStats.MuzzleHeight(kind)),end,magicDamage);
            }
        }

        public float[] RuneCharges {get;private set;}
        public int[] RunePulses {get;private set;}
        sealed class RuneWave
        {
            public int source,runeDamage,maxStacks,magic;public Vector3 center;public float age,radius,duration;
            public readonly HashSet<int> hit=new HashSet<int>();
        }
        readonly List<RuneWave> runeWaves=new List<RuneWave>();
        void TickRuneWaves(float dt)
        {
            for(int i=runeWaves.Count-1;i>=0;i--)
            {
                var wave=runeWaves[i];float inner=wave.radius*Mathf.Clamp01(wave.age/wave.duration);
                wave.age+=dt;float outer=wave.radius*Mathf.Clamp01(wave.age/wave.duration);
                foreach(var m in Minions)
                {
                    if(m.hp<=0||wave.hit.Contains(m.id))continue;
                    float distance=Mathf.Sqrt(FlatDistanceSquared(m.position,wave.center));
                    if(distance-m.groundRadius>outer||distance+m.groundRadius<inner)continue;
                    wave.hit.Add(m.id);
                    if(m.runes.Count<wave.maxStacks)m.runes.Add(new RuneMark{damage=wave.runeDamage,sourceCell=wave.source});
                    if(wave.magic>0)DealTowerDamage(m,wave.magic,wave.source,false,0,true);
                    if(m.hp>0)InscribeRune(m,wave.source);
                }
                if(wave.age>=wave.duration)runeWaves.RemoveAt(i);
            }
        }
        private void TickChargedAttack(int cell,TowerFormDefinition form,float dt)
        {
            if(RuneCharges==null){RuneCharges=new float[Towers.Length];RunePulses=new int[Towers.Length];}
            var position=Definition.Cells[cell].position;
            int range=AttackRange(cell);SimMinion target=null;
            foreach(var m in Minions)if(m.hp>0&&HexRange.Contains(position,m.position,range,form.minimumRange)&&CanTarget(m,form.targetFilter)&&
                (target==null||m.hp>target.hp||m.hp==target.hp&&m.id<target.id))target=m;
            if(target==null){RuneCharges[cell]=0;return;}
            float speed=1+TowerSpeedBonus[cell]+(UpgradeStates[cell].killSpeedRemaining>0?Modifier(cell,UpgradeStat.KillSpeed):0)+InfluenceSpeedBonus(cell)+EmpowerSpeed(cell);
            RuneCharges[cell]=Mathf.Min(1,RuneCharges[cell]+dt*speed/form.chargeDuration);
            if(RuneCharges[cell]<1)return;
            RuneCharges[cell]=0;RunePulses[cell]++;TowerAttacked?.Invoke(cell);
            if(form.attack==TowerAttack.RunePulse)
            {
                int pulseDamage=0;int pulseMagic=PrepareArcaneAttack(cell,target,ref pulseDamage,out bool pulseEcho);
                for(int cast=0;cast<(pulseEcho?2:1);cast++)runeWaves.Add(new RuneWave
                {
                    source=cell,center=position,radius=HexRange.WorldReach(range),duration=form.pulseDuration,
                    runeDamage=form.runeDamage,maxStacks=form.maxRuneStacks,
                    magic=cast==0?pulseMagic:InfusionDamage(cell)
                });
                return;
            }
            int damage=AttackDamage(cell);int magic=PrepareArcaneAttack(cell,target,ref damage,out bool echo);
            for(int cast=0;cast<(echo?2:1);cast++)LaunchShot(form.kind,TowerAttack.Splash,form,damage,cell,target,
                position+Vector3.up*(Heights[cell]+1.0f),target.position+Vector3.up*.3f,cast==0?magic:InfusionDamage(cell));
        }
        private bool CanTarget(SimMinion target,TowerTargetFilter filter) => filter switch
        {
            TowerTargetFilter.Unpoisoned=>!HasDebuffOrIncoming(target,false),
            TowerTargetFilter.Unslowed=>!HasDebuffOrIncoming(target,true),
            _=>true
        };

        private bool HasDebuffOrIncoming(SimMinion target,bool slow)
        {
            if(slow?target.slowRemaining>0:IsPoisoned(target))return true;
            foreach(var shot in Shots)
            {
                if(shot.remaining<=0||shot.age>=shot.duration)continue;
                if(slow?!(shot.form?.slowMultiplier<1):
                    shot.form?.hitPolicy!=TowerHitPolicy.Poison&&Modifier(shot.sourceCell,UpgradeStat.PoisonDamage)<=0)continue;
                if(shot.attack==TowerAttack.Arrow&&shot.targetId==target.id)return true;
                if(shot.attack==TowerAttack.Splash)
                {
                    float radius=Progression.shardUpgrades.BlastRadius(shot.form,Modifier(shot.sourceCell,UpgradeStat.AreaRadius));
                    Vector3 center=shot.trackingTarget!=null&&shot.trackingTarget.id==shot.targetId&&shot.trackingTarget.hp>0?shot.trackingTarget.position:shot.to;
                    if(FlatDistanceSquared(target.position,center)<=radius*radius)return true;
                }
            }
            return false;
        }
    }
}
