// Copy into isolated Assets/Editor. Run JusticarSliceChecks.Start without -quit.
using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using ValleyTD.Match;

public static class JusticarSliceChecks
{
    private const string Key="ValleyTD.JusticarSliceChecks";
    private static double deadline;
    private static int stage;
    private static MatchSession session;
    public static void Start(){SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/ValleyTD/Multiplayer/Board/Scenes/TowerDefense.unity");Register();EditorApplication.EnterPlaymode();}
    [InitializeOnLoadMethod] private static void Register(){if(!SessionState.GetBool(Key,false))return;deadline=EditorApplication.timeSinceStartup+120;EditorApplication.update-=Tick;EditorApplication.update+=Tick;}
    private static void Require(bool value,string reason){if(!value)throw new Exception(reason);}
    private static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try
        {
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Slice timeout stage "+stage);
            session=UnityEngine.Object.FindFirstObjectByType<MatchSession>();if(session==null)return;
            if(stage==0)
            {
                if(session.Runtime?.View==null||!session.Runtime.View.IsReady)return;
                CheckSlice(session.Runtime);session.ReturnToMenu();stage=1;
            }
            else if(stage==1)
            {
                if(session.Phase!=MatchSession.SessionPhase.Menu)return;
                Require(session.StartSimulation(3),"Local multiplayer start failed");stage=2;
            }
            else if(stage==2)
            {
                if(session.Runtime?.View==null||!session.Runtime.View.IsReady)return;
                CheckSlice(session.Runtime);Require(session.Runtime.View.ViewPlayer(1),"Spectator board failed");stage=3;
            }
            else if(stage==3)
            {
                Require(session.Runtime.View.ViewPlayer(session.LocalBoard),"Own board restore failed");
                Debug.Log("JUSTICAR_SLICE_OK solo,shop-placement,shards,affinity,evolutions,blessings,snapshots,local-multiplayer,board-switch");Finish(0);
            }
        }
        catch(Exception e){Debug.LogException(e);Finish(1);}
    }
    private static void CheckSlice(MatchRuntime runtime)
    {
        runtime.enabled=false;var board=runtime.Engine.Boards[runtime.Session.LocalBoard];board.Gold=1000;
        var shop=runtime.View.ViewedMap.gameObject.scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<TowerShop>()).First();
        var tiles=runtime.View.ViewedMap.GetComponentsInChildren<HexTile>().OrderBy(t=>new SerializedObject(t).FindProperty("gridPosition").vector2IntValue.x).ThenBy(t=>new SerializedObject(t).FindProperty("gridPosition").vector2IntValue.y).ToArray();
        int first=Site(board,runtime,shop,tiles,-1);int second=Site(board,runtime,shop,tiles,first);
        Purchase(runtime,shop,tiles,OfferKind.JusticarWatchtower,first);
        Purchase(runtime,shop,tiles,OfferKind.JusticarWatchtower,first);Require(board.TowerLevels[first]==1&&board.TowerShards[first]==1,"Partial shard incorrectly levels");
        Purchase(runtime,shop,tiles,OfferKind.JusticarWatchtower,first);Require(board.TowerLevels[first]==2,"Level2 not reached");
        Purchase(runtime,shop,tiles,OfferKind.JusticarWatchtower,second);Require(board.JusticarAffinity==3,"Affinity not3");
        Require(runtime.Command(new PlayerCommand{kind=CommandKind.Refresh}),"Refresh failed");
        Purchase(runtime,shop,tiles,OfferKind.VotiveChapelUpgrade,first);Purchase(runtime,shop,tiles,OfferKind.SunArbalestUpgrade,second);
        Require(board.TowerLevels[first]==1&&board.TowerShards[first]==0&&board.UnlockedJusticarAffinity>=3,"Evolution reset/unlock failed");
        Purchase(runtime,shop,tiles,OfferKind.JusticarWatchtower,second);Purchase(runtime,shop,tiles,OfferKind.JusticarWatchtower,second);
        Require(board.TowerLevels[second]==2,"Evolved tower cannot level using basic copies");
        for(int tick=0;tick<35;tick++)board.Tick(.1f);
        Require(board.Blessings.Any(v=>v>0),"Chapel did not bless a nearby attacker");
        Require(runtime.Command(new PlayerCommand{kind=CommandKind.Refresh}),"Publish refresh failed");
        var snapshot=JsonUtility.FromJson<BoardSnapshot>(JsonUtility.ToJson(runtime.GetBoard(runtime.Session.LocalBoard)));
        Require(snapshot.IsValid()&&snapshot.towerLevels[second]==2&&snapshot.towerShards[first]==0&&snapshot.offerPrices.Length==9,"Progression snapshot invalid");
        var visual=(BoardVisual)typeof(MatchBoardView).GetField("visual",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(runtime.View);
        snapshot.sequence+=100;snapshot.board=(runtime.Session.LocalBoard+2)%3;visual.Apply(snapshot,.05f);
        Require(TowerIdentity.Read(tiles[first].TowerSlot.Tower)==TowerKind.VotiveChapel&&TowerIdentity.Read(tiles[second].TowerSlot.Tower)==TowerKind.SunArbalest,"Remote form prefabs incorrect");
        shop.OpenTree(0);
        Physics.SyncTransforms();
        var model=tiles[second].TowerSlot.Tower.transform;
        var hitTile=(HexTile)typeof(TowerShop).GetMethod("PickTile",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(shop,new object[]{new Ray(model.position+new Vector3(0,.6f,-.8f),Vector3.forward)});
        Require(hitTile==tiles[second],"Clicking a tower model does not select its own hex");
        var tree=shop.GetComponentsInChildren<Transform>(true).First(t=>t.name=="Upgrade Tree");Require(tree.gameObject.activeSelf,"Tree did not open");
        Require(tree.GetComponentsInChildren<TowerTreeLine>().Length==2,"Tree relationship lines missing");
        Require(tree.GetComponentsInChildren<Transform>().Count(t=>t.name.StartsWith("Node "))==3,"Tree form nodes missing");
        Require(tree.GetComponentsInChildren<Transform>().Count(t=>t.name.StartsWith("Requirement "))==2,"Source locks should appear after both Watchtowers evolved");
        Require(shop.GetComponentsInChildren<Transform>().Any(t=>t.name=="Affinity JUSTICARS"&&t.gameObject.activeSelf),"Affinity rail missing for two Justicar towers");
        foreach(OfferKind offer in Enum.GetValues(typeof(OfferKind)))Require(TowerPresentation.Icon(offer)!=null,"Missing icon "+offer);
        Require(TowerPresentation.Tier(TowerKind.JusticarWatchtower)==1&&TowerPresentation.Tier(TowerKind.VotiveChapel)==2,"Tier vocabulary incorrect");
        Require(TowerPresentation.Details(TowerKind.SunArbalest,runtime.Engine.Rules.towerProgression,2,1).Contains("62 damage"),"Shared hover level stats incorrect");
        shop.OpenTree(4);Require(tree.GetComponentsInChildren<TowerHover>().Length>=2,"Legacy tree portraits missing");
        shop.GetComponentsInChildren<Button>(true).First(b=>b.name=="Close Tree").onClick.Invoke();
        Require(!tree.gameObject.activeSelf,"Tree did not close");
        Debug.Log($"JUSTICAR_SLICE_BOARD_OK levels={board.TowerLevels[first]}/{board.TowerLevels[second]} affinity={board.JusticarAffinity} unlock={board.UnlockedJusticarAffinity}");
    }
    private static int Site(BoardSimulation b,MatchRuntime runtime,TowerShop shop,HexTile[] tiles,int near)
    {
        var candidates=Enumerable.Range(0,b.Towers.Length).Where(i=>i!=near&&!b.Towers[i]&&!b.Definition.Cells[i].river&&(near<0||Vector3.Distance(b.Definition.Cells[i].position,b.Definition.Cells[near].position)<=3.5f)).OrderBy(i=>b.CanBuild(i)?0:1);
        foreach(int cell in candidates)
        {
            if(b.CanBuild(cell))return cell;
            if(b.CanRaise(cell)){Purchase(runtime,shop,tiles,OfferKind.RaiseHex,cell);return cell;}
        }
        throw new Exception("No build site");
    }
    private static void Purchase(MatchRuntime runtime,TowerShop shop,HexTile[] tiles,OfferKind kind,int cell)
    {
        var b=runtime.Engine.Boards[runtime.Session.LocalBoard];
        int offer=Array.FindIndex(b.Offers,(o)=>o==kind);if(offer<0||b.Sold[offer])
        {
            offer=Enumerable.Range(0,b.Offers.Length).Where(i=>b.Offers[i]==kind&&!b.Sold[i]).DefaultIfEmpty(-1).First();
            if(offer<0){Require(runtime.Command(new PlayerCommand{kind=CommandKind.Refresh}),"Refresh for card failed");offer=Enumerable.Range(0,b.Offers.Length).Where(i=>b.Offers[i]==kind&&!b.Sold[i]).DefaultIfEmpty(-1).First();}
        }
        Require(offer>=0,"Card unavailable: "+kind);shop.ApplyMatchBoard(b);Require(shop.SelectOffer(offer),"Select failed: "+kind);Require(shop.TryPurchaseTile(tiles[cell]),"Placement failed: "+kind);
    }
    private static void Finish(int code){SessionState.SetBool(Key,false);EditorApplication.update-=Tick;EditorApplication.Exit(code);}
}
