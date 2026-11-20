using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ValleyTD.Match
{
    public enum TowerAttack { Arrow, Pierce, Splash, Beam, Support }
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
        public float splashRadius=1.15f,slowMultiplier=1,slowDuration;
        public OfferKind card;
        public int price=10,affinityRequired,damage=20,blessingDamage;
        public float interval=1.3f,range=4,blessingRange=3.5f;
        public TowerUpgradeDefinition[] upgrades={new TowerUpgradeDefinition()};
        public bool evolution;
        public TowerKind sourceKind=TowerKind.JusticarWatchtower;
        public int sourceLevel=1;
        public TowerFormDefinition Copy(){var copy=(TowerFormDefinition)MemberwiseClone();copy.upgrades=upgrades?.Select(u=>u.Copy()).ToArray();return copy;}
    }
    [Serializable] public sealed class TowerProgressionSettings
    {
        public int[] shardsPerLevel={2,5};
        public float[] damageByLevel={1,1.25f,1.6f};
        public TowerFormDefinition[] forms=Defaults();
        public int MaxLevel=>damageByLevel.Length;
        // Temporary playable roster. Keep catalogue IDs/assets intact for later redesign work.
        public static bool IsBaseCard(OfferKind card)=>card==OfferKind.JusticarWatchtower||card==OfferKind.WildfangTower||card==OfferKind.RunekeeperTower||card==OfferKind.SporebornTower;
        public static bool IsPlayableCard(OfferKind card)=>IsBaseCard(card)||card==OfferKind.SunspireBeacon||card==OfferKind.SanctuaryOfGrace||card==OfferKind.FangBallista||card==OfferKind.FalconRoost||card==OfferKind.SpiralTotem||card==OfferKind.SporeMortar;
        public static TowerFormDefinition[] Defaults()=>new[]{
            new TowerFormDefinition{id="justicar_watchtower",name="Justicar Watchtower",description="Steady light arrows from the Paladin watchtower.",kind=TowerKind.JusticarWatchtower,card=OfferKind.JusticarWatchtower,trait=0,tier=1,attack=TowerAttack.Arrow,prefabResource="Towers/Roster/JusticarWatchtower",price=10,affinityRequired=0,damage=20,interval=1f,range=4f,splashRadius=1.15f},
            new TowerFormDefinition{id="sunspire_beacon",name="Sunspire Beacon",description="Solar crystal pulses strike clustered creatures.",kind=TowerKind.SunspireBeacon,card=OfferKind.SunspireBeacon,trait=0,tier=2,attack=TowerAttack.Splash,prefabResource="Towers/Justicars/SunspireBeacon",price=16,affinityRequired=10,damage=12,interval=1.8f,range=4f,splashRadius=1.2f},
            new TowerFormDefinition{id="sanctuary_of_grace",name="Sanctuary of Grace",description="Blesses a nearby attacker with extra damage on its next shot.",kind=TowerKind.SanctuaryOfGrace,card=OfferKind.SanctuaryOfGrace,trait=0,tier=3,attack=TowerAttack.Support,prefabResource="Towers/Justicars/SanctuaryOfGrace",price=18,affinityRequired=20,damage=0,interval=2.5f,range=0f,blessingDamage=12,blessingRange=4f},
            new TowerFormDefinition{id="dawn_mortar",name="Dawn Mortar",description="Slow, low-damage holy blasts against clustered creatures.",kind=TowerKind.DawnMortar,card=OfferKind.DawnMortar,trait=0,tier=1,attack=TowerAttack.Splash,prefabResource="Towers/Roster/DawnMortar",price=12,affinityRequired=0,damage=8,interval=2.2f,range=4f,splashRadius=1.15f},
            new TowerFormDefinition{id="sun_arbalest",name="Sun Arbalest",description="Long-range light bolts deliver heavy single-target damage.",kind=TowerKind.SunArbalest,card=OfferKind.SunArbalestUpgrade,trait=0,tier=2,attack=TowerAttack.Arrow,prefabResource="Towers/Roster/SunArbalest",price=28,affinityRequired=10,damage=160,interval=1.6f,range=5f,splashRadius=1.5f},
            new TowerFormDefinition{id="votive_chapel",name="Votive Chapel",description="Blesses a nearby attacker; its next attack gains bonus damage.",kind=TowerKind.VotiveChapel,card=OfferKind.VotiveChapelUpgrade,trait=0,tier=2,attack=TowerAttack.Support,prefabResource="Towers/Roster/VotiveChapel",price=24,affinityRequired=10,damage=0,interval=2f,range=0f,splashRadius=1.5f,blessingDamage=48,blessingRange=4},
            new TowerFormDefinition{id="judgment",name="Judgment",description="Repeated holy explosions punish dense groups.",kind=TowerKind.Judgment,card=OfferKind.Judgment,trait=0,tier=2,attack=TowerAttack.Splash,prefabResource="Towers/Roster/Judgment",price=30,affinityRequired=10,damage=30,interval=1.8f,range=4.5f,splashRadius=1.5f},
            new TowerFormDefinition{id="high_justicar",name="High Justicar",description="A champion fires precise, powerful light arrows.",kind=TowerKind.HighJusticar,card=OfferKind.HighJusticar,trait=0,tier=3,attack=TowerAttack.Arrow,prefabResource="Towers/Roster/HighJusticar",price=70,affinityRequired=30,damage=450,interval=1.2f,range=6f,splashRadius=2f},
            new TowerFormDefinition{id="solar_bastion",name="Solar Bastion",description="Large solar blasts clear a wide circle around their target.",kind=TowerKind.SolarBastion,card=OfferKind.SolarBastion,trait=0,tier=3,attack=TowerAttack.Splash,prefabResource="Towers/Roster/SolarBastion",price=75,affinityRequired=30,damage=150,interval=2.4f,range=5f,splashRadius=2f},
            new TowerFormDefinition{id="wildfang",name="Wildfang Lookout",description="Fast nature arrows from a timber lookout.",kind=TowerKind.Wildfang,card=OfferKind.WildfangTower,trait=1,tier=1,attack=TowerAttack.Arrow,prefabResource="Towers/Roster/Wildfang",price=10,affinityRequired=0,damage=10,interval=0.4f,range=4f,splashRadius=1.15f},
            new TowerFormDefinition{id="fang_ballista",name="Fang Ballista",description="Heavy Wildfang bolts pierce creatures along a fixed lane.",kind=TowerKind.FangBallista,card=OfferKind.FangBallista,trait=1,tier=2,attack=TowerAttack.Pierce,prefabResource="Towers/Wildfang/FangBallista",price=16,affinityRequired=10,damage=28,interval=1.5f,range=5f},
            new TowerFormDefinition{id="falcon_roost",name="Falcon Roost",description="A high Wildfang nest watches a wide stretch of the lane.",kind=TowerKind.FalconRoost,card=OfferKind.FalconRoost,trait=1,tier=3,attack=TowerAttack.Arrow,prefabResource="Towers/Wildfang/FalconRoost",price=18,affinityRequired=20,damage=14,interval=.65f,range=5f},
            new TowerFormDefinition{id="thorn_piercer",name="Thorn Piercer",description="Slow, heavy thorns pierce every creature along the firing line.",kind=TowerKind.ThornPiercer,card=OfferKind.ThornPiercer,trait=1,tier=1,attack=TowerAttack.Pierce,prefabResource="Towers/Roster/ThornPiercer",price=12,affinityRequired=0,damage=28,interval=1.8f,range=5f,splashRadius=1.15f},
            new TowerFormDefinition{id="snarefang",name="Snarefang",description="Barbed arrows slow their target and help hold the front line.",kind=TowerKind.Snarefang,card=OfferKind.Snarefang,trait=1,tier=2,attack=TowerAttack.Arrow,prefabResource="Towers/Roster/Snarefang",price=24,affinityRequired=10,damage=60,interval=0.75f,range=4.5f,splashRadius=1.5f,slowMultiplier=.6f,slowDuration=1.5f},
            new TowerFormDefinition{id="briar_volley",name="Briar Volley",description="Briars burst around the target, punishing compact packs.",kind=TowerKind.BriarVolley,card=OfferKind.BriarVolley,trait=1,tier=2,attack=TowerAttack.Splash,prefabResource="Towers/Roster/BriarVolley",price=26,affinityRequired=10,damage=22,interval=1.4f,range=4.5f,splashRadius=1.5f},
            new TowerFormDefinition{id="huntmaster",name="Huntmaster",description="A long-range greatbow punches through a column of creatures.",kind=TowerKind.Huntmaster,card=OfferKind.Huntmaster,trait=1,tier=2,attack=TowerAttack.Pierce,prefabResource="Towers/Roster/Huntmaster",price=28,affinityRequired=10,damage=95,interval=2f,range=6f,splashRadius=1.5f},
            new TowerFormDefinition{id="elderfang",name="Elderfang",description="Ancient hunters fire a relentless stream of arrows.",kind=TowerKind.Elderfang,card=OfferKind.Elderfang,trait=1,tier=3,attack=TowerAttack.Arrow,prefabResource="Towers/Roster/Elderfang",price=65,affinityRequired=30,damage=90,interval=0.25f,range=5f,splashRadius=2f},
            new TowerFormDefinition{id="worldthorn",name="Worldthorn",description="Enormous thorns spear a long line of enemies.",kind=TowerKind.Worldthorn,card=OfferKind.Worldthorn,trait=1,tier=3,attack=TowerAttack.Pierce,prefabResource="Towers/Roster/Worldthorn",price=75,affinityRequired=30,damage=420,interval=2.2f,range=7f,splashRadius=2f},
            new TowerFormDefinition{id="runekeeper",name="Runekeeper",description="A focused arcane beam holds one target while it stays in range.",kind=TowerKind.Runekeeper,card=OfferKind.RunekeeperTower,trait=2,tier=1,attack=TowerAttack.Beam,prefabResource="Towers/Roster/Runekeeper",price=10,affinityRequired=0,damage=6,interval=0.25f,range=4f,splashRadius=1.15f},
            new TowerFormDefinition{id="arcane_burst",name="Arcane Burst",description="Low-damage arcane detonations for compact early waves.",kind=TowerKind.ArcaneBurst,card=OfferKind.ArcaneBurst,trait=2,tier=1,attack=TowerAttack.Splash,prefabResource="Towers/Roster/ArcaneBurst",price=12,affinityRequired=0,damage=6,interval=1.8f,range=4f,splashRadius=1.15f},
            new TowerFormDefinition{id="frost_rune",name="Frost Rune",description="A chilling beam slows one creature while dealing steady damage.",kind=TowerKind.FrostRune,card=OfferKind.FrostRune,trait=2,tier=2,attack=TowerAttack.Beam,prefabResource="Towers/Roster/FrostRune",price=24,affinityRequired=10,damage=18,interval=0.25f,range=4.5f,splashRadius=1.5f,slowMultiplier=.6f,slowDuration=1.5f},
            new TowerFormDefinition{id="storm_glyph",name="Storm Glyph",description="Area storms strike the target and nearby creatures.",kind=TowerKind.StormGlyph,card=OfferKind.StormGlyph,trait=2,tier=2,attack=TowerAttack.Splash,prefabResource="Towers/Roster/StormGlyph",price=28,affinityRequired=10,damage=22,interval=1.5f,range=4.5f,splashRadius=1.5f},
            new TowerFormDefinition{id="arcane_lance",name="Arcane Lance",description="A slow arcane projectile pierces a long line of enemies.",kind=TowerKind.ArcaneLance,card=OfferKind.ArcaneLance,trait=2,tier=2,attack=TowerAttack.Pierce,prefabResource="Towers/Roster/ArcaneLance",price=28,affinityRequired=10,damage=100,interval=2.1f,range=6f,splashRadius=1.5f},
            new TowerFormDefinition{id="prism_beam",name="Prism Beam",description="An intensified beam delivers rapid, concentrated damage.",kind=TowerKind.PrismBeam,card=OfferKind.PrismBeam,trait=2,tier=3,attack=TowerAttack.Beam,prefabResource="Towers/Roster/PrismBeam",price=65,affinityRequired=30,damage=50,interval=0.15f,range=5f,splashRadius=2f},
            new TowerFormDefinition{id="cataclysm",name="Cataclysm",description="Slow, wide arcane blasts devastate tightly packed groups.",kind=TowerKind.Cataclysm,card=OfferKind.Cataclysm,trait=2,tier=3,attack=TowerAttack.Splash,prefabResource="Towers/Roster/Cataclysm",price=75,affinityRequired=30,damage=130,interval=2.2f,range=5f,splashRadius=2f},
            new TowerFormDefinition{id="sporeborn",name="Sporeborn",description="Purple spores burst on their target and damage nearby creatures.",kind=TowerKind.Sporeborn,card=OfferKind.SporebornTower,trait=3,tier=1,attack=TowerAttack.Splash,prefabResource="Towers/SporebornTower",price=12,affinityRequired=0,damage=10,interval=1.6f,range=4f,splashRadius=1.1f},
            new TowerFormDefinition{id="spiral_totem",name="Spiral Totem",description="A living Sporeborn tree releases spores over nearby creatures.",kind=TowerKind.SpiralTotem,card=OfferKind.SpiralTotem,trait=3,tier=2,attack=TowerAttack.Splash,prefabResource="Towers/Sporeborn/SpiralTotem",price=16,affinityRequired=10,damage=12,interval=1.8f,range=4.3f,splashRadius=1.3f},
            new TowerFormDefinition{id="spore_mortar",name="Spore Mortar",description="A rooted mortar sends spore bursts into groups of creatures.",kind=TowerKind.SporeMortar,card=OfferKind.SporeMortar,trait=3,tier=3,attack=TowerAttack.Splash,prefabResource="Towers/Sporeborn/SporeMortar",price=18,affinityRequired=20,damage=18,interval=2.1f,range=4.6f,splashRadius=1.5f},
        };
        public TowerProgressionSettings Copy()=>new TowerProgressionSettings{shardsPerLevel=(int[])shardsPerLevel.Clone(),damageByLevel=(float[])damageByLevel.Clone(),forms=forms.Select(f=>f.Copy()).ToArray()};
        public TowerFormDefinition Find(TowerKind kind)=>forms.FirstOrDefault(f=>f.kind==kind);
        public TowerFormDefinition Card(OfferKind card)=>forms.FirstOrDefault(f=>f.card==card);
        public void Validate()
        {
            if(damageByLevel==null||damageByLevel.Length<2||damageByLevel.Length>10||damageByLevel[0]!=1||damageByLevel.Any(v=>!Finite(v)||v<1)||shardsPerLevel==null||shardsPerLevel.Length!=MaxLevel-1||shardsPerLevel.Any(v=>v<1||v>100))throw new ArgumentException("Invalid tower level/shard settings.");
            if(forms==null||forms.Length!=28||forms.Any(f=>f==null)||forms.Select(f=>f.kind).Distinct().Count()!=28||forms.Select(f=>f.card).Distinct().Count()!=28)throw new ArgumentException("Roster requires 28 unique forms/cards.");
            foreach(var f in forms)
                if(f.trait<0||f.trait>=TowerStats.TraitCount||f.tier<1||f.tier>3||f.affinityRequired!=(f.tier==1?0:f.tier==2?10:IsPlayableCard(f.card)?20:30)||string.IsNullOrWhiteSpace(f.id)||string.IsNullOrWhiteSpace(f.name)||string.IsNullOrWhiteSpace(f.prefabResource)||f.price<1||f.damage<0||!Finite(f.interval)||f.interval<=0||!Finite(f.range)||f.range<0||!Finite(f.splashRadius)||f.splashRadius<=0||!Finite(f.slowMultiplier)||f.slowMultiplier<=0||f.slowMultiplier>1||!Finite(f.slowDuration)||f.slowDuration<0)throw new ArgumentException("Invalid tower form: "+f.id);
            foreach(var f in forms.Where(f=>IsPlayableCard(f.card)))
                if(f.evolution)throw new ArgumentException("Shop towers must be standalone builds: "+f.id);

        }
        private static bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
        public static bool IsJusticar(TowerKind kind)=>kind==TowerKind.JusticarWatchtower||kind==TowerKind.SunArbalest||kind==TowerKind.VotiveChapel||kind==TowerKind.SunspireBeacon||kind==TowerKind.SanctuaryOfGrace||(kind>=TowerKind.DawnMortar&&kind<=TowerKind.SolarBastion);
    }
    public sealed partial class BoardSimulation
    {
        public int[] TraitShards { get; private set; }=new int[TowerStats.TraitCount];
        public float[] TowerDamageBonus,TowerSpeedBonus;
        public int[] TowerLevels { get; private set; }
        public int[] TowerShards { get; private set; }
        public int[] Blessings { get; private set; }
        public int[] TraitAffinities { get; private set; }=new int[TowerStats.TraitCount];
        public int[] UnlockedAffinities { get; private set; }=new int[TowerStats.TraitCount];
        public int JusticarAffinity { get; private set; }
        public int UnlockedJusticarAffinity { get; private set; }
        public TowerProgressionSettings Progression=>rules.towerProgression;
        private void InitializeProgression()
        {
            TowerDamageBonus=new float[Heights.Length];TowerSpeedBonus=new float[Heights.Length];TowerLevels=Enumerable.Repeat(1,Heights.Length).ToArray();TowerShards=new int[Heights.Length];Blessings=new int[Heights.Length];RefreshAffinity();
        }
        private void RefreshAffinity()
        {
            Array.Clear(TraitAffinities,0,TraitAffinities.Length);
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
            if(PendingHexPiece>=0)return false;
            int t=(int)offer-(int)OfferKind.JusticarShard;
            if(t>=0&&t<TowerStats.TraitCount)return UnlockedAffinities[t]>=10;
            if(!TowerProgressionSettings.IsPlayableCard(offer))return false;
            var form=Progression.Card(offer);
            return offer==OfferKind.RaiseHex || form!=null&&UnlockedAffinities[form.trait]>=form.affinityRequired;
        }
        public int OfferPrice(OfferKind offer)=>IsShard(offer)?10:OpeningRaisesRemaining>0&&offer==OfferKind.RaiseHex?0:Progression.Card(offer)?.price??(offer==OfferKind.RaiseHex?rules.raisePrice:rules.towerPrice);
        public static bool IsShard(OfferKind offer)=>offer>=OfferKind.JusticarShard&&offer<=OfferKind.SporebornShard;
        public bool CanApplyOffer(int offer,int cell)
        {
            if(offer<0||offer>=Offers.Length||!OfferUsable(Offers[offer])||Sold[offer]||cell<0||cell>=Heights.Length||Gold<OfferPrice(Offers[offer]))return false;
            if(IsShard(Offers[offer]))return true;
            if(OpeningRaisesRemaining>0)return Offers[offer]==OfferKind.RaiseHex&&Mathf.Approximately(Heights[cell],1)&&CanRaise(cell);
            var form=Progression.Card(Offers[offer]);
            if(form==null)return Offers[offer]==OfferKind.RaiseHex?CanRaise(cell):CanBuild(cell);
            if(UnlockedAffinities[form.trait]<form.affinityRequired)return false;
            return CanBuild(cell);
        }
        public int UpgradePrice(int cell)
        {
            return cell>=0&&cell<Towers.Length&&Towers[cell]&&TowerLevels[cell]<int.MaxValue?TowerLevels[cell]:-1;
        }
        public bool Upgrade(int cell,int upgrade=0)
        {
            int cost=UpgradePrice(cell);if(cost<0||PendingHexPiece>=0)return false;
            var form=Progression.Find(TowerKinds[cell]);
            if(form?.upgrades==null||upgrade<0||upgrade>=form.upgrades.Length||TraitShards[form.trait]<cost)return false;
            var choice=form.upgrades[upgrade];if(choice==null)return false;
            float damage=TowerDamageBonus[cell]+choice.damageBonus,speed=TowerSpeedBonus[cell]+choice.attackSpeedBonus;
            if(float.IsNaN(damage)||float.IsInfinity(damage)||float.IsNaN(speed)||float.IsInfinity(speed)||choice.damageBonus<0||choice.attackSpeedBonus<0)return false;
            TraitShards[form.trait]-=cost;TowerLevels[cell]++;
            TowerDamageBonus[cell]=damage;TowerSpeedBonus[cell]=speed;
            cooldown[cell]=0;Emit("tower-upgrade",form.id,0);return true;
        }
        private void ApplyProgression(TowerFormDefinition form,int cell)
        {
            Towers[cell]=true;TowerKinds[cell]=form.kind;TowerLevels[cell]=1;TowerShards[cell]=0;Blessings[cell]=0;
            cooldown[cell]=0;BeamTargets[cell]=0;laserLocks[cell]=null;
            Emit("tower-build",form.id,0);RefreshAffinity();
        }
        private int AttackDamage(int cell)
        {
            var form=Progression.Find(TowerKinds[cell]);
            int damage=form==null?TowerStats.Damage(TowerKinds[cell]):Mathf.RoundToInt(form.damage*(1+TowerDamageBonus[cell]));
            damage+=Blessings[cell];Blessings[cell]=0;return damage;
        }
        private void TickBlessings(float dt)
        {
            for(int source=0;source<Towers.Length;source++)
            {
                if(!Towers[source]||Progression.Find(TowerKinds[source])?.attack!=TowerAttack.Support)continue;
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
