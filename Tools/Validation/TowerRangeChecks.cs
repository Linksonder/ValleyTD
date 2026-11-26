using System;
using System.Linq;
using UnityEngine;
using ValleyTD.Match;
public static class TowerRangeChecks
{
    static void Check(bool value,string message){if(!value)throw new Exception(message);}
    public static int Main()
    {
        try
        {
            // Verify odd/even columns, negative coordinates, ring counts, symmetry and world/grid agreement.
            Func<Vector2Int,Vector3> center=c=>new Vector3(c.x*1.5f,0,(c.y+(c.x&1)*.5f)*Mathf.Sqrt(3));
            foreach(var originCell in new[]{new Vector2Int(0,0),new Vector2Int(1,2),new Vector2Int(-3,-2)})
            {
                for(int radius=1;radius<=5;radius++)
                {
                    int ring=0,coverage=0;
                    for(int x=originCell.x-7;x<=originCell.x+7;x++)for(int y=originCell.y-7;y<=originCell.y+7;y++)
                    {
                        var cell=new Vector2Int(x,y);int distance=HexRange.Distance(originCell,cell);
                        Check(distance==HexRange.Distance(cell,originCell),"Asymmetric hex distance");
                        Check(distance==HexRange.Distance(center(originCell),center(cell)),"World/grid range mismatch");
                        if(distance==radius)ring++;
                        if(distance>0&&HexRange.Contains(distance,radius))coverage++;
                        if(radius==1)Check((distance==1)==BoardDefinition.AreNeighbours(originCell,cell),"Neighbour parity mismatch");
                    }
                    Check(ring==6*radius,"Ring must contain 6 * radius hexes");
                    Check(coverage==3*radius*(radius+1),"Incorrect total coverage");
                }
            }
            Check(HexRange.Contains(1,1)&&!HexRange.Contains(2,1),"Outer boundary must include ring 1 only");
            Check(!HexRange.Contains(0,3,1)&&!HexRange.Contains(1,3,1)&&HexRange.Contains(2,3,1),"Inner rings must be blocked");
            Check(HexRange.Empowered(4,.2f)==5&&HexRange.Empowered(4,0)==4,"Whole-ring reach bonus");
            var settings=new TowerProgressionSettings();settings.Validate();
            var form=settings.Find(TowerKind.JusticarWatchtower);
            foreach(int invalid in new[]{-1,form.range+1})
            {
                form.minimumRange=invalid;bool rejected=false;try{settings.Validate();}catch(ArgumentException){rejected=true;}
                Check(rejected,"Invalid minimum range accepted");
            }
            foreach(var kind in new[]{TowerKind.JusticarWatchtower,TowerKind.Runekeeper})
            {
                var cells=Enumerable.Range(0,10).SelectMany(x=>Enumerable.Range(0,5).Select(y=>new BoardDefinition.Cell{x=x,y=y,height=1,position=new Vector3(x*1.5f,0,(y+(x&1)*.5f)*Mathf.Sqrt(3))})).ToArray();
                var map=new BoardDefinition(cells,Vector2Int.zero,new Vector2Int(9,4));int source=map.Index(2,2);
                map.Cells[source].tower=true;map.Cells[source].towerKind=kind;map.Cells[source].height=2;
                var board=new BoardSimulation(map,new MatchRules{openingFreeRaises=0},1);
                board.Progression.Find(kind).minimumRange=1;
                board.Progression.Find(kind).range=2;
                Vector3 origin=map.Cells[source].position;
                board.Spawn(1,-1);var enemy=board.Minions.Last();enemy.speed=0;enemy.hp=enemy.maxHp=1000;
                enemy.position=origin+Vector3.right*.5f;board.Tick(.01f);
                Check(board.Shots.Count==0&&enemy.hp==1000,"Fired inside minimum range: "+kind);
                enemy.position=origin+new Vector3(0,0,Mathf.Sqrt(3));board.Tick(.01f);
                Check(board.Shots.Count==0&&enemy.hp==1000,"Fired into blocked first ring: "+kind);
                enemy.position=origin+new Vector3(0,0,3*Mathf.Sqrt(3));board.Tick(.01f);
                Check(board.Shots.Count==0&&enemy.hp==1000,"Fired beyond second ring: "+kind);
                // Far edge of a second-ring hex remains eligible despite its world-space distance.
                enemy.position=origin+new Vector3(0,0,2*Mathf.Sqrt(3)+.6f);board.Tick(.01f);
                Check(board.Shots.Count>0||enemy.hp<1000,"Failed to fire in annulus: "+kind);
                if(kind==TowerKind.Runekeeper)
                {
                    enemy.position=origin+Vector3.right*.5f;int hp=enemy.hp;board.Tick(1);
                    Check(enemy.hp==hp,"Beam kept damaging target inside dead zone");
                }
            }
            CheckProjectileEffects(TowerKind.ScraplingBoomcannon);CheckProjectileEffects(TowerKind.ScraplingSawspitter);
            Console.WriteLine("PASS: hex ring counts 6/12/18/24/30, odd/even/negative grid coordinates, world/grid agreement, inner/outer boundaries, integer reach bonuses, projectile/beam targeting, beam lock exclusion, delayed splash and swept piercing.");return 0;
        }
        catch(Exception e){Console.WriteLine(e);return 1;}
    }
    static void CheckProjectileEffects(TowerKind kind)
    {
        var cells=Enumerable.Range(0,10).SelectMany(x=>Enumerable.Range(0,5).Select(y=>new BoardDefinition.Cell{x=x,y=y,height=1,position=new Vector3(x*1.5f,0,(y+(x&1)*.5f)*Mathf.Sqrt(3))})).ToArray();
        var map=new BoardDefinition(cells,Vector2Int.zero,new Vector2Int(9,4));int source=map.Index(2,2);
        map.Cells[source].tower=true;map.Cells[source].towerKind=kind;map.Cells[source].height=2;
        var board=new BoardSimulation(map,new MatchRules{openingFreeRaises=0},1);var origin=map.Cells[source].position;
        Func<int,Vector3,SimMinion> add=(id,offset)=>{board.Spawn(id,-1);var m=board.Minions.Last();m.position=origin+offset;m.speed=0;m.hp=m.maxHp=100;return m;};
        bool cannon=kind==TowerKind.ScraplingBoomcannon;
        var first=add(1,new Vector3(cannon?3:1,0,0));
        var second=add(2,cannon?new Vector3(3.8f,0,.2f):new Vector3(4,0,.1f));
        var outside=add(3,new Vector3(cannon?4:2,0,1.8f));
        board.Tick(.01f);var shot=board.Shots.Single();
        Check(first.hp==100&&second.hp==100,"Projectile damaged before arrival");
        if(cannon)
        {
            board.Tick(shot.duration+.01f);
            Check(first.hp==68&&second.hp==68&&outside.hp==100,"Hex targeting changed delayed splash damage");
        }
        else
        {
            board.Tick(shot.duration*.15f);Check(first.hp==70&&second.hp==100,"Pierce failed first contact");
            board.Tick(shot.duration*.4f);Check(first.hp==70&&second.hp==70&&outside.hp==100,"Pierce hit wrong enemies");
        }
    }

}
