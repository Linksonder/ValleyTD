// Validation-only: copy to isolated Assets (not Editor). Never shipped with the game.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using ValleyTD.Match;
#if UNITY_EDITOR
using UnityEditor;
#endif

public sealed class MultiplayerEconomyChecks : MonoBehaviour
{
    private MatchSession session;
    private MatchRuntime runtime;
    private int stage,openingSequence=-1,defenseRewards;
    private bool countdownHeld;
    private float deadline,next,networkPublish;
    private int StartGold=>runtime.Engine.Rules.startingGold;
    private bool host,draw,solo,spectateCheck,menuCapture;
    private string output;
    private static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if(Environment.GetCommandLineArgs().Contains("--td-menu-capture")||Environment.GetCommandLineArgs().Contains("--td-mp-check")||Environment.GetCommandLineArgs().Contains("--td-shop-solo"))new GameObject("Multiplayer Checks").AddComponent<MultiplayerEconomyChecks>();
    }
    private void Start()
    {
        var args=Environment.GetCommandLineArgs();host=args.Contains("--td-host");solo=args.Contains("--td-shop-solo");draw=args.Contains("--td-check-draw");
        spectateCheck=args.Contains("--td-check-spectate");menuCapture=args.Contains("--td-menu-capture");
        int index=Array.IndexOf(args,"--td-check-output");output=args[index+1];deadline=Time.unscaledTime+100;
        DontDestroyOnLoad(gameObject);
    }
    private static void Require(bool value,string message){if(!value)throw new Exception(message);}
    private void Publish()=>typeof(MatchRuntime).GetMethod("Publish",Private).Invoke(runtime,null);
    private void Raw(int sequence,int count=1)
    {
        var command=new PlayerCommand{kind=CommandKind.Summon,count=count,sequence=sequence};string json=JsonUtility.ToJson(command);
        using(var writer=new FastBufferWriter(2048,Allocator.Temp))
        {writer.WriteValueSafe(json);session.Net.CustomMessagingManager.SendNamedMessage("match.command.v23",0,writer,NetworkDelivery.ReliableFragmentedSequenced);}
    }
    private void AdvanceTo(RoundPhase phase)
    {
        for(int n=0;n<3000&&runtime.Engine.Clock.Phase!=phase;n++)runtime.Engine.Tick(.05f);
        Require(runtime.Engine.Clock.Phase==phase,"Failed to reach "+phase);Publish();
    }
    private void Kill(int boardId,int id){runtime.Engine.Boards[boardId].Lives=0;}
    private static void PopulateNetworkRoster(BoardSimulation b)
    {
        b.Gold=100000;
        foreach(var form in b.Progression.forms.OrderBy(f=>f.kind==TowerKind.Sporeborn?-1:f.attack==TowerAttack.Beam?0:1))
        {
            var indices=Enumerable.Range(0,b.Heights.Length).OrderBy(i=>(b.Definition.Cells[i].position-b.Definition.Cells[b.Definition.Spawn].position).sqrMagnitude);
            int cell=indices.Where(b.CanBuild).DefaultIfEmpty(-1).First();
            if(form.kind==TowerKind.Sporeborn&&cell>=0&&(b.Definition.Cells[cell].position-b.Definition.Cells[b.Definition.Spawn].position).sqrMagnitude>9)cell=-1;
            if(cell<0){cell=indices.First(i=>!b.Towers[i]&&b.CanRaise(i));b.Offers[0]=OfferKind.RaiseHex;b.Sold[0]=false;Require(b.Buy(0,cell),"Fixture terrain failed");}
            b.Towers[cell]=true;b.TowerKinds[cell]=form.kind;b.TowerLevels[cell]=3;
        }
        typeof(BoardSimulation).GetMethod("RefreshAffinity",Private).Invoke(b,null);
        b.Spawn(99999,-1);var target=b.Minions.First(m=>m.id==99999);target.hp=target.maxHp=5000000;target.speed=.0001f;
    }
    private void Update()
    {
        try
        {
            if(menuCapture)
            {
                if(next==0){next=Time.unscaledTime+1;return;}
                if(Time.unscaledTime<next)return;
                if(stage==0){ScreenCapture.CaptureScreenshot(output+"-menu.png");stage=1;next=Time.unscaledTime+1;return;}
                Application.Quit();enabled=false;return;
            }
            if(Time.unscaledTime>deadline)throw new Exception("Timeout at stage "+stage);
            if(session==null){session=FindFirstObjectByType<MatchSession>();return;}
            if(session.Phase==MatchSession.SessionPhase.Ended)throw new Exception("Session failed: "+session.State.reason);
            if(host&&stage==0&&session.Phase==MatchSession.SessionPhase.Lobby&&session.PlayerCount==2)
            {
                if(!session.State.players.Where(p=>p.board!=0).All(p=>p.ready))return;
                Require(session.AddBot(),"Add third player failed");session.SetReady(true);Require(session.StartMatch(),"Start failed");stage=1;
            }
            if(runtime==null)
            {
                runtime=session.Runtime;if(runtime==null||runtime.Summary==null||runtime.View==null||!runtime.View.IsReady){runtime=null;return;}
                if(host||solo)
                {
                    runtime.enabled=false;
                    var agents=(Array)typeof(MatchEngine).GetField("agents",Private).GetValue(runtime.Engine);if(!solo)agents.SetValue(null,2);
                    foreach(var b in runtime.Engine.Boards)b.Lives=10000;
                    if(host){runtime.Engine.Boards[1].Observed+=e=>{if(e.kind=="kill")defenseRewards+=e.amount;};FinishOpening(runtime.Engine.Boards[0]);FinishOpening(runtime.Engine.Boards[2]);PopulateNetworkRoster(runtime.Engine.Boards[2]);}
                    Publish();
                }
            }
            if(host&&Time.unscaledTime>=networkPublish){Publish();networkPublish=Time.unscaledTime+.2f;}
            if(spectateCheck)SpectateCheck();else if(solo)Solo();else if(host)Host();else Guest();
        }
        catch(Exception e){Debug.LogException(e);File.WriteAllText(output+(host?"-host.fail":"-guest.fail"),e.ToString());Application.Quit(1);enabled=false;}
    }
    private void SpectateCheck()
    {
        var summary=runtime.Summary;
        if(host)
        {
            if(stage==1)
            {
                if(next==0){next=Time.unscaledTime+1;return;}if(Time.unscaledTime<next)return;
                Kill(1,101);runtime.Engine.Tick(.05f);Publish();
                Require(!runtime.Engine.Finished,"Elimination incorrectly ended three-player match");stage=2;
            }
            if(stage==2&&File.Exists(output+"-spectate.ok"))
            {Kill(2,102);runtime.Engine.Tick(.05f);Publish();Require(runtime.Engine.Finished,"Winner missing");stage=3;}
            if(stage==3&&File.Exists(output+"-guest.ok"))
            {File.WriteAllText(output+"-host.ok","Eliminated remote client stayed connected; watched both survivors and final boards");next=Time.unscaledTime+1;stage=8;}
        }
        else
        {
            if(stage==0&&summary.players[1].eliminated&&!summary.finished&&runtime.View.IsReady&&runtime.View.ViewedPlayer!=1)
            {
                Require(session.Phase==MatchSession.SessionPhase.Playing&&!runtime.LocalCanBuild&&!runtime.LocalCanSummon,"Eliminated player permissions wrong");
                Require(FindFirstObjectByType<TowerShop>().IsSpectating,"Eliminated shop still enabled");
                Require(runtime.View.ViewPlayer(2),"Cannot switch to second survivor");stage=1;
            }
            if(stage==1&&runtime.View.IsReady&&runtime.View.ViewedPlayer==2)
            {
                CaptureResult();File.Copy(output+"-result.png",output+"-spectating.png",true);
                File.WriteAllText(output+"-spectate.ok","Auto-follow then switch to surviving enemy passed");stage=2;
            }
            if(stage==2&&summary.finished)
            {
                var result=GameObject.Find("Match Result");var keep=GameObject.Find("Keep Watching");if(result==null||keep==null)return;
                keep.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();Require(!result.activeSelf,"Keep spectating did not dismiss result");
                Require(runtime.View.ViewPlayer(0),"Cannot inspect winner after losing");stage=3;
            }
            if(stage==3&&runtime.View.IsReady&&runtime.View.ViewedPlayer==0)
            {
                CaptureResult();File.WriteAllText(output+"-guest.ok","Loss spectating, remote board switch, dismissed result, winner view passed");stage=9;
            }
            if(stage==9&&File.Exists(output+"-host.ok")){Application.Quit();enabled=false;}
        }
    }
    private static void FinishOpening(BoardSimulation b)
    {
        while(b.OpeningRaisesRemaining>0){int cell=Enumerable.Range(0,b.Heights.Length).First(i=>Mathf.Approximately(b.Heights[i],1)&&b.CanRaise(i));Require(b.Buy(Array.FindIndex(b.Sold,v=>!v),cell),"Host free placement failed");}
    }
    private void Host()
    {
        var game=runtime.Engine;var b=game.Boards[1];
        if(stage==1)
        {
            if(!File.Exists(output+"-opening.ok"))return;
            if(next==0){next=Time.unscaledTime+1;return;}if(Time.unscaledTime<next)return;
            Require(StartGold==60&&game.Rules.buildSeconds==60,"Expected 60 gold and 45-second opening");
            Require(b.Gold==StartGold&&b.Income==5&&b.Queued==0,"Build purchase accepted");
            AdvanceTo(RoundPhase.PortalRotation);next=Time.unscaledTime+1;stage=2;
        }
        if(stage==2&&Time.unscaledTime>=next)
        {
            Require(b.Gold==StartGold&&b.Income==5,"Portal summon accepted");
            Require(game.CanBuild&&runtime.LocalCanBuild,"Portal tower shop locked");
            var defense=game.Boards[0];int cell=Enumerable.Range(0,defense.Heights.Length).First(defense.CanRaise);var position=defense.Definition.Cells[cell];
            int raise=Array.FindIndex(defense.Offers,o=>o==OfferKind.RaiseHex),tower=Array.FindIndex(defense.Offers,o=>o==OfferKind.JusticarWatchtower);
            Require(game.Execute(0,new PlayerCommand{kind=CommandKind.Buy,offer=raise,x=position.x,y=position.y}),"Portal raise failed");
            Require(game.Execute(0,new PlayerCommand{kind=CommandKind.Buy,offer=tower,x=position.x,y=position.y}),"Portal build failed");
            Require(game.Execute(0,new PlayerCommand{kind=CommandKind.Refresh}),"Portal refresh failed");AdvanceTo(RoundPhase.Combat);for(int ticks=0;ticks<40&&!game.Boards[2].Shots.Any(s=>s.kind==TowerKind.Sporeborn&&s.remaining>.4f);ticks++)game.Tick(.05f);Publish();Require(b.Gold==StartGold+5,"Initial payout wrong");stage=3;
        }
        if(stage==3&&b.Income==7)
        {
            Require(b.Gold==StartGold+1,"Repeated card purchase or duplicate replay wrong");game.Tick(.05f);Require(b.Queued==0,"Combat purchases did not dispatch");Publish();stage=4;
        }
        if(stage==4&&File.Exists(output+"-shop.ok"))
        {
            if(!countdownHeld){
                for(int n=0;n<600&&game.Clock.Remaining>2.5f;n++)game.Tick(.05f);
                Publish();countdownHeld=true;next=Time.unscaledTime+1;return;
            }
            if(Time.unscaledTime<next||!File.Exists(output+"-countdown.ok"))return;
            Kill(2,100001);game.Tick(.05f);AdvanceTo(RoundPhase.Rest);
            Require(game.Targets[2]==-1&&game.Targets[0]==1&&game.Targets[1]==0,"Survivor ring wrong");Publish();stage=5;
        }
        if(stage==5&&File.Exists(output+"-rest.ok")){AdvanceTo(RoundPhase.Combat);Require(b.Gold==StartGold-22+defenseRewards,"Next payout wrong");stage=6;}
        if(stage==6&&b.Income==8&&b.Gold==StartGold-27+defenseRewards)
        {
            Require(b.Gold==StartGold-27+defenseRewards,"Skeleton and attack-only tank price wrong");Kill(0,100002);if(draw)Kill(1,100003);
            game.Tick(.05f);Require(game.Finished&&game.Winner==(draw?-1:1),"Result wrong");Publish();stage=7;
        }
        if(stage==7&&File.Exists(output+"-guest.ok"))
        {
            File.WriteAllText(output+"-host.ok",JsonUtility.ToJson(game.Summary("check")));
            Debug.Log("MP_SHOP_HOST_OK combat-only,repeat-cards,replay,income,survivor-ring,"+(draw?"draw":"winner"));next=Time.unscaledTime+1;stage=8;
        }
    }
    private void LateUpdate(){if(host&&stage==8&&Time.unscaledTime>=next){Application.Quit();enabled=false;}}
    private void CaptureResult()
    {
        var camera=Camera.main;var oldTarget=camera.targetTexture;
        var canvases=FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c=>c.isRootCanvas&&c.renderMode==RenderMode.ScreenSpaceOverlay).ToArray();
        foreach(var canvas in canvases){canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;}
        var texture=new RenderTexture(1280,720,24);texture.Create();camera.targetTexture=texture;
        Canvas.ForceUpdateCanvases();camera.Render();var oldActive=RenderTexture.active;RenderTexture.active=texture;
        var image=new Texture2D(1280,720,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();
        File.WriteAllBytes(output+"-result.png",image.EncodeToPNG());RenderTexture.active=oldActive;camera.targetTexture=oldTarget;
        foreach(var canvas in canvases)canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        Destroy(image);texture.Release();Destroy(texture);
    }
    private void BuyCard(string id)
    {
        var hud=runtime.GetComponent<MatchHud>();
        var offers=(MonsterDefinition[])typeof(MatchHud).GetField("monsterOffers",Private).GetValue(hud);
        int index=Array.FindIndex(offers,m=>m.id==id);Require(index>=0,"Missing monster card: "+id);
        while((int)typeof(MatchHud).GetField("monsterPage",Private).GetValue(hud)!=index/9)
            typeof(MatchHud).GetMethod("ChangeMonsterPage",Private).Invoke(hud,new object[]{1});
        var buttons=(UnityEngine.UI.Button[])typeof(MatchHud).GetField("monsterButtons",Private).GetValue(hud);
        Require(buttons[index%9].interactable&&buttons[index%9].gameObject.activeSelf,"Card unavailable: "+id);
        buttons[index%9].onClick.Invoke();
    }
    private void Solo()
    {
        var game=runtime.Engine;
        if(stage==0)
        {
            Require(!runtime.View.ShowOffense(),"Solo offense enabled during Build");AdvanceTo(RoundPhase.Combat);Require(runtime.View.ShowOffense(),"Solo offense failed");stage=1;
        }
        if(stage==1&&GameObject.Find("Monster Shop")!=null)
        {
            Require(runtime.View.IsOffense&&runtime.View.ViewedPlayer==0&&FindFirstObjectByType<TowerShop>().IsSpectating,"Solo mode did not hide defense shop");
            int gold=game.Boards[0].Gold;BuyCard("chicken");BuyCard("chicken");game.Tick(.05f);
            Require(game.Boards[0].Gold==gold-6&&game.Boards[0].Income==5,"Solo price or income wrong");
            Require(game.Boards[0].Minions.Concat(game.Boards[0].PendingCreatures).Count(m=>m.attacker==0)==2,"Solo repeats did not spawn");
            Publish();stage=2;
        }
        if(stage==2)
        {
            CaptureResult();File.Copy(output+"-result.png",output+"-shop.png",true);AdvanceTo(RoundPhase.Rest);stage=3;return;
        }
        if(stage==3&&!runtime.View.IsOffense)
        {
            Require(runtime.View.ViewedPlayer==0&&!FindFirstObjectByType<TowerShop>().IsSpectating&&!runtime.LocalCanSummon,"Solo defense not restored");
            File.WriteAllText(output+"-solo.ok","Solo offense, repeats, price, no income, defense restore passed");Debug.Log("SOLO_SHOP_OK");Application.Quit();enabled=false;
        }
    }
    private void Guest()
    {
        var summary=runtime.Summary;Require(summary.IsValid(3),"Invalid summary");
        if(stage==0&&summary.phase==RoundPhase.Build)
        {
            var snapshot=runtime.GetBoard(session.LocalBoard);if(snapshot==null||!runtime.View.IsReady)return;
            var shop=FindFirstObjectByType<TowerShop>();
            if(snapshot.openingRaisesRemaining>0)
            {
                if(snapshot.sequence==openingSequence)return;
                int offer=Array.FindIndex(snapshot.sold,v=>!v);Require(shop.GetPrice(offer)==0,"Remote opening price not free");
                if(snapshot.openingRaisesRemaining==5){CaptureResult();File.Copy(output+"-result.png",output+"-opening.png",true);}
                var tile=runtime.View.ViewedMap.GetComponentsInChildren<HexTile>().First(t=>Mathf.Approximately(t.SurfaceHeight,1)&&t.CanRaise);
                Require(shop.SelectOffer(offer)&&shop.TryPurchaseTile(tile),"Client starter-hex UI purchase failed");openingSequence=snapshot.sequence;return;
            }
            if(Enumerable.Range(0,9).All(i=>shop.GetOffer(i)==TowerShop.ShopItem.RaiseHex))return;
            Require(snapshot.gold==60&&snapshot.heights.Count(h=>h>1.01f)==5,"Free opening spent gold or wrong raised count");
            Require(snapshot.offers.Any(o=>o!=(int)OfferKind.RaiseHex)&&snapshot.sold.All(v=>!v),"Fifth placement did not auto-refresh remote shop");
            CaptureResult();File.Copy(output+"-result.png",output+"-normal-shop.png",true);File.WriteAllText(output+"-opening.ok","Five remote UI raises, gold unchanged at 60, free auto-refresh, normal shop passed");
            Require(!runtime.View.ShowOffense()&&!runtime.LocalCanSummon,"Offense enabled in Build");
            Require(GameObject.Find("Offense Lock")!=null,"Build lock indicator missing");
            runtime.Command(new PlayerCommand{kind=CommandKind.Summon});stage=1;
        }
        if(stage==1&&summary.phase==RoundPhase.PortalRotation)
        {
            Require(!runtime.View.ShowOffense(),"Offense enabled in portal");runtime.Command(new PlayerCommand{kind=CommandKind.Summon});stage=2;
        }
        if(stage==2&&summary.phase==RoundPhase.Combat)
        {
            Require(runtime.View.ShowOffense(),"Offense toggle failed");stage=3;
        }
        if(stage==3&&runtime.View.IsReady&&GameObject.Find("Monster Shop")!=null)
        {
            Require(runtime.View.IsOffense&&runtime.View.IsAttackTarget,"Wrong attack view");
            Require(runtime.View.ViewedMap.GetComponentsInChildren<HexTowerSlot>().Where(slot=>slot.Tower!=null).Select(slot=>TowerIdentity.Read(slot.Tower)).Distinct().Count()==22,"Client lost one of the 21 tower forms");
            Require(FindFirstObjectByType<TowerShop>().IsSpectating,"Enemy turret placement enabled");
            BuyCard("chicken");BuyCard("chicken");Raw(4);stage=4;
        }
        if(stage==4&&summary.players[1].income==7&&GameObject.Find("Monster Shop")!=null)
        {
            var mushroom=runtime.View.ViewedMap.GetComponentsInChildren<SporebornEffects>().FirstOrDefault();if(mushroom==null||mushroom.AttackCount<1)return;
            Require(mushroom.enabled,"Remote mushroom effects disabled");File.WriteAllText(output+"-sporeborn.ok","Remote mushroom model and purple shot effects passed");
            CaptureResult();File.Copy(output+"-result.png",output+"-shop.png",true);
            Require(runtime.View.ShowDefense()&&runtime.View.ViewedPlayer==1&&!runtime.View.IsOffense,"Defense toggle failed");
            stage=40;
        }
        if(stage==40&&runtime.View.IsReady)
        {
            var shop=FindFirstObjectByType<TowerShop>();Require(!shop.IsSpectating,"Defense shop not restored");
            int offer=Enumerable.Range(0,9).First(i=>shop.GetOffer(i)==TowerShop.ShopItem.JusticarWatchtower&&!shop.IsSold(i));
            var tile=runtime.View.ViewedMap.GetComponentsInChildren<HexTile>().First(t=>t.TowerSlot.CanBuild);
            Require(shop.SelectOffer(offer)&&shop.TryPurchaseTile(tile),"Client tower build failed");stage=41;
        }
        if(stage==41&&runtime.View.IsReady)
        {
            var snapshot=runtime.GetBoard(1);if(snapshot==null||snapshot.towers.Count(v=>v)!=1||snapshot.gold!=51)return;
            var shop=FindFirstObjectByType<TowerShop>();var tile=runtime.View.ViewedMap.GetComponentsInChildren<HexTile>().FirstOrDefault(t=>t.TowerSlot.Tower!=null);if(tile==null)return;
            Require(shop.OpenQuickUpgrade(tile),"Tower click upgrade panel failed");Require(shop.TryQuickUpgrade(),"Client one-click upgrade rejected");stage=42;
        }
        if(stage==42&&runtime.View.IsReady)
        {
            var snapshot=runtime.GetBoard(1);if(snapshot==null||!snapshot.towerLevels.Any(level=>level==2))return;
            Require(snapshot.gold==31,"Direct upgrade wrong price or duplicate charge");
            CaptureResult();File.Copy(output+"-result.png",output+"-quick-upgrade.png",true);
            Require(runtime.View.ShowOffense(),"Reopen offense failed");File.WriteAllText(output+"-shop.ok","Client tower panel and direct upgrade to Level 2 for 20 gold passed");stage=5;
        }
        if(stage==5&&summary.phase==RoundPhase.Combat&&summary.remaining<=3)
        {
            var heading=GameObject.Find("Notification Heading");
            if(heading!=null&&heading.GetComponent<UnityEngine.UI.Text>().text==Mathf.CeilToInt(summary.remaining).ToString())
            {CaptureResult();File.Copy(output+"-result.png",output+"-countdown.png",true);File.WriteAllText(output+"-countdown.ok","closing countdown rendered");}
        }
        if(stage==5&&summary.phase==RoundPhase.Rest&&runtime.View.IsReady)
        {
            Require(runtime.View.ViewedPlayer==2&&runtime.View.IsOffense&&!runtime.LocalCanSummon&&!runtime.View.ShowOffense(),"Fight close moved camera or allowed sending");
            Require(FindFirstObjectByType<TowerShop>().IsSpectating,"Enemy tower shop enabled");
            var hud=runtime.GetComponent<MatchHud>();Require(!hud.BuyMonster(0),"Closed shop bought monster");
            var title=GameObject.Find("Monster Shop Title");if(title==null||!title.GetComponent<UnityEngine.UI.Text>().text.Contains("Sending opens in"))return;
            Require(summary.secondsUntilSummon>summary.remaining,"Countdown omitted Portal duration");
            CaptureResult();File.Copy(output+"-result.png",output+"-rest-watching.png",true);
            File.WriteAllText(output+"-rest.ok","Enemy camera retained, closed cards, same-shop reopening countdown and next-target preview passed");stage=6;
        }
        if(stage==6&&summary.phase==RoundPhase.Combat)
        {
            Require(runtime.View.ViewedPlayer==2,"New Fight moved camera without a click");
            Require(!runtime.GetComponent<MatchHud>().BuyMonster(0),"Sent to previous target");
            Require(runtime.View.ShowOffense(),"Explicit switch to new target failed");stage=7;
        }
        if(stage==7&&runtime.View.IsReady&&GameObject.Find("Monster Shop")!=null){BuyCard("chicken");BuyCard("cat");stage=8;}
        if(stage==8&&summary.finished)
        {
            Require(summary.winner==(draw?-1:1),"Client result mismatch");Require(!runtime.LocalCanBuild&&!runtime.LocalCanSummon,"Finished purchases enabled");
            var result=GameObject.Find("Match Result");if(result==null)return;
            Require(result.GetComponentsInChildren<UnityEngine.UI.Text>().Any(t=>t.text==(draw?"DRAW":"VICTORY")),"Result label wrong");CaptureResult();
            File.WriteAllText(output+"-guest.ok",JsonUtility.ToJson(summary));Debug.Log("MP_SHOP_GUEST_OK enemy-board,own-gold,cards,paging,defense-restore,result");stage=9;
        }
        if(stage==9&&File.Exists(output+"-host.ok")){Application.Quit();enabled=false;}
    }
#if UNITY_EDITOR
    public static void Build()
    {
        var target=Path.Combine(Path.GetDirectoryName(Application.dataPath),"Build/MultiplayerCheck.exe");
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/ValleyTD/Multiplayer/Scenes/Multiplayer.unity","Assets/ValleyTD/Multiplayer/Board/Scenes/TowerDefense.unity"},locationPathName=target,target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development});
        Require(report.summary.result==UnityEditor.Build.Reporting.BuildResult.Succeeded,"Validation player build failed");EditorApplication.Exit(0);
    }
#endif
}
