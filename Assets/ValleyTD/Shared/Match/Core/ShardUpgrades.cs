using System;
using System.Linq;
using UnityEngine;

namespace ValleyTD.Match
{
    [Flags] public enum TowerCapability { None=0, Attack=1, Area=2, Effect=4, Aura=8, Periodic=16, Resource=32, Heat=64, DirectAttack=128, Projectile=256, DamageOverTime=512, Poison=1024 }
    public enum UpgradeStat { Damage, AttackSpeed, Range, CriticalChance, CriticalDamage, AreaRadius, EffectDuration, EffectStrength, AuraRadius, TickRate, ResourceCapacity, ResourceRecovery, ResourceEfficiency, DoubleCast, Execute, FocusFire, HighHeatDamage, FlatLight, PoisonDamage, BurnDamage, Mark, IncomingBuff, AuraSpeed, AuraDamage, OpeningShot, KillSpeed, DotDamage, Slots, MarkedDamage, ArcaneInfusion, SpellEcho, ArcaneFocus, RunicInscription, UnstableEnergy, ArcaneCorruption, SpellResonance }
    public enum UpgradeTier { Basic, Advanced, Special, Mastery }
    [Serializable] public sealed class UpgradeModifier { public UpgradeStat stat; public float value; }
    [Serializable] public sealed class ShardUpgradeDefinition
    {
        public string id,name,description,iconResource;
        public int[] shardTraits;
        public UpgradeTier tier;
        public TowerCapability required;
        public int goldCost=10,slotConsumption=1;
        public bool functional=true;
        public TowerCapability grants;
        public float duration=3,spreadRadius=3;
        public float maximum=.5f,tickInterval=1;
        public int runeStacks=3;
        public int spreadTargets=1;
        public int maxStacks; // 0: unlimited. Provisional balance, configurable per definition.
        public float weight=1;
        public UpgradeModifier[] modifiers;
        public string ModifierText()=>string.Join("\n",modifiers.Select(m=>System.Text.RegularExpressions.Regex.Replace(m.stat.ToString(),"([a-z])([A-Z])","$1 $2")+" +"+(m.stat==UpgradeStat.Range||m.stat==UpgradeStat.AuraRadius?m.value.ToString("0.##")+" hex":m.stat==UpgradeStat.CriticalChance||m.stat==UpgradeStat.DoubleCast||m.stat==UpgradeStat.Execute?(m.value*100).ToString("0.#")+" percentage points":m.value.ToString("P0"))));
    }
    [Serializable] public sealed class ShardUpgradeRules
    {
        public int secondTowerAffinity=3,thirdTowerAffinity=6;
        public int[] upgradeAffinity={3,6,9,12};
        public int affinityPerShard=0,maxUpgradesPerTower=3,destroyTowerPrice=10;
        public bool requireTargetAffinity=false;
        public float upgradeOfferChance=.8f,specialWeight=.35f,legendaryWeight=.1f;
        public bool additionalAttacksConsumeResource=false;
        public float hexRadiusWorld=1.732f;
        public float baseCriticalChance=.05f,baseCriticalMultiplier=1.5f;
        public float heatCapacity=10,coolingRate=2,heatPerAttack=4;
        public float overheatCoolingMultiplier=4;
        public float seedCapacity=6,seedGrowthRate=1,seedDamagePerSeed=.25f;
        public bool seedsAreStoredShots=true;
        [Min(.01f)] public float seedShotIntervalMultiplier=.15f;
        public float SeedIntervalMultiplier(TowerFormDefinition form)=>seedsAreStoredShots&&form?.trait==3?(form.kind==TowerKind.SporeMortar?1.2f/Mathf.Max(.1f,form.interval):seedShotIntervalMultiplier):1;
        public float SeedReloadRate(TowerFormDefinition form)=>seedsAreStoredShots&&form?.trait==3?seedGrowthRate/Mathf.Max(.1f,form.interval):seedGrowthRate;
        public float poisonDuration=4,poisonTickInterval=1,poisonDamageFraction=.2f;
        public ShardUpgradeDefinition[] definitions=Defaults();
        public float Modifier(TowerUpgradeState state,UpgradeStat stat)
        {
            if(state==null)return 0;
            if(state.cachedModifiers==null||state.cachedCount!=state.applied.Length)
            {
                state.cachedModifiers=new float[Enum.GetValues(typeof(UpgradeStat)).Length];
                foreach(var id in state.applied)
                {
                    var d=definitions.FirstOrDefault(u=>u.id==id);
                    if(d!=null)foreach(var m in d.modifiers)state.cachedModifiers[(int)m.stat]+=m.value;
                }
                state.cachedCount=state.applied.Length;
            }
            return state.cachedModifiers[(int)stat];
        }
        public const int UpgradeOfferStart=41;
        public static OfferKind UpgradeCard(int index)=>(OfferKind)(UpgradeOfferStart+index+(index>=45?1:0));
        public ShardUpgradeDefinition Offer(OfferKind offer){int value=(int)offer;if(value==86)return null;int index=value-UpgradeOfferStart-(value>86?1:0);return index>=0&&index<definitions.Length?definitions[index]:null;}
        public int ShardAffinity=>upgradeAffinity[0];
        public int TowerAffinity(TowerFormDefinition form)=>form.tier==1?0:form.tier==2?secondTowerAffinity:thirdTowerAffinity;
        public ShardUpgradeRules Copy()=>JsonUtility.FromJson<ShardUpgradeRules>(JsonUtility.ToJson(this));
        public void Validate()
        {
            bool Good(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v)&&v>0;
            if(float.IsNaN(upgradeOfferChance)||upgradeOfferChance<0||upgradeOfferChance>1||!Good(specialWeight)||!Good(legendaryWeight)||!Good(hexRadiusWorld)||!Good(baseCriticalChance)||baseCriticalChance>1||!Good(baseCriticalMultiplier)||secondTowerAffinity<0||thirdTowerAffinity<secondTowerAffinity||upgradeAffinity==null||upgradeAffinity.Length!=4||upgradeAffinity.Any(v=>v<0)||!upgradeAffinity.SequenceEqual(upgradeAffinity.OrderBy(v=>v))||destroyTowerPrice<1||affinityPerShard<0||maxUpgradesPerTower<0||!Good(heatCapacity)||!Good(coolingRate)||!Good(overheatCoolingMultiplier)||!Good(heatPerAttack)||!Good(seedShotIntervalMultiplier)||!Good(seedCapacity)||!Good(seedGrowthRate)||!Good(seedDamagePerSeed)||!Good(poisonDuration)||!Good(poisonTickInterval)||!Good(poisonDamageFraction))throw new ArgumentException("Invalid shard progression/resource settings.");
            if(definitions==null||definitions.Length>52||definitions.Any(d=>d==null||string.IsNullOrWhiteSpace(d.id)||string.IsNullOrWhiteSpace(d.name)||d.shardTraits==null||d.shardTraits.Length==0||d.shardTraits.Any(t=>!ActiveTrait(t))||!Enum.IsDefined(typeof(UpgradeTier),d.tier)||!Good(d.weight)||d.maxStacks<0||d.goldCost<1||!Good(d.duration)||!Good(d.spreadRadius)||d.spreadTargets<0||d.slotConsumption<0||float.IsNaN(d.maximum)||float.IsInfinity(d.maximum)||d.maximum<0||!Good(d.tickInterval)||d.runeStacks<1||d.runeStacks>32||d.modifiers==null||d.modifiers.Length==0||d.modifiers.Any(m=>m==null||!Enum.IsDefined(typeof(UpgradeStat),m.stat)||float.IsNaN(m.value)||float.IsInfinity(m.value)))||definitions.Select(d=>d.id).Distinct().Count()!=definitions.Length)throw new ArgumentException("Invalid shard upgrade catalogue.");
        }
        public static bool ActiveTrait(int trait)=>trait>=0&&trait<TowerStats.TraitCount;
        public static TowerCapability Capabilities(TowerFormDefinition f)
        {
            if(f==null)return TowerCapability.None;
            var c=f.attack==TowerAttack.Support?TowerCapability.None:TowerCapability.Attack;
            if(f.attack!=TowerAttack.Support&&f.attack!=TowerAttack.HexLight)c|=TowerCapability.DirectAttack;
            if(f.attack==TowerAttack.Arrow||f.attack==TowerAttack.Pierce||f.attack==TowerAttack.Splash)c|=TowerCapability.Projectile;
            if(f.attack==TowerAttack.Splash)c|=TowerCapability.Area;
            if(f.slowDuration>0||f.trait==3||f.attack==TowerAttack.HexLight)c|=TowerCapability.Effect;
            if(f.kind==TowerKind.SanctuaryOfGrace)c|=TowerCapability.Aura;
            if(f.trait==3)c|=TowerCapability.Resource|TowerCapability.Periodic|TowerCapability.DamageOverTime|TowerCapability.Poison;
            if(f.attack==TowerAttack.HexLight)c|=TowerCapability.Periodic;
            if(f.trait==4)c|=TowerCapability.Resource|TowerCapability.Heat;
            return c;
        }
        static ShardUpgradeDefinition D(string id,string name,string text,int[] traits,TowerCapability caps,UpgradeStat stat,float value,UpgradeTier tier=UpgradeTier.Basic)=>new ShardUpgradeDefinition{id=id,name=name,description=text,shardTraits=traits,required=caps,tier=tier,modifiers=new[]{new UpgradeModifier{stat=stat,value=value}}};
        public TowerCapability EffectiveCapabilities(TowerFormDefinition form,TowerUpgradeState state)
        {
            var caps=Capabilities(form);
            foreach(var id in state?.applied??Array.Empty<string>())caps|=definitions.FirstOrDefault(d=>d.id==id)?.grants??TowerCapability.None;
            return caps;
        }
        public int Capacity(TowerUpgradeState state)=>Math.Max(0,maxUpgradesPerTower)+Mathf.RoundToInt(Modifier(state,UpgradeStat.Slots));
        public int UsedSlots(TowerUpgradeState state)=>(state?.applied??Array.Empty<string>()).Sum(id=>definitions.FirstOrDefault(d=>d.id==id)?.slotConsumption??1);
        public bool Compatible(TowerFormDefinition form,TowerUpgradeState state,ShardUpgradeDefinition d,int affinity)
        {
            return form!=null&&d!=null&&d.functional&&affinity>=upgradeAffinity[(int)d.tier]&&(EffectiveCapabilities(form,state)&d.required)==d.required
                &&(d.slotConsumption==0||UsedSlots(state)+d.slotConsumption<=Capacity(state))
                &&(d.maxStacks==0||(state?.applied??Array.Empty<string>()).Count(id=>id==d.id)<d.maxStacks);
        }
        public static ShardUpgradeDefinition[] Defaults()
        {
            var list=new System.Collections.Generic.List<ShardUpgradeDefinition>();
            void Add(string id,string name,string text,int trait,UpgradeTier tier,TowerCapability caps,bool live,params UpgradeModifier[] mods)
            {
                string folder=trait==0?"Justicars":trait==1?"Wildfang":trait==2?"Runekeepers":trait==3?"Sporeborn":"Scraplings";
                list.Add(new ShardUpgradeDefinition{id=id,name=name,description=text,iconResource=folder+"/"+folder.ToLowerInvariant()+"_"+id,shardTraits=new[]{trait},tier=tier,required=caps,functional=live,maxStacks=1,modifiers=mods});
            }
            UpgradeModifier M(UpgradeStat stat,float value)=>new UpgradeModifier{stat=stat,value=value};
            var A=TowerCapability.Attack;var R=TowerCapability.Resource;var E=TowerCapability.Effect;var P=TowerCapability.DamageOverTime;
            var B=UpgradeTier.Basic;var V=UpgradeTier.Advanced;var S=UpgradeTier.Special;var L=UpgradeTier.Mastery;
            Add("holy_weapon","Holy Weapon","Each attack deals 5 additional light damage.",0,B,A,true,M(UpgradeStat.FlatLight,5));
            Add("blessing","Blessing","+10% damage and attack speed.",0,B,A,true,M(UpgradeStat.Damage,.1f),M(UpgradeStat.AttackSpeed,.1f));
            Add("inspiration","Inspiration","Adjacent towers gain +5% attack speed.",0,B,TowerCapability.None,true,M(UpgradeStat.AuraSpeed,.05f));
            list[list.Count-1].grants=TowerCapability.Aura;
            Add("divine_reach","Divine Reach","+1 attack range.",0,B,A,true,M(UpgradeStat.Range,1));
            Add("holy_mark","Holy Mark","Attacks mark enemies: +5% damage from all sources for 2 seconds.",0,B,A,true,M(UpgradeStat.Mark,.05f));list[list.Count-1].duration=2;list[list.Count-1].grants=TowerCapability.Effect;
            Add("greater_blessing","Greater Blessing","Adjacent towers gain +10% damage and attack speed.",0,V,TowerCapability.None,true,M(UpgradeStat.AuraSpeed,.1f),M(UpgradeStat.AuraDamage,.1f));list[list.Count-1].grants=TowerCapability.Aura;
            Add("radiant_reach","Radiant Reach","+1 aura radius.",0,V,TowerCapability.Aura,false,M(UpgradeStat.AuraRadius,1));
            Add("sanctuary","Sanctuary","Incoming buffs are 25% stronger.",0,V,A,false,M(UpgradeStat.IncomingBuff,.25f));
            Add("judgment","Judgment","Marked enemies take 10% more damage from this tower.",0,V,A,false,M(UpgradeStat.MarkedDamage,.1f));
            Add("divine_socket","Divine Socket","Adds one upgrade slot; consumes no slot.",0,S,TowerCapability.None,true,M(UpgradeStat.Slots,1));list[list.Count-1].slotConsumption=0;
            Add("ascension","Ascension","Adds two upgrade slots; consumes no slot.",0,L,TowerCapability.None,true,M(UpgradeStat.Slots,2));list[list.Count-1].slotConsumption=0;
            Add("frenzy","Frenzy","+25% attack speed.",1,B,A,true,M(UpgradeStat.AttackSpeed,.25f));
            Add("predator","Predator","+15 percentage points critical chance.",1,B,A,true,M(UpgradeStat.CriticalChance,.15f));
            Add("savage_strike","Savage Strike","+50 percentage points critical multiplier.",1,B,A,true,M(UpgradeStat.CriticalDamage,.5f));
            Add("double_strike","Double Strike","20% chance to attack twice.",1,B,TowerCapability.DirectAttack,true,M(UpgradeStat.DoubleCast,.2f));
            Add("bloodlust","Bloodlust","Kills grant +30% attack speed for 3 seconds.",1,B,A,true,M(UpgradeStat.KillSpeed,.3f));
            Add("momentum","Momentum","Consecutive attacks stack attack speed, up to 30%. Stack size/reset timing pending.",1,V,A,false,M(UpgradeStat.AttackSpeed,.3f));
            Add("multishot","Multishot","Fire one additional projectile. Target selection pending.",1,V,TowerCapability.Projectile,false,M(UpgradeStat.DoubleCast,1));
            Add("killing_spree","Killing Spree","Kills temporarily grant +20 percentage points critical chance. Duration pending.",1,V,A,false,M(UpgradeStat.CriticalChance,.2f));
            Add("ricochet","Ricochet","Projectiles bounce to one additional enemy. Bounce range/damage pending.",1,V,TowerCapability.Projectile,false,M(UpgradeStat.DoubleCast,1));
            Add("executioner","Executioner","Execute enemies below 5% health.",1,V,A,true,M(UpgradeStat.Execute,.05f));
            Add("relentless","Relentless","Critical hits have a 25% chance to trigger another attack.",1,S,A,false,M(UpgradeStat.DoubleCast,.25f));
            Add("unleashed","Unleashed","Critical hits stack attack speed until combat ends. Stack size/cap pending.",1,L,A,false,M(UpgradeStat.AttackSpeed,0));
            Add("toxic_weapon","Toxic Weapon","Attacks poison for 3 damage per second for 4 seconds.",3,B,A,true,M(UpgradeStat.PoisonDamage,3));list[list.Count-1].duration=4;list[list.Count-1].grants=E|P|TowerCapability.Periodic|TowerCapability.Poison;
            Add("rapid_growth","Rapid Growth","+25% resource recovery.",3,B,R,true,M(UpgradeStat.ResourceRecovery,.25f));
            Add("persistence","Persistence","+30% debuff and damage-over-time duration.",3,B,E,true,M(UpgradeStat.EffectDuration,.3f));
            Add("contagion","Contagion","Poison spreads to one nearby enemy on death.",3,B,TowerCapability.Poison,true,M(UpgradeStat.FocusFire,0));
            Add("potency","Potency","+30% damage-over-time damage.",3,V,P,true,M(UpgradeStat.DotDamage,.3f));
            Add("accelerated_decay","Accelerated Decay","Damage-over-time effects tick 25% faster.",3,V,P,true,M(UpgradeStat.TickRate,.25f));
            Add("proliferation","Proliferation","Poison spreads to two additional targets on death.",3,V,TowerCapability.Poison,true,M(UpgradeStat.FocusFire,0));list[list.Count-1].spreadTargets=2;
            Add("recycling","Recycling","Killing affected enemies restores resource. Restore amount pending.",3,V,R|P,false,M(UpgradeStat.ResourceRecovery,0));
            Add("infestation","Infestation","Poison stacks up to three times.",3,S,P,false,M(UpgradeStat.PoisonDamage,0));
            Add("epidemic","Epidemic","Dying enemies spread this tower's damage-over-time effects. Radius/target cap pending.",3,L,P,false,M(UpgradeStat.DotDamage,0));
            Add("heavy_weapon","Heavy Weapon","+30% attack damage.",4,B,A,true,M(UpgradeStat.Damage,.3f));
            Add("expansion","Expansion","+1 hex AOE radius.",4,B,TowerCapability.Area,true,M(UpgradeStat.AreaRadius,1));
            Add("overcapacity","Overcapacity","+25% resource capacity.",4,B,R,true,M(UpgradeStat.ResourceCapacity,.25f));
            Add("opening_shot","Opening Shot","First attack against each enemy deals 50% bonus damage.",4,B,A,true,M(UpgradeStat.OpeningShot,.5f));
            Add("incendiary_rounds","Incendiary Rounds","Attacks burn for 5 damage per second for 3 seconds.",4,B,A,true,M(UpgradeStat.BurnDamage,5));list[list.Count-1].grants=E|P|TowerCapability.Periodic;
            Add("heavy_caliber","Heavy Caliber","+60% damage, -20% attack speed.",4,V,A,true,M(UpgradeStat.Damage,.6f),M(UpgradeStat.AttackSpeed,-.2f));
            Add("efficiency","Efficiency","20% less heat generation or resource consumption.",4,V,R,true,M(UpgradeStat.ResourceEfficiency,.2f));
            Add("collateral_damage","Collateral Damage","+30% damage to secondary AOE targets.",4,V,TowerCapability.Area,false,M(UpgradeStat.Damage,.3f));
            Add("piercing_rounds","Piercing Rounds","Projectiles penetrate additional enemies. Count/width pending.",4,V,TowerCapability.Projectile,false,M(UpgradeStat.DoubleCast,0));
            Add("overdrive","Overdrive","Up to +50% damage based on resource depletion.",4,V,R,false,M(UpgradeStat.HighHeatDamage,.5f));
            Add("chain_reaction","Chain Reaction","Kills explode. Explosion damage/radius pending.",4,S,A,false,M(UpgradeStat.AreaRadius,0));
            Add("meltdown","Meltdown","Overheating releases an AOE attack. Damage/radius pending.",4,L,TowerCapability.Heat,false,M(UpgradeStat.Damage,0));
            Add("arcane_infusion","Arcane Infusion","Each attack adds 5 magic damage, preserving its original damage type.",2,B,A,true,M(UpgradeStat.ArcaneInfusion,5));
            Add("spell_echo","Spell Echo","Every fifth attack repeats for free. Echoes cannot trigger another Echo.",2,V,A,true,M(UpgradeStat.SpellEcho,5));
            Add("arcane_focus","Arcane Focus","Gain 10% damage per consecutive second attacking the same target, up to 50%.",2,V,A,true,M(UpgradeStat.ArcaneFocus,.1f));list[list.Count-1].maximum=.5f;
            Add("runic_inscription","Runic Inscription","Attacks apply a Rune after impact. Later non-magic hits consume one for 24 magic damage; up to 3 stacks.",2,B,A,true,M(UpgradeStat.RunicInscription,24));
            Add("unstable_energy","Unstable Energy","Every 5 seconds, the next attack adds 100% of its damage as magic damage.",2,S,A,true,M(UpgradeStat.UnstableEnergy,1));list[list.Count-1].duration=5;
            Add("arcane_corruption","Arcane Corruption","Each damage instance, including poison and burn ticks, adds an independent 3-second stack dealing 2 magic damage per second. Corruption cannot trigger itself.",2,S,A,true,M(UpgradeStat.ArcaneCorruption,2));list[list.Count-1].duration=3;
            Add("spell_resonance","Spell Resonance","Kills collect one Rune, even if the killing hit consumed its last Rune. The next attack adds 30 magic damage per stored Rune.",2,L,A,true,M(UpgradeStat.SpellResonance,30));
            return list.ToArray();
        }
    }
    [Serializable] public sealed class TowerUpgradeState
    {
        public string[] applied=Array.Empty<string>();
        [NonSerialized] internal float[] cachedModifiers;
        [NonSerialized] internal int cachedCount=-1;
        public int arcaneAttacks,arcaneFocusTarget=-1,resonanceStored,resonanceCollected,resonanceSpent;
        public float arcaneFocusSeconds,lastArcaneAttack=-1000,unstableCharge;
        public Vector3 resonanceOrigin;
        public float resource,killSpeedRemaining;
        public float seedReloadProgress,seedFireDelay;
        public bool overheated;
        public int focusTarget=-1,focusAttacks;
        public TowerUpgradeState Copy()=>new TowerUpgradeState{arcaneAttacks=arcaneAttacks,arcaneFocusTarget=arcaneFocusTarget,arcaneFocusSeconds=arcaneFocusSeconds,lastArcaneAttack=lastArcaneAttack,unstableCharge=unstableCharge,resonanceStored=resonanceStored,resonanceCollected=resonanceCollected,resonanceSpent=resonanceSpent,resonanceOrigin=resonanceOrigin,killSpeedRemaining=killSpeedRemaining,applied=(string[])applied.Clone(),resource=resource,seedReloadProgress=seedReloadProgress,seedFireDelay=seedFireDelay,overheated=overheated,focusTarget=focusTarget,focusAttacks=focusAttacks};
    }
    [Serializable] public sealed class ShardUpgradeSelection
    {
        public int cell,trait,revision;
        public string[] choices;
        public ShardUpgradeSelection Copy()=>new ShardUpgradeSelection{cell=cell,trait=trait,revision=revision,choices=(string[])choices.Clone()};
    }
    public sealed partial class BoardSimulation
    {
        sealed class Poison
        {
            public SimMinion target; public int targetId,source,damage; public bool burn; public System.Collections.Generic.HashSet<int> spreadHistory=new System.Collections.Generic.HashSet<int>();
            public float remaining,nextTick,interval;
        }
        readonly System.Collections.Generic.List<Poison> poisons=new System.Collections.Generic.List<Poison>();
        bool IsPoisoned(SimMinion target)=>poisons.Any(p=>!p.burn&&p.targetId==target.id&&p.remaining>0);
        void ApplyPoison(SimMinion target,int damage,int source,bool burn=false)
        {
            var r=Progression.shardUpgrades;
            var p=poisons.FirstOrDefault(e=>e.targetId==target.id&&e.source==source&&e.burn==burn);
            if(p==null){p=new Poison{target=target,targetId=target.id,source=source,burn=burn};poisons.Add(p);}
            float flat=Modifier(source,burn?UpgradeStat.BurnDamage:UpgradeStat.PoisonDamage);
            p.damage=Mathf.Max(1,Mathf.RoundToInt((flat>0?flat:damage*r.poisonDamageFraction)*(1+Modifier(source,UpgradeStat.DotDamage))));
            p.remaining=(r.definitions.FirstOrDefault(d=>d.id==(burn?"incendiary_rounds":"toxic_weapon"))?.duration??r.poisonDuration)*(1+Modifier(source,UpgradeStat.EffectDuration));
            p.interval=r.poisonTickInterval/(1+Modifier(source,UpgradeStat.TickRate));
            if(p.nextTick<=0)p.nextTick=p.interval;
        }
        void TickPoison(float dt)
        {
            for(int i=poisons.Count-1;i>=0;i--)
            {
                var p=poisons[i];
                if(p.target.id!=p.targetId||p.target.hp<=0||!Minions.Contains(p.target))
                {
                    if(p.target.id==p.targetId&&p.target.hp<=0&&!p.burn&&Towers[p.source])
                    {
                        var defs=Progression.shardUpgrades.definitions.Where(d=>UpgradeStates[p.source].applied.Contains(d.id)&&(d.id=="contagion"||d.id=="proliferation")).ToArray();
                        int count=defs.Sum(d=>d.spreadTargets);float radius=defs.Length>0?defs.Max(d=>d.spreadRadius):0;
                        p.spreadHistory.Add(p.targetId);
                        foreach(var target in Minions.Where(m=>m.hp>0&&!p.spreadHistory.Contains(m.id)&&FlatDistanceSquared(m.position,p.target.position)<=radius*radius).OrderBy(m=>FlatDistanceSquared(m.position,p.target.position)).Take(count).ToArray())
                        {
                            p.spreadHistory.Add(target.id);
                            if(poisons.Any(e=>e.source==p.source&&e.targetId==target.id&&!e.burn))continue;
                            poisons.Add(new Poison{target=target,targetId=target.id,source=p.source,damage=p.damage,remaining=p.remaining,interval=p.interval,nextTick=p.interval,spreadHistory=p.spreadHistory});
                        }
                    }
                    poisons.RemoveAt(i);continue;
                }
                float active=Mathf.Min(dt,p.remaining);p.remaining-=dt;p.nextTick-=active;
                while(p.nextTick<=.00001f&&p.target.hp>0){Damage(p.target,p.damage,p.source);p.nextTick+=p.interval;}
                if(p.remaining<=0)poisons.RemoveAt(i);
            }
        }
        ShardUpgradeDefinition ArcaneDefinition(int cell,string id)=>UpgradeStates[cell].applied.Contains(id)?Progression.shardUpgrades.definitions.FirstOrDefault(d=>d.id==id):null;
        int PrepareArcaneAttack(int cell,SimMinion target,ref int damage,out bool echo)
        {
            var state=UpgradeStates[cell];float gap=EventTime-state.lastArcaneAttack;
            if(state.arcaneFocusTarget!=target.id||gap>AttackInterval(cell)*1.6f+.1f)state.arcaneFocusSeconds=0;
            else state.arcaneFocusSeconds+=Mathf.Max(0,gap);
            state.arcaneFocusTarget=target.id;state.lastArcaneAttack=EventTime;
            var focus=ArcaneDefinition(cell,"arcane_focus");
            if(focus!=null)damage=Mathf.RoundToInt(damage*(1+Mathf.Min(focus.maximum,state.arcaneFocusSeconds*Modifier(cell,UpgradeStat.ArcaneFocus))));
            int magic=Mathf.RoundToInt(Modifier(cell,UpgradeStat.ArcaneInfusion));
            var unstable=ArcaneDefinition(cell,"unstable_energy");
            if(unstable!=null&&state.unstableCharge>=unstable.duration){magic+=Mathf.RoundToInt(damage*Modifier(cell,UpgradeStat.UnstableEnergy));state.unstableCharge=0;}
            if(state.resonanceStored>0&&Modifier(cell,UpgradeStat.SpellResonance)>0){magic+=Mathf.RoundToInt(state.resonanceStored*Modifier(cell,UpgradeStat.SpellResonance));state.resonanceStored=0;state.resonanceSpent++;}
            state.arcaneAttacks++;int every=Mathf.RoundToInt(Modifier(cell,UpgradeStat.SpellEcho));echo=every>0&&state.arcaneAttacks%every==0;
            return magic;
        }
        void TickArcaneTimers(float dt)
        {
            for(int cell=0;cell<Towers.Length;cell++)if(Towers[cell])
            {var definition=ArcaneDefinition(cell,"unstable_energy");if(definition!=null)UpgradeStates[cell].unstableCharge=Mathf.Min(definition.duration,UpgradeStates[cell].unstableCharge+dt);}
        }
        void InscribeRune(SimMinion target,int source)
        {
            var d=ArcaneDefinition(source,"runic_inscription");int damage=Mathf.RoundToInt(Modifier(source,UpgradeStat.RunicInscription));
            if(d!=null&&damage>0&&target.runes.Count<d.runeStacks)target.runes.Add(new RuneMark{damage=damage,sourceCell=source});
        }
        sealed class Corruption { public SimMinion target;public int targetId,source,damage;public float remaining,nextTick,interval; }
        readonly System.Collections.Generic.List<Corruption> corruptions=new System.Collections.Generic.List<Corruption>();
        void ApplyCorruption(SimMinion target,int source)
        {
            var d=ArcaneDefinition(source,"arcane_corruption");if(d==null)return;
            target.corruptionStacks++;
            corruptions.Add(new Corruption{target=target,targetId=target.id,source=source,damage=Mathf.Max(1,Mathf.RoundToInt(Modifier(source,UpgradeStat.ArcaneCorruption))),remaining=d.duration,nextTick=d.tickInterval,interval=d.tickInterval});
        }
        void TickCorruption(float dt)
        {
            for(int i=corruptions.Count-1;i>=0;i--)
            {
                var c=corruptions[i];if(c.target.id!=c.targetId||c.target.hp<=0){corruptions.RemoveAt(i);continue;}
                float active=Mathf.Min(dt,c.remaining);c.remaining-=dt;c.nextTick-=active;
                while(c.nextTick<=.00001f&&c.target.hp>0){DealTowerDamage(c.target,c.damage,c.source,true,c.target.runes.Count);c.nextTick+=c.interval;}
                if(c.remaining<=0)corruptions.RemoveAt(i);
            }
            foreach(var m in Minions)m.corruptionStacks=0;
            foreach(var c in corruptions)if(c.target.id==c.targetId&&c.target.hp>0)c.target.corruptionStacks++;
        }
        bool CanManageObject(int cell)=>!Eliminated&&!GiftBlocking&&PendingHexPiece<0&&cell>=0&&cell<Towers.Length;
        public bool MovePlacedObject(int source,int target)
        {
            if(!CanManageObject(source)||!CanManageObject(target)||source==target)return false;
            if(Towers[source])
            {
                if(!CanBuild(target))return false;
                Towers[target]=true;TowerKinds[target]=TowerKinds[source];TowerLevels[target]=TowerLevels[source];TowerShards[target]=TowerShards[source];
                TowerDamageBonus[target]=TowerDamageBonus[source];TowerSpeedBonus[target]=TowerSpeedBonus[source];Blessings[target]=Blessings[source];
                UpgradeStates[target]=UpgradeStates[source];cooldown[target]=cooldown[source];
                if(UpgradeSelection?.cell==source)UpgradeSelection.cell=target;
                foreach(var shot in Shots)if(shot.sourceCell==source)shot.sourceCell=target;
                foreach(var poison in poisons)if(poison.source==source)poison.source=target;
                foreach(var corruption in corruptions)if(corruption.source==source)corruption.source=target;
                foreach(var wave in runeWaves)if(wave.source==source)wave.source=target;
                foreach(var key in openingHits.Where(key=>(int)(key>>32)==source).ToArray()){openingHits.Remove(key);openingHits.Add(((long)target<<32)|(uint)key);}
                ClearTower(source);RefreshAffinity();return true;
            }
            if(!MazeRules.enabled||Heights[source]<=1.01f||Definition.Cells[source].river||source==SpawnCell||source==GoalCell||Definition.Portals.Contains(source)||Towers[target]||!Mathf.Approximately(Heights[target],1))return false;
            float height=Heights[source];Heights[source]=1;
            bool valid=CanRaise(target);
            Heights[source]=height;
            if(!valid)return false;
            Heights[target]=height;Heights[source]=1;EmpoweredHexes[target]=EmpoweredHexes[source];EmpoweredHexes[source]=HexEmpowerment.None;
            Distances=Flow(-1);RebuildHordeRoute();RouteRevision++;return true;
        }
        void ClearTower(int cell)
        {
            if(RuneCharges!=null){RuneCharges[cell]=0;}
            Towers[cell]=false;TowerKinds[cell]=default;TowerLevels[cell]=1;TowerShards[cell]=0;Blessings[cell]=0;
            TowerDamageBonus[cell]=TowerSpeedBonus[cell]=cooldown[cell]=0;UpgradeStates[cell]=new TowerUpgradeState();
            BeamTargets[cell]=0;laserLocks[cell]=null;illumination.ClearSource(cell);
        }
        public bool CanTrash(int cell)=>CanManageObject(cell)&&(Towers[cell]?UpgradeSelection?.cell!=cell:CanDestroyHex(cell));
        public bool Trash(int cell)=>cell>=0&&cell<Towers.Length&&(Towers[cell]?DestroyTower(cell):DestroyHex(cell));
        public bool DestroyTower(int cell)
        {
            // Object removal is free while players learn to build their maze.
            const int price=0;
            if(!CanManageObject(cell)||!Towers[cell]||Gold<price||UpgradeSelection?.cell==cell)return false;
            Gold-=price;poisons.RemoveAll(p=>p.source==cell);corruptions.RemoveAll(p=>p.source==cell);runeWaves.RemoveAll(p=>p.source==cell);openingHits.RemoveWhere(key=>(int)(key>>32)==cell);ClearTower(cell);RefreshAffinity();Emit("purchase","destroy-tower",-price);return true;
        }
        public TowerUpgradeState[] UpgradeStates { get; private set; }
        public ShardUpgradeSelection UpgradeSelection { get; private set; }
        public int UpgradeRevision { get; private set; }
        void InitializeShardUpgrades()=>UpgradeStates=Enumerable.Range(0,Heights.Length).Select(_=>new TowerUpgradeState()).ToArray();
        public float Modifier(int cell,UpgradeStat stat)=>UpgradeStates==null||cell<0||cell>=UpgradeStates.Length?0:Progression.shardUpgrades.Modifier(UpgradeStates[cell],stat);
        public bool EligibleUpgrade(int cell,int trait,ShardUpgradeDefinition d)
        {
            if(cell<0||cell>=Towers.Length||!Towers[cell]||!ShardUpgradeRules.ActiveTrait(trait)||d==null||!Progression.shardUpgrades.definitions.Contains(d)||!d.shardTraits.Contains(trait))return false;
            return Progression.shardUpgrades.Compatible(Progression.Find(TowerKinds[cell]),UpgradeStates[cell],d,UnlockedAffinities[trait]);
        }
        public void ResetUpgradeCombat()
        {
            poisons.Clear();corruptions.Clear();runeWaves.Clear();foreach(var m in Minions)m.corruptionStacks=0;enemyMarks.Clear();openingHits.Clear();
            foreach(var state in UpgradeStates){state.killSpeedRemaining=0;state.focusTarget=-1;state.focusAttacks=0;state.arcaneFocusTarget=-1;state.arcaneFocusSeconds=0;state.lastArcaneAttack=-1000;}
        }
        public bool ApplyShopUpgrade(int offer,int cell)
        {
            if(!CanApplyOffer(offer,cell)||Eliminated)return false;
            var d=UpgradeOffer(Offers[offer]);if(d==null)return false;
            Gold-=d.goldCost;Sold[offer]=true;
            var state=UpgradeStates[cell];state.applied=state.applied.Concat(new[]{d.id}).ToArray();state.cachedModifiers=null;
            foreach(var m in d.modifiers){if(m.stat==UpgradeStat.Damage)TowerDamageBonus[cell]+=m.value;if(m.stat==UpgradeStat.AttackSpeed)TowerSpeedBonus[cell]+=m.value;}
            Emit("tower-upgrade",d.id,-d.goldCost);return true;
        }
        public bool BeginShardUpgrade(int cell,int trait)
        {
            return false;
        }
        public bool ChooseShardUpgrade(int cell,int choice,int revision)
        {
            return false;
        }
        public float ResourceCapacity(int cell)
        {
            bool heat=Progression.Find(TowerKinds[cell])?.trait==4;
            var rules=Progression.shardUpgrades;
            float capacity=(heat?rules.heatCapacity:rules.seedCapacity)*(1+Modifier(cell,UpgradeStat.ResourceCapacity));
            return !heat&&rules.seedsAreStoredShots?Mathf.Max(1,Mathf.RoundToInt(capacity)):capacity;
        }
        void TickTowerResources(float dt)
        {
            for(int cell=0;cell<Towers.Length;cell++)
            {
                if(!Towers[cell])continue;UpgradeStates[cell].killSpeedRemaining=Mathf.Max(0,UpgradeStates[cell].killSpeedRemaining-dt);var f=Progression.Find(TowerKinds[cell]);if(f==null||f.trait!=3&&f.trait!=4)continue;
                var state=UpgradeStates[cell];var resourceRules=Progression.shardUpgrades;
                float rate=(f.trait==4?resourceRules.coolingRate*(state.overheated?resourceRules.overheatCoolingMultiplier:1):resourceRules.SeedReloadRate(f))*(1+Modifier(cell,UpgradeStat.ResourceRecovery));
                if(f.trait==3&&Progression.shardUpgrades.seedsAreStoredShots)
                {
                    state.seedFireDelay=Mathf.Max(0,state.seedFireDelay-dt);
                    // Empty magazines reload during the final shot's cooldown rather
                    // than adding its firing delay on top of the reload time.
                    if(cooldown[cell]>0&&state.resource>=1||state.seedFireDelay>0)continue;
                    float capacity=ResourceCapacity(cell);
                    if(state.resource>=capacity){state.resource=capacity;state.seedReloadProgress=0;continue;}
                    state.seedReloadProgress+=rate*dt;
                    if(state.seedReloadProgress>=1)
                    {
                        state.resource=Mathf.Min(capacity,state.resource+1);
                        state.seedReloadProgress=0;
                        // Let the newly loaded seed be visible briefly before it fires.
                        state.seedFireDelay=f.kind==TowerKind.SporeMortar?0:.08f;
                    }
                }
                else state.resource=Mathf.Clamp(state.resource+(f.trait==4?-1:1)*rate*dt,0,ResourceCapacity(cell));
                if(state.overheated&&state.resource<=0)state.overheated=false;
            }
        }
        bool ResourceReady(int cell)
        {
            int trait=Progression.Find(TowerKinds[cell])?.trait??-1;
            return trait==4?!UpgradeStates[cell].overheated:trait!=3||UpgradeStates[cell].resource>=1&&UpgradeStates[cell].seedFireDelay<=0;
        }
        float SpendAttackResource(int cell,int target)
        {
            var state=UpgradeStates[cell];var r=Progression.shardUpgrades;int trait=Progression.Find(TowerKinds[cell])?.trait??-1;float multiplier=1;
            if(trait==3)
            {
                if(r.seedsAreStoredShots)
                {
                    // Efficiency conserves a whole seed instead of leaving fractional ammunition.
                    if(Modifier(cell,UpgradeStat.ResourceEfficiency)<=0||random.NextDouble()>=Mathf.Clamp01(Modifier(cell,UpgradeStat.ResourceEfficiency)))state.resource=Mathf.Max(0,state.resource-1);
                    state.seedReloadProgress=0;state.seedFireDelay=0;
                }
                else{multiplier+=state.resource*r.seedDamagePerSeed;state.resource*=Mathf.Clamp01(Modifier(cell,UpgradeStat.ResourceEfficiency));}
            }
            if(trait==4)
            {
                multiplier+=Modifier(cell,UpgradeStat.HighHeatDamage)*Mathf.Clamp01(state.resource/ResourceCapacity(cell));
                state.resource=Mathf.Min(ResourceCapacity(cell),state.resource+r.heatPerAttack*Mathf.Max(0,1-Modifier(cell,UpgradeStat.ResourceEfficiency)));
                if(state.resource>=ResourceCapacity(cell))state.overheated=true;
            }
            if(state.focusTarget!=target){state.focusTarget=target;state.focusAttacks=0;}
            multiplier+=Modifier(cell,UpgradeStat.FocusFire)*state.focusAttacks;state.focusAttacks=state.focusAttacks<int.MaxValue?state.focusAttacks+1:int.MaxValue;return multiplier;
        }
        float AuraBonus(int target,bool speed=false)
        {
            if(!Towers[target]||Progression.Find(TowerKinds[target])?.attack==TowerAttack.Support)return 0;
            float best=0;
            for(int source=0;source<Towers.Length;source++)
            {
                if(!Towers[source]||source==target)continue;
                if(HexRange.Distance(Definition.Cells[source].position,Definition.Cells[target].position)>1+Mathf.RoundToInt(Modifier(source,UpgradeStat.AuraRadius)))continue;
                float native=TowerKinds[source]==TowerKind.SanctuaryOfGrace?.2f*(1+Modifier(source,UpgradeStat.EffectStrength)):0;
                best=Mathf.Max(best,native+Modifier(source,speed?UpgradeStat.AuraSpeed:UpgradeStat.AuraDamage));
            }
            return best*(1+Modifier(target,UpgradeStat.IncomingBuff));
        }
    }
}
