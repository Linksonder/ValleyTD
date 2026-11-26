// Copy to isolated Assets/Editor. Run Start without -quit; uses a local multiplayer match.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using ValleyTD.Match;
using ValleyTD.Monsters;
public static class RosterPlaytestChecks
{
    private const string Key="ValleyTD.RosterPlaytestChecks";
    private static int stage;
    private static MatchSession session;
    private static double deadline;
    private static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    private static string Output=>Path.Combine(Path.GetDirectoryName(Application.dataPath),"RosterChecks");
    public static void Start(){SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/ValleyTD/Multiplayer/Scenes/Multiplayer.unity");Register();EditorApplication.EnterPlaymode();}
    [InitializeOnLoadMethod] private static void Register(){if(!SessionState.GetBool(Key,false))return;deadline=EditorApplication.timeSinceStartup+300;EditorApplication.update-=Tick;EditorApplication.update+=Tick;}
    private static void Require(bool value,string message){if(!value)throw new Exception(message);}
    private static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try
        {
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Roster runtime timeout");
            if(session==null){session=UnityEngine.Object.FindFirstObjectByType<MatchSession>();return;}
            if(stage==0){if(session.Phase!=MatchSession.SessionPhase.Menu)return;session.Rules.startingGold=30;session.Rules.buildSeconds=20;Require(session.StartSimulation(3),"Multiplayer start failed");stage=1;return;}
            var runtime=session.Runtime;if(runtime==null||runtime.View==null||!runtime.View.IsReady||runtime.Engine==null)return;
            Require(runtime.Engine.Rules.startingGold==60&&runtime.Engine.Clock.Remaining>40,"Editor legacy opening was not upgraded");Directory.CreateDirectory(Output);runtime.enabled=false;Run(runtime);Debug.Log("ROSTER_RUNTIME_OK all21,three-affinities,build-upgrade-highlights,cancel,spectate,remote-snapshot,codex");
            File.WriteAllText(Path.Combine(Output,"runtime.ok"),"21 forms; highlights; codex; shared board renderer; multiplayer kernel passed");Finish(0);
        }
        catch(Exception e){Debug.LogException(e);Directory.CreateDirectory(Output);File.WriteAllText(Path.Combine(Output,"runtime.fail"),e.ToString());Finish(1);}
    }
    private static int Site(BoardSimulation b)
    {
        var center=b.Definition.Cells.Select(c=>c.position).Aggregate(Vector3.zero,(a,p)=>a+p)/b.Heights.Length;
        var order=Enumerable.Range(0,b.Heights.Length).OrderBy(i=>(b.Definition.Cells[i].position-center).sqrMagnitude);
        int cell=order.Where(i=>b.CanBuild(i)).DefaultIfEmpty(-1).First();
        if(cell>=0)return cell;
        cell=order.First(i=>!b.Towers[i]&&b.CanRaise(i));Buy(b,OfferKind.RaiseHex,cell);return cell;
    }
    private static void Buy(BoardSimulation b,OfferKind card,int cell){b.Offers[0]=card;b.Sold[0]=false;Require(b.Buy(0,cell),"Purchase failed: "+card);}
    private static void Run(MatchRuntime runtime)
    {
        var b=runtime.Engine.Boards[0];while(b.OpeningRaisesRemaining>0){int cell=Enumerable.Range(0,b.Heights.Length).First(i=>Mathf.Approximately(b.Heights[i],1)&&b.CanRaise(i));Require(b.Buy(Array.FindIndex(b.Sold,v=>!v),cell),"Free opening failed");}b.Gold=100000;
        for(int trait=0;trait<3;trait++)
        {
            var starters=b.Progression.forms.Where(f=>f.trait==trait&&f.tier==1).ToArray();
            for(int n=0;n<10;n++){int cell=Site(b);Buy(b,starters[n%2].card,cell);for(int feed=0;feed<7;feed++)Buy(b,starters[0].card,cell);}
            Require(b.UnlockedAffinities[trait]>=30,"Affinity not unlocked");
            foreach(var form in b.Progression.forms.Where(f=>f.trait==trait&&f.tier>1))Buy(b,form.card,Site(b));
        }
        Buy(b,OfferKind.SporebornTower,Site(b));Require(b.TowerKinds.Where((kind,i)=>b.Towers[i]).Distinct().Count()==22,"Missing placed form");Site(b);b.Refresh();int original=Array.FindIndex(b.Offers,card=>card==OfferKind.JusticarWatchtower);var swap=b.Offers[0];b.Offers[0]=b.Offers[original];b.Offers[original]=swap;
        typeof(MatchRuntime).GetMethod("Publish",Private).Invoke(runtime,null);typeof(MatchBoardView).GetMethod("ApplyCurrent",Private).Invoke(runtime.View,null);
        var shop=UnityEngine.Object.FindFirstObjectByType<TowerShop>();var tiles=runtime.View.ViewedMap.GetComponentsInChildren<HexTile>().OrderBy(t=>new SerializedObject(t).FindProperty("gridPosition").vector2IntValue.x).ThenBy(t=>new SerializedObject(t).FindProperty("gridPosition").vector2IntValue.y).ToArray();
        b.Offers[0]=OfferKind.JusticarWatchtower;b.Sold[0]=false;shop.ApplyMatchBoard(b);Require(shop.SelectOffer(0),"Select failed");typeof(TowerShop).GetMethod("UpdatePlacementHexes",Private).Invoke(shop,null);
        Require(shop.HighlightedBuildCount>0&&shop.HighlightedUpgradeCount>=5,"Missing blue/purple placements");
        Capture("PlacementHighlights.png");int upgrade=Enumerable.Range(0,b.Towers.Length).First(i=>b.Towers[i]&&b.Progression.Find(b.TowerKinds[i])?.trait==0&&b.TowerLevels[i]<3);
        Require(shop.TryPurchaseTile(tiles[upgrade]),"Purple upgrade failed");Require(b.TowerShards[upgrade]==1&&shop.HighlightedBuildCount==0&&shop.HighlightedUpgradeCount==0,"Upgrade did not clear selection");
        b.Offers[0]=OfferKind.JusticarWatchtower;b.Sold[0]=false;shop.ApplyMatchBoard(b);shop.SelectOffer(0);typeof(TowerShop).GetMethod("UpdatePlacementHexes",Private).Invoke(shop,null);
        Require(runtime.View.ViewPlayer(1),"Spectate failed");Require(shop.HighlightedBuildCount==0&&shop.HighlightedUpgradeCount==0,"Spectator retained highlights");Require(runtime.View.ShowDefense(),"Defense restore failed");
        shop.OpenTree(0);Capture("TowerCodex.png");((GameObject)typeof(TowerShop).GetField("treePanel",Private).GetValue(shop)).SetActive(false);
        var snapshot=JsonUtility.FromJson<BoardSnapshot>(JsonUtility.ToJson(runtime.GetBoard(0)));Require(snapshot.IsValid(),"Snapshot invalid");Require(snapshot.unlockedAffinities.Take(3).All(a=>a>=30)&&snapshot.unlockedAffinities[3]>=1,"Lost affinity in JSON");
        var visual=(BoardVisual)typeof(MatchBoardView).GetField("visual",Private).GetValue(runtime.View);snapshot.board=2;snapshot.sequence+=100;visual.Apply(snapshot,.1f);
        Require(tiles.Where(t=>t.TowerSlot?.Tower!=null).Select(t=>TowerIdentity.Read(t.TowerSlot.Tower)).Distinct().Count()==22,"Remote renderer lost forms");
        RenderStyles();Balance(runtime.Engine.Boards[0].Definition);
    }
    private static void Capture(string name)
    {
        Canvas.ForceUpdateCanvases();var camera=Camera.main;var canvases=UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c=>c.isRootCanvas&&c.renderMode==RenderMode.ScreenSpaceOverlay).ToArray();
        foreach(var c in canvases){c.renderMode=RenderMode.ScreenSpaceCamera;c.worldCamera=camera;c.planeDistance=1;}
        Render(camera,Path.Combine(Output,name),1280,720);
        foreach(var c in canvases)c.renderMode=RenderMode.ScreenSpaceOverlay;
    }
    private static void Render(Camera camera,string path,int width,int height)
    {
        var target=new RenderTexture(width,height,24);target.Create();var old=camera.targetTexture;camera.targetTexture=target;camera.Render();var active=RenderTexture.active;RenderTexture.active=target;
        var image=new Texture2D(width,height,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();File.WriteAllBytes(path,image.EncodeToPNG());RenderTexture.active=active;camera.targetTexture=old;UnityEngine.Object.DestroyImmediate(image);target.Release();UnityEngine.Object.DestroyImmediate(target);
    }
    private static void RenderStyles()
    {
        var group=new GameObject("Style comparison");var kinds=new[]{TowerKind.Runekeeper,TowerKind.Wildfang,TowerKind.JusticarWatchtower};var settings=new TowerProgressionSettings();
        for(int i=0;i<3;i++){var model=UnityEngine.Object.Instantiate(ValleyTD.Towers.TowerProgressionAsset.LoadPrefab(settings.Find(kinds[i]).prefabResource),group.transform);model.transform.position=new Vector3((i-1)*1.5f,0,0);foreach(var t in model.GetComponentsInChildren<Transform>(true))t.gameObject.layer=31;}
        var go=new GameObject("Style Camera",typeof(Camera));var camera=go.GetComponent<Camera>();camera.orthographic=true;camera.orthographicSize=1.25f;camera.backgroundColor=new Color(.08f,.1f,.14f);camera.clearFlags=CameraClearFlags.SolidColor;camera.cullingMask=1<<31;camera.nearClipPlane=.01f;camera.farClipPlane=100;camera.transform.position=new Vector3(0,2,-7);camera.transform.LookAt(new Vector3(0,.62f,0));
        Render(camera,Path.Combine(Output,"ThreeTowerStyles.png"),1600,900);
        group.transform.GetChild(0).gameObject.SetActive(false);group.transform.GetChild(1).gameObject.SetActive(false);
        var center=group.transform.GetChild(2).position+Vector3.up*.6f;camera.orthographicSize=.8f;camera.transform.position=center+new Vector3(2.5f,1.8f,-4);camera.transform.LookAt(center);
        Render(camera,Path.Combine(Output,"PaladinPortrait.png"),512,512);UnityEngine.Object.DestroyImmediate(go);UnityEngine.Object.DestroyImmediate(group);
    }
    public static void RefreshPortraitsAndExit()
    {
        Directory.CreateDirectory(Output);EditorSceneManager.OpenScene("Assets/ValleyTD/Multiplayer/Board/Scenes/TowerDefense.unity");RenderStyles();
        File.Copy(Path.Combine(Output,"PaladinPortrait.png"),"Assets/ValleyTD/Shared/Resources/UI/Towers/JC_T1_Watchtower_Icon.png",true);AssetDatabase.ImportAsset("Assets/ValleyTD/Shared/Resources/UI/Towers/JC_T1_Watchtower_Icon.png",ImportAssetOptions.ForceUpdate);EditorApplication.Exit(0);
    }
    private static void Balance(BoardDefinition actualMap)
    {
        var catalog=Resources.Load<MonsterCatalogAsset>("Monsters/MonsterCatalog").CreateRuntimeCatalog();var rows=new System.Collections.Generic.List<string>{"seed,policy,winner,round,lives,gold,income,towers,towerSpent,summonSpent"};
        foreach(int seed in new[]{1347,91,2026})foreach(string policy in new[]{"defense","balanced","greedy"})
        {
            var rules=new MatchRules{seed=seed,startingGold=60,buildSeconds=45,waves=ValleyTD.Monsters.WaveSettingsAsset.LoadSettings(),towerProgression=new TowerProgressionSettings()};
            var engine=new MatchEngine(actualMap,new[]{false,false,false},rules,catalog);var budgets=new int[3];int[] towerSpend=new int[3],summonSpend=new int[3];int previousRound=0;float think=0;
            for(int tick=0;tick<10000&&!engine.Finished&&engine.Clock.Round<=8;tick++)
            {
                if(engine.Clock.Phase==RoundPhase.Combat&&previousRound!=engine.Clock.Round)
                {previousRound=engine.Clock.Round;budgets[0]=Mathf.FloorToInt(engine.Boards[0].Gold*(policy=="greedy"?.7f:policy=="balanced"?.35f:0));}
                if(think<=0)
                {
                    think=1;
                    for(int player=0;player<3;player++)
                    {
                        var b=engine.Boards[player];if(b.Eliminated)continue;
                        if(player==0&&engine.Clock.Phase==RoundPhase.Combat&&budgets[0]>=3&&b.Gold>=3)
                        {int count=Math.Min(20,Math.Min(budgets[0],b.Gold)/3);if(engine.Execute(player,new PlayerCommand{kind=CommandKind.Summon,count=count})){budgets[0]-=count*3;summonSpend[0]+=count*3;}}
                        if(!engine.CanBuild)continue;
                        if(b.OpeningRaisesRemaining>0){int cell=Enumerable.Range(0,b.Heights.Length).First(i=>Mathf.Approximately(b.Heights[i],1)&&b.CanRaise(i));var p=b.Definition.Cells[cell];engine.Execute(player,new PlayerCommand{kind=CommandKind.Buy,offer=Array.FindIndex(b.Sold,v=>!v),x=p.x,y=p.y});continue;}
                        var path=b.PreferredHordePath;var order=Enumerable.Range(0,b.Offers.Length).Where(o=>!b.Sold[o]&&b.Offers[o]!=OfferKind.RaiseHex&&b.OfferUsable(b.Offers[o])).OrderByDescending(o=>
                        {var f=b.Progression.Card(b.Offers[o]);return f==null?0:(f.damage/Math.Max(.1f,f.interval))*(f.attack==TowerAttack.Splash?4:f.attack==TowerAttack.Pierce?2:f.attack==TowerAttack.Support?0:1)/f.price;});
                        bool bought=false;
                        foreach(int offer in order)
                        {
                            int price=b.OfferPrice(b.Offers[offer]);if(b.Gold<price)continue;
                            int cell=Enumerable.Range(0,b.Towers.Length).Where(i=>b.CanBuild(i)).OrderByDescending(i=>path.Count(p=>(b.Definition.Cells[p].position-b.Definition.Cells[i].position).sqrMagnitude<=16)).DefaultIfEmpty(-1).First();
                            if(cell<0)continue;var c=b.Definition.Cells[cell];if(engine.Execute(player,new PlayerCommand{kind=CommandKind.Buy,offer=offer,x=c.x,y=c.y})){towerSpend[player]+=price;bought=true;break;}
                        }
                        if(!bought&&b.Gold>=15)
                        {
                            int offer=Array.FindIndex(b.Offers,o=>o==OfferKind.RaiseHex);
                            if(offer>=0&&!b.Sold[offer]){int cell=Enumerable.Range(0,b.Towers.Length).Where(i=>!b.Towers[i]&&Mathf.Approximately(b.Heights[i],1)&&b.CanRaise(i)).OrderByDescending(i=>path.Count(p=>(b.Definition.Cells[p].position-b.Definition.Cells[i].position).sqrMagnitude<=16)).DefaultIfEmpty(-1).First();if(cell>=0){var c=b.Definition.Cells[cell];if(engine.Execute(player,new PlayerCommand{kind=CommandKind.Buy,offer=offer,x=c.x,y=c.y})){towerSpend[player]+=5;bought=true;}}}
                            if(!bought&&b.Gold>=15)engine.Execute(player,new PlayerCommand{kind=CommandKind.Refresh});
                        }
                    }
                }
                engine.Tick(.1f);think-=.1f;
            }
            var tested=engine.Boards[0];rows.Add($"{seed},{policy},{engine.Winner},{engine.Clock.Round},{tested.Lives},{tested.Gold},{tested.Income},{tested.Towers.Count(t=>t)},{towerSpend[0]},{summonSpend[0]}");
        }
        File.WriteAllLines(Path.Combine(Output,"balance.csv"),rows);Debug.Log("ROSTER_BALANCE_OK nine seeded multiplayer runs (heuristic policies, eight-round cap)");
    }
    private static void Finish(int code){SessionState.SetBool(Key,false);EditorApplication.update-=Tick;EditorApplication.Exit(code);}
}
