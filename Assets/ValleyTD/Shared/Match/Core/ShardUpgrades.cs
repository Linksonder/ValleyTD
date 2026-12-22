using System;
using System.Linq;
using UnityEngine;

namespace ValleyTD.Match
{
    [Flags] public enum TowerCapability { None=0, Attack=1, Area=2, Effect=4, Aura=8, Periodic=16, Resource=32, Heat=64, DirectAttack=128, Projectile=256, DamageOverTime=512, Poison=1024, Hit=2048, Repeating=4096, BaseDamage=8192, DamagingDebuff=16384 }
    public enum UpgradeStat { Damage, AttackSpeed, Range, CriticalChance, CriticalDamage, AreaRadius, EffectDuration, EffectStrength, AuraRadius, TickRate, ResourceCapacity, ResourceRecovery, ResourceEfficiency, DoubleCast, Execute, FocusFire, HighHeatDamage, FlatLight, PoisonDamage, BurnDamage, Mark, IncomingBuff, AuraSpeed, AuraDamage, OpeningShot, KillSpeed, DotDamage, Slots, MarkedDamage, ArcaneInfusion, SpellEcho, ArcaneFocus, RunicInscription, UnstableEnergy, ArcaneCorruption, SpellResonance, Momentum }
    public enum UpgradeTier { Basic, Advanced, Special, Mastery }
    [Serializable] public sealed class UpgradeModifier { public UpgradeStat stat; public float value; }
    [Serializable] public sealed class ShardUpgradeDefinition
    {
        public string id,name,description,iconResource;
        public int[] shardTraits;
        public UpgradeTier tier;
        public TowerCapability required;
        public int cardId,goldCost=5,slotConsumption=1;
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
    [Serializable] public sealed partial class ShardUpgradeRules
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
        public ShardUpgradeDefinition Offer(OfferKind offer)
        {
            if((int)offer<UpgradeOfferStart||offer==OfferKind.RuneWeaver)return null;
            foreach(var definition in definitions)if(definition.cardId==(int)offer)return definition;
            return null;
        }
        public int ShardAffinity=>upgradeAffinity[0];
        public int TowerAffinity(TowerFormDefinition form)=>form.tier==1?0:form.tier==2?secondTowerAffinity:thirdTowerAffinity;
        public ShardUpgradeRules Copy()=>JsonUtility.FromJson<ShardUpgradeRules>(JsonUtility.ToJson(this));
        public void Validate()
        {
            bool Good(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v)&&v>0;
            if(float.IsNaN(upgradeOfferChance)||upgradeOfferChance<0||upgradeOfferChance>1||!Good(specialWeight)||!Good(legendaryWeight)||!Good(hexRadiusWorld)||!Good(baseCriticalChance)||baseCriticalChance>1||!Good(baseCriticalMultiplier)||secondTowerAffinity<0||thirdTowerAffinity<secondTowerAffinity||upgradeAffinity==null||upgradeAffinity.Length!=4||upgradeAffinity.Any(v=>v<0)||!upgradeAffinity.SequenceEqual(upgradeAffinity.OrderBy(v=>v))||destroyTowerPrice<1||affinityPerShard<0||maxUpgradesPerTower<0||!Good(heatCapacity)||!Good(coolingRate)||!Good(overheatCoolingMultiplier)||!Good(heatPerAttack)||!Good(seedShotIntervalMultiplier)||!Good(seedCapacity)||!Good(seedGrowthRate)||!Good(seedDamagePerSeed)||!Good(poisonDuration)||!Good(poisonTickInterval)||!Good(poisonDamageFraction))throw new ArgumentException("Invalid shard progression/resource settings.");
            if(definitions==null||definitions.Length>52||definitions.Any(d=>d==null||d.cardId<UpgradeOfferStart||d.cardId>=TowerStats.CardCount||d.cardId==(int)OfferKind.RuneWeaver||string.IsNullOrWhiteSpace(d.id)||string.IsNullOrWhiteSpace(d.name)||d.shardTraits==null||d.shardTraits.Length==0||d.shardTraits.Any(t=>!ActiveTrait(t))||!Enum.IsDefined(typeof(UpgradeTier),d.tier)||!Good(d.weight)||d.maxStacks<0||d.goldCost<1||!Good(d.duration)||!Good(d.spreadRadius)||d.spreadTargets<0||d.slotConsumption<0||float.IsNaN(d.maximum)||float.IsInfinity(d.maximum)||d.maximum<0||!Good(d.tickInterval)||d.runeStacks<1||d.runeStacks>32||d.modifiers==null||d.modifiers.Length==0||d.modifiers.Any(m=>m==null||!Enum.IsDefined(typeof(UpgradeStat),m.stat)||float.IsNaN(m.value)||float.IsInfinity(m.value)))||definitions.Select(d=>d.cardId).Distinct().Count()!=definitions.Length||definitions.Select(d=>d.id).Distinct().Count()!=definitions.Length)throw new ArgumentException("Invalid shard upgrade catalogue.");
        }
        public static bool ActiveTrait(int trait)=>trait>=0&&trait<TowerStats.TraitCount;
        public static TowerCapability Capabilities(TowerFormDefinition f)
        {
            if(f==null)return TowerCapability.None;
            var c=f.attack==TowerAttack.Support?TowerCapability.None:TowerCapability.Attack;
            if(f.attack!=TowerAttack.Support&&f.damage>0)c|=TowerCapability.BaseDamage;
            if(f.attack!=TowerAttack.Support&&f.attack!=TowerAttack.HexLight&&f.attack!=TowerAttack.RunePulse)
            {
                c|=TowerCapability.DirectAttack|TowerCapability.Hit;
                if(!f.UsesCharge)c|=TowerCapability.Repeating;
                if(f.hitPolicy!=TowerHitPolicy.SlowOnly)c|=TowerCapability.DamagingDebuff;
            }
            if(f.attack==TowerAttack.Arrow||f.attack==TowerAttack.Pierce||f.attack==TowerAttack.Splash)c|=TowerCapability.Projectile;
            if(f.attack==TowerAttack.Splash)c|=TowerCapability.Area;
            if(f.slowDuration>0||f.hitPolicy==TowerHitPolicy.Poison||f.attack==TowerAttack.HexLight)c|=TowerCapability.Effect;
            if(ValleyTD.Towers.Behaviors.TowerBehaviors.Influence(f.kind)!=null)c|=TowerCapability.Aura;
            if(f.resource!=TowerResource.None)c|=TowerCapability.Resource;
            if(f.hitPolicy==TowerHitPolicy.Poison)c|=TowerCapability.Periodic|TowerCapability.DamageOverTime|TowerCapability.Poison;
            if(f.attack==TowerAttack.HexLight)c|=TowerCapability.Periodic;
            if(f.resource==TowerResource.Heat)c|=TowerCapability.Heat;
            return c;
        }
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
            if(form==null||d==null||!d.functional||affinity<upgradeAffinity[(int)d.tier])return false;
            return (EffectiveCapabilities(form,state)&d.required)==d.required
                &&(d.slotConsumption==0||UsedSlots(state)+d.slotConsumption<=Capacity(state))
                &&(d.maxStacks==0||(state?.applied??Array.Empty<string>()).Count(id=>id==d.id)<d.maxStacks);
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
        public float resource,killSpeedRemaining,momentum,momentumRemaining;
        public float seedReloadProgress,seedFireDelay;
        public bool overheated;
        public int focusTarget=-1,focusAttacks;
        public TowerUpgradeState Copy()=>new TowerUpgradeState{arcaneAttacks=arcaneAttacks,arcaneFocusTarget=arcaneFocusTarget,arcaneFocusSeconds=arcaneFocusSeconds,lastArcaneAttack=lastArcaneAttack,unstableCharge=unstableCharge,resonanceStored=resonanceStored,resonanceCollected=resonanceCollected,resonanceSpent=resonanceSpent,resonanceOrigin=resonanceOrigin,killSpeedRemaining=killSpeedRemaining,momentum=momentum,momentumRemaining=momentumRemaining,applied=(string[])applied.Clone(),resource=resource,seedReloadProgress=seedReloadProgress,seedFireDelay=seedFireDelay,overheated=overheated,focusTarget=focusTarget,focusAttacks=focusAttacks};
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
            float fraction=Modifier(source,burn?UpgradeStat.BurnDamage:UpgradeStat.PoisonDamage);
            p.damage=r.TickDamage(damage,!burn&&Progression.Find(TowerKinds[source])?.hitPolicy==TowerHitPolicy.Poison,fraction,Modifier(source,UpgradeStat.DotDamage));
            p.remaining=r.TickDuration(burn,Modifier(source,UpgradeStat.EffectDuration));
            p.interval=r.TickInterval(Modifier(source,UpgradeStat.TickRate));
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
                        if(defs.Length==0){poisons.RemoveAt(i);continue;}
                        int count=defs.Sum(d=>d.spreadTargets);float radius=defs.Length>0?defs.Max(d=>d.spreadRadius):0;
                        float duration=defs.Any(d=>d.id=="contagion")?Progression.shardUpgrades.TickDuration(false,Modifier(p.source,UpgradeStat.EffectDuration)):p.remaining;
                        p.spreadHistory.Add(p.targetId);
                        foreach(var target in Minions.Where(m=>m.hp>0&&!p.spreadHistory.Contains(m.id)&&!poisons.Any(e=>e.source==p.source&&e.targetId==m.id&&!e.burn)&&FlatDistanceSquared(m.position,p.target.position)<=radius*radius).OrderBy(m=>FlatDistanceSquared(m.position,p.target.position)).Take(count).ToArray())
                        {
                            p.spreadHistory.Add(target.id);
                            poisons.Add(new Poison{target=target,targetId=target.id,source=p.source,damage=p.damage,remaining=duration,interval=p.interval,nextTick=p.interval,spreadHistory=p.spreadHistory});
                        }
                    }
                    poisons.RemoveAt(i);continue;
                }
                float active=Mathf.Min(dt,p.remaining);p.remaining-=dt;p.nextTick-=active;
                while(p.nextTick<=.00001f&&p.target.hp>0){Damage(p.target,p.damage,p.source);p.nextTick+=p.interval;}
                if(p.remaining<=0)poisons.RemoveAt(i);
            }
        }
        ShardUpgradeDefinition AppliedUpgrade(int cell,string id)
        {
            if(Array.IndexOf(UpgradeStates[cell].applied,id)<0)return null;
            foreach(var definition in Progression.shardUpgrades.definitions)
                if(definition.id==id)return definition;
            return null;
        }
        int InfusionDamage(int cell) =>
            TowerCombatStats.BaseBonus(Progression.Find(TowerKinds[cell]),Modifier(cell,UpgradeStat.ArcaneInfusion));

        int PrepareArcaneAttack(int cell,SimMinion target,ref int damage,out bool echo)
        {
            var state=UpgradeStates[cell];float gap=EventTime-state.lastArcaneAttack;
            if(state.arcaneFocusTarget!=target.id||gap>AttackInterval(cell)*1.6f+.1f)state.arcaneFocusSeconds=0;
            else state.arcaneFocusSeconds+=Mathf.Max(0,gap);
            state.arcaneFocusTarget=target.id;state.lastArcaneAttack=EventTime;
            var focus=AppliedUpgrade(cell,"arcane_focus");
            if(focus!=null)damage=Mathf.RoundToInt(damage*(1+Mathf.Min(focus.maximum,state.arcaneFocusSeconds*Modifier(cell,UpgradeStat.ArcaneFocus))));
            int magic=InfusionDamage(cell);
            var unstable=AppliedUpgrade(cell,"unstable_energy");
            if(unstable!=null&&state.unstableCharge>=unstable.duration){magic+=Mathf.RoundToInt(damage*Modifier(cell,UpgradeStat.UnstableEnergy));state.unstableCharge=0;}
            if(state.resonanceStored>0&&Modifier(cell,UpgradeStat.SpellResonance)>0){magic+=Mathf.RoundToInt(state.resonanceStored*Modifier(cell,UpgradeStat.SpellResonance));state.resonanceStored=0;state.resonanceSpent++;}
            state.arcaneAttacks++;int every=Mathf.RoundToInt(Modifier(cell,UpgradeStat.SpellEcho));echo=every>0&&state.arcaneAttacks%every==0;
            return magic;
        }
        void TickArcaneTimers(float dt)
        {
            for(int cell=0;cell<Towers.Length;cell++)if(Towers[cell])
            {var definition=AppliedUpgrade(cell,"unstable_energy");if(definition!=null)UpgradeStates[cell].unstableCharge=Mathf.Min(definition.duration,UpgradeStates[cell].unstableCharge+dt);}
        }
        void InscribeRune(SimMinion target,int source)
        {
            var d=AppliedUpgrade(source,"runic_inscription");int damage=Mathf.RoundToInt(Modifier(source,UpgradeStat.RunicInscription));
            if(d!=null&&damage>0&&target.runes.Count<d.runeStacks)target.runes.Add(new RuneMark{damage=damage,sourceCell=source});
        }
        sealed class Corruption { public SimMinion target;public int targetId,source,damage;public float remaining,nextTick,interval; }
        readonly System.Collections.Generic.List<Corruption> corruptions=new System.Collections.Generic.List<Corruption>();
        void ApplyCorruption(SimMinion target,int source)
        {
            var d=AppliedUpgrade(source,"arcane_corruption");if(d==null)return;
            int stacks=0;
            foreach(var active in corruptions)
                if(active.targetId==target.id&&active.source==source&&++stacks>=d.maximum)return;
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
        bool HasUpgradeTarget(ShardUpgradeDefinition upgrade)
        {
            int affinity=UnlockedAffinities[upgrade.shardTraits[0]];
            if(!upgrade.functional||affinity<Progression.shardUpgrades.upgradeAffinity[(int)upgrade.tier])return false;
            for(int cell=0;cell<Towers.Length;cell++)
                if(Towers[cell]&&Progression.shardUpgrades.Compatible(Progression.Find(TowerKinds[cell]),UpgradeStates[cell],upgrade,affinity))return true;
            return false;
        }

        public bool EligibleUpgrade(int cell,int trait,ShardUpgradeDefinition d)
        {
            if(cell<0||cell>=Towers.Length||!Towers[cell]||!ShardUpgradeRules.ActiveTrait(trait)||d==null||!Progression.shardUpgrades.definitions.Contains(d)||!d.shardTraits.Contains(trait))return false;
            return Progression.shardUpgrades.Compatible(Progression.Find(TowerKinds[cell]),UpgradeStates[cell],d,UnlockedAffinities[trait]);
        }
        public void ResetUpgradeCombat()
        {
            poisons.Clear();corruptions.Clear();runeWaves.Clear();foreach(var m in Minions)m.corruptionStacks=0;enemyMarks.Clear();openingHits.Clear();
            foreach(var state in UpgradeStates){state.killSpeedRemaining=0;state.momentum=state.momentumRemaining=0;state.focusTarget=-1;state.focusAttacks=0;state.arcaneFocusTarget=-1;state.arcaneFocusSeconds=0;state.lastArcaneAttack=-1000;}
        }
        public bool ApplyShopUpgrade(int offer,int cell)
        {
            if(!CanApplyOffer(offer,cell)||Eliminated)return false;
            var d=UpgradeOffer(Offers[offer]);if(d==null)return false;
            int price=OfferPrice(Offers[offer]);Gold-=price;Sold[offer]=true;
            var state=UpgradeStates[cell];state.applied=state.applied.Concat(new[]{d.id}).ToArray();state.cachedModifiers=null;
            foreach(var m in d.modifiers){if(m.stat==UpgradeStat.Damage)TowerDamageBonus[cell]+=m.value;if(m.stat==UpgradeStat.AttackSpeed)TowerSpeedBonus[cell]+=m.value;}
            Emit("tower-upgrade",d.id,-price);return true;
        }
        public bool BeginShardUpgrade(int cell,int trait)
        {
            return false;
        }
        public bool ChooseShardUpgrade(int cell,int choice,int revision)
        {
            return false;
        }
    }
}
