using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ValleyTD.Match
{
    public enum TowerAttack { Arrow, Pierce, Splash, Beam, Support, HexLight, RunePulse }
    [Serializable] public sealed class TowerUpgradeDefinition
    {
        // Each form owns its upgrade menu. Bonuses are additive fractions of base stats.
        public string name="Empower";
        public float damageBonus=.1f,attackSpeedBonus=.1f;
        public TowerUpgradeDefinition Copy()=>(TowerUpgradeDefinition)MemberwiseClone();
    }
    [Serializable] public sealed class TowerFormDefinition
    {
        public string id,name,description,prefabResource;
        public TowerKind kind;
        public int trait,tier=1;
        public TowerAttack attack;
        [Tooltip("Charge a splash shot against the highest-health enemy and track it to impact.")]
        public bool chargedSplash;
        public bool UsesCharge=>attack==TowerAttack.RunePulse||attack==TowerAttack.Splash&&chargedSplash;
        public TowerTargetFilter targetFilter;
        public TowerResource resource;
        public TowerHitPolicy hitPolicy;
        [Min(0),Tooltip("Seconds between stored shots. Zero uses the faction multiplier.")]
        public float seedBurstInterval;
        [Min(0),Tooltip("Delay before a newly loaded seed can fire.")]
        public float seedFireDelay;
        public float splashRadius=1.15f,slowMultiplier=1,slowDuration;
        [Min(.1f)] public float chargeDuration=3.5f;
        [Min(.1f)] public float pulseDuration=1.2f;
        [Range(0,1)] public float splashDamageFraction=.12f;
        [Min(0)] public int runeDamage=24;
        [Range(1,32)] public int maxRuneStacks=3;
        public OfferKind card;
        public int price=10,affinityRequired,damage=20,blessingDamage;
        public float interval=1.3f,blessingRange=3.5f;
        [Min(0),Tooltip("Maximum number of hex rings that can be targeted.")] public int range=2;
        [Min(0),Tooltip("Inner hex rings excluded from targeting; 0 disables the dead zone.")] public int minimumRange;
        public TowerUpgradeDefinition[] upgrades={new TowerUpgradeDefinition()};
        public bool evolution;
        public TowerKind sourceKind=TowerKind.JusticarWatchtower;
        public int sourceLevel=1;
        public TowerFormDefinition Copy(){var copy=(TowerFormDefinition)MemberwiseClone();copy.upgrades=upgrades?.Select(u=>u.Copy()).ToArray();return copy;}
    }
    [Serializable] public sealed class TowerProgressionSettings
    {
        public ShardUpgradeRules shardUpgrades=new ShardUpgradeRules();
        public int[] shardsPerLevel={2,5};
        public float[] damageByLevel={1,1.25f,1.6f};
        public TowerFormDefinition[] forms=Defaults();
        public int MaxLevel=>damageByLevel.Length;
        // Active standalone roster; serialized enum IDs remain stable.
        public static bool IsBaseCard(OfferKind card)=>card==OfferKind.RunekeeperTower||card==OfferKind.JusticarWatchtower||card==OfferKind.WildfangTower||card==OfferKind.SporebornTower||card==OfferKind.ScraplingBoltwatch;
        public static bool IsPlayableCard(OfferKind card)=>IsBaseCard(card)||card==OfferKind.ArcaneBurst||card==OfferKind.RuneWeaver||card==OfferKind.SunspireBeacon||card==OfferKind.SanctuaryOfGrace||card==OfferKind.FangBallista||card==OfferKind.FalconRoost||card==OfferKind.SpiralTotem||card==OfferKind.SporeMortar||card==OfferKind.ScraplingBoomcannon||card==OfferKind.ScraplingSawspitter;
        public static TowerFormDefinition[] Defaults()=>new[]{
            new TowerFormDefinition{id="arcane_burst",chargedSplash=true,name="Arcane Burst",description="Charges a powerful magic orb, with a small blast around its target.",kind=TowerKind.ArcaneBurst,card=OfferKind.ArcaneBurst,trait=2,tier=2,attack=TowerAttack.Splash,prefabResource="Towers/Runekeepers/ArcaneBurst",price=16,affinityRequired=3,damage=150,interval=3.5f,chargeDuration=3.5f,range=3,splashRadius=1.1f,splashDamageFraction=.12f},
            new TowerFormDefinition{id="rune_weaver",name="Rune Weaver",description="Marks nearby enemies with Runes that non-magical hits detonate.",kind=TowerKind.RuneWeaver,card=OfferKind.RuneWeaver,trait=2,tier=3,attack=TowerAttack.RunePulse,prefabResource="Towers/Runekeepers/RuneWeaver",price=18,affinityRequired=6,damage=0,interval=3f,chargeDuration=3f,range=2,runeDamage=24,maxRuneStacks=3},
            new TowerFormDefinition{id="scrapling_boomcannon",name="Scrapling Boomcannon",description="Lobs explosive shells into groups of enemies.",kind=TowerKind.ScraplingBoomcannon,card=OfferKind.ScraplingBoomcannon,trait=4,resource=TowerResource.Heat,tier=2,attack=TowerAttack.Splash,prefabResource="Towers/Scraplings/Boomcannon",price=16,affinityRequired=3,damage=32,interval=2.3f,range=3,minimumRange=1,splashRadius=1.3f},
            new TowerFormDefinition{id="scrapling_sawspitter",name="Scrapling Sawspitter",description="Launches spinning saws that pierce enemies in a straight line.",kind=TowerKind.ScraplingSawspitter,card=OfferKind.ScraplingSawspitter,trait=4,resource=TowerResource.Heat,tier=3,attack=TowerAttack.Pierce,prefabResource="Towers/Scraplings/Sawspitter",price=18,affinityRequired=6,damage=30,interval=1.05f,range=2},
            new TowerFormDefinition{id="scrapling_boltwatch",name="Scrapling Boltwatch",description="Fires heavy scrap bolts at a single enemy.",kind=TowerKind.ScraplingBoltwatch,card=OfferKind.ScraplingBoltwatch,trait=4,resource=TowerResource.Heat,tier=1,attack=TowerAttack.Arrow,prefabResource="Towers/Scraplings/Boltwatch",price=10,affinityRequired=0,damage=24,interval=1.2f,range=2},
            new TowerFormDefinition{id="justicar_watchtower",name="Justicar Watchtower",description="Fires steady arrows at a single enemy.",kind=TowerKind.JusticarWatchtower,card=OfferKind.JusticarWatchtower,trait=0,tier=1,attack=TowerAttack.Arrow,prefabResource="Towers/Roster/JusticarWatchtower",price=10,affinityRequired=0,damage=20,interval=1f,range=2,splashRadius=1.15f},
            new TowerFormDefinition{id="sunspire_beacon",name="Sunspire Beacon",description="Lights a crowded hex, damaging enemies and making them take more damage.",kind=TowerKind.SunspireBeacon,card=OfferKind.SunspireBeacon,trait=0,tier=2,attack=TowerAttack.HexLight,prefabResource="Towers/Justicars/SunspireBeacon",price=16,affinityRequired=3,damage=4,interval=1f,range=2,splashRadius=1.2f},
            new TowerFormDefinition{id="sanctuary_of_grace",name="Sanctuary of Grace",description="Boosts the damage and attack speed of adjacent towers.",kind=TowerKind.SanctuaryOfGrace,card=OfferKind.SanctuaryOfGrace,trait=0,tier=3,attack=TowerAttack.Support,prefabResource="Towers/Justicars/SanctuaryOfGrace",price=18,affinityRequired=6,damage=0,interval=2.5f,range=0,blessingDamage=0,blessingRange=0f},
            new TowerFormDefinition{id="wildfang",name="Wildfang Lookout",description="Rapid nature arrows wear down a single enemy.",kind=TowerKind.Wildfang,card=OfferKind.WildfangTower,trait=1,tier=1,attack=TowerAttack.Arrow,prefabResource="Towers/Roster/Wildfang",price=10,affinityRequired=0,damage=10,interval=0.4f,range=2,splashRadius=1.15f},
            new TowerFormDefinition{id="fang_ballista",name="Fang Ballista",description="Fires heavy bolts that pierce enemies along a straight line.",kind=TowerKind.FangBallista,card=OfferKind.FangBallista,trait=1,tier=2,attack=TowerAttack.Pierce,prefabResource="Towers/Wildfang/FangBallista",price=16,affinityRequired=3,damage=28,interval=1.5f,range=2},
            new TowerFormDefinition{id="falcon_roost",name="Falcon Roost",description="Picks off individual enemies with quick nature shots.",kind=TowerKind.FalconRoost,card=OfferKind.FalconRoost,trait=1,tier=3,attack=TowerAttack.Arrow,prefabResource="Towers/Wildfang/FalconRoost",price=18,affinityRequired=6,damage=14,interval=.65f,range=2},
            new TowerFormDefinition{id="runekeeper",name="Runekeeper",description="Locks a magic beam onto one enemy while it stays in range.",kind=TowerKind.Runekeeper,card=OfferKind.RunekeeperTower,trait=2,tier=1,attack=TowerAttack.Beam,prefabResource="Towers/Roster/Runekeeper",price=10,affinityRequired=0,damage=6,interval=0.25f,range=2,splashRadius=1.15f},
            new TowerFormDefinition{id="sporeborn",name="Sporeborn",description="Fires poisonous spores only at enemies without poison. Waits until a fresh target is available.",kind=TowerKind.Sporeborn,card=OfferKind.SporebornTower,trait=3,resource=TowerResource.Seeds,hitPolicy=TowerHitPolicy.Poison,targetFilter=TowerTargetFilter.Unpoisoned,seedFireDelay=.08f,tier=1,attack=TowerAttack.Arrow,prefabResource="Towers/SporebornTower",price=12,affinityRequired=0,damage=10,interval=1.6f,range=2,splashRadius=1.1f},
            new TowerFormDefinition{id="spiral_totem",name="Spiral Totem",description="Slows one enemy by 20% for 2 seconds. Only targets enemies without slow; slows do not stack.",kind=TowerKind.SpiralTotem,card=OfferKind.SpiralTotem,trait=3,resource=TowerResource.Seeds,hitPolicy=TowerHitPolicy.SlowOnly,targetFilter=TowerTargetFilter.Unslowed,seedFireDelay=.08f,tier=2,attack=TowerAttack.Arrow,prefabResource="Towers/Sporeborn/SpiralTotem",price=16,affinityRequired=3,damage=12,interval=.6f,range=2,splashRadius=1.3f,slowMultiplier=.8f,slowDuration=2f},
            new TowerFormDefinition{id="spore_mortar",name="Spore Mortar",description="Lobs spores only at unpoisoned targets, damaging and poisoning all enemies in the blast.",kind=TowerKind.SporeMortar,card=OfferKind.SporeMortar,trait=3,resource=TowerResource.Seeds,hitPolicy=TowerHitPolicy.Poison,targetFilter=TowerTargetFilter.Unpoisoned,seedBurstInterval=1.2f,tier=3,attack=TowerAttack.Splash,prefabResource="Towers/Sporeborn/SporeMortar",price=18,affinityRequired=6,damage=18,interval=2.1f,range=2,minimumRange=0,splashRadius=1.5f},
        };
        public TowerProgressionSettings Copy()=>new TowerProgressionSettings{shardUpgrades=shardUpgrades.Copy(),shardsPerLevel=(int[])shardsPerLevel.Clone(),damageByLevel=(float[])damageByLevel.Clone(),forms=forms.Select(f=>f.Copy()).ToArray()};
        public TowerFormDefinition Find(TowerKind kind)=>forms.FirstOrDefault(f=>f.kind==kind);
        public TowerFormDefinition Card(OfferKind card)=>forms.FirstOrDefault(f=>f.card==card);
        public void Validate()
        {
            shardUpgrades.Validate();
            foreach(var form in forms??Array.Empty<TowerFormDefinition>())if(form!=null&&IsPlayableCard(form.card))form.affinityRequired=shardUpgrades.TowerAffinity(form);
            if(damageByLevel==null||damageByLevel.Length<2||damageByLevel.Length>10||damageByLevel[0]!=1||damageByLevel.Any(v=>!Finite(v)||v<1)||shardsPerLevel==null||shardsPerLevel.Length!=MaxLevel-1||shardsPerLevel.Any(v=>v<1||v>100))throw new ArgumentException("Invalid tower level/shard settings.");
            if(forms==null||forms.Length!=15||forms.Any(f=>f==null)||forms.Select(f=>f.kind).Distinct().Count()!=15||forms.Select(f=>f.card).Distinct().Count()!=15)throw new ArgumentException("Roster requires 15 unique forms/cards.");
            foreach(var f in forms)
                if(!Finite(f.seedBurstInterval)||f.seedBurstInterval<0||!Finite(f.seedFireDelay)||f.seedFireDelay<0||f.trait<0||f.trait>=TowerStats.TraitCount||f.tier<1||f.tier>3||f.affinityRequired<0||string.IsNullOrWhiteSpace(f.id)||string.IsNullOrWhiteSpace(f.name)||string.IsNullOrWhiteSpace(f.prefabResource)||f.price<1||f.damage<0||!Finite(f.interval)||f.interval<=0||f.range<0||f.minimumRange<0||f.minimumRange>f.range||!Finite(f.splashRadius)||f.splashRadius<=0||!Finite(f.pulseDuration)||f.pulseDuration<=0||!Finite(f.chargeDuration)||f.chargeDuration<=0||!Finite(f.splashDamageFraction)||f.splashDamageFraction<0||f.splashDamageFraction>1||f.runeDamage<0||f.maxRuneStacks<1||f.maxRuneStacks>32||!Finite(f.slowMultiplier)||f.slowMultiplier<=0||f.slowMultiplier>1||!Finite(f.slowDuration)||f.slowDuration<0)throw new ArgumentException("Invalid tower form: "+f.id);
            foreach(var f in forms.Where(f=>IsPlayableCard(f.card)))
                if(f.evolution)throw new ArgumentException("Shop towers must be standalone builds: "+f.id);

        }
        private static bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
        public static bool IsJusticar(TowerKind kind)=>kind==TowerKind.JusticarWatchtower||kind==TowerKind.SunArbalest||kind==TowerKind.VotiveChapel||kind==TowerKind.SunspireBeacon||kind==TowerKind.SanctuaryOfGrace||(kind>=TowerKind.DawnMortar&&kind<=TowerKind.SolarBastion);
    }
    public sealed partial class BoardSimulation
    {
        public float InfluenceSpeedBonus(int cell)=>AuraBonus(cell,true);
        public float InfluenceDamageBonus(int cell)=>AuraBonus(cell);
        public float AttackInterval(int cell)
        {
            var form=Progression.Find(TowerKinds[cell]);
            float speed=TowerSpeedBonus[cell]+UpgradeStates[cell].momentum+(UpgradeStates[cell].killSpeedRemaining>0?Modifier(cell,UpgradeStat.KillSpeed):0)+InfluenceSpeedBonus(cell)+EmpowerSpeed(cell);
            return Progression.shardUpgrades.AttackInterval(form,TowerKinds[cell],speed);
        }
        public int[] TraitShards { get; private set; }=new int[TowerStats.TraitCount];
        public float[] TowerDamageBonus,TowerSpeedBonus;
        public int[] TowerLevels { get; private set; }
        public int[] TowerShards { get; private set; }
        public int[] Blessings { get; private set; }
        // Testing baseline per faction; set back to 0 for normal progression.
        private int startingDevotion = 0;
        public int[] TraitAffinities { get; private set; }=new int[TowerStats.TraitCount];
        public int[] UnlockedAffinities { get; private set; }=new int[TowerStats.TraitCount];
        public int JusticarAffinity { get; private set; }
        public int UnlockedJusticarAffinity { get; private set; }
        public TowerProgressionSettings Progression=>rules.towerProgression;
        private void InitializeProgression()
        {
            InitializeShardUpgrades();TowerDamageBonus=new float[Heights.Length];TowerSpeedBonus=new float[Heights.Length];TowerLevels=Enumerable.Repeat(1,Heights.Length).ToArray();TowerShards=new int[Heights.Length];Blessings=new int[Heights.Length];RefreshAffinity();
        }
        private void RefreshAffinity()
        {
            for(int trait=0;trait<TraitAffinities.Length;trait++)TraitAffinities[trait]=startingDevotion;
            for(int i=0;i<Towers.Length;i++)if(Towers[i]){var f=Progression.Find(TowerKinds[i]);if(f!=null)TraitAffinities[f.trait]++;}
            for(int trait=0;trait<TowerStats.TraitCount;trait++)UnlockedAffinities[trait]=Math.Max(UnlockedAffinities[trait],TraitAffinities[trait]);
            JusticarAffinity=TraitAffinities[0];UnlockedJusticarAffinity=UnlockedAffinities[0];
        }
        public bool HasEvolutionTarget(TowerFormDefinition form)
        {
            if(form==null)return false;
            for(int i=0;i<Towers.Length;i++)if(Towers[i]&&TowerKinds[i]==form.sourceKind&&TowerLevels[i]==form.sourceLevel&&TowerShards[i]==0)return true;
            return false;
        }
        public bool OfferUsable(OfferKind offer)
        {
            if(GiftBlocking||PendingHexPiece>=0)return false;
            var upgrade=UpgradeOffer(offer);if(upgrade!=null)return upgrade.functional&&UnlockedAffinities[upgrade.shardTraits[0]]>=Progression.shardUpgrades.upgradeAffinity[(int)upgrade.tier];
            if(MazeRules.enabled&&offer==OfferKind.HexBox)return false;
            if(offer==OfferKind.HexBox||offer==OfferKind.RaiseHex)return true;
            int t=ShardTrait(offer);
            if(t>=0&&t<TowerStats.TraitCount)return ShardUpgradeRules.ActiveTrait(t)&&UnlockedAffinities[t]>=Progression.shardUpgrades.ShardAffinity;
            if(!TowerProgressionSettings.IsPlayableCard(offer))return false;
            var form=Progression.Card(offer);
            return offer==OfferKind.RaiseHex || form!=null&&UnlockedAffinities[form.trait]>=form.affinityRequired;
        }
        public ShardUpgradeDefinition UpgradeOffer(OfferKind offer)=>Progression.shardUpgrades.Offer(offer);
        public int OfferPrice(OfferKind offer)=>SoloDraft?0:UpgradeOffer(offer)?.goldCost??(offer==OfferKind.HexBox?HexBoxPrice:IsShard(offer)?10:OpeningRaisesRemaining>0&&offer==OfferKind.RaiseHex?0:Progression.Card(offer)?.price??(offer==OfferKind.RaiseHex?rules.raisePrice:rules.towerPrice));
        public static int ShardTrait(OfferKind offer)=>offer==OfferKind.ScraplingsShard?4:offer>=OfferKind.JusticarShard&&offer<=OfferKind.SporebornShard?(int)offer-(int)OfferKind.JusticarShard:-1;
        public static OfferKind ShardCard(int trait)=>trait==4?OfferKind.ScraplingsShard:(OfferKind)((int)OfferKind.JusticarShard+trait);
        public static bool IsShard(OfferKind offer)=>ShardTrait(offer)>=0;
        public bool CanApplyOffer(int offer,int cell)
        {
            if(offer<0||offer>=Offers.Length||!OfferUsable(Offers[offer])||Sold[offer]||cell<0||cell>=Heights.Length||Gold<OfferPrice(Offers[offer]))return false;
            var upgrade=UpgradeOffer(Offers[offer]);if(upgrade!=null)return EligibleUpgrade(cell,upgrade.shardTraits[0],upgrade);
            if(IsShard(Offers[offer]))return false;
            if(OpeningRaisesRemaining>0)return Offers[offer]==OfferKind.RaiseHex&&Mathf.Approximately(Heights[cell],1)&&CanRaise(cell);
            var form=Progression.Card(Offers[offer]);
            if(form==null)return Offers[offer]==OfferKind.RaiseHex?Mathf.Approximately(Heights[cell],1)&&CanRaise(cell):CanBuild(cell);
            if(UnlockedAffinities[form.trait]<form.affinityRequired)return false;
            return CanBuild(cell)||SoloDraft&&Mathf.Approximately(Heights[cell],1)&&CanRaise(cell);
        }
        public int UpgradePrice(int cell)=>cell>=0&&cell<Towers.Length&&Towers[cell]?1:-1;
        public bool Upgrade(int cell,int upgrade=0)=>ChooseShardUpgrade(cell,upgrade,UpgradeSelection?.revision??-1);
        private void ApplyProgression(TowerFormDefinition form,int cell)
        {
            UpgradeStates[cell]=new TowerUpgradeState();TowerDamageBonus[cell]=0;TowerSpeedBonus[cell]=0;
            Towers[cell]=true;TowerKinds[cell]=form.kind;TowerLevels[cell]=1;TowerShards[cell]=0;Blessings[cell]=0;
            cooldown[cell]=0;BeamTargets[cell]=0;laserLocks[cell]=null;
            UnlockedAffinities[form.trait]=(int)Math.Min(int.MaxValue,(long)UnlockedAffinities[form.trait]+1);
            Emit("tower-build",form.id,0);RefreshAffinity();
        }
        private int AttackDamage(int cell)
        {
            var form=Progression.Find(TowerKinds[cell]);
            int damage=TowerCombatStats.Damage(form?.damage??TowerStats.Damage(TowerKinds[cell]),TowerDamageBonus[cell],EmpowerDamage(cell),InfluenceDamageBonus(cell));
            if(random.NextDouble()<Mathf.Clamp01(Progression.shardUpgrades.baseCriticalChance+Modifier(cell,UpgradeStat.CriticalChance)))damage=Mathf.RoundToInt(damage*(Progression.shardUpgrades.baseCriticalMultiplier+Modifier(cell,UpgradeStat.CriticalDamage)));
            damage+=TowerCombatStats.BaseBonus(form,Modifier(cell,UpgradeStat.FlatLight));damage+=Blessings[cell];Blessings[cell]=0;return damage;
        }
        private void TickBlessings(float dt)
        {
            for(int source=0;source<Towers.Length;source++)
            {
                if(!Towers[source]||ValleyTD.Towers.Behaviors.TowerBehaviors.Influence(TowerKinds[source])!=null||Progression.Find(TowerKinds[source])?.attack!=TowerAttack.Support)continue;
                cooldown[source]-=dt;if(cooldown[source]>0)continue;
                var form=Progression.Find(TowerKinds[source]);int target=-1;float nearest=form.blessingRange*form.blessingRange;
                for(int i=0;i<Towers.Length;i++)
                {
                    if(!Towers[i]||i==source||Progression.Find(TowerKinds[i])?.attack==TowerAttack.Support||Blessings[i]>0)continue;
                    float distance=FlatDistanceSquared(Definition.Cells[i].position,Definition.Cells[source].position);
                    if(distance<=nearest){nearest=distance;target=i;}
                }
                if(target<0){cooldown[source]=0;continue;}
                Blessings[target]=Mathf.RoundToInt(form.blessingDamage*(1+TowerDamageBonus[source]));cooldown[source]=form.interval/(1+TowerSpeedBonus[source]);
            }
        }
    }
}
