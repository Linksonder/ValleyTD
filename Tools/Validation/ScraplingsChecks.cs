using System;
using System.Linq;
using System.Collections.Generic;
using ValleyTD.Match;
using UnityEngine;
public static class ScraplingsChecks
{
    static void Check(bool ok,string label){if(!ok)throw new Exception(label);}
    public static int Main()
    {
        try
        {
            var settings=new TowerProgressionSettings();settings.Validate();
            var form=settings.Card(OfferKind.ScraplingBoltwatch);
            Check(form!=null&&form.trait==4&&form.kind==TowerKind.ScraplingBoltwatch&&form.price==10&&form.damage==24&&form.attack==TowerAttack.Arrow,"Scraplings starter stats");
            Check((int)OfferKind.HexBox==36&&(int)OfferKind.SporebornShard==35,"Preserve saved card IDs");
            Check(!BoardSimulation.IsShard(OfferKind.HexBox)&&!BoardSimulation.IsShard(OfferKind.ScraplingBoltwatch),"HexBox and tower are not shards");
            for(int i=0;i<TowerStats.TraitCount;i++)Check(BoardSimulation.ShardTrait(BoardSimulation.ShardCard(i))==i,"Shard mapping round trip");
            var cells=Enumerable.Range(0,8).SelectMany(x=>Enumerable.Range(0,6).Select(y=>new BoardDefinition.Cell{x=x,y=y,height=1,position=new Vector3(x*1.5f,0,(y+(x&1)*.5f)*Mathf.Sqrt(3))})).ToArray();
            cells[6].height=2;cells[6].tower=true;cells[6].towerKind=TowerKind.ScraplingBoltwatch;
            var board=new BoardSimulation(new BoardDefinition(cells,new Vector2Int(0,0),new Vector2Int(7,5)),new MatchRules{startingGold=100000,openingFreeRaises=0},17);
            Check(board.TraitAffinities.Length==5&&board.TraitAffinities[4]==1&&board.UnlockedAffinities[4]==1,"Fifth trait affinity");
            Check(board.OfferUsable(OfferKind.ScraplingBoltwatch)&&!board.OfferUsable(OfferKind.ScraplingsShard),"Starter unlocked and shard gated");
            board.TraitShards[3]=50;Check(!board.Upgrade(6),"Other trait shards rejected");
            board.TraitShards[4]=1;Check(board.Upgrade(6)&&board.TraitShards[4]==0&&board.TraitShards[3]==50,"Matching shards upgrade Scraplings");
            board.UnlockedAffinities[4]=10;board.Offers[0]=OfferKind.ScraplingsShard;board.Sold[0]=false;
            Check(board.Buy(0,6)&&board.TraitShards[4]==1,"Scraplings shard purchase");
            var seen=new HashSet<OfferKind>();
            for(int i=0;i<250;i++)
            {
                Check(board.Refresh(),"Shop refresh");
                Check(board.Offers.Length==5&&board.Offers.Distinct().Count()==5,"Five distinct cards per roll");
                Check(board.Offers.Count(TowerProgressionSettings.IsBaseCard)==4,"Four rotating starter slots");
                foreach(var offer in board.Offers)seen.Add(offer);
            }
            Check(seen.Contains(OfferKind.ScraplingBoltwatch)&&seen.Contains(OfferKind.ScraplingsShard)&&seen.Contains(OfferKind.FangBallista)&&seen.Contains(OfferKind.SporeMortar),"Starter, shard and advanced towers all remain in shop pool");
            Check(seen.Contains(OfferKind.ScraplingBoomcannon)&&seen.Contains(OfferKind.ScraplingSawspitter),"Both advanced Scraplings cards roll in the shop");
            foreach(var card in new[]{OfferKind.ScraplingBoomcannon,OfferKind.ScraplingSawspitter})
            {
                var advanced=settings.Card(card);Check(advanced.trait==4&&!advanced.evolution,"Standalone Scraplings builds");
                board.UnlockedAffinities[4]=advanced.affinityRequired-1;Check(!board.OfferUsable(card),"Affinity lock before threshold");
                board.UnlockedAffinities[4]=advanced.affinityRequired;Check(board.OfferUsable(card),"Affinity unlock at threshold");
                int cell=board.Definition.Index(3,2);board.Heights[cell]=2;board.Towers[cell]=false;
                board.Offers[0]=card;board.Sold[0]=false;int gold=board.Gold;
                Check(board.Buy(0,cell)&&board.TowerKinds[cell]==advanced.kind&&board.Gold==gold-advanced.price,"Buy advanced tower into empty raised hex");
            }
            CheckCombat(TowerKind.ScraplingBoomcannon);CheckCombat(TowerKind.ScraplingSawspitter);
            Console.WriteLine("PASS: all 3 Scraplings definitions, saved IDs, affinity locks 0/10/20, purchases, trait-bound upgrades, 250 shop rolls, delayed cannon splash and swept saw piercing.");return 0;
        }
        catch(Exception e){Console.WriteLine(e);return 1;}
    }
    static void CheckCombat(TowerKind kind)
    {
        var cells=Enumerable.Range(0,10).SelectMany(x=>Enumerable.Range(0,5).Select(y=>new BoardDefinition.Cell{x=x,y=y,height=1,position=new Vector3(x*1.5f,0,(y+(x&1)*.5f)*Mathf.Sqrt(3))})).ToArray();
        var map=new BoardDefinition(cells,new Vector2Int(0,0),new Vector2Int(9,4));int source=map.Index(2,2);
        map.Cells[source].tower=true;map.Cells[source].towerKind=kind;map.Cells[source].height=2;
        var b=new BoardSimulation(map,new MatchRules{openingFreeRaises=0},1);Vector3 origin=map.Cells[source].position;
        Func<int,Vector3,SimMinion> add=(id,offset)=>{b.Spawn(id,-1);var m=b.Minions.Last();m.position=origin+offset;m.speed=.00001f;m.hp=m.maxHp=100;return m;};
        var near=add(1,new Vector3(1,0,0));var second=add(2,kind==TowerKind.ScraplingBoomcannon?new Vector3(1.8f,0,.2f):new Vector3(4,0,.1f));
        var outside=add(3,new Vector3(2,0,1.8f));b.Tick(.01f);var shot=b.Shots.Single();
        Check(near.hp==100&&second.hp==100,"Damage waits for projectile arrival");
        if(kind==TowerKind.ScraplingSawspitter)
        {
            b.Tick(shot.duration*.45f);Check(near.hp==70&&second.hp==100,"Saw reaches first victim before second");
            b.Tick(shot.duration*.60f);Check(second.hp==70&&near.hp==70&&outside.hp==100,"Saw hits each lane victim once and misses outside lane");
        }
        else
        {
            b.Tick(shot.duration+.01f);Check(near.hp==68&&second.hp==68&&outside.hp==100,"Cannon damages its circle only at impact");
        }
    }
}
