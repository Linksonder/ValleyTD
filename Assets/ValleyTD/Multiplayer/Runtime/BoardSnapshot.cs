using System;
using System.Linq;
using UnityEngine;
using ValleyTD.Match;

[Serializable]
public sealed class BoardSnapshot
{
    public const int MaxCreatures=4096;
    public const int MaxShots=128;
    [Serializable] public sealed class Orc { public int id; public Vector3 p; public float visualScale=1; public float yaw,speed; public int hp,maxHp; public string monsterId;
        public int corruptionStacks;public RuneMark[] runes=Array.Empty<RuneMark>();public int cell,next=-1,attacker=-1,spawnRound,killGold,leakDamage;public float groundRadius=.14f;
    }
    [Serializable] public sealed class Shot { public int id,kind,targetId;public Vector3 from,to;public float duration,age; }
    [Serializable] public sealed class Beam { public int cell,target;public Vector3 from,to; }
    public string matchId;
    public int board, sequence, lives, riverStyle;
    public float[] runeCharges;
    public int[] runePulses;
    public int routeRevision;
    public int[] enemyRoute;
    public int openingRaisesRemaining;
    public string[] minionOffers;
    public int[] minionStock;
    public int hexPlacements;
    public int normalHexesBought;
    public float shopRefreshRemaining=15;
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
    public void RestoreEmptyInventorySlots()
    {
        // JsonUtility serializes inline null class-array entries as default objects.
        // Restore only the exact empty-slot representation, before validation/UI use.
        if(inventory==null)return;
        for(int i=0;i<inventory.Length;i++)
            if(inventory[i]!=null&&inventory[i].count==0&&inventory[i].item==default(OfferKind))
                inventory[i]=null;
    }
    public bool IsValid()
    {
        return (enemyRoute==null||enemyRoute.Length<=heights?.Length&&enemyRoute.All(c=>c>=0&&c<heights.Length))&&(mazeSettings==null||!mazeSettings.enabled||mazeSettings.capacity>=1&&mazeSettings.capacity<=36&&mazeSettings.stackLimit>=1&&mazeSettings.stackLimit<=999&&inventory!=null&&inventory.Length==mazeSettings.capacity&&inventory.All(s=>s==null||s.count>0&&s.count<=mazeSettings.stackLimit&&(s.item==OfferKind.RaiseHex||TowerProgressionSettings.IsPlayableCard(s.item)))&&empoweredHexes!=null&&empoweredHexes.Length==heights?.Length&&empoweredHexes.All(v=>v>=0&&v<=3)&&pendingGiftChoice>=-1&&pendingGiftChoice<3&&giftEmpoweredCells!=null&&giftEmpoweredCells.Length==3&&giftEmpoweredCells.All(v=>v>=0&&v<5))&&(killFeedback==null||killFeedback.Length<=BoardSimulation.FeedbackCapacity&&killFeedback.All(e=>e!=null&&e.sequence>0&&e.amount>=0&&Finite(e.size)&&e.size>=1&&Finite(e.position.x)&&Finite(e.position.y)&&Finite(e.position.z)))&&!string.IsNullOrEmpty(matchId) && matchId.Length<=64 && board>=0 && board<8 && sequence>0 &&
            (storedHexPieces==null||storedHexPieces.Length<=BoardSimulation.InventoryPieceCapacity&&storedHexPieces.All(v=>v>=0&&v<HexPieces.VariantCount))&&equippedHexIndex>=-1&&(equippedHexIndex<0||storedHexPieces!=null&&equippedHexIndex<storedHexPieces.Length&&pendingHexPiece==storedHexPieces[equippedHexIndex])&&hexBoxes>=0&&giftsGranted>=0&&giftsClaimed>=0&&giftsClaimed<=giftsGranted&&openingRaisesRemaining>=0&&openingRaisesRemaining<=5&&hexBoxesOpened>=0&&pendingHexPiece>=-1&&pendingHexPiece<HexPieces.VariantCount&&(!hexBoxPending?pendingHexPiece==-1:hexBoxChoices!=null&&hexBoxChoices.Length==3&&hexBoxChoices.All(v=>v>=0&&v<HexPieces.VariantCount)&&(pendingHexPiece<0||hexBoxChoices.Contains(pendingHexPiece)))&&
            (upgradeStates==null||upgradeStates.Length==heights?.Length&&upgradeStates.All(u=>u!=null&&u.applied!=null&&u.applied.All(id=>!string.IsNullOrEmpty(id)&&id.Length<=128)&&Finite(u.resource)&&u.resource>=0&&u.focusAttacks>=0&&u.arcaneAttacks>=0&&u.arcaneFocusTarget>=-1&&Finite(u.arcaneFocusSeconds)&&u.arcaneFocusSeconds>=0&&Finite(u.lastArcaneAttack)&&Finite(u.unstableCharge)&&u.unstableCharge>=0&&u.resonanceStored>=0&&u.resonanceCollected>=0&&u.resonanceSpent>=0&&Finite(u.resonanceOrigin.x)&&Finite(u.resonanceOrigin.y)&&Finite(u.resonanceOrigin.z)))&&
            upgradeRevision>=0&&(upgradeSelection==null||upgradeSelection.cell>=0&&upgradeSelection.cell<heights?.Length&&towers!=null&&upgradeSelection.cell<towers.Length&&towers[upgradeSelection.cell]&&ShardUpgradeRules.ActiveTrait(upgradeSelection.trait)&&upgradeSelection.revision>0&&upgradeSelection.revision<=upgradeRevision&&upgradeSelection.choices!=null&&upgradeSelection.choices.Length==3&&upgradeSelection.choices.All(id=>!string.IsNullOrEmpty(id)&&id.Length<=128)&&upgradeSelection.choices.Distinct().Count()==3)&&
            traitShards!=null&&traitShards.Length==TowerStats.TraitCount&&traitShards.All(v=>v>=0)&&
            towerDamageBonus!=null&&towerDamageBonus.Length==heights?.Length&&towerDamageBonus.All(v=>Finite(v)&&v>=0)&&
            towerSpeedBonus!=null&&towerSpeedBonus.Length==heights?.Length&&towerSpeedBonus.All(v=>Finite(v)&&v>=0)&&
            minionOffers!=null&&minionStock!=null&&minionOffers.Length<=5&&minionStock.Length==minionOffers.Length&&minionOffers.All(id=>!string.IsNullOrEmpty(id)&&id.Length<=64)&&minionOffers.Distinct().Count()==minionOffers.Length&&minionStock.All(n=>n>=0&&n<=5)&&hexPlacements>=0&&
            Finite(shopRefreshRemaining)&&shopRefreshRemaining>=0&&shopRefreshRemaining<=BoardSimulation.ShopRefreshInterval&&shopRevision>=0&&normalHexesBought>=0 && lives>=0 && lives<=100000 && riverStyle>=0 && riverStyle<=1 &&
            (runeCharges==null||runeCharges.Length==heights?.Length&&runeCharges.All(v=>Finite(v)&&v>=0&&v<=1))&&(runePulses==null||runePulses.Length==heights?.Length&&runePulses.All(v=>v>=0))&&
            heights!=null && heights.Length>0 && heights.Length<=1024 && towers!=null && towers.Length==heights.Length &&
            towerKinds!=null && towerKinds.Length==heights.Length && towerKinds.All(k=>k>=0&&k<TowerStats.KindCount) &&
            towerLevels!=null&&towerLevels.Length==heights.Length&&towerLevels.All(v=>v>=1)&&
            towerShards!=null&&towerShards.Length==heights.Length&&towerShards.All(v=>v>=0&&v<=100)&&
            blessings!=null&&blessings.Length==heights.Length&&blessings.All(v=>v>=0)&&
            offers!=null&&offers.Length==TowerStats.OfferCount&&offers.All(o=>o>=0&&o<TowerStats.CardCount)&&
            offerPrices!=null&&offerPrices.Length==TowerStats.OfferCount&&offerPrices.Select((v,i)=>v>=1||(v==0&&openingRaisesRemaining>0&&offers[i]==(int)OfferKind.RaiseHex)).All(v=>v)&&offerUsable!=null&&offerUsable.Length==TowerStats.OfferCount&&
            (traitAffinities==null||(traitAffinities.Length==TowerStats.TraitCount&&traitAffinities.All(v=>v>=0)))&&
            (unlockedAffinities==null||(unlockedAffinities.Length==TowerStats.TraitCount&&unlockedAffinities.All(v=>v>=0)))&&
            justicarAffinity>=0&&unlockedJusticarAffinity>=justicarAffinity&&
            (shots==null||(shots.Length<=MaxShots&&shots.All(s=>s!=null&&s.id>0&&s.kind>=0&&s.kind<TowerStats.KindCount&&
                Finite(s.age)&&s.age>=0f&&Finite(s.duration)&&s.duration>=0f&&
                Finite(s.from.x)&&Finite(s.from.y)&&Finite(s.from.z)&&Finite(s.to.x)&&Finite(s.to.y)&&Finite(s.to.z))))&&
            beams!=null&&beams.Length<=heights.Length&&beams.All(b=>b!=null&&b.cell>=0&&b.cell<heights.Length&&towers[b.cell]&&(towerKinds[b.cell]==(int)TowerKind.Runekeeper||towerKinds[b.cell]==(int)TowerKind.FrostRune||towerKinds[b.cell]==(int)TowerKind.PrismBeam)&&b.target>0&&Finite(b.from.x)&&Finite(b.from.y)&&Finite(b.from.z)&&Finite(b.to.x)&&Finite(b.to.y)&&Finite(b.to.z))&&
            (illuminatedHexes==null||(illuminatedHexes.Length<=heights.Length&&illuminatedHexes.All(h=>h!=null&&h.cell>=0&&h.cell<heights.Length&&h.sourceCell>=0&&h.sourceCell<towers.Length&&towers[h.sourceCell]&&towerKinds[h.sourceCell]==(int)TowerKind.SunspireBeacon&&h.damage>=0&&Finite(h.remaining)&&h.remaining>0)&&illuminatedHexes.Select(h=>h.cell).Distinct().Count()==illuminatedHexes.Length))&&
            heights.All(h=>!float.IsNaN(h)&&!float.IsInfinity(h)&&h>=.05f&&h<=1000f) &&
            orcs!=null && orcs.Length<=MaxCreatures && orcs.All(o=>o!=null && o.hp>0 && o.maxHp>=o.hp && Finite(o.visualScale)&&o.visualScale>=1&&o.visualScale<=100&&Finite(o.speed)&&o.speed>0 && !string.IsNullOrEmpty(o.monsterId)&&o.monsterId.Length<=64 &&
                Finite(o.yaw)&&Finite(o.p.x)&&Finite(o.p.y)&&Finite(o.p.z)&&o.p.sqrMagnitude<100000000f) &&
            orcs.Select(o=>o.id).Distinct().Count()==orcs.Length;
    }
    private static bool Finite(float n)=>!float.IsNaN(n)&&!float.IsInfinity(n);
}


