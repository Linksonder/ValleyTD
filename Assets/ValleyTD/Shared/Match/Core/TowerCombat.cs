using System.Linq;
using UnityEngine;

namespace ValleyTD.Match
{
    public enum TowerResource { None, Seeds, Heat }
    public enum TowerTargetFilter { Any, Unpoisoned, Unslowed }
    public enum TowerHitPolicy { Standard, Poison, SlowOnly }

    // Shared by combat, shop previews, the journal and the board HUD.
    public static class TowerCombatStats
    {
        public static int Damage(int damage,float bonus,float empower,float aura) =>
            Mathf.RoundToInt(damage*(1+bonus+empower)*(1+aura));

        public static int BaseBonus(TowerFormDefinition form,float fraction) =>
            Mathf.RoundToInt((form?.damage??0)*fraction);

        public static float SlowMultiplier(TowerFormDefinition form,float strength) =>
            Mathf.Clamp(1-(1-form.slowMultiplier)*(1+strength),.05f,1);
    }

    public sealed partial class ShardUpgradeRules
    {
        public float AuraContribution(TowerKind kind,TowerUpgradeState state,bool speed)
        {
            float native=ValleyTD.Towers.Behaviors.TowerBehaviors.NativeAura(kind,speed,Modifier(state,UpgradeStat.EffectStrength));
            return native+Modifier(state,speed?UpgradeStat.AuraSpeed:UpgradeStat.AuraDamage);
        }

        public float AttackInterval(TowerFormDefinition form,TowerKind kind,float speed=0)
        {
            float interval=form?.interval??TowerStats.Interval(kind);
            if(form?.UsesCharge==true)
                interval=form.chargeDuration;
            if(seedsAreStoredShots&&form?.resource==TowerResource.Seeds)
                interval*=form.seedBurstInterval>0?form.seedBurstInterval/Mathf.Max(.1f,form.interval):seedShotIntervalMultiplier;
            return interval/(1+speed);
        }

        public float ResourceCapacity(TowerFormDefinition form,float bonus=0)
        {
            if(form?.resource==TowerResource.Heat)return heatCapacity*(1+bonus);
            if(form?.resource!=TowerResource.Seeds)return 0;
            float seeds=seedCapacity*(1+bonus);
            return seedsAreStoredShots?Mathf.Max(1,Mathf.RoundToInt(seeds)):seeds;
        }

        public float SeedReloadRate(TowerFormDefinition form,float recovery=0) =>
            (seedsAreStoredShots?seedGrowthRate/Mathf.Max(.1f,form.interval):seedGrowthRate)*(1+recovery);
        public float CoolingRate(bool overheated,float recovery=0) =>
            coolingRate*(overheated?overheatCoolingMultiplier:1)*(1+recovery);
        public float HeatPerShot(float efficiency=0) => heatPerAttack*Mathf.Max(0,1-efficiency);
        public float BlastRadius(TowerFormDefinition form,float bonus) =>
            (form?.splashRadius??TowerStats.SplashRadius)*(1+bonus);
        public int TickDamage(int hit,bool innatePoison=true,float extraFraction=0,float bonus=0) =>
            Mathf.Max(1,Mathf.RoundToInt(hit*((innatePoison?poisonDamageFraction:0)+extraFraction)*(1+bonus)));
        public float TickDuration(bool burn,float bonus=0) =>
            (definitions.FirstOrDefault(d=>d.id==(burn?"incendiary_rounds":"toxic_weapon"))?.duration??poisonDuration)*(1+bonus);
        public float TickInterval(float bonus=0) => poisonTickInterval/(1+bonus);
    }

    public sealed partial class BoardSimulation
    {
        // Stateless strategies share no mutable data between boards. Only the
        // simulator owns resources, cooldowns and random draws.
        abstract class ResourceStrategy
        {
            public abstract bool Ready(TowerUpgradeState state);
            public abstract void Tick(BoardSimulation board,int cell,TowerFormDefinition form,float dt);
            public abstract float Spend(BoardSimulation board,int cell,TowerFormDefinition form);
        }

        sealed class Seeds : ResourceStrategy
        {
            public override bool Ready(TowerUpgradeState state)=>state.resource>=1&&state.seedFireDelay<=0;

            public override void Tick(BoardSimulation board,int cell,TowerFormDefinition form,float dt)
            {
                var state=board.UpgradeStates[cell];
                var rules=board.Progression.shardUpgrades;
                if(rules.seedsAreStoredShots)
                {
                    state.seedFireDelay=Mathf.Max(0,state.seedFireDelay-dt);
                    // The last shot's cooldown overlaps the first reload.
                    if((board.cooldown[cell]>0&&state.resource>=1)||state.seedFireDelay>0)return;
                }
                float capacity=rules.ResourceCapacity(form,board.Modifier(cell,UpgradeStat.ResourceCapacity));
                float rate=rules.SeedReloadRate(form,board.Modifier(cell,UpgradeStat.ResourceRecovery));
                if(!rules.seedsAreStoredShots)
                {
                    state.resource=Mathf.Clamp(state.resource+rate*dt,0,capacity);
                    return;
                }
                if(state.resource>=capacity){state.resource=capacity;state.seedReloadProgress=0;return;}
                state.seedReloadProgress+=rate*dt;
                if(state.seedReloadProgress<1)return;
                state.resource=Mathf.Min(capacity,state.resource+1);
                state.seedReloadProgress=0;
                state.seedFireDelay=form.seedFireDelay;
            }

            public override float Spend(BoardSimulation board,int cell,TowerFormDefinition form)
            {
                var state=board.UpgradeStates[cell];
                var rules=board.Progression.shardUpgrades;
                float efficiency=board.Modifier(cell,UpgradeStat.ResourceEfficiency);
                float overdrive=board.Modifier(cell,UpgradeStat.HighHeatDamage);
                float boost=overdrive>0?overdrive*(1-Mathf.Clamp01(state.resource/board.ResourceCapacity(cell))):0;
                if(!rules.seedsAreStoredShots)
                {
                    float multiplier=1+boost+state.resource*rules.seedDamagePerSeed;
                    state.resource*=Mathf.Clamp01(efficiency);
                    return multiplier;
                }
                // Do not advance the seeded RNG without an efficiency upgrade.
                if(efficiency<=0||board.random.NextDouble()>=Mathf.Clamp01(efficiency))
                    state.resource=Mathf.Max(0,state.resource-1);
                state.seedReloadProgress=0;
                state.seedFireDelay=0;
                return 1+boost;
            }
        }

        sealed class Heat : ResourceStrategy
        {
            public override bool Ready(TowerUpgradeState state)=>!state.overheated;

            public override void Tick(BoardSimulation board,int cell,TowerFormDefinition form,float dt)
            {
                var state=board.UpgradeStates[cell];
                var rules=board.Progression.shardUpgrades;
                float capacity=rules.ResourceCapacity(form,board.Modifier(cell,UpgradeStat.ResourceCapacity));
                float rate=rules.CoolingRate(state.overheated,board.Modifier(cell,UpgradeStat.ResourceRecovery));
                state.resource=Mathf.Clamp(state.resource-rate*dt,0,capacity);
                if(state.resource<=0)state.overheated=false;
            }

            public override float Spend(BoardSimulation board,int cell,TowerFormDefinition form)
            {
                var state=board.UpgradeStates[cell];
                var rules=board.Progression.shardUpgrades;
                float capacity=rules.ResourceCapacity(form,board.Modifier(cell,UpgradeStat.ResourceCapacity));
                float multiplier=1+board.Modifier(cell,UpgradeStat.HighHeatDamage)*Mathf.Clamp01(state.resource/capacity);
                state.resource=Mathf.Min(capacity,state.resource+rules.HeatPerShot(board.Modifier(cell,UpgradeStat.ResourceEfficiency)));
                if(state.resource>=capacity)state.overheated=true;
                return multiplier;
            }
        }

        static readonly ResourceStrategy seeds=new Seeds(),heat=new Heat();
        static ResourceStrategy ResourceFor(TowerFormDefinition form) => form?.resource switch
        {
            TowerResource.Seeds=>seeds,
            TowerResource.Heat=>heat,
            _=>null
        };

        public float ResourceCapacity(int cell) =>
            Progression.shardUpgrades.ResourceCapacity(Progression.Find(TowerKinds[cell]),Modifier(cell,UpgradeStat.ResourceCapacity));

        void TickTowerResources(float dt)
        {
            for(int cell=0;cell<Towers.Length;cell++)
            {
                if(!Towers[cell])continue;
                var state=UpgradeStates[cell];
                state.killSpeedRemaining=Mathf.Max(0,state.killSpeedRemaining-dt);
                state.momentumRemaining=Mathf.Max(0,state.momentumRemaining-dt);
                if(state.momentumRemaining<=.00001f)state.momentum=0;
                var form=Progression.Find(TowerKinds[cell]);
                ResourceFor(form)?.Tick(this,cell,form,dt);
            }
        }

        float SpendAttackResource(int cell,int target,TowerFormDefinition form,ResourceStrategy resource)
        {
            float multiplier=resource?.Spend(this,cell,form)??1;
            var state=UpgradeStates[cell];
            if(state.focusTarget!=target){state.focusTarget=target;state.focusAttacks=0;}
            multiplier+=Modifier(cell,UpgradeStat.FocusFire)*state.focusAttacks;
            if(state.focusAttacks<int.MaxValue)state.focusAttacks++;
            return multiplier;
        }

        // Resolve effects inline in a fixed order, before armor and lethal damage.
        void OnAttackHit(SimMinion victim,int amount,int cell,TowerFormDefinition form)
        {
            if(form.slowMultiplier<1)
            {
                float slow=TowerCombatStats.SlowMultiplier(form,Modifier(cell,UpgradeStat.EffectStrength));
                victim.slowMultiplier=victim.slowRemaining>0?Mathf.Min(victim.slowMultiplier,slow):slow;
                victim.slowRemaining=Mathf.Max(victim.slowRemaining,form.slowDuration*(1+Modifier(cell,UpgradeStat.EffectDuration)));
            }
            if(form.hitPolicy==TowerHitPolicy.SlowOnly)return;
            if(form.hitPolicy==TowerHitPolicy.Poison||Modifier(cell,UpgradeStat.PoisonDamage)>0)
                ApplyPoison(victim,amount,cell);
            if(Modifier(cell,UpgradeStat.BurnDamage)>0)ApplyPoison(victim,amount,cell,true);
        }

        void OnTowerKill(int cell)
        {
            UpgradeStates[cell].killSpeedRemaining=AppliedUpgrade(cell,"bloodlust")?.duration??0;
        }

        float AuraBonus(int target,bool speed=false)
        {
            if(!Towers[target]||Progression.Find(TowerKinds[target])?.attack==TowerAttack.Support)return 0;
            float best=0;
            for(int source=0;source<Towers.Length;source++)
            {
                if(!Towers[source]||source==target)continue;
                if(HexRange.Distance(Definition.Cells[source].position,Definition.Cells[target].position)>1+Mathf.RoundToInt(Modifier(source,UpgradeStat.AuraRadius)))continue;
                float contribution=Progression.shardUpgrades.AuraContribution(TowerKinds[source],UpgradeStates[source],speed);
                best=Mathf.Max(best,contribution);
            }
            return best*(1+Modifier(target,UpgradeStat.IncomingBuff));
        }
    }
}
