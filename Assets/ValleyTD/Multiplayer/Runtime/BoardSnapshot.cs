using System;
using System.Linq;
using UnityEngine;
using ValleyTD.Match;

[Serializable]
public sealed class BoardSnapshot
{
    public const int MaxCreatures=4096;
    public const int MaxShots=128;
    [Serializable] public sealed class Orc { public bool bossReward; public int projectileShieldRadius;public float guardianCooldown=MonsterStats.GuardianInterval,guardianRemaining;public float speedAuraApplied;public int id,shield,packBonus,healPulse; public float sporeShieldRemaining=4; public Vector3 p; public float auraHealRemaining=2; public float visualScale=1; public float yaw,speed,baseSpeed; public int hp,maxHp; public string monsterId;
        public int corruptionStacks;public RuneMark[] runes=Array.Empty<RuneMark>();public int cell,next=-1,attacker=-1,spawnRound,killGold,leakDamage;public float groundRadius=.14f;
    }
    [Serializable] public sealed class Shot { public int id,kind,targetId;public Vector3 from,to;public float duration,age; }
    [Serializable] public sealed class Beam { public int cell,target;public Vector3 from,to; }
    public string matchId;
    public int board, sequence, lives, riverStyle;
    public float[] runeCharges;
    public float[] towerStunRemaining;
    public int[] runePulses;
    public int routeRevision;
    public int[] enemyRoute;
    public int openingRaisesRemaining;
    public string[] minionOffers;
    public int[] minionStock;
    public int hexPlacements;
    public int normalHexesBought;
    public float shopRefreshRemaining=15;
    public int freeRefreshes;
    public int shopRevision;
    public int hexBoxes,giftsGranted,giftsClaimed;
    public int hexBoxesOpened,pendingHexPiece=-1;
    public bool hexBoxPending;
    public int[] hexBoxChoices;
    public InventoryStack[] inventory;
    public MazeSettings mazeSettings;
    public int[] empoweredHexes,giftEmpoweredCells;
    public int pendingGiftChoice=-1,giftsSkipped;
    public int[] storedHexPieces;
    public int equippedHexIndex=-1;
    public int[] traitShards;
    public float[] towerDamageBonus,towerSpeedBonus;
    public TowerUpgradeState[] upgradeStates;
    public ShardUpgradeSelection upgradeSelection;
    public int upgradeRevision;
    public int gold,justicarAffinity,unlockedJusticarAffinity;
    public int[] traitAffinities,unlockedAffinities;
    public int[] towerLevels,towerShards,blessings,offerPrices;
    public bool[] offerUsable;
    public int[] offers;
    public bool[] sold;
    public Shot[] shots;
    public Beam[] beams;
    public ValleyTD.Towers.Behaviors.IlluminatedHex[] illuminatedHexes;
    public float[] heights;
    public bool[] towers;
    public int[] towerKinds;
    public KillFeedback[] killFeedback;
    public Orc[] orcs;
    public bool hasUpgradeSelection;
    public void RestoreEmptyInventorySlots()
    {
        if(!hasUpgradeSelection)upgradeSelection=null;
        // JsonUtility turns uninitialized rune arrays into empty arrays on the wire.
        // They mean no charging tower has ticked yet, so restore zero-filled board state.
        if(heights!=null&&heights.Length>0&&heights.Length<=1024)
        {
            if(runeCharges==null||runeCharges.Length==0)runeCharges=new float[heights.Length];
            if(runePulses==null||runePulses.Length==0)runePulses=new int[heights.Length];
        }
        // JsonUtility serializes inline null class-array entries as default objects.
        // Restore only the exact empty-slot representation, before validation/UI use.
        if(inventory==null)return;
        for(int i=0;i<inventory.Length;i++)
            if(inventory[i]!=null&&inventory[i].count==0&&inventory[i].item==default(OfferKind))
                inventory[i]=null;
    }
    public bool IsValid()=>TryValidate(out _);
    public bool TryValidate(out string reason)
    {
        if(!((enemyRoute==null||enemyRoute.Length<=heights?.Length&&enemyRoute.All(c=>c>=0&&c<heights.Length)))){reason="enemyRoute";return false;}
        if(!((mazeSettings==null||!mazeSettings.enabled||mazeSettings.capacity>=1&&mazeSettings.capacity<=36&&mazeSettings.stackLimit>=1&&mazeSettings.stackLimit<=999&&inventory!=null&&inventory.Length==mazeSettings.capacity&&inventory.All(s=>s==null||s.count>0&&s.count<=mazeSettings.stackLimit&&(s.item==OfferKind.RaiseHex||TowerProgressionSettings.IsPlayableCard(s.item)))&&empoweredHexes!=null&&empoweredHexes.Length==heights?.Length&&empoweredHexes.All(v=>v>=0&&v<=3)&&pendingGiftChoice>=-1&&pendingGiftChoice<3&&giftEmpoweredCells!=null&&giftEmpoweredCells.Length==3&&giftEmpoweredCells.All(v=>v>=0&&v<5)))){reason="mazeSettings";return false;}
        if(!((killFeedback==null||killFeedback.Length<=BoardSimulation.FeedbackCapacity&&killFeedback.All(e=>e!=null&&e.sequence>0&&e.amount>=0&&Finite(e.size)&&e.size>=1&&Finite(e.position.x)&&Finite(e.position.y)&&Finite(e.position.z))))){reason="killFeedback";return false;}
        if(!(!string.IsNullOrEmpty(matchId))){reason="string";return false;}
        if(!(matchId.Length<=64)){reason="matchId";return false;}
        if(!(board>=0)){reason="board";return false;}
        if(!(board<8)){reason="board";return false;}
        if(!(sequence>0)){reason="sequence";return false;}
        if(!((storedHexPieces==null||storedHexPieces.Length<=BoardSimulation.InventoryPieceCapacity&&storedHexPieces.All(v=>v>=0&&v<HexPieces.VariantCount)))){reason="storedHexPieces";return false;}
        if(!(equippedHexIndex>=-1)){reason="equippedHexIndex";return false;}
        if(!((equippedHexIndex<0||storedHexPieces!=null&&equippedHexIndex<storedHexPieces.Length&&pendingHexPiece==storedHexPieces[equippedHexIndex]))){reason="equippedHexIndex";return false;}
        if(!(hexBoxes>=0)){reason="hexBoxes";return false;}
        if(!(giftsGranted>=0)){reason="giftsGranted";return false;}
        if(!(giftsClaimed>=0)){reason="giftsClaimed";return false;}
        if(!(giftsClaimed<=giftsGranted)){reason="giftsClaimed";return false;}
        if(!(openingRaisesRemaining>=0)){reason="openingRaisesRemaining";return false;}
        if(!(openingRaisesRemaining<=5)){reason="openingRaisesRemaining";return false;}
        if(!(hexBoxesOpened>=0)){reason="hexBoxesOpened";return false;}
        if(!(pendingHexPiece>=-1)){reason="pendingHexPiece";return false;}
        if(!(pendingHexPiece<HexPieces.VariantCount)){reason="pendingHexPiece";return false;}
        if(!((!hexBoxPending?pendingHexPiece==-1:hexBoxChoices!=null&&hexBoxChoices.Length==3&&hexBoxChoices.All(v=>v>=0&&v<HexPieces.VariantCount)&&(pendingHexPiece<0||hexBoxChoices.Contains(pendingHexPiece))))){reason="hexBoxPending";return false;}
        if(!((upgradeStates==null||upgradeStates.Length==heights?.Length&&upgradeStates.All(u=>u!=null&&u.applied!=null&&u.applied.All(id=>!string.IsNullOrEmpty(id)&&id.Length<=128)&&Finite(u.resource)&&u.resource>=0&&u.focusAttacks>=0&&u.arcaneAttacks>=0&&u.arcaneFocusTarget>=-1&&Finite(u.arcaneFocusSeconds)&&u.arcaneFocusSeconds>=0&&Finite(u.lastArcaneAttack)&&Finite(u.unstableCharge)&&u.unstableCharge>=0&&u.resonanceStored>=0&&u.resonanceCollected>=0&&u.resonanceSpent>=0&&Finite(u.resonanceOrigin.x)&&Finite(u.resonanceOrigin.y)&&Finite(u.resonanceOrigin.z))))){reason="upgradeStates";return false;}
        if(!((towerStunRemaining==null||towerStunRemaining.Length==heights?.Length&&towerStunRemaining.All(v=>Finite(v)&&v>=0&&v<=1)))){reason="towerStunRemaining";return false;}
        if(!(upgradeRevision>=0)){reason="upgradeRevision";return false;}
        if(!((upgradeSelection==null||upgradeSelection.cell>=0&&upgradeSelection.cell<heights?.Length&&towers!=null&&upgradeSelection.cell<towers.Length&&towers[upgradeSelection.cell]&&ShardUpgradeRules.ActiveTrait(upgradeSelection.trait)&&upgradeSelection.revision>0&&upgradeSelection.revision<=upgradeRevision&&upgradeSelection.choices!=null&&upgradeSelection.choices.Length==3&&upgradeSelection.choices.All(id=>!string.IsNullOrEmpty(id)&&id.Length<=128)&&upgradeSelection.choices.Distinct().Count()==3))){reason="upgradeSelection";return false;}
        if(!(traitShards!=null)){reason="traitShards";return false;}
        if(!(traitShards.Length==TowerStats.TraitCount)){reason="traitShards";return false;}
        if(!(traitShards.All(v=>v>=0))){reason="traitShards";return false;}
        if(!(towerDamageBonus!=null)){reason="towerDamageBonus";return false;}
        if(!(towerDamageBonus.Length==heights?.Length)){reason="towerDamageBonus";return false;}
        if(!(towerDamageBonus.All(v=>Finite(v)&&v>=0))){reason="towerDamageBonus";return false;}
        if(!(towerSpeedBonus!=null)){reason="towerSpeedBonus";return false;}
        if(!(towerSpeedBonus.Length==heights?.Length)){reason="towerSpeedBonus";return false;}
        if(!(towerSpeedBonus.All(v=>Finite(v)&&v>=0))){reason="towerSpeedBonus";return false;}
        if(!(minionOffers!=null)){reason="minionOffers";return false;}
        if(!(minionStock!=null)){reason="minionStock";return false;}
        if(!(minionOffers.Length<=5)){reason="minionOffers";return false;}
        if(!(minionStock.Length==minionOffers.Length)){reason="minionStock";return false;}
        if(!(minionOffers.All(id=>!string.IsNullOrEmpty(id)&&id.Length<=64))){reason="minionOffers";return false;}
        if(!(minionStock.All(n=>n>=0&&n<=5))){reason="minionStock";return false;}
        if(!(hexPlacements>=0)){reason="hexPlacements";return false;}
        if(!(Finite(shopRefreshRemaining))){reason="Finite";return false;}
        if(!(shopRefreshRemaining>=0)){reason="shopRefreshRemaining";return false;}
        if(!(shopRefreshRemaining<=BoardSimulation.ShopRefreshInterval)){reason="shopRefreshRemaining";return false;}
        if(!(shopRevision>=0)){reason="shopRevision";return false;}
        if(!(normalHexesBought>=0)){reason="normalHexesBought";return false;}
        if(!(lives>=0)){reason="lives";return false;}
        if(!(lives<=100000)){reason="lives";return false;}
        if(!(riverStyle>=0)){reason="riverStyle";return false;}
        if(!(riverStyle<=1)){reason="riverStyle";return false;}
        if(!((runeCharges==null||runeCharges.Length==heights?.Length&&runeCharges.All(v=>Finite(v)&&v>=0&&v<=1)))){reason="runeCharges";return false;}
        if(!((runePulses==null||runePulses.Length==heights?.Length&&runePulses.All(v=>v>=0)))){reason="runePulses";return false;}
        if(!(heights!=null)){reason="heights";return false;}
        if(!(heights.Length>0)){reason="heights";return false;}
        if(!(heights.Length<=1024)){reason="heights";return false;}
        if(!(towers!=null)){reason="towers";return false;}
        if(!(towers.Length==heights.Length)){reason="towers";return false;}
        if(!(towerKinds!=null)){reason="towerKinds";return false;}
        if(!(towerKinds.Length==heights.Length)){reason="towerKinds";return false;}
        if(!(towerKinds.All(k=>k>=0&&k<TowerStats.KindCount))){reason="towerKinds";return false;}
        if(!(towerLevels!=null)){reason="towerLevels";return false;}
        if(!(towerLevels.Length==heights.Length)){reason="towerLevels";return false;}
        if(!(towerLevels.All(v=>v>=1))){reason="towerLevels";return false;}
        if(!(towerShards!=null)){reason="towerShards";return false;}
        if(!(towerShards.Length==heights.Length)){reason="towerShards";return false;}
        if(!(towerShards.All(v=>v>=0&&v<=100))){reason="towerShards";return false;}
        if(!(blessings!=null)){reason="blessings";return false;}
        if(!(blessings.Length==heights.Length)){reason="blessings";return false;}
        if(!(blessings.All(v=>v>=0))){reason="blessings";return false;}
        if(!(offers!=null)){reason="offers";return false;}
        if(!(offers.Length==TowerStats.OfferCount)){reason="offers";return false;}
        if(!(offers.All(o=>o>=0&&o<TowerStats.CardCount))){reason="offers";return false;}
        if(!(offerPrices!=null)){reason="offerPrices";return false;}
        if(!(offerPrices.Length==TowerStats.OfferCount)){reason="offerPrices";return false;}
        if(!(offerPrices.Select((v,i)=>v>=1||(v==0&&openingRaisesRemaining>0&&offers[i]==(int)OfferKind.RaiseHex)).All(v=>v))){reason="offerPrices";return false;}
        if(!(offerUsable!=null)){reason="offerUsable";return false;}
        if(!(offerUsable.Length==TowerStats.OfferCount)){reason="offerUsable";return false;}
        if(!((traitAffinities==null||(traitAffinities.Length==TowerStats.TraitCount&&traitAffinities.All(v=>v>=0))))){reason="traitAffinities";return false;}
        if(!((unlockedAffinities==null||(unlockedAffinities.Length==TowerStats.TraitCount&&unlockedAffinities.All(v=>v>=0))))){reason="unlockedAffinities";return false;}
        if(!(justicarAffinity>=0)){reason="justicarAffinity";return false;}
        if(!(unlockedJusticarAffinity>=justicarAffinity)){reason="unlockedJusticarAffinity";return false;}
        if(!((shots==null||(shots.Length<=MaxShots&&shots.All(s=>s!=null&&s.id>0&&s.kind>=0&&s.kind<TowerStats.KindCount&&
                Finite(s.age)&&s.age>=0f&&Finite(s.duration)&&s.duration>=0f&&
                Finite(s.from.x)&&Finite(s.from.y)&&Finite(s.from.z)&&Finite(s.to.x)&&Finite(s.to.y)&&Finite(s.to.z)))))){reason="shots";return false;}
        if(!(beams!=null)){reason="beams";return false;}
        if(!(beams.Length<=heights.Length)){reason="beams";return false;}
        if(!(beams.All(b=>b!=null&&b.cell>=0&&b.cell<heights.Length&&towers[b.cell]&&(towerKinds[b.cell]==(int)TowerKind.Runekeeper||towerKinds[b.cell]==(int)TowerKind.FrostRune||towerKinds[b.cell]==(int)TowerKind.PrismBeam)&&b.target>0&&Finite(b.from.x)&&Finite(b.from.y)&&Finite(b.from.z)&&Finite(b.to.x)&&Finite(b.to.y)&&Finite(b.to.z)))){reason="beams";return false;}
        if(!((illuminatedHexes==null||(illuminatedHexes.Length<=heights.Length&&illuminatedHexes.All(h=>h!=null&&h.cell>=0&&h.cell<heights.Length&&h.sourceCell>=0&&h.sourceCell<towers.Length&&towers[h.sourceCell]&&towerKinds[h.sourceCell]==(int)TowerKind.SunspireBeacon&&h.damage>=0&&Finite(h.remaining)&&h.remaining>0)&&illuminatedHexes.Select(h=>h.cell).Distinct().Count()==illuminatedHexes.Length)))){reason="illuminatedHexes";return false;}
        if(!(heights.All(h=>!float.IsNaN(h)&&!float.IsInfinity(h)&&h>=.05f&&h<=1000f))){reason="heights";return false;}
        if(!(orcs!=null)){reason="orcs";return false;}
        if(!(orcs.Length<=MaxCreatures)){reason="orcs";return false;}
        if(!(orcs.All(o=>o!=null && o.hp>0 && o.maxHp>=o.hp && Finite(o.visualScale)&&o.visualScale>=1&&o.visualScale<=100&&Finite(o.speed)&&o.speed>0 && !string.IsNullOrEmpty(o.monsterId)&&o.monsterId.Length<=64 &&
                Finite(o.yaw)&&Finite(o.p.x)&&Finite(o.p.y)&&Finite(o.p.z)&&o.p.sqrMagnitude<100000000f))){reason="orcs";return false;}
        if(!(orcs.Select(o=>o.id).Distinct().Count()==orcs.Length)){reason="orcs";return false;}
        reason=null;return true;
    }
    private static bool Finite(float n)=>!float.IsNaN(n)&&!float.IsInfinity(n);
}


