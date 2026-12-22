using System;

namespace ValleyTD.Match
{
    [Serializable] public sealed class KillFeedback
    {
        public int sequence,amount;
        public bool bossReward;
        public UnityEngine.Vector3 position;
        public float size=1;
        public int blastRadius;
    }
    [Serializable] public sealed class PortalTraveller
    {
        public int shield;
        public bool bossReward;
        public float guardianCooldown=MonsterStats.GuardianInterval,guardianRemaining;
        public float sporeShieldRemaining=4;
        public string monsterId;
        public int hp,maxHp,attacker,spawnRound,killGold,leakDamage;
        public float speed,visualScale,slowRemaining,slowMultiplier;
        public bool HasValidAbilityTimers()=>!float.IsNaN(sporeShieldRemaining)&&!float.IsInfinity(sporeShieldRemaining)&&sporeShieldRemaining>=0&&sporeShieldRemaining<=4&&
            !float.IsNaN(guardianCooldown)&&!float.IsInfinity(guardianCooldown)&&guardianCooldown>=0&&guardianCooldown<=MonsterStats.GuardianInterval&&
            !float.IsNaN(guardianRemaining)&&!float.IsInfinity(guardianRemaining)&&guardianRemaining>=0&&guardianRemaining<=MonsterStats.GuardianDuration;
        public PortalTraveller(){}
        public PortalTraveller(SimMinion m){bossReward=m.bossReward;guardianCooldown=m.guardianCooldown;guardianRemaining=m.guardianRemaining;shield=m.shield;sporeShieldRemaining=m.sporeShieldRemaining;monsterId=m.monsterId;hp=m.hp;maxHp=m.maxHp;attacker=m.attacker;spawnRound=m.spawnRound;killGold=m.killGold;leakDamage=m.leakDamage;speed=m.speed;visualScale=m.visualScale;slowRemaining=m.slowRemaining;slowMultiplier=m.slowMultiplier;}
    }
    [Serializable] public sealed class SimulationEvent
    {
        public string kind,source,monsterId;
        public int board,round,spawnRound,attacker=-1,amount,count=1,gold,lives,lifeLoss;
        public float time;
    }
}
