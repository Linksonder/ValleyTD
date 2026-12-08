using System;

namespace ValleyTD.Match
{
    [Serializable] public sealed class KillFeedback
    {
        public int sequence,amount;
        public UnityEngine.Vector3 position;
        public float size=1;
    }
    [Serializable] public sealed class PortalTraveller
    {
        public string monsterId;
        public int hp,maxHp,attacker,spawnRound,killGold,leakDamage;
        public float speed,visualScale,slowRemaining,slowMultiplier;
        public PortalTraveller(){}
        public PortalTraveller(SimMinion m){monsterId=m.monsterId;hp=m.hp;maxHp=m.maxHp;attacker=m.attacker;spawnRound=m.spawnRound;killGold=m.killGold;leakDamage=m.leakDamage;speed=m.speed;visualScale=m.visualScale;slowRemaining=m.slowRemaining;slowMultiplier=m.slowMultiplier;}
    }
    [Serializable] public sealed class SimulationEvent
    {
        public string kind,source,monsterId;
        public int board,round,spawnRound,attacker=-1,amount,count=1,gold,lives,lifeLoss;
        public float time;
    }
}
