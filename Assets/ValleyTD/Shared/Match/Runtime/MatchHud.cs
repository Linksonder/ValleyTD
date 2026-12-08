using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using ValleyTD.Match;

public sealed partial class MatchHud : MonoBehaviour
{
    private MatchRuntime runtime;
    private bool Seamless=>view!=null&&view.ViewedMap!=null&&view.ViewedMap.GetComponent<V2DetailScene>()!=null;
    private MatchBoardView view;
    private GameObject root;
    private readonly Text[] names=new Text[8],lives=new Text[8],targets=new Text[8];
    private readonly Image[] bars=new Image[8];
    private readonly Outline[] selected=new Outline[8];
    private readonly GameObject[] cards=new GameObject[8];
    private Text clock,detail,resultText,roundTrack,economy,incomeBalance,timerCaption,timerSeconds;
    private Button testSpeedButton;
    private Text testSpeedLabel;
    private RectTransform incomeCoinAnchor,walletCoinAnchor;
    private RectTransform timerFill;
    private Image timerFillImage;
    private MatchSummary timerSample;
    private float timerSampleAt;
    private HudIcon phaseIcon;
    private readonly HudIcon[] roundIcons=new HudIcon[8];
    private readonly Image[] roundSlots=new Image[8];
    private GameObject resultPanel;
    private bool resultDismissed;
    private RectTransform playerRail;
    private IslandAttackLinks islandLinks;
    private readonly PlayerIslandGraphic[] islandGraphics=new PlayerIslandGraphic[8];
    private readonly Text[] relations=new Text[8];
    private readonly GameObject[] shields=new GameObject[8];
    private Button offenseButton,defenseButton;
    private Text monsterGold,pageLabel,monsterTitle,offenseName,offenseStatus,modeHint,noticeHeading,noticeDetail;
    private Image towerTabLine,creepTabLine;
    private Image phaseBackground;
    private readonly Image[] roundUnderlines=new Image[8];
    private Outline offenseOutline;
    private GameObject offenseLock,phaseNotice;
    private CanvasGroup noticeFade;
    private RoundPhase? observedPhase;
    private bool previousCanOffense;
    private float noticeUntil,openPulseUntil;
    private string noticeTitle,noticeMessage;
    private const int MonsterSlots=5;
    private readonly Text[] monsterBadges=new Text[MonsterSlots];
    private GameObject monsterPanel;
    private readonly Button[] monsterButtons=new Button[MonsterSlots];
    private readonly Text[] monsterLabels=new Text[MonsterSlots];
    private readonly Image[] monsterIcons=new Image[MonsterSlots];
    private ValleyTD.Match.MonsterDefinition[] monsterOffers;
    private ValleyTD.Match.MonsterDefinition[] minionCatalog;
    private int monsterPage;
    private Button minionRefresh;
    private AudioSource minionAudio;
    private bool displayedOffense;
    private GameObject readonlyBanner;
    private MatchSummary displayedSummary;
    private int displayedPlayer=-1;
    private bool displayedReady;
    public void Initialize(MatchRuntime value,MatchBoardView boardView)
    {
        runtime=value;view=boardView;
        root=new GameObject("Match HUD",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));root.transform.SetParent(transform,false);
        var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=20;canvas.pixelPerfect=true;
        var scale=root.GetComponent<CanvasScaler>();scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scale.referenceResolution=new Vector2(1600,900);scale.matchWidthOrHeight=.5f;
        var phase=Panel("Match Clock",root.transform,new Color(.045f,.055f,.025f,.62f));Place(phase,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(-210,-58),new Vector2(210,-8));
        phaseBackground=phase.GetComponent<Image>();StyleStageSurface(phaseBackground,0);phaseBackground.sprite=CreateStageFadeSprite(true);phaseBackground.type=Image.Type.Simple;
        clock=Label("Phase",phase,20,TextAnchor.MiddleCenter);Place(clock.rectTransform,Vector2.zero,Vector2.one,new Vector2(6,20),new Vector2(-6,0));
        detail=Label("Portals",phase,12,TextAnchor.MiddleCenter);Place(detail.rectTransform,Vector2.zero,Vector2.one,new Vector2(6,1),new Vector2(-6,-26));
        roundTrack=Label("Stage rounds",root.transform,17,TextAnchor.MiddleCenter);
        Place(roundTrack.rectTransform,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(-340,-84),new Vector2(340,-59));
        roundTrack.gameObject.SetActive(false);detail.gameObject.SetActive(false);
        Place(phase,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(-270,-60),new Vector2(270,-12));
        Place(clock.rectTransform,Vector2.zero,new Vector2(.24f,1),new Vector2(36,4),new Vector2(0,-4));
        phaseIcon=HudIcon.Add(phase,HudIconKind.Build,new Color(1,.82f,.38f));
        Place(phaseIcon.rectTransform,Vector2.zero,Vector2.zero,new Vector2(12,46),new Vector2(39,73));
        phase.gameObject.AddComponent<TowerHover>().Content=()=>runtime.Summary==null?"Round progression":"Stage "+runtime.Summary.stage+" · Round "+runtime.Summary.stageSlot+" · "+runtime.Summary.roundKind+"\n"+runtime.Summary.phase+" · "+Mathf.CeilToInt(runtime.Summary.remaining)+" seconds";
        for(int i=0;i<8;i++)
        {
            int slot=i;var round=Panel("Round icon "+i,phase,new Color(.1f,.15f,.18f));
            Place(round,new Vector2(.035f+i*.12f,.12f),new Vector2(.145f+i*.12f,.88f),Vector2.zero,Vector2.zero);
            roundSlots[i]=round.GetComponent<Image>();roundIcons[i]=HudIcon.Add(round,HudIconKind.Attack,new Color(.55f,.62f,.65f),5);
                        StyleStageSurface(roundSlots[i],0);
            var underline=Panel("Current round underline",round,Color.clear);
            roundUnderlines[i]=underline.GetComponent<Image>();roundUnderlines[i].raycastTarget=false;
            Place(underline,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-16,0),new Vector2(16,2));
            Place(roundIcons[i].rectTransform,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(-9,-7),new Vector2(9,11));
            round.gameObject.AddComponent<TowerHover>().Content=()=>runtime.Summary?.stageRounds!=null&&slot<runtime.Summary.stageRounds.Length?"Round "+(slot+1)+" · "+runtime.Summary.stageRounds[slot]:"Round "+(slot+1);
        }
        clock.gameObject.SetActive(false);phaseIcon.gameObject.SetActive(true);
        var timeline=Panel("Round timeline",root.transform,new Color(.025f,.04f,.055f,.98f));
        Place(timeline,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(-270,-94),new Vector2(270,-66));
        var countdownTrack=Panel("Countdown track",timeline,Color.clear);countdownTrack.GetComponent<Image>().raycastTarget=false;
        Place(countdownTrack,Vector2.zero,Vector2.one,new Vector2(2,2),new Vector2(-2,-2));
        timerFill=Panel("Time remaining",countdownTrack,new Color(.2f,.48f,.43f));timerFillImage=timerFill.GetComponent<Image>();timerFillImage.raycastTarget=false;
        Place(timerFill,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
        timerCaption=Label("Current round name",timeline,14,TextAnchor.MiddleLeft);Place(timerCaption.rectTransform,Vector2.zero,Vector2.one,new Vector2(10,0),new Vector2(-64,0));
        timerSeconds=Label("Seconds left",timeline,15,TextAnchor.MiddleRight);Place(timerSeconds.rectTransform,new Vector2(1,0),Vector2.one,new Vector2(-58,0),new Vector2(-10,0));
        timeline.gameObject.AddComponent<TowerHover>().Content=()=>runtime.Summary?.finished==true?"Match complete":"Time until the next phase. Preparation and the next wave start on schedule, even with enemies still on the map.";
        // Borderless stage heading above a quiet row of round icons.
        Place(phase,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(-280,-80),new Vector2(280,0));
        timeline.SetParent(phase,false);
        Place(timeline,new Vector2(0,1),Vector2.one,new Vector2(278,-28),new Vector2(-60,-18));
        StyleStageSurface(timeline.GetComponent<Image>(),5);timeline.GetComponent<Image>().color=new Color(1,1,1,.18f);
        StyleStageSurface(timerFillImage,5);
        timerCaption.transform.SetParent(phase,false);timerSeconds.transform.SetParent(phase,false);
        timerCaption.fontSize=19;timerCaption.fontStyle=FontStyle.Normal;timerCaption.resizeTextForBestFit=true;
        Place(timerCaption.rectTransform,new Vector2(0,1),Vector2.one,new Vector2(50,-42),new Vector2(-290,-4));
        timerSeconds.fontSize=20;timerSeconds.resizeTextForBestFit=false;
        Place(timerSeconds.rectTransform,Vector2.one,Vector2.one,new Vector2(-56,-42),new Vector2(-10,-4));
        var stageFont=PlaytestUi.SoftFont;
        timerCaption.font=stageFont;timerCaption.resizeTextMaxSize=19;
        timerSeconds.font=stageFont;timerSeconds.fontSize=17;
        var divider=Panel("Stage divider",phase,Color.clear);
        var dividerImage=divider.GetComponent<Image>();dividerImage.sprite=CreateStageFadeSprite(false);dividerImage.color=new Color(1,.88f,.58f,.35f);dividerImage.raycastTarget=false;
        Place(divider,new Vector2(0,1),Vector2.one,new Vector2(0,-45),new Vector2(0,-44));
        var wallet=Panel("Shop economy",root.transform,new Color(.045f,.055f,.025f,.48f));PlaytestUi.CleanShopSurface(wallet.GetComponent<Image>());
        Place(wallet,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-107,181),new Vector2(107,219));
        var income=Panel("Passive income",wallet,Color.clear);Place(income,new Vector2(.56f,0),Vector2.one,Vector2.zero,Vector2.zero);
        var incomeCoin=HudIcon.Add(income,HudIconKind.Coin,new Color(.7f,.9f,.45f));Place(incomeCoin.rectTransform,new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(10,-8),new Vector2(26,8));
        incomeBalance=Label("Income amount",income,18,TextAnchor.MiddleLeft);incomeBalance.color=new Color(.75f,.94f,.55f);Place(incomeBalance.rectTransform,Vector2.zero,Vector2.one,new Vector2(36,0),new Vector2(-4,0));
        income.gameObject.AddComponent<TowerHover>().Content=()=>runtime.Summary==null?"Passive income":"Passive income: +"+runtime.Summary.players[runtime.Session.LocalBoard].income+" gold\nPaid once at the start of every round. Buying income units increases this amount.";
        var arrow=HudIcon.Add(wallet,HudIconKind.ChevronRight,new Color(.8f,.7f,.42f));Place(arrow.rectTransform,new Vector2(.44f,.5f),new Vector2(.44f,.5f),new Vector2(-7,-7),new Vector2(7,7));
        var total=Panel("Total gold",wallet,Color.clear);Place(total,Vector2.zero,new Vector2(.56f,1),Vector2.zero,Vector2.zero);
        var totalCoin=HudIcon.Add(total,HudIconKind.Coin,new Color(1,.8f,.25f));Place(totalCoin.rectTransform,new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(10,-9),new Vector2(28,9));
        arrow.gameObject.SetActive(false);incomeCoinAnchor=incomeCoin.rectTransform;walletCoinAnchor=totalCoin.rectTransform;
        economy=Label("Spendable gold",total,20,TextAnchor.MiddleLeft);Place(economy.rectTransform,Vector2.zero,Vector2.one,new Vector2(39,0),new Vector2(-7,0));
        economy.font=incomeBalance.font=PlaytestUi.SoftFont;economy.alignByGeometry=incomeBalance.alignByGeometry=true;
        total.gameObject.AddComponent<TowerHover>().Content=()=>runtime.Summary==null?"Total gold":"Total gold: "+runtime.Summary.players[runtime.Session.LocalBoard].gold+"\nAvailable to spend on towers, upgrades and units.";
        var speedControl=Panel("Test simulation speed",root.transform,new Color(.09f,.14f,.18f,.97f));
        Place(speedControl,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(290,-72),new Vector2(350,-34));
        testSpeedButton=speedControl.gameObject.AddComponent<Button>();testSpeedButton.onClick.AddListener(runtime.CycleTestSpeed);
        testSpeedLabel=Label("Speed multiplier",speedControl,16,TextAnchor.MiddleCenter);Place(testSpeedLabel.rectTransform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
        speedControl.gameObject.AddComponent<TowerHover>().Content=()=>"Testing speed: "+runtime.SimulationSpeed+"×\n"+(runtime.Session.IsAuthority?"Click to cycle 1× / 2× / 4× / 8× for everyone.":"Controlled by the host; all players share the same speed.");
        var players=Panel("Island attack ring",root.transform,Color.clear);playerRail=players;
        Place(players,new Vector2(1,0),new Vector2(1,0),new Vector2(-264,18),new Vector2(-14,268));
        var links=new GameObject("Attack links",typeof(RectTransform),typeof(CanvasRenderer),typeof(IslandAttackLinks));links.transform.SetParent(players,false);
        Place((RectTransform)links.transform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
        islandLinks=links.GetComponent<IslandAttackLinks>();islandLinks.raycastTarget=false;
        for(int id=0;id<8;id++)
        {
            int player=id;var card=Panel("Player island "+id,players,Color.clear);cards[id]=card.gameObject;
            card.GetComponent<Image>().color=new Color(.045f,.055f,.025f,.58f);PlaytestUi.CleanShopSurface(card.GetComponent<Image>());
            var button=card.gameObject.AddComponent<Button>();button.transition=Selectable.Transition.None;button.navigation=new Navigation{mode=Navigation.Mode.None};button.onClick.AddListener(()=>runtime.ShowPlayerBoard(player));
            card.gameObject.AddComponent<TowerHover>().Content=()=>PlayerHint(player);
            var terrain=new GameObject("Floating island",typeof(RectTransform),typeof(CanvasRenderer),typeof(PlayerIslandGraphic));terrain.transform.SetParent(card,false);
            Place((RectTransform)terrain.transform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
            islandGraphics[id]=terrain.GetComponent<PlayerIslandGraphic>();islandGraphics[id].raycastTarget=false;islandGraphics[id].enabled=false;
            selected[id]=card.gameObject.AddComponent<Outline>();selected[id].effectColor=new Color(1,.76f,.20f,.75f);selected[id].effectDistance=new Vector2(1.5f,-1.5f);
            var badge=Panel("Player emblem",card,new Color(.07f,.17f,.25f));
            Place(badge,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(-17,-18),new Vector2(17,16));
            badge.gameObject.SetActive(false);HudIcon.Add(badge,id==runtime.Session.LocalBoard?HudIconKind.Boss:HudIconKind.Star,new Color(1,.78f,.24f),7);
            var plate=Panel("Island name",card,Color.clear);
            Place(plate,new Vector2(0,.46f),Vector2.one,Vector2.zero,Vector2.zero);
            names[id]=Label("Name",plate,12,TextAnchor.MiddleCenter);Place(names[id].rectTransform,Vector2.zero,Vector2.one,new Vector2(5,2),new Vector2(-5,-2));
            var health=Panel("Island lives",card,Color.clear);
            Place(health,new Vector2(.5f,0),new Vector2(.5f,.48f),new Vector2(-37,0),new Vector2(37,0));
            var heart=HudIcon.Add(health,HudIconKind.Heart,new Color(1,.28f,.16f),0);
            Place(heart.rectTransform,new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(16,-5),new Vector2(26,5));
            lives[id]=Label("Lives",health,12,TextAnchor.MiddleCenter);Place(lives[id].rectTransform,Vector2.zero,Vector2.one,new Vector2(29,2),new Vector2(-5,-2));
            targets[id]=Label("Gold",card,11,TextAnchor.MiddleCenter);Place(targets[id].rectTransform,Vector2.zero,new Vector2(1,.16f),new Vector2(4,0),new Vector2(-4,0));targets[id].color=new Color(1,.82f,.40f);
        }
        var directionIcon=HudIcon.Add(players,HudIconKind.Direction,new Color(1,.83f,.4f,.8f),0);
        Place(directionIcon.rectTransform,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(-12,-12),new Vector2(12,12));
        var modes=Panel("Combat Modes",root.transform,new Color(.045f,.055f,.025f,.62f));
        Place(modes,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-160,125),new Vector2(160,162));
        defenseButton=ModeButton("Defense",modes,0,()=>{if(Seamless)view.SendingPanelOpen=false;else view.ShowDefense();});
        offenseButton=ModeButton("Offense",modes,.5f,()=>{if(Seamless)view.SendingPanelOpen=true;else view.ShowOffense();});
        PlaytestUi.CleanShopSurface(modes.GetComponent<Image>(),true);
        modes.GetComponent<Image>().color=new Color(.045f,.055f,.025f,.72f);
        PlaytestUi.CleanShopSurface(defenseButton.GetComponent<Image>());
        PlaytestUi.CleanShopSurface(offenseButton.GetComponent<Image>());
        towerTabLine=CreateShopTabLine(defenseButton);creepTabLine=CreateShopTabLine(offenseButton);
        var towerGlyph=HudIcon.Add(defenseButton.transform,HudIconKind.Build,new Color(1,.82f,.32f),0);
        Place(towerGlyph.rectTransform,new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(22,-8),new Vector2(38,8));
        var creepGlyph=HudIcon.Add(offenseButton.transform,HudIconKind.Paw,new Color(.8f,.82f,.75f),0);
        Place(creepGlyph.rectTransform,new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(22,-8),new Vector2(38,8));
        BuildPhaseFeedback();
        BuildMonsterShop();
        defenseButton.GetComponentInChildren<Text>(true).text="Towers";Place(defenseButton.GetComponentInChildren<Text>(true).rectTransform,Vector2.zero,Vector2.one,new Vector2(34,0),new Vector2(-4,0));offenseName.text="Creeps";Place(offenseName.rectTransform,Vector2.zero,Vector2.one,new Vector2(34,0),new Vector2(-4,0));offenseStatus.gameObject.SetActive(false);modeHint.gameObject.SetActive(false);offenseLock.SetActive(false);
        
        
        defenseButton.gameObject.AddComponent<TowerHover>().Content=()=>"Tower shop · Build your defense";
        detail.gameObject.SetActive(false);

        var result=Panel("Match Result",root.transform,new Color(.055f,.08f,.1f,.98f));
        Place(result,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(-230,-85),new Vector2(230,85));resultPanel=result.gameObject;
        resultText=Label("Result",result,28,TextAnchor.MiddleCenter);Place(resultText.rectTransform,Vector2.zero,Vector2.one,new Vector2(12,58),new Vector2(-12,-12));
        var back=Panel("Return to Menu",result,new Color(.22f,.35f,.3f));Place(back,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-110,16),new Vector2(110,54));
        back.gameObject.AddComponent<Button>().onClick.AddListener(()=>runtime.Session.ReturnToMenu());
        var backText=Label("Menu Label",back,18,TextAnchor.MiddleCenter);backText.text="Return to menu";Place(backText.rectTransform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
        var keep=Panel("Keep Watching",result,new Color(.16f,.20f,.22f));Place(keep,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(6,16),new Vector2(218,54));
        keep.gameObject.AddComponent<Button>().onClick.AddListener(()=>{resultDismissed=true;resultPanel.SetActive(false);});
        var keepText=Label("Watch Label",keep,16,TextAnchor.MiddleCenter);keepText.text="Keep spectating";Place(keepText.rectTransform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
        Place(back,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-218,16),new Vector2(-6,54));
        resultPanel.SetActive(false);
        var banner=Panel("Watching",root.transform,new Color(.08f,.12f,.15f,.95f));Place(banner,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-245,18),new Vector2(245,52));readonlyBanner=banner.gameObject;
        var text=Label("Read Only",banner,16,TextAnchor.MiddleCenter);text.text="Spectating · Read only";Place(text.rectTransform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
    }
    private void Update()
    {
        var summary=runtime.Summary;if(summary==null||runtime.Session.Phase!=MatchSession.SessionPhase.Playing||runtime.Session.LocalBoard<0)return;
        int hotkey=PlaytestUi.ShopSlotHotkey();
        if(hotkey>=0&&!view.BlocksShopHotkeys&&monsterPanel!=null&&monsterPanel.activeInHierarchy&&monsterButtons[hotkey].IsInteractable())BuyMonster(hotkey);
        UpdateFeedbackAnimations();ObservePurchases(summary);ObserveIncome(summary);
        UpdatePhaseFeedback(summary);UpdateShopTabs();UpdateRoundTimeline(summary);testSpeedButton.interactable=runtime.CanChangeTestSpeed;testSpeedLabel.text=summary.simulationSpeed+"×";
        // Static card state changes with summaries; feedback pulses animate every frame.
        if(ReferenceEquals(summary,displayedSummary)&&displayedPlayer==view.ViewedPlayer&&displayedReady==view.IsReady&&displayedOffense==(view.IsOffense||view.SendingPanelOpen))return;
        displayedSummary=summary;displayedPlayer=view.ViewedPlayer;displayedReady=view.IsReady;displayedOffense=view.IsOffense||view.SendingPanelOpen;
        string phase=summary.phase==RoundPhase.Build?"DEFENSE":summary.phase==RoundPhase.PortalRotation?"PORTAL ROTATION":summary.phase==RoundPhase.Combat?"FIGHT · OFFENSE OPEN":"DEFENSE";
        int displayRound=summary.phase==RoundPhase.Build||summary.phase==RoundPhase.Rest?summary.round+1:summary.round;
        if(Seamless)phase=summary.phase==RoundPhase.Combat?"SENDING OPEN":summary.phase==RoundPhase.PortalRotation?"PORTAL ROTATION":"BUILD";
        clock.text=phase+"  ·  "+Mathf.CeilToInt(summary.remaining)+"s  ·  Wave "+displayRound;
        if(summary.staged)
        {
            clock.text=summary.stage+"-"+summary.stageSlot+"  "+Mathf.CeilToInt(summary.remaining);
            phaseIcon.Kind=summary.phase==RoundPhase.Build||summary.phase==RoundPhase.Rest?HudIconKind.Build:RoundGlyph(summary.roundKind);phaseIcon.SetVerticesDirty();
            for(int i=0;i<8;i++)
            {
                bool present=summary.stageRounds!=null&&i<summary.stageRounds.Length;roundSlots[i].gameObject.SetActive(present);if(!present)continue;
                bool active=i==summary.stageSlot-1;
                float roundX=(i-(summary.stageRounds.Length-1)*.5f)*44;
                Place(roundSlots[i].rectTransform,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(roundX-17,2),new Vector2(roundX+17,32));
                roundIcons[i].Kind=RoundGlyph(summary.stageRounds[i]);roundIcons[i].color=active?new Color(1,.82f,.32f):new Color(.78f,.8f,.72f,.48f);roundIcons[i].SetVerticesDirty();
                roundSlots[i].color=Color.clear;roundUnderlines[i].color=active?new Color(1,.82f,.32f):Color.clear;
            }
            var labels=(summary.stageRounds??System.Array.Empty<StageRoundKind>()).Select(k=>k==StageRoundKind.Attack?"ATK":k.ToString().ToUpperInvariant()).ToArray();
            roundTrack.text=string.Join("  —  ",labels.Select((s,i)=>i==summary.stageSlot-1?"["+s+"]":s));
        }
        int local=runtime.Session.LocalBoard;var me=summary.players[local];economy.text=me.gold.ToString();incomeBalance.text="+"+me.income;
        resultPanel.SetActive(summary.finished&&!resultDismissed);
        resultText.text=summary.winner<0?"DRAW":summary.winner==local&&!me.bot?"VICTORY":"WINNER: "+summary.players[Mathf.Max(0,summary.winner)].name;
        if(summary.finished)clock.text="MATCH COMPLETE";
        string targetName=me.target<0||summary.players[me.target].eliminated?"Awaiting survivor":summary.players[me.target].name;
        string incomingName=me.incoming<0?"—":summary.players[me.incoming].name;
        detail.text=summary.players.Length==1?"Solo · Income "+me.income:(me.eliminated?"Eliminated · Click a player to spectate":(summary.phase==RoundPhase.Combat?"Attack: ":"NEXT ATTACK: ")+targetName+" · DEFEND vs "+incomingName);
        if(summary.finished)detail.text=summary.winner<0?"No survivors · Draw":summary.players[summary.winner].name+" wins";
        for(int i=0;i<8;i++)
        {
            cards[i].SetActive(i<summary.players.Length);if(i>=summary.players.Length)continue;var player=summary.players[i];
            names[i].text=i==local?"You":player.name;names[i].color=i==local?new Color(1,.87f,.49f):Color.white;
            lives[i].text=player.eliminated?"OUT":player.lives.ToString();
            selected[i].enabled=i==local;
            islandGraphics[i].SetState(i==local,view.ViewedPlayer==i,player.eliminated);
            targets[i].text=player.gold+" gold";targets[i].gameObject.SetActive(false);
        }
        ArrangePortalOrder(summary,local);
        bool watching=(view.ViewedPlayer!=local&&!view.IsOffense)||me.bot||me.eliminated;
        readonlyBanner.SetActive(watching&&view.ViewedPlayer==local);
        readonlyBanner.GetComponentInChildren<Text>(true).text="WATCHING "+summary.players[view.ViewedPlayer].name+" · Click a player to switch";
        defenseButton.interactable=!me.bot&&!me.eliminated&&!summary.finished;
        offenseButton.interactable=!me.bot&&!me.eliminated&&!summary.finished;
        defenseButton.GetComponent<Image>().color=!view.IsOffense&&view.ViewedPlayer==local?new Color(.22f,.38f,.3f):new Color(.14f,.18f,.22f);

        monsterPanel.SetActive((Seamless?view.SendingPanelOpen:view.ViewedPlayer!=local||view.IsOffense)&&view.IsReady);
        defenseButton.GetComponentInChildren<Text>(true).text="Towers";
        if(view.ViewedPlayer!=local&&!me.eliminated&&!me.bot)defenseButton.GetComponent<Image>().color=new Color(.32f,.29f,.12f);
        RefreshMonsterShop();UpdateShopTabs();
    }
    private void UpdateRoundTimeline(MatchSummary summary)
    {
        if(!ReferenceEquals(timerSample,summary)){timerSample=summary;timerSampleAt=Time.unscaledTime;}
        float remaining=summary.finished?0:Mathf.Max(0,summary.remaining-(Time.unscaledTime-timerSampleAt)*summary.simulationSpeed);
        float fraction=summary.finished?0:Mathf.Clamp01(remaining/Mathf.Max(.01f,summary.phaseDuration));
        timerFill.anchorMax=new Vector2(fraction,1);
        bool building=summary.phase==RoundPhase.Build||summary.phase==RoundPhase.Rest;
        timerFillImage.color=new Color(1,.79f,.31f);
        string stage=string.IsNullOrEmpty(summary.stageName)?"Stage "+summary.stage:summary.stageName;
        string action=building?"Preparation":summary.roundKind==StageRoundKind.Gift?"Gift":summary.roundKind==StageRoundKind.Boss?"Boss":summary.roundKind==StageRoundKind.Portal?"Portal":"Attack";
        timerCaption.text=summary.finished?"MATCH COMPLETE":summary.round==0&&!building?"Opening gift":stage+" – "+action;
        timerSeconds.text=summary.finished?"":Mathf.CeilToInt(remaining)+"s";
    }
    private void BuildPhaseFeedback()
    {
        offenseName=offenseButton.transform.Find("Offense Label").GetComponent<Text>();Place(offenseName.rectTransform,new Vector2(.12f,.43f),Vector2.one,Vector2.zero,Vector2.zero);
        offenseStatus=Label("Offense Availability",offenseButton.transform,12,TextAnchor.MiddleCenter);Place(offenseStatus.rectTransform,Vector2.zero,new Vector2(1,.46f),new Vector2(3,0),new Vector2(-3,0));
        var colors=offenseButton.colors;colors.disabledColor=Color.white;colors.fadeDuration=.15f;offenseButton.colors=colors;
        offenseOutline=offenseButton.gameObject.AddComponent<Outline>();offenseOutline.effectDistance=new Vector2(2,2);
        var locked=Panel("Offense Lock",offenseButton.transform,Color.clear);offenseLock=locked.gameObject;Place(locked,new Vector2(.12f,.55f),new Vector2(.12f,.55f),new Vector2(-8,-9),new Vector2(8,9));
        var shackle=Panel("Lock Shackle",locked,new Color(.55f,.6f,.65f));Place(shackle,new Vector2(.25f,.48f),new Vector2(.75f,.96f),Vector2.zero,Vector2.zero);
        var hole=Panel("Lock Hole",shackle,new Color(.075f,.085f,.1f));Place(hole,new Vector2(.25f,0),new Vector2(.75f,.73f),Vector2.zero,Vector2.zero);
        var body=Panel("Lock Body",locked,new Color(.55f,.6f,.65f));Place(body,new Vector2(.12f,.08f),new Vector2(.88f,.6f),Vector2.zero,Vector2.zero);
        foreach(var image in locked.GetComponentsInChildren<Image>())image.raycastTarget=false;
        offenseButton.gameObject.AddComponent<TowerHover>().Content=()=>runtime.LocalCanSummon?"Buy during Preparation to queue units for the next attack. Buy during Fight to send immediately.":"Sending opens in "+Mathf.CeilToInt(runtime.Summary.secondsUntilSummon)+"s. You can keep watching this board; Offense switches to your current attack target.";
        modeHint=Label("Buying Window Status",root.transform,14,TextAnchor.MiddleCenter);Place(modeHint.rectTransform,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-330,224),new Vector2(330,244));
        var notice=Panel("Phase Notification",root.transform,new Color(.035f,.045f,.06f,.95f));phaseNotice=notice.gameObject;notice.GetComponent<Image>().raycastTarget=false;
        Place(notice,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(-240,-148),new Vector2(240,-70));noticeFade=notice.gameObject.AddComponent<CanvasGroup>();noticeFade.blocksRaycasts=false;noticeFade.interactable=false;
        noticeHeading=Label("Notification Heading",notice,24,TextAnchor.MiddleCenter);Place(noticeHeading.rectTransform,new Vector2(0,.3f),Vector2.one,new Vector2(8,0),new Vector2(-8,0));
        noticeDetail=Label("Notification Detail",notice,14,TextAnchor.MiddleCenter);Place(noticeDetail.rectTransform,Vector2.zero,new Vector2(1,.34f),new Vector2(8,0),new Vector2(-8,0));phaseNotice.SetActive(false);
    }
    private void Notify(string title,string message)
    {noticeTitle=title;noticeMessage=message;noticeUntil=Time.unscaledTime+2.2f;}
    private void UpdatePhaseFeedback(MatchSummary summary)
    {
        if(Seamless)
        {
            offenseName.text="Creeps";offenseStatus.text=summary.finished?"Match complete":runtime.LocalCanSummon?"Sending open":summary.staged&&summary.roundKind==StageRoundKind.Gift&&summary.phase==RoundPhase.Combat?"Gift round":"Opens in "+Mathf.CeilToInt(summary.secondsUntilSummon)+"s";
            offenseLock.SetActive(false);offenseOutline.enabled=view.SendingPanelOpen;
            offenseButton.GetComponent<Image>().color=view.SendingPanelOpen?new Color(.4f,.25f,.1f):new Color(.14f,.18f,.22f);
            return;
        }
        var me=summary.players[runtime.Session.LocalBoard];bool can=view.CanUseOffense;int seconds=Mathf.Max(1,Mathf.CeilToInt(summary.remaining));bool closing=can&&summary.remaining<=5;
        if(observedPhase!=summary.phase)
        {
            var previous=observedPhase;observedPhase=summary.phase;
            if(!summary.finished&&!me.bot&&!me.eliminated)
            {
                if(summary.phase==RoundPhase.Combat){Notify("MONSTER BUYING OPEN","Offense is available · Towers can still be built in Defense");openPulseUntil=Time.unscaledTime+1.5f;}
                else if(previous==RoundPhase.Combat)Notify("SENDING CLOSED","Keep watching · Next attack: "+(me.target<0?"Awaiting survivor":summary.players[me.target].name));
                else if(summary.phase==RoundPhase.PortalRotation)Notify("PORTALS ROTATING","Tower building stays open · Monster buying opens next");
                else Notify("PREPARATION","Build and upgrade · Sending opens with the next attack");
            }
        }
        else if(previousCanOffense&&!can&&summary.phase==RoundPhase.Combat&&!summary.finished)
            Notify(me.eliminated?"ELIMINATED":"TARGET ELIMINATED",me.eliminated?"Select another player to spectate":"Offense closed · Return to Defense");
        previousCanOffense=can;
        string locked=summary.finished?"Match complete":me.eliminated||me.bot?"Spectating":summary.phase==RoundPhase.Combat?"No living target":"Opens in "+Mathf.CeilToInt(summary.secondsUntilSummon)+"s";
        offenseStatus.text=can?(closing?$"CLOSES IN {seconds}s":view.IsOffense&&!view.IsReady?"Loading enemy board...":$"Buy monsters · {seconds}s"):locked;
        offenseStatus.color=can?new Color(1,.87f,.62f):new Color(.56f,.6f,.65f);offenseName.color=can?Color.white:new Color(.56f,.6f,.65f);offenseLock.SetActive(!can);offenseOutline.enabled=can;
        float pulse=.5f+.5f*Mathf.Sin(Time.unscaledTime*8);bool pulsing=closing||can&&Time.unscaledTime<openPulseUntil;
        var baseColor=view.IsOffense?new Color(.65f,.23f,.09f):new Color(.4f,.16f,.07f);
        offenseButton.GetComponent<Image>().color=can?(pulsing?Color.Lerp(baseColor,new Color(.8f,.46f,.12f),pulse*.6f):baseColor):new Color(.075f,.085f,.1f);
        offenseOutline.effectColor=Color.Lerp(new Color(1,.55f,.12f),new Color(1,.9f,.4f),pulsing?pulse:0);offenseButton.transform.localScale=Vector3.one*(pulsing?1+.025f*pulse:1);
        phaseBackground.color=new Color(.045f,.055f,.025f,.62f);
        modeHint.text=summary.finished?"MATCH COMPLETE":can?(closing?$"MONSTER BUYING CLOSES IN {seconds}s":$"MONSTER BUYING OPEN · {seconds}s LEFT"):me.eliminated||me.bot?"SPECTATING · READ ONLY":summary.phase==RoundPhase.Combat?"TARGET ELIMINATED · OFFENSE CLOSED":summary.phase==RoundPhase.PortalRotation?"PORTALS ROTATING · TOWERS AVAILABLE":"SENDING OPENS IN "+Mathf.CeilToInt(summary.secondsUntilSummon)+"s · TOWERS AVAILABLE AT HOME";
        modeHint.color=can?new Color(1,.78f,.35f):new Color(.7f,.76f,.78f);
        bool countdown=can&&summary.remaining<=3;bool toast=Time.unscaledTime<noticeUntil;
        phaseNotice.SetActive(!summary.finished&&(countdown||toast));
        if(countdown){noticeHeading.fontSize=42;noticeHeading.text=seconds.ToString();noticeDetail.text="Monster buying closes";noticeHeading.color=new Color(1,.75f,.25f);noticeFade.alpha=1;}
        else if(toast){noticeHeading.fontSize=23;noticeHeading.text=noticeTitle;noticeDetail.text=noticeMessage;noticeHeading.color=new Color(1,.85f,.5f);noticeFade.alpha=Mathf.Clamp01((noticeUntil-Time.unscaledTime)/.35f);}
    }
    private Image CreateShopTabLine(Button button)
    {
        var line=Panel("Active shop tab",button.transform,Color.clear);line.GetComponent<Image>().raycastTarget=false;
        Place(line,new Vector2(0,0),new Vector2(1,0),new Vector2(10,0),new Vector2(-10,3));
        return line.GetComponent<Image>();
    }
    private void UpdateShopTabs()
    {
        bool creeps=Seamless?view.SendingPanelOpen:view.IsOffense||view.ViewedPlayer!=runtime.Session.LocalBoard;
        defenseButton.GetComponent<Image>().color=Color.clear;offenseButton.GetComponent<Image>().color=Color.clear;
        offenseOutline.enabled=false;offenseLock.SetActive(false);offenseButton.transform.localScale=Vector3.one;
        var gold=new Color(1,.82f,.32f);var muted=new Color(.85f,.86f,.8f);
        towerTabLine.color=creeps?Color.clear:gold;creepTabLine.color=creeps?gold:Color.clear;
        var towerText=defenseButton.GetComponentInChildren<Text>(true);towerText.color=creeps?muted:gold;towerText.font=PlaytestUi.SoftFont;towerText.fontSize=16;towerText.resizeTextForBestFit=false;towerText.alignByGeometry=true;
        offenseName.text="Creeps";offenseName.color=creeps?gold:muted;offenseName.font=PlaytestUi.SoftFont;offenseName.fontSize=16;offenseName.resizeTextForBestFit=false;offenseName.alignByGeometry=true;
    }
    private Button ModeButton(string name,Transform parent,float left,UnityEngine.Events.UnityAction action)
    {
        var panel=Panel(name,parent,new Color(.14f,.18f,.22f));Place(panel,new Vector2(left,0),new Vector2(left+.5f,1),new Vector2(3,3),new Vector2(-3,-3));
        var button=panel.gameObject.AddComponent<Button>();button.onClick.AddListener(action);button.navigation=new Navigation{mode=Navigation.Mode.None};
        var label=Label(name+" Label",panel,18,TextAnchor.MiddleCenter);label.text=name.ToUpperInvariant();Place(label.rectTransform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);return button;
    }
    private void BuildMonsterShop()
    {
        monsterOffers=runtime.Catalog.Entries.Select(e=>e.CreateDefinition()).Where(m=>runtime.Session.PlayerCount==1?m.solo.enabled:m.multiplayer.enabled).OrderBy(m=>m.multiplayer.tier).ThenBy(m=>runtime.Session.PlayerCount==1?m.solo.price:m.multiplayer.price).ThenBy(m=>m.id).ToArray();
        minionCatalog=monsterOffers;
        var panel=Panel("Monster Shop",root.transform,new Color(.07f,.09f,.12f,.96f));monsterPanel=panel.gameObject;PlaytestUi.ShapeShopBody(panel.GetComponent<Image>());panel.GetComponent<Image>().color=new Color(.045f,.055f,.025f,.72f);
        Place(panel,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-395,26),new Vector2(395,130));
        monsterTitle=Label("Monster Shop Title",panel,17,TextAnchor.MiddleLeft);monsterTitle.text="OFFENSE · Click a card to send one monster";Place(monsterTitle.rectTransform,new Vector2(0,.82f),new Vector2(.52f,1),new Vector2(18,0),new Vector2(0,-4));
        monsterGold=Label("Monster Gold",panel,22,TextAnchor.MiddleRight);Place(monsterGold.rectTransform,new Vector2(.52f,.82f),new Vector2(.76f,1),Vector2.zero,new Vector2(-12,-4));
        var previous=ModeButton("<",panel,.76f,()=>runtime.Command(new PlayerCommand{kind=CommandKind.RefreshMinions}));Place((RectTransform)previous.transform,new Vector2(.77f,.84f),new Vector2(.82f,.98f),Vector2.zero,Vector2.zero);
        pageLabel=Label("Monster Page",panel,15,TextAnchor.MiddleCenter);Place(pageLabel.rectTransform,new Vector2(.82f,.82f),new Vector2(.94f,1),Vector2.zero,Vector2.zero);
        var next=ModeButton(">",panel,.94f,()=>ChangeMonsterPage(1));Place((RectTransform)next.transform,new Vector2(.94f,.84f),new Vector2(.99f,.98f),Vector2.zero,Vector2.zero);
        for(int i=0;i<MonsterSlots;i++)
        {
            int slot=i;var card=Panel("Monster Card "+i,panel,new Color(.15f,.18f,.23f));
            Place(card,new Vector2(i/(float)MonsterSlots,0),new Vector2((i+1)/(float)MonsterSlots,1),new Vector2(3,5),new Vector2(-3,-5));
            PlaytestUi.CleanShopSurface(card.GetComponent<Image>());card.GetComponent<Image>().color=Color.clear;
            monsterButtons[i]=card.gameObject.AddComponent<Button>();monsterButtons[i].onClick.AddListener(()=>BuyMonster(slot));monsterButtons[i].navigation=new Navigation{mode=Navigation.Mode.None};
            var portrait=Panel("Monster Portrait",card,Color.white);Place(portrait,new Vector2(0,.35f),Vector2.one,new Vector2(3,2),new Vector2(-3,-3));monsterIcons[i]=portrait.GetComponent<Image>();monsterIcons[i].preserveAspect=true;monsterIcons[i].raycastTarget=false;
            monsterLabels[i]=Label("Monster Card Label",card,14,TextAnchor.MiddleCenter);Place(monsterLabels[i].rectTransform,Vector2.zero,new Vector2(1,.35f),new Vector2(3,2),new Vector2(-3,0));
            var badge=Panel("Monster Role Badge",card,new Color(.025f,.035f,.05f,.92f));badge.GetComponent<Image>().raycastTarget=false;Place(badge,new Vector2(.04f,.85f),new Vector2(.96f,.98f),Vector2.zero,Vector2.zero);
            monsterBadges[i]=Label("Monster Role",badge,11,TextAnchor.MiddleCenter);Place(monsterBadges[i].rectTransform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
            card.gameObject.AddComponent<TowerHover>().Content=()=>MonsterDetails(slot);
        }
        monsterTitle.gameObject.SetActive(false);monsterGold.gameObject.SetActive(false);pageLabel.gameObject.SetActive(false);
        previous.GetComponentInChildren<Text>(true).gameObject.SetActive(false);next.GetComponentInChildren<Text>(true).gameObject.SetActive(false);
        Place((RectTransform)previous.transform,Vector2.zero,Vector2.zero,new Vector2(-36,0),new Vector2(-4,36));
        Place((RectTransform)next.transform,new Vector2(1,0),new Vector2(1,0),new Vector2(4,0),new Vector2(36,36));
        HudIcon.Add(previous.transform,HudIconKind.ChevronLeft,Color.white,9);HudIcon.Add(next.transform,HudIconKind.ChevronRight,Color.white,9);
        minionRefresh=previous;
        previous.GetComponentInChildren<HudIcon>().Kind=HudIconKind.Refresh;
        previous.gameObject.AddComponent<TowerHover>().Content=()=>"Refresh minions · "+runtime.Session.Rules.refreshPrice+" gold\nFind new creatures and replenish stock.";
        next.gameObject.SetActive(false);
        next.gameObject.AddComponent<TowerHover>().Content=()=>"Next monsters · Page "+(monsterPage+1);
        for(int i=0;i<MonsterSlots;i++)
        {
            monsterLabels[i].gameObject.SetActive(true);monsterBadges[i].transform.parent.gameObject.SetActive(false);
            Place(monsterIcons[i].rectTransform,new Vector2(0,.3f),Vector2.one,new Vector2(3,3),new Vector2(-3,-3));
            if(i<MonsterSlots)
            {
                var key=Label("Slot hotkey",monsterButtons[i].transform,13,TextAnchor.UpperLeft);key.text=(i+1).ToString();key.color=new Color(1,.83f,.38f);
                Place(key.rectTransform,new Vector2(0,1),new Vector2(0,1),new Vector2(5,-21),new Vector2(26,-3));
            }
        }
        monsterPanel.SetActive(false);
    }
    private int MonsterPageCount=>Mathf.Max(1,(monsterOffers.Length+MonsterSlots-1)/MonsterSlots);
    private void ChangeMonsterPage(int direction){monsterPage=(monsterPage+direction+MonsterPageCount)%MonsterPageCount;RefreshMonsterShop();}
    public bool BuyMonster(int slot)
    {
        int index=monsterPage*MonsterSlots+slot;
        var summary=runtime.Summary;if(summary==null)return false;
        int purchaseRound=summary.phase==RoundPhase.Build||summary.phase==RoundPhase.Rest?summary.round+1:summary.round;
        if(slot<0||slot>=MonsterSlots||index>=monsterOffers.Length||purchaseRound<monsterOffers[index].multiplayer.unlockWave||!runtime.LocalCanSummon)return false;
        return runtime.Command(new PlayerCommand{kind=CommandKind.Summon,monsterId=monsterOffers[index].id,count=1});
    }
    private string MonsterDetails(int slot)
    {
        int index=monsterPage*MonsterSlots+slot;if(index>=monsterOffers.Length)return "";var m=monsterOffers[index];
        bool assault=m.multiplayer.useAttackStats;int hp=(int)System.Math.Min(1000000000d,System.Math.Round((assault?m.multiplayer.attackHealth:m.stats.health)*runtime.Summary.summonHealthScale)),leak=assault?m.multiplayer.attackLeakDamage:m.stats.leakDamage;float speed=(assault?m.multiplayer.attackSpeed:m.stats.speed)*runtime.Summary.summonSpeedScale;
        return m.displayName+" · "+(runtime.Session.PlayerCount==1?m.solo.price:m.multiplayer.price)+" gold · "+m.role+" · Unlock wave "+m.multiplayer.unlockWave+"\n"+m.description+"\nSend HP: "+hp+" · Speed: "+speed.ToString("0.##")+"\nLeak damage: "+leak+" · Kill gold for defender: "+(assault?m.multiplayer.attackKillGold:m.stats.killGold)+"\nOne purchase sends one monster. Stats follow the current wave scaling.\n"+(runtime.Session.PlayerCount>1?(m.multiplayer.incomeGain>0?"Permanent income +"+m.multiplayer.incomeGain+" per purchase, paid at the start of the next round.":"ATTACK ONLY: no permanent income. Buy this to pressure the enemy, not to grow income."):"No repeat spawns in later waves.")+(assault?"\nPurchased units use this profile; automatic waves use their own base stats. All units gain 8% HP and 0.5% base speed per wave.":"");
    }
    private void RefreshMonsterShop()
    {
        var summary=runtime.Summary;if(summary==null)return;var me=summary.players[runtime.Session.LocalBoard];
        monsterPage=0;
        var all=minionCatalog;
        monsterOffers=(me.minionOffers??System.Array.Empty<string>()).Select(id=>all.FirstOrDefault(m=>m.id==id)).Where(m=>m!=null).ToArray();
        minionRefresh.interactable=!me.eliminated&&!me.bot&&!summary.finished&&me.gold>=runtime.Session.Rules.refreshPrice;
        bool canBuy=runtime.LocalCanSummon;
        string watched=summary.players[view.ViewedPlayer].name;
        string next=me.target>=0&&!summary.players[me.target].eliminated?summary.players[me.target].name:"Awaiting survivor";
        monsterTitle.text=summary.finished?"WATCHING "+watched+" · Match complete":me.eliminated||me.bot?"SPECTATING "+watched+" · Read only":summary.phase!=RoundPhase.Combat?"WATCHING "+watched+" · Sending opens in "+Mathf.CeilToInt(summary.secondsUntilSummon)+"s · Next: "+next:!canBuy?"SPECTATING "+watched+" · Click Offense to send to "+next:monsterOffers.Any(m=>me.gold>=(runtime.Session.PlayerCount==1?m.solo.price:m.multiplayer.price))?"ATTACKING "+watched+" · Click a card to send":"NOT ENOUGH GOLD · Income arrives at round start";
        if(Seamless)monsterTitle.text=canBuy?"SEND TO "+next+" - click a card":"SEND TO "+next+" - opens in "+Mathf.CeilToInt(summary.secondsUntilSummon)+"s";
        if(canBuy&&summary.phase!=RoundPhase.Combat)monsterTitle.text="QUEUE FOR NEXT ATTACK - "+me.queued+" queued - click a card";
        monsterGold.text=me.gold+" GOLD";pageLabel.text=(monsterPage+1)+" / "+MonsterPageCount;
        for(int i=0;i<MonsterSlots;i++)
        {
            int index=monsterPage*MonsterSlots+i;monsterButtons[i].gameObject.SetActive(index<monsterOffers.Length);if(index>=monsterOffers.Length)continue;
            var m=monsterOffers[index];int price=runtime.Session.PlayerCount==1?m.solo.price:m.multiplayer.price;
            int stockIndex=System.Array.IndexOf(me.minionOffers,m.id);
            int stock=stockIndex>=0&&me.minionStock!=null&&stockIndex<me.minionStock.Length?me.minionStock[stockIndex]:0;
            monsterLabels[i].text=stock==0?"SOLD OUT":price+"g · ×"+stock;
            monsterLabels[i].color=stock==0?Color.gray:me.gold<price?new Color(1,.3f,.25f):new Color(1,.83f,.38f);
            int shownWave=summary.phase==RoundPhase.Build||summary.phase==RoundPhase.Rest?summary.round+1:summary.round;
            bool unlocked=shownWave>=m.multiplayer.unlockWave;
            monsterBadges[i].text=!unlocked?"WAVE "+m.multiplayer.unlockWave+" · LOCKED":m.multiplayer.role==SummonRole.Boss?"BOSS":"L"+m.multiplayer.tier+" · "+m.multiplayer.role.ToString().ToUpperInvariant();
            monsterBadges[i].color=!unlocked?new Color(.6f,.6f,.65f):m.multiplayer.role==SummonRole.Money?new Color(1,.83f,.3f):m.multiplayer.role==SummonRole.Fast?new Color(.3f,.85f,1):m.multiplayer.role==SummonRole.Boss?new Color(1,.3f,.65f):new Color(.85f,.75f,.6f);
            monsterButtons[i].interactable=canBuy&&unlocked&&me.gold>=price&&stock>0;
            monsterIcons[i].sprite=Resources.Load<Sprite>("UI/Monsters/"+m.id);monsterIcons[i].color=monsterIcons[i].sprite!=null?(canBuy&&unlocked&&me.gold>=price&&stock>0?Color.white:new Color(.7f,.7f,.7f,.45f)):new Color(.22f,.28f,.32f);
        }
    }

    private static HudIconKind RoundGlyph(StageRoundKind kind)=>kind==StageRoundKind.Gift?HudIconKind.Gift:kind==StageRoundKind.Boss?HudIconKind.Boss:kind==StageRoundKind.Portal?HudIconKind.Portal:HudIconKind.Attack;
    private string PlayerHint(int id)
    {
        var p=runtime.Summary.players[id];return p.name+" · Click to spectate\nSword → attacking "+(p.target<0?"none":runtime.Summary.players[p.target].name)+"\nShield ← defending against "+(p.incoming<0?"none":runtime.Summary.players[p.incoming].name)+"\nArrows show attack direction; the bottom wraps to the top.";
    }
    private static GameObject Mark(Transform parent,int kind,Vector2 min,Vector2 max)
    {
        var go=new GameObject(kind==2?"Shield":"Portal Mark",typeof(RectTransform),typeof(CanvasRenderer),typeof(PortalMark));go.transform.SetParent(parent,false);
        var mark=go.GetComponent<PortalMark>();mark.kind=kind;mark.color=PlaytestUi.Gold;mark.raycastTarget=false;
        Place((RectTransform)go.transform,Vector2.zero,Vector2.zero,min,max);return go;
    }
    private void ArrangePortalOrder(MatchSummary summary,int local)
    {
        var order=new System.Collections.Generic.List<int>();int current=local;
        for(int n=0;n<summary.players.Length;n++)
        {
            if(current<0||order.Contains(current))break;
            order.Add(current);current=summary.players[current].target;
        }
        foreach(var player in summary.players)if(!order.Contains(player.id))order.Add(player.id);
        var positions=new Vector2[summary.players.Length];
        float radius=order.Count==1?0:order.Count>6?96:88;
        for(int index=0;index<order.Count;index++)
        {
            int id=order[index];float angle=(-90+index*360f/order.Count)*Mathf.Deg2Rad;
            Vector2 point=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius;
            positions[id]=point;
            Place((RectTransform)cards[id].transform,new Vector2(.5f,.5f),new Vector2(.5f,.5f),point-new Vector2(37,23),point+new Vector2(37,23));
        }
        islandLinks.SetLinks(positions,summary.players.Select(p=>p.eliminated?-1:p.target).ToArray());
    }
    // The full-width heading tapers into a narrower round strip; both fade into the map.
    private static Sprite CreateStageFadeSprite(bool silhouette)
    {
        const int width=560;int height=silhouette?80:1;
        var texture=new Texture2D(width,height,TextureFormat.RGBA32,false){name="Stage edge fade",hideFlags=HideFlags.HideAndDontSave,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        var pixels=new Color[width*height];
        for(int y=0;y<height;y++)for(int x=0;x<width;x++)
        {
            float inset=silhouette&&y<35?70+(35-y)*.65f:0;
            float edge=Mathf.Min(x+.5f,width-x-.5f)-inset;
            float fade=Mathf.SmoothStep(0,1,Mathf.Clamp01(edge/65f));
            pixels[y*width+x]=new Color(1,1,1,fade);
        }
        texture.SetPixels(pixels);texture.Apply();
        var sprite=Sprite.Create(texture,new Rect(0,0,width,height),Vector2.one*.5f,100);
        sprite.hideFlags=HideFlags.HideAndDontSave;return sprite;
    }
    // A soft rounded surface without the shared HUD's ornamental frame.
    private static void StyleStageSurface(Image image,int radius)
    {
        var border=image.GetComponent<FantasyPanelBorder>();if(border!=null)border.enabled=false;
        image.raycastTarget=image.gameObject.name=="Match Clock";
        if(radius==0){image.sprite=null;return;}
        const int size=32;
        var texture=new Texture2D(size,size,TextureFormat.RGBA32,false){name="Stage surface",hideFlags=HideFlags.HideAndDontSave,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        var pixels=new Color[size*size];
        for(int y=0;y<size;y++)for(int x=0;x<size;x++)
        {
            float dx=Mathf.Max(radius-x-.5f,x+.5f-(size-radius));
            float dy=Mathf.Max(radius-y-.5f,y+.5f-(size-radius));
            float distance=Mathf.Sqrt(Mathf.Max(0,dx)*Mathf.Max(0,dx)+Mathf.Max(0,dy)*Mathf.Max(0,dy));
            pixels[y*size+x]=new Color(1,1,1,Mathf.Clamp01(radius-distance));
        }
        texture.SetPixels(pixels);texture.Apply();
        image.sprite=Sprite.Create(texture,new Rect(0,0,size,size),Vector2.one*.5f,100,0,SpriteMeshType.FullRect,new Vector4(radius,radius,radius,radius));
        image.sprite.hideFlags=HideFlags.HideAndDontSave;image.type=Image.Type.Sliced;
    }
    private static RectTransform Panel(string name,Transform parent,Color colour){var go=new GameObject(name,typeof(RectTransform),typeof(Image));go.transform.SetParent(parent,false);go.GetComponent<Image>().color=colour;PlaytestUi.Frame(go.GetComponent<Image>());return (RectTransform)go.transform;}
    private static Text Label(string name,Transform parent,int size,TextAnchor alignment){var go=new GameObject(name,typeof(RectTransform),typeof(Text));go.transform.SetParent(parent,false);var label=go.GetComponent<Text>();label.font=PlaytestUi.SoftFont;label.fontSize=size;label.alignment=alignment;label.color=new Color(.95f,.93f,.83f);label.raycastTarget=false;label.resizeTextForBestFit=true;label.resizeTextMinSize=9;label.resizeTextMaxSize=size;return label;}
    private static void Place(RectTransform rect,Vector2 min,Vector2 max,Vector2 offsetMin,Vector2 offsetMax){rect.anchorMin=min;rect.anchorMax=max;rect.offsetMin=offsetMin;rect.offsetMax=offsetMax;}
    public void SetVisible(bool value){if(root!=null)root.SetActive(value);}
    private void OnDestroy(){DisposePurchasePreview();if(root!=null)Destroy(root);}
}


public sealed partial class MatchHud
{
    private sealed class CoinFlight { public RectTransform icon;public Vector2 start;public float age,arcHeight;public bool incomeArc;public int soundCount; }
    private readonly System.Collections.Generic.List<CoinFlight> coinFlights=new System.Collections.Generic.List<CoinFlight>();
    private int observedPurchases=-1,observedIncomePayments=-1;
    private AudioSource coinAudio;
    private AudioClip coinClip;
    private int pendingCoinSounds,playedCoinSounds;
    private float nextCoinSound,coinQuietUntil;
    private void QueueCoinSounds(int amount)
    {
        if(amount<=0||Time.unscaledTime<coinQuietUntil)return;
        if(pendingCoinSounds==0)playedCoinSounds=0;
        pendingCoinSounds=Mathf.Min(pendingCoinSounds+Mathf.Min(amount,6),6-playedCoinSounds);
    }
    private void UpdateCoinSounds()
    {
        if(root==null||!root.activeInHierarchy){pendingCoinSounds=0;return;}
        if(pendingCoinSounds<=0||Time.unscaledTime<nextCoinSound)return;
        if(coinClip==null)coinClip=Resources.Load<AudioClip>("Audio/Interactions/Coin");
        if(coinClip==null){pendingCoinSounds=0;return;}
        if(coinAudio==null)
        {
            coinAudio=gameObject.AddComponent<AudioSource>();coinAudio.playOnAwake=false;
            coinAudio.spatialBlend=0f;coinAudio.volume=.12f;
        }
        coinAudio.pitch=1f+playedCoinSounds*.025f;
        coinAudio.PlayOneShot(coinClip);
        pendingCoinSounds--;playedCoinSounds++;nextCoinSound=Time.unscaledTime+.09f;
        if(pendingCoinSounds==0)coinQuietUntil=Time.unscaledTime+.45f;
    }
    private GameObject purchaseStage,purchasePopup;
    private RenderTexture purchaseTexture;
    private CanvasGroup purchaseFade;
    private RectTransform purchaseRect;
    private Vector2 purchaseStart;
    private float purchaseAge;
    public void ShowKillGold(Vector3 position,int amount,Camera camera)
    {
        if(root==null||!root.activeInHierarchy||camera==null||amount<=0)return;
        Vector3 screen=camera.WorldToScreenPoint(position);if(screen.z<=0)return;
        var canvas=(RectTransform)root.transform;RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas,screen,null,out var start);
        SpawnFeedbackCoin(start,false,0,0,amount);
    }
    private void ObserveIncome(MatchSummary summary)
    {
        var me=summary.players[runtime.Session.LocalBoard];
        if(observedIncomePayments<0){observedIncomePayments=me.incomePayments;return;}
        if(me.incomePayments<=observedIncomePayments)return;observedIncomePayments=me.incomePayments;
        if(me.lastIncomePayment<=0||root==null||!root.activeInHierarchy)return;
        RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)root.transform,incomeCoinAnchor.position,null,out var start);
        int count=Mathf.Clamp(me.lastIncomePayment,1,8);
        for(int i=0;i<count;i++)SpawnFeedbackCoin(start,true,i*.065f,42+i%3*5,i==0?me.lastIncomePayment:0);
    }
    private void SpawnFeedbackCoin(Vector2 start,bool incomeArc,float delay,float height,int soundCount)
    {
        if(coinFlights.Count>=48){Destroy(coinFlights[0].icon.gameObject);coinFlights.RemoveAt(0);}
        var go=new GameObject(incomeArc?"Passive income coin":"Kill gold coin",typeof(RectTransform));go.transform.SetParent(root.transform,false);
        var rect=(RectTransform)go.transform;rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);rect.sizeDelta=new Vector2(20,20);rect.anchoredPosition=start;
        HudIcon.Add(rect,HudIconKind.Coin,new Color(1,.78f,.15f),1);
        rect.gameObject.SetActive(delay<=0);coinFlights.Add(new CoinFlight{icon=rect,start=start,age=-delay,incomeArc=incomeArc,arcHeight=height,soundCount=soundCount});
    }
    private void UpdateFeedbackAnimations()
    {
        float dt=Time.unscaledDeltaTime;
        for(int i=coinFlights.Count-1;i>=0;i--)
        {
            var flight=coinFlights[i];flight.age+=dt;
            if(flight.age<0)continue;flight.icon.gameObject.SetActive(true);
            if(flight.incomeArc)
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)root.transform,walletCoinAnchor.position,null,out var destination);
                float progress=Mathf.Clamp01(flight.age/.58f),ease=progress*progress*(3-2*progress);
                flight.icon.anchoredPosition=Vector2.Lerp(flight.start,destination,ease)+Vector2.up*(Mathf.Sin(progress*Mathf.PI)*flight.arcHeight);
                flight.icon.localScale=Vector3.one*Mathf.Lerp(.9f,.5f,progress);
                if(progress>=1){QueueCoinSounds(flight.soundCount);Destroy(flight.icon.gameObject);coinFlights.RemoveAt(i);}
                continue;
            }
            var pop=flight.start+Vector2.up*(26*Mathf.Clamp01(flight.age/.18f));
            float t=Mathf.Clamp01((flight.age-.4f)/.23f);t=t*t;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)root.transform,walletCoinAnchor.position,null,out var target);
            flight.icon.anchoredPosition=Vector2.Lerp(pop,target,t);flight.icon.localScale=Vector3.one*Mathf.Lerp(1,.45f,t);
            if(flight.age>=.63f){QueueCoinSounds(flight.soundCount);Destroy(flight.icon.gameObject);coinFlights.RemoveAt(i);}
        }
        UpdateCoinSounds();
        if(purchasePopup!=null)
        {
            purchaseAge+=dt;purchaseRect.anchoredPosition=purchaseStart+Vector2.up*(18+purchaseAge*95);
            purchaseRect.localScale=Vector3.one*(1f+.22f*Mathf.Sin(Mathf.Clamp01(purchaseAge/.3f)*Mathf.PI));purchaseFade.alpha=Mathf.Clamp01((.9f-purchaseAge)/.3f);
            if(purchaseAge>=.9f)DisposePurchasePreview();
        }
    }
    private void ObservePurchases(MatchSummary summary)
    {
        var me=summary.players[runtime.Session.LocalBoard];
        if(observedPurchases<0){observedPurchases=me.summonPurchases;return;}
        if(me.summonPurchases<=observedPurchases)return;observedPurchases=me.summonPurchases;
        if(string.IsNullOrEmpty(me.lastPurchasedMonster)||!runtime.Catalog.TryGetPrefab(me.lastPurchasedMonster,out var prefab))return;
        if(minionAudio==null){minionAudio=gameObject.AddComponent<AudioSource>();minionAudio.playOnAwake=false;minionAudio.spatialBlend=0;minionAudio.volume=.3f;}
        var summonClip=Resources.Load<AudioClip>("Audio/Interactions/Summon");if(summonClip!=null)minionAudio.PlayOneShot(summonClip);
        DisposePurchasePreview();
        int slot=System.Array.FindIndex(monsterOffers,offer=>offer.id==me.lastPurchasedMonster)-monsterPage*MonsterSlots;
        Vector3 source=slot>=0&&slot<MonsterSlots?monsterButtons[slot].transform.position:monsterPanel.transform.position;
        RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)root.transform,source,null,out purchaseStart);
        purchasePopup=new GameObject("Purchased unit confirmation",typeof(RectTransform),typeof(CanvasRenderer),typeof(RawImage),typeof(CanvasGroup));purchasePopup.transform.SetParent(root.transform,false);
        purchaseRect=(RectTransform)purchasePopup.transform;purchaseRect.anchorMin=purchaseRect.anchorMax=new Vector2(.5f,.5f);purchaseRect.sizeDelta=new Vector2(110,110);purchaseRect.anchoredPosition=purchaseStart;
        purchaseFade=purchasePopup.GetComponent<CanvasGroup>();purchaseFade.blocksRaycasts=false;purchaseFade.interactable=false;purchaseAge=0;
        purchaseTexture=new RenderTexture(160,160,16,RenderTextureFormat.ARGB32){name="Unit purchase preview"};purchaseTexture.Create();purchasePopup.GetComponent<RawImage>().texture=purchaseTexture;purchasePopup.GetComponent<RawImage>().raycastTarget=false;
        purchaseStage=new GameObject("Temporary purchased unit preview");purchaseStage.transform.position=new Vector3(10000,10000,10000);
        var body=Instantiate(prefab,purchaseStage.transform,false);
        foreach(var behaviour in body.GetComponentsInChildren<MonoBehaviour>(true))behaviour.enabled=false;
        foreach(var collider in body.GetComponentsInChildren<Collider>(true))collider.enabled=false;
        foreach(var rigidbody in body.GetComponentsInChildren<Rigidbody>(true))rigidbody.isKinematic=true;
        foreach(var child in body.GetComponentsInChildren<Transform>(true))child.gameObject.layer=31;
        float offset=MonsterVisualPreparation.Prepare(body,null,.9f);body.transform.localPosition=Vector3.up*offset;body.transform.localRotation=Quaternion.Euler(0,165,0);
        var cameraObject=new GameObject("Purchase preview camera",typeof(Camera));cameraObject.transform.SetParent(purchaseStage.transform,false);cameraObject.transform.localPosition=new Vector3(0,.5f,-3);
        var previewCamera=cameraObject.GetComponent<Camera>();previewCamera.orthographic=true;previewCamera.orthographicSize=.6f;previewCamera.nearClipPlane=.1f;previewCamera.farClipPlane=8;previewCamera.cullingMask=1<<31;previewCamera.clearFlags=CameraClearFlags.SolidColor;previewCamera.backgroundColor=Color.clear;previewCamera.targetTexture=purchaseTexture;previewCamera.depth=-10;
        var lightObject=new GameObject("Purchase preview light",typeof(Light));lightObject.transform.SetParent(purchaseStage.transform,false);lightObject.transform.localRotation=Quaternion.Euler(40,-30,0);var light=lightObject.GetComponent<Light>();light.type=LightType.Directional;light.intensity=1.2f;light.cullingMask=1<<31;
    }
    private void DisposePurchasePreview()
    {
        if(purchasePopup!=null){purchasePopup.GetComponent<RawImage>().texture=null;Destroy(purchasePopup);purchasePopup=null;}
        if(purchaseStage!=null){var preview=purchaseStage.GetComponentInChildren<Camera>();if(preview!=null){preview.enabled=false;preview.targetTexture=null;}Destroy(purchaseStage);purchaseStage=null;}
        if(purchaseTexture!=null){purchaseTexture.Release();Destroy(purchaseTexture);purchaseTexture=null;}
    }
}
