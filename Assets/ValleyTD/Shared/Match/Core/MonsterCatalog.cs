using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Linq;

namespace ValleyTD.Match
{
    public enum CreatureFamily { Monster, Animal }
    public enum SummonRole { Normal, Fast, Money, Tank, Boss }
    [Serializable]
    public sealed class MonsterStats
    {
        public const float GuardianInterval = 8f;
        public const float GuardianDuration = 2f;
        public int health = 50;
        public int physicalArmor,magicResistance;
        public int auraHealAmount;
        public int projectileShieldRadius;
        public float speedAuraBonus;
        public int speedAuraRadius=2;
        public int sporeShieldAmount,sporeShieldRadius=2;
        public int deathStunRadius;
        public int auraHealRadius=2;
        public bool healsFromSporeborn,packWolf;
        public float speed = .9f;
        public float groundRadius = .10f;
        public int killGold = 1;
        public int leakDamage = 1;
        public float healthGrowthPerWave = .15f;
        public float speedGrowthPerWave = .15f;
        // Flat defenses may absorb at most 90% of a positive hit, rounded up.
        public static int ReduceDamage(int damage,int defense)=>damage<=0?0:Math.Max(damage/10+(damage%10>0?1:0),damage-Math.Max(0,defense));
        public MonsterStats Copy() => (MonsterStats)MemberwiseClone();
    }

    [Serializable]
    public sealed class SoloMonsterOffer
    {
        public bool enabled;
        public int price;
        public int totalKillGold;
        public SoloMonsterOffer Copy() => (SoloMonsterOffer)MemberwiseClone();
    }

    [Serializable]
    public sealed class MultiplayerMonsterOffer
    {
        public bool enabled;
        public int price = 3;
        public int incomeGain=1;
        public int tier=1,unlockWave=1;
        public SummonRole role;
        public bool useAttackStats;
        public int attackHealth,attackLeakDamage=1,attackKillGold=1;
        public float attackSpeed;
        public MultiplayerMonsterOffer Copy() => (MultiplayerMonsterOffer)MemberwiseClone();
    }

    /// <summary>Serializable data only; no prefab, scene or array-index identity.</summary>
    [Serializable]
    public sealed class MonsterDefinition
    {
        public string id = "orc";
        public string displayName = "Orc";
        public CreatureFamily family;
        public int shopTrait=-1,shopAffinityRequired;
        public string role="Balanced",description="";
        public MonsterStats stats = new MonsterStats();
        public SoloMonsterOffer solo = new SoloMonsterOffer();
        public MultiplayerMonsterOffer multiplayer = new MultiplayerMonsterOffer();
        public MonsterWaveProfile wave = new MonsterWaveProfile();

        public IEnumerable<string> ValidationErrors()
        {
            if(shopTrait< -1||shopTrait>=TowerStats.TraitCount||shopAffinityRequired<0)yield return "Invalid shop affinity requirement.";
            if (string.IsNullOrEmpty(id) || id.Length>64 || !Regex.IsMatch(id, "\\A[a-z][a-z0-9_-]*\\z"))
                yield return "ID must start with a lowercase letter and contain only a-z, 0-9, _ or -.";
            if (string.IsNullOrWhiteSpace(displayName)) yield return "Display name is required.";
            if (stats == null) yield return "Stats are required.";
            else
            {
                if (stats.health < 1) yield return "Health must be positive.";
                if(stats.projectileShieldRadius<0)yield return "Invalid projectile shield radius.";
                if(!Finite(stats.speedAuraBonus)||stats.speedAuraBonus<0||stats.speedAuraRadius<1)yield return "Invalid movement aura.";
                if(stats.sporeShieldAmount<0||stats.sporeShieldRadius<1)yield return "Invalid spore shield.";
                if(stats.deathStunRadius<0)yield return "Invalid death stun radius.";
                if(stats.auraHealAmount<0||!Finite(stats.auraHealRadius)||stats.auraHealRadius<=0)yield return "Invalid healing aura.";
                if (stats.magicResistance < 0) yield return "Magic resistance must be nonnegative.";
                if (stats.physicalArmor < 0) yield return "Physical armor must be nonnegative.";
                if (!Finite(stats.speed) || stats.speed <= 0) yield return "Speed must be finite and positive.";
                if (!Finite(stats.groundRadius) || stats.groundRadius < .05f || stats.groundRadius > .3f) yield return "Ground radius must be between 0.05 and 0.3.";
                if (stats.killGold < 0 || stats.leakDamage < 0) yield return "Kill gold and leak damage must be nonnegative.";
                if (!Finite(stats.healthGrowthPerWave) || stats.healthGrowthPerWave < 0 ||
                    !Finite(stats.speedGrowthPerWave) || stats.speedGrowthPerWave < 0)
                    yield return "Growth must be finite and nonnegative.";
            }
            if (solo == null) yield return "Solo offer configuration is required.";
            else if (solo.price < 0 || solo.totalKillGold < 0 || (solo.enabled && solo.price == 0))
                yield return "Solo price/reward must be nonnegative; enabled offers require a positive price.";
            if (multiplayer == null) yield return "Multiplayer offer configuration is required.";
            else if (multiplayer.price < 0 || multiplayer.incomeGain < 0 || (multiplayer.enabled && multiplayer.price == 0))
                yield return "Multiplayer price/income must be nonnegative; enabled offers require a positive price.";
            if(multiplayer!=null&&(multiplayer.tier<1||multiplayer.tier>5||multiplayer.unlockWave<1||!Enum.IsDefined(typeof(SummonRole),multiplayer.role)))yield return "Invalid summon tier, role or unlock wave.";
            if(multiplayer!=null&&multiplayer.useAttackStats&&(multiplayer.attackHealth<1||!Finite(multiplayer.attackSpeed)||multiplayer.attackSpeed<=0||multiplayer.attackLeakDamage<0||multiplayer.attackKillGold<0))yield return "Invalid multiplayer attack profile.";
            if(wave==null||wave.threatCost<1||wave.threatCost>1000000||wave.unlockWave<1||wave.weight<1||wave.weight>10000)
                yield return "Wave profile requires positive cost, unlock wave and weight (weight <= 10000).";
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        public MonsterDefinition Copy()
        {
            return new MonsterDefinition { id = id, displayName = displayName, family=family,shopTrait=shopTrait,shopAffinityRequired=shopAffinityRequired,role=role,description=description,stats = stats?.Copy(),
                solo = solo?.Copy(), multiplayer = multiplayer?.Copy(),wave=wave?.Copy() };
        }
    }

    /// <summary>A validated match-local snapshot. Neither source edits nor returned values mutate it.</summary>
    public sealed class MonsterCatalog
    {
        private readonly Dictionary<string, MonsterDefinition> definitions = new Dictionary<string, MonsterDefinition>(StringComparer.Ordinal);
        public int Count => definitions.Count;
        public string[] Ids => definitions.Keys.OrderBy(id => id, StringComparer.Ordinal).ToArray();

        public MonsterCatalog(IEnumerable<MonsterDefinition> source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            foreach (var definition in source)
            {
                if (definition == null) throw new ArgumentException("Null monster definition.", nameof(source));
                var errors = new List<string>(definition.ValidationErrors());
                if (errors.Count > 0) throw new ArgumentException($"Monster '{definition.id}': {string.Join("; ", errors)}", nameof(source));
                if (definitions.ContainsKey(definition.id)) throw new ArgumentException($"Duplicate monster ID '{definition.id}'.", nameof(source));
                definitions.Add(definition.id, definition.Copy());
            }
            if (definitions.Count == 0) throw new ArgumentException("Catalog must contain at least one monster.", nameof(source));
        }

        public bool TryGet(string id, out MonsterDefinition definition)
        {
            if (id != null && definitions.TryGetValue(id, out var found)) { definition = found.Copy(); return true; }
            definition = null; return false;
        }
    }
}
