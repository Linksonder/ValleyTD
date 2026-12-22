using System.Collections.Generic;

namespace ValleyTD.Match
{
    public sealed partial class ShardUpgradeRules
    {
        static int Price(UpgradeTier tier) => tier switch
        {
            UpgradeTier.Basic => 5,
            UpgradeTier.Advanced => 8,
            UpgradeTier.Special => 12,
            UpgradeTier.Mastery => 18,
            _ => throw new System.ArgumentOutOfRangeException(nameof(tier))
        };

        // Card IDs are part of saved shop state and the wire format. 86 is Rune Weaver.
        public static ShardUpgradeDefinition[] Defaults()
        {
            var list=new List<ShardUpgradeDefinition>();
            void Add(int cardId,string id,string name,string text,int trait,UpgradeTier tier,TowerCapability caps,bool live,params UpgradeModifier[] mods)
            {
                string folder=trait==0?"Justicars":trait==1?"Wildfang":trait==2?"Runekeepers":trait==3?"Sporeborn":"Scraplings";
                list.Add(new ShardUpgradeDefinition{cardId=cardId,goldCost=Price(tier),id=id,name=name,description=text,iconResource=folder+"/"+folder.ToLowerInvariant()+"_"+id,shardTraits=new[]{trait},tier=tier,required=caps,functional=live,maxStacks=1,modifiers=mods});
            }
            UpgradeModifier M(UpgradeStat stat,float value)=>new UpgradeModifier{stat=stat,value=value};
            var A=TowerCapability.Attack;var R=TowerCapability.Resource;var E=TowerCapability.Effect;var P=TowerCapability.DamageOverTime;
            var B=UpgradeTier.Basic;var V=UpgradeTier.Advanced;var S=UpgradeTier.Special;var L=UpgradeTier.Mastery;
            Add(41,"holy_weapon","Holy Weapon","Adds 20% of base damage as light damage.",0,B,TowerCapability.BaseDamage,true,M(UpgradeStat.FlatLight,.2f));
            Add(42,"blessing","Blessing","+10% damage and attack speed.",0,B,A,true,M(UpgradeStat.Damage,.1f),M(UpgradeStat.AttackSpeed,.1f));
            Add(43,"inspiration","Inspiration","Adjacent towers gain +10% attack speed.",0,B,TowerCapability.None,true,M(UpgradeStat.AuraSpeed,.1f));
            Add(44,"divine_reach","Divine Reach","+1 attack range.",0,V,A,true,M(UpgradeStat.Range,1));
            Add(45,"holy_mark","Holy Mark","Marks enemies for 3 seconds. Tower hits deal 10% more damage to marked enemies.",0,B,TowerCapability.Hit,true,M(UpgradeStat.Mark,.1f));list[list.Count-1].duration=3;list[list.Count-1].grants=TowerCapability.Effect;
            Add(46,"greater_blessing","Greater Blessing","Adjacent towers gain +10% damage and attack speed.",0,V,TowerCapability.None,true,M(UpgradeStat.AuraSpeed,.1f),M(UpgradeStat.AuraDamage,.1f));list[list.Count-1].grants=TowerCapability.Aura;
            Add(47,"radiant_reach","Radiant Reach","+1 aura radius.",0,V,TowerCapability.Aura,true,M(UpgradeStat.AuraRadius,1));
            Add(48,"sanctuary","Sanctuary","Incoming buffs are 25% stronger.",0,V,A,true,M(UpgradeStat.IncomingBuff,.25f));
            Add(49,"judgment","Judgment","Marked enemies take 10% more damage from this tower.",0,V,TowerCapability.BaseDamage,true,M(UpgradeStat.MarkedDamage,.1f));
            Add(50,"divine_socket","Divine Socket","Adds one upgrade slot; consumes no slot.",0,S,TowerCapability.None,true,M(UpgradeStat.Slots,1));list[list.Count-1].slotConsumption=0;
            Add(51,"ascension","Ascension","Adds two upgrade slots; consumes no slot.",0,L,TowerCapability.None,true,M(UpgradeStat.Slots,2));list[list.Count-1].slotConsumption=0;
            Add(52,"frenzy","Frenzy","+20% attack speed.",1,B,A,true,M(UpgradeStat.AttackSpeed,.2f));
            Add(53,"predator","Predator","+20 percentage points critical chance.",1,B,TowerCapability.BaseDamage,true,M(UpgradeStat.CriticalChance,.2f));
            Add(54,"savage_strike","Savage Strike","+75 percentage points critical damage and +5 percentage points critical chance.",1,B,TowerCapability.BaseDamage,true,M(UpgradeStat.CriticalDamage,.75f),M(UpgradeStat.CriticalChance,.05f));
            Add(55,"double_strike","Double Strike","20% chance to attack twice.",1,B,TowerCapability.Repeating,true,M(UpgradeStat.DoubleCast,.2f));
            Add(56,"bloodlust","Bloodlust","Kills grant +40% attack speed for 4 seconds.",1,B,A,true,M(UpgradeStat.KillSpeed,.4f));list[list.Count-1].duration=4;
            Add(57,"momentum","Momentum","Each attack grants 5% attack speed, up to 40%. Resets after 3 seconds without attacking.",1,V,TowerCapability.Repeating,true,M(UpgradeStat.Momentum,.05f));list[list.Count-1].maximum=.4f;
            Add(58,"multishot","Multishot","Fire one additional projectile. Target selection pending.",1,V,TowerCapability.Projectile,false,M(UpgradeStat.DoubleCast,1));
            Add(59,"killing_spree","Killing Spree","Kills temporarily grant +20 percentage points critical chance. Duration pending.",1,V,A,false,M(UpgradeStat.CriticalChance,.2f));
            Add(60,"ricochet","Ricochet","Projectiles bounce to one additional enemy. Bounce range/damage pending.",1,V,TowerCapability.Projectile,false,M(UpgradeStat.DoubleCast,1));
            Add(61,"executioner","Executioner","Execute enemies at 10% health or less (5% for bosses).",1,V,TowerCapability.BaseDamage,true,M(UpgradeStat.Execute,.1f));
            Add(62,"relentless","Relentless","Critical hits have a 25% chance to trigger another attack.",1,S,A,false,M(UpgradeStat.DoubleCast,.25f));
            Add(63,"unleashed","Unleashed","Critical hits stack attack speed until combat ends. Stack size/cap pending.",1,L,A,false,M(UpgradeStat.AttackSpeed,0));
            Add(64,"toxic_weapon","Toxic Weapon","Adds 10% of hit damage as poison per second for 4 seconds, on top of innate poison.",3,B,TowerCapability.DamagingDebuff,true,M(UpgradeStat.PoisonDamage,.1f));list[list.Count-1].duration=4;list[list.Count-1].grants=E|P|TowerCapability.Periodic|TowerCapability.Poison;
            Add(65,"rapid_growth","Rapid Growth","+35% resource recovery.",3,B,R,true,M(UpgradeStat.ResourceRecovery,.35f));
            Add(66,"persistence","Persistence","+30% debuff and damage-over-time duration.",3,B,E,true,M(UpgradeStat.EffectDuration,.3f));
            Add(67,"contagion","Contagion","On death, poison spreads to a nearby enemy with its full duration.",3,B,TowerCapability.Poison,true,M(UpgradeStat.FocusFire,0));
            Add(68,"potency","Potency","+40% damage over time.",3,V,P,true,M(UpgradeStat.DotDamage,.4f));
            Add(69,"accelerated_decay","Accelerated Decay","Damage-over-time effects tick 35% faster.",3,V,P,true,M(UpgradeStat.TickRate,.35f));
            Add(70,"proliferation","Proliferation","Poison spreads to two additional targets on death.",3,V,TowerCapability.Poison,true,M(UpgradeStat.FocusFire,0));list[list.Count-1].spreadTargets=2;
            Add(71,"recycling","Recycling","Killing affected enemies restores resource. Restore amount pending.",3,V,R|P,false,M(UpgradeStat.ResourceRecovery,0));
            Add(72,"infestation","Infestation","Poison stacks up to three times.",3,S,P,false,M(UpgradeStat.PoisonDamage,0));
            Add(73,"epidemic","Epidemic","Dying enemies spread this tower's damage-over-time effects. Radius/target cap pending.",3,L,P,false,M(UpgradeStat.DotDamage,0));
            Add(74,"heavy_weapon","Heavy Weapon","+25% attack damage.",4,B,TowerCapability.BaseDamage,true,M(UpgradeStat.Damage,.25f));
            Add(75,"expansion","Expansion","+30% blast radius.",4,B,TowerCapability.Area,true,M(UpgradeStat.AreaRadius,.3f));
            Add(76,"overcapacity","Overcapacity","+40% resource capacity.",4,B,R,true,M(UpgradeStat.ResourceCapacity,.4f));
            Add(77,"opening_shot","Opening Shot","First hit against each enemy deals 75% bonus damage.",4,B,TowerCapability.Hit,true,M(UpgradeStat.OpeningShot,.75f));
            Add(78,"incendiary_rounds","Incendiary Rounds","Burns for 15% of hit damage per second for 3 seconds.",4,B,TowerCapability.DamagingDebuff,true,M(UpgradeStat.BurnDamage,.15f));list[list.Count-1].grants=E|P|TowerCapability.Periodic;
            Add(79,"heavy_caliber","Heavy Caliber","+80% damage, -20% attack speed.",4,V,TowerCapability.BaseDamage,true,M(UpgradeStat.Damage,.8f),M(UpgradeStat.AttackSpeed,-.2f));
            Add(80,"efficiency","Efficiency","25% less heat per shot or a 25% chance to conserve a seed.",4,V,R,true,M(UpgradeStat.ResourceEfficiency,.25f));
            Add(81,"collateral_damage","Collateral Damage","+30% damage to secondary AOE targets.",4,V,TowerCapability.Area,false,M(UpgradeStat.Damage,.3f));
            Add(82,"piercing_rounds","Piercing Rounds","Projectiles penetrate additional enemies. Count/width pending.",4,V,TowerCapability.Projectile,false,M(UpgradeStat.DoubleCast,0));
            Add(83,"overdrive","Overdrive","Up to +50% damage as heat rises or seeds run low.",4,V,R,true,M(UpgradeStat.HighHeatDamage,.5f));
            Add(84,"chain_reaction","Chain Reaction","Kills explode. Explosion damage/radius pending.",4,S,A,false,M(UpgradeStat.AreaRadius,0));
            Add(85,"meltdown","Meltdown","Overheating releases an AOE attack. Damage/radius pending.",4,L,TowerCapability.Heat,false,M(UpgradeStat.Damage,0));
            Add(87,"arcane_infusion","Arcane Infusion","Adds 20% of base damage as magic damage per attack.",2,B,TowerCapability.BaseDamage,true,M(UpgradeStat.ArcaneInfusion,.2f));
            Add(88,"spell_echo","Spell Echo","Every fourth attack repeats for free. Echoes cannot trigger another Echo.",2,V,A,true,M(UpgradeStat.SpellEcho,4));
            Add(89,"arcane_focus","Arcane Focus","Gain 10% damage per consecutive second attacking the same target, up to 50%.",2,V,TowerCapability.BaseDamage,true,M(UpgradeStat.ArcaneFocus,.1f));list[list.Count-1].maximum=.5f;
            Add(90,"runic_inscription","Runic Inscription","Hits apply a Rune. Later non-magic hits consume one for 15 magic damage. Maximum 3 stacks.",2,B,A,true,M(UpgradeStat.RunicInscription,15));
            Add(91,"unstable_energy","Unstable Energy","Every 5 seconds, the next attack adds 150% of its damage as magic damage.",2,S,TowerCapability.BaseDamage,true,M(UpgradeStat.UnstableEnergy,1.5f));list[list.Count-1].duration=5;
            Add(92,"arcane_corruption","Arcane Corruption","Damage adds a 3-second stack dealing 2 magic damage per second. Maximum 10 per tower per enemy. Corruption cannot trigger itself.",2,S,TowerCapability.BaseDamage,true,M(UpgradeStat.ArcaneCorruption,2));list[list.Count-1].duration=3;list[list.Count-1].maximum=10;
            Add(93,"spell_resonance","Spell Resonance","Kills on runed enemies store one Rune, up to 5. The next attack adds 30 magic damage per Rune.",2,L,A,true,M(UpgradeStat.SpellResonance,30));list[list.Count-1].maximum=5;
            return list.ToArray();
        }
    }
}
