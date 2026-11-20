using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using ValleyTD.Match;

public sealed class MatchHud : MonoBehaviour
{
    private MatchRuntime runtime;
    private MatchBoardView view;
    private GameObject root;
    private readonly Text[] names=new Text[8],lives=new Text[8],targets=new Text[8];
    private readonly Image[] bars=new Image[8];
    private readonly Outline[] selected=new Outline[8];
    private readonly GameObject[] cards=new GameObject[8];
    private Text clock,detail,resultText;
    private GameObject resultPanel;
    private bool resultDismissed;
    private RectTransform playerRail;
    private readonly Text[] relations=new Text[8];
    private readonly GameObject[] shields=new GameObject[8];
    private Button offenseButton,defenseButton;
    private Text monsterGold,pageLabel,monsterTitle,offenseName,offenseStatus,modeHint,noticeHeading,noticeDetail;
    private Image phaseBackground;
    private Outline offenseOutline;
    private GameObject offenseLock,phaseNotice;
    private CanvasGroup noticeFade;
    private RoundPhase? observedPhase;
    private bool previousCanOffense;
    private float noticeUntil,openPulseUntil;
    private string noticeTitle,noticeMessage;
    private readonly Text[] monsterBadges=new Text[9];
    private GameObject monsterPanel;
    private readonly Button[] monsterButtons=new Button[9];
    private readonly Text[] monsterLabels=new Text[9];
    private readonly Image[] monsterIcons=new Image[9];
    private ValleyTD.Match.MonsterDefinition[] monsterOffers;
    private int monsterPage;
    private bool displayedOffense;
    private GameObject readonlyBanner;
    private MatchSummary displayedSummary;
    private int displayedPlayer=-1;
    private bool displayedReady;
    public void Initialize(MatchRuntime value,MatchBoardView boardView)
    {
        runtime=value;view=boardView;
        root=new GameObject("Match HUD",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));root.transform.SetParent(transform,false);
        var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=20;
        var scale=root.GetComponent<CanvasScaler>();scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scale.referenceResolution=new Vector2(1600,900);scale.matchWidthOrHeight=.5f;
        var phase=Panel("Match Clock",root.transform,new Color(.055f,.08f,.1f,.96f));Place(phase,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(-210,-58),new Vector2(210,-8));
        phaseBackground=phase.GetComponent<Image>();
        clock=Label("Phase",phase,20,TextAnchor.MiddleCenter);Place(clock.rectTransform,Vector2.zero,Vector2.one,new Vector2(6,20),new Vector2(-6,0));
        detail=Label("Portals",phase,12,TextAnchor.MiddleCenter);Place(detail.rectTransform,Vector2.zero,Vector2.one,new Vector2(6,1),new Vector2(-6,-26));
        var players=Panel("Players",root.transform,new Color(.035f,.05f,.06f,.95f));playerRail=players;
        Place(players,Vector2.one,Vector2.one,new Vector2(-238,-100-runtime.Session.PlayerCount*56),new Vector2(-14,-66));
        var title=Label("Title",players,13,TextAnchor.MiddleLeft);title.text="PORTAL LOOP  ·  ATTACK ↓";Place(title.rectTransform,new Vector2(0,1),Vector2.one,new Vector2(14,-28),new Vector2(-8,0));
        for(int row=0;row<8;row++)
        {
            int id=row;var card=Panel("Player "+id,players,new Color(.065f,.085f,.10f));cards[id]=card.gameObject;
            float top=-34-row*56;Place(card,new Vector2(0,1),Vector2.one,new Vector2(27,top-50),new Vector2(-8,top));
            var button=card.gameObject.AddComponent<Button>();button.navigation=new Navigation{mode=Navigation.Mode.None};button.onClick.AddListener(()=>view.ViewPlayer(id));
            card.gameObject.AddComponent<TowerHover>().Content=()=>PlayerHint(id);
            selected[id]=card.gameObject.AddComponent<Outline>();selected[id].effectColor=new Color(1,.78f,.32f);selected[id].effectDistance=new Vector2(2,-2);
            names[id]=Label("Name",card,15,TextAnchor.MiddleLeft);Place(names[id].rectTransform,Vector2.zero,Vector2.one,new Vector2(10,24),new Vector2(-65,0));
            lives[id]=Label("Lives",card,14,TextAnchor.MiddleRight);lives[id].color=new Color(1,.62f,.5f);Place(lives[id].rectTransform,Vector2.zero,Vector2.one,new Vector2(113,24),new Vector2(-8,0));
            var track=Panel("Life Track",card,new Color(.025f,.035f,.04f));Place(track,Vector2.zero,new Vector2(1,0),new Vector2(8,20),new Vector2(-8,22));
            var fill=Panel("Life Fill",track,new Color(.75f,.5f,.22f));Place(fill,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);bars[id]=fill.GetComponent<Image>();
            targets[id]=Label("Portal",card,10,TextAnchor.MiddleLeft);Place(targets[id].rectTransform,Vector2.zero,new Vector2(1,0),new Vector2(27,1),new Vector2(-5,20));
            relations[id]=Label("Relations",card,10,TextAnchor.MiddleLeft);relations[id].gameObject.SetActive(false);Place(relations[id].rectTransform,Vector2.zero,new Vector2(1,0),new Vector2(120,1),new Vector2(-5,20));
            Mark(card,0,new Vector2(-18,0),new Vector2(-6,48));
            Mark(card,1,new Vector2(9,3),new Vector2(19,18));shields[id]=Mark(card,2,new Vector2(105,3),new Vector2(115,18));shields[id].SetActive(false);
        }
        var modes=Panel("Combat Modes",root.transform,new Color(.055f,.08f,.1f,.96f));
        Place(modes,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-175,184),new Vector2(175,222));
        defenseButton=ModeButton("Defense",modes,0,()=>view.ShowDefense());
        offenseButton=ModeButton("Offense",modes,.5f,()=>view.ShowOffense());
        BuildPhaseFeedback();
        BuildMonsterShop();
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
        UpdatePhaseFeedback(summary);
        // Static card state changes with summaries; feedback pulses animate every frame.
        if(ReferenceEquals(summary,displayedSummary)&&displayedPlayer==view.ViewedPlayer&&displayedReady==view.IsReady&&displayedOffense==view.IsOffense)return;
        displayedSummary=summary;displayedPlayer=view.ViewedPlayer;displayedReady=view.IsReady;displayedOffense=view.IsOffense;
        string phase=summary.phase==RoundPhase.Build?"DEFENSE":summary.phase==RoundPhase.PortalRotation?"PORTAL ROTATION":summary.phase==RoundPhase.Combat?"FIGHT · OFFENSE OPEN":"DEFENSE";
        int displayRound=summary.phase==RoundPhase.Build||summary.phase==RoundPhase.Rest?summary.round+1:summary.round;
        clock.text=phase+"  ·  "+Mathf.CeilToInt(summary.remaining)+"s  ·  Wave "+displayRound;
        int local=runtime.Session.LocalBoard;var me=summary.players[local];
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
            names[i].text=i==local&&!player.bot?"YOU":player.name;lives[i].text=player.eliminated?"OUT":player.lives+" HP";
            cards[i].GetComponent<Image>().color=i==local?new Color(.25f,.18f,.065f):player.eliminated?new Color(.045f,.05f,.055f):new Color(.065f,.085f,.10f);
            bars[i].rectTransform.anchorMax=new Vector2(Mathf.Clamp01((float)player.lives/summary.maxLives),1);selected[i].enabled=view.ViewedPlayer==i;
            targets[i].text=player.eliminated?"ELIMINATED · CLICK TO WATCH":summary.players.Length==1?"Computer wave":player.target<0?"No target":"→ "+summary.players[player.target].name+"   ·   "+player.minions+" units";

        }
        ArrangePortalOrder(summary,local);
        bool watching=(view.ViewedPlayer!=local&&!view.IsOffense)||me.bot||me.eliminated;
        readonlyBanner.SetActive(watching&&view.ViewedPlayer==local);
        readonlyBanner.GetComponentInChildren<Text>().text="WATCHING "+summary.players[view.ViewedPlayer].name+" · Click a player to switch";
        defenseButton.interactable=!me.bot&&!me.eliminated&&!summary.finished;
        offenseButton.interactable=view.CanUseOffense;
        defenseButton.GetComponent<Image>().color=!view.IsOffense&&view.ViewedPlayer==local?new Color(.22f,.38f,.3f):new Color(.14f,.18f,.22f);

        monsterPanel.SetActive((view.ViewedPlayer!=local||view.IsOffense)&&view.IsReady);
        defenseButton.GetComponentInChildren<Text>().text=view.ViewedPlayer!=local?"RETURN TO DEFENSE":"DEFENSE";
        if(view.ViewedPlayer!=local&&!me.eliminated&&!me.bot)defenseButton.GetComponent<Image>().color=new Color(.32f,.29f,.12f);
        RefreshMonsterShop();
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
        offenseButton.gameObject.AddComponent<TowerHover>().Content=()=>runtime.LocalCanSummon?"Monster buying is OPEN during Fight. Switch to the enemy board and click a monster card. Towers can still be built in Defense.":"Sending opens in "+Mathf.CeilToInt(runtime.Summary.secondsUntilSummon)+"s. You can keep watching this board; Offense switches to your current attack target.";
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
        var me=summary.players[runtime.Session.LocalBoard];bool can=view.CanUseOffense;int seconds=Mathf.Max(1,Mathf.CeilToInt(summary.remaining));bool closing=can&&summary.remaining<=5;
        if(observedPhase!=summary.phase)
        {
            var previous=observedPhase;observedPhase=summary.phase;
            if(!summary.finished&&!me.bot&&!me.eliminated)
            {
                if(summary.phase==RoundPhase.Combat){Notify("MONSTER BUYING OPEN","Offense is available · Towers can still be built in Defense");openPulseUntil=Time.unscaledTime+1.5f;}
                else if(previous==RoundPhase.Combat)Notify("SENDING CLOSED","Keep watching · Next attack: "+(me.target<0?"Awaiting survivor":summary.players[me.target].name));
                else if(summary.phase==RoundPhase.PortalRotation)Notify("PORTALS ROTATING","Tower building stays open · Monster buying opens next");
                else Notify("DEFENSE PHASE","Build towers · Monster buying opens when Fight starts");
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
        phaseBackground.color=summary.finished?new Color(.055f,.08f,.1f,.96f):summary.phase==RoundPhase.Combat?new Color(.24f,.1f,.045f,.97f):summary.phase==RoundPhase.PortalRotation?new Color(.12f,.1f,.22f,.97f):new Color(.055f,.15f,.13f,.97f);
        modeHint.text=summary.finished?"MATCH COMPLETE":can?(closing?$"MONSTER BUYING CLOSES IN {seconds}s":$"MONSTER BUYING OPEN · {seconds}s LEFT"):me.eliminated||me.bot?"SPECTATING · READ ONLY":summary.phase==RoundPhase.Combat?"TARGET ELIMINATED · OFFENSE CLOSED":summary.phase==RoundPhase.PortalRotation?"PORTALS ROTATING · TOWERS AVAILABLE":"SENDING OPENS IN "+Mathf.CeilToInt(summary.secondsUntilSummon)+"s · TOWERS AVAILABLE AT HOME";
        modeHint.color=can?new Color(1,.78f,.35f):new Color(.7f,.76f,.78f);
        bool countdown=can&&summary.remaining<=3;bool toast=Time.unscaledTime<noticeUntil;
        phaseNotice.SetActive(!summary.finished&&(countdown||toast));
        if(countdown){noticeHeading.fontSize=42;noticeHeading.text=seconds.ToString();noticeDetail.text="Monster buying closes";noticeHeading.color=new Color(1,.75f,.25f);noticeFade.alpha=1;}
        else if(toast){noticeHeading.fontSize=23;noticeHeading.text=noticeTitle;noticeDetail.text=noticeMessage;noticeHeading.color=new Color(1,.85f,.5f);noticeFade.alpha=Mathf.Clamp01((noticeUntil-Time.unscaledTime)/.35f);}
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
        var panel=Panel("Monster Shop",root.transform,new Color(.07f,.09f,.12f,.96f));monsterPanel=panel.gameObject;
        Place(panel,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-650,12),new Vector2(650,174));
        monsterTitle=Label("Monster Shop Title",panel,17,TextAnchor.MiddleLeft);monsterTitle.text="OFFENSE · Click a card to send one monster";Place(monsterTitle.rectTransform,new Vector2(0,.82f),new Vector2(.52f,1),new Vector2(18,0),new Vector2(0,-4));
        monsterGold=Label("Monster Gold",panel,22,TextAnchor.MiddleRight);Place(monsterGold.rectTransform,new Vector2(.52f,.82f),new Vector2(.76f,1),Vector2.zero,new Vector2(-12,-4));
        var previous=ModeButton("<",panel,.76f,()=>ChangeMonsterPage(-1));Place((RectTransform)previous.transform,new Vector2(.77f,.84f),new Vector2(.82f,.98f),Vector2.zero,Vector2.zero);
        pageLabel=Label("Monster Page",panel,15,TextAnchor.MiddleCenter);Place(pageLabel.rectTransform,new Vector2(.82f,.82f),new Vector2(.94f,1),Vector2.zero,Vector2.zero);
        var next=ModeButton(">",panel,.94f,()=>ChangeMonsterPage(1));Place((RectTransform)next.transform,new Vector2(.94f,.84f),new Vector2(.99f,.98f),Vector2.zero,Vector2.zero);
        for(int i=0;i<9;i++)
        {
            int slot=i;var card=Panel("Monster Card "+i,panel,new Color(.15f,.18f,.23f));
            Place(card,new Vector2(i/9f,0),new Vector2((i+1)/9f,.8f),new Vector2(3,5),new Vector2(-3,-5));
            monsterButtons[i]=card.gameObject.AddComponent<Button>();monsterButtons[i].onClick.AddListener(()=>BuyMonster(slot));monsterButtons[i].navigation=new Navigation{mode=Navigation.Mode.None};
            var portrait=Panel("Monster Portrait",card,Color.white);Place(portrait,new Vector2(0,.35f),Vector2.one,new Vector2(3,2),new Vector2(-3,-3));monsterIcons[i]=portrait.GetComponent<Image>();monsterIcons[i].preserveAspect=true;monsterIcons[i].raycastTarget=false;
            monsterLabels[i]=Label("Monster Card Label",card,14,TextAnchor.MiddleCenter);Place(monsterLabels[i].rectTransform,Vector2.zero,new Vector2(1,.35f),new Vector2(3,2),new Vector2(-3,0));
            var badge=Panel("Monster Role Badge",card,new Color(.025f,.035f,.05f,.92f));badge.GetComponent<Image>().raycastTarget=false;Place(badge,new Vector2(.04f,.85f),new Vector2(.96f,.98f),Vector2.zero,Vector2.zero);
            monsterBadges[i]=Label("Monster Role",badge,11,TextAnchor.MiddleCenter);Place(monsterBadges[i].rectTransform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
            card.gameObject.AddComponent<TowerHover>().Content=()=>MonsterDetails(slot);
        }
        monsterPanel.SetActive(false);
    }
    private void ChangeMonsterPage(int direction){int pages=Mathf.Max(1,(monsterOffers.Length+8)/9);monsterPage=(monsterPage+direction+pages)%pages;RefreshMonsterShop();}
    public bool BuyMonster(int slot)
    {
        int index=monsterPage*9+slot;
        if(slot<0||slot>=9||index>=monsterOffers.Length||runtime.Summary.round<monsterOffers[index].multiplayer.unlockWave||!view.IsOffense||!view.IsReady||!view.IsAttackTarget||!runtime.LocalCanSummon)return false;
        return runtime.Command(new PlayerCommand{kind=CommandKind.Summon,monsterId=monsterOffers[index].id,count=1});
    }
    private string MonsterDetails(int slot)
    {
        int index=monsterPage*9+slot;if(index>=monsterOffers.Length)return "";var m=monsterOffers[index];
        bool assault=m.multiplayer.useAttackStats;int hp=(int)System.Math.Min(1000000000d,System.Math.Round((assault?m.multiplayer.attackHealth:m.stats.health)*runtime.Summary.summonHealthScale)),leak=assault?m.multiplayer.attackLeakDamage:m.stats.leakDamage;float speed=(assault?m.multiplayer.attackSpeed:m.stats.speed)*runtime.Summary.summonSpeedScale;
        return m.displayName+" · "+m.role+" · Unlock wave "+m.multiplayer.unlockWave+"\n"+m.description+"\nSend HP: "+hp+" · Speed: "+speed.ToString("0.##")+"\nLeak damage: "+leak+" · Kill gold for defender: "+(assault?m.multiplayer.attackKillGold:m.stats.killGold)+"\nOne purchase sends one monster. Stats follow the current wave scaling.\n"+(runtime.Session.PlayerCount>1?(m.multiplayer.incomeGain>0?"Permanent income +"+m.multiplayer.incomeGain+" per purchase, paid from the next Fight.":"ATTACK ONLY: no permanent income. Buy this to pressure the enemy, not to grow income."):"No repeat spawns in later waves.")+(assault?"\nPurchased units use this profile; automatic waves use their own base stats. All units gain 8% HP and 0.5% base speed per wave.":"");
    }
    private void RefreshMonsterShop()
    {
        var summary=runtime.Summary;if(summary==null)return;var me=summary.players[runtime.Session.LocalBoard];
        bool canBuy=view.IsOffense&&view.IsAttackTarget&&runtime.LocalCanSummon&&view.IsReady;
        string watched=summary.players[view.ViewedPlayer].name;
        string next=me.target>=0&&!summary.players[me.target].eliminated?summary.players[me.target].name:"Awaiting survivor";
        monsterTitle.text=summary.finished?"WATCHING "+watched+" · Match complete":me.eliminated||me.bot?"SPECTATING "+watched+" · Read only":summary.phase!=RoundPhase.Combat?"WATCHING "+watched+" · Sending opens in "+Mathf.CeilToInt(summary.secondsUntilSummon)+"s · Next: "+next:!canBuy?"SPECTATING "+watched+" · Click Offense to send to "+next:monsterOffers.Any(m=>me.gold>=(runtime.Session.PlayerCount==1?m.solo.price:m.multiplayer.price))?"ATTACKING "+watched+" · Click a card to send":"NOT ENOUGH GOLD · Income arrives next fight";
        monsterGold.text=me.gold+" GOLD";pageLabel.text=(monsterPage+1)+" / "+Mathf.Max(1,(monsterOffers.Length+8)/9);
        for(int i=0;i<9;i++)
        {
            int index=monsterPage*9+i;monsterButtons[i].gameObject.SetActive(index<monsterOffers.Length);if(index>=monsterOffers.Length)continue;
            var m=monsterOffers[index];int price=runtime.Session.PlayerCount==1?m.solo.price:m.multiplayer.price;
            monsterLabels[i].text=m.displayName+"\n"+price+" gold"+(runtime.Session.PlayerCount>1?(m.multiplayer.incomeGain>0?" · +"+m.multiplayer.incomeGain+" income":" · Attack"):"");
            int shownWave=summary.phase==RoundPhase.Build||summary.phase==RoundPhase.Rest?summary.round+1:summary.round;
            bool unlocked=shownWave>=m.multiplayer.unlockWave;
            monsterBadges[i].text=!unlocked?"WAVE "+m.multiplayer.unlockWave+" · LOCKED":m.multiplayer.role==SummonRole.Boss?"BOSS":"L"+m.multiplayer.tier+" · "+m.multiplayer.role.ToString().ToUpperInvariant();
            monsterBadges[i].color=!unlocked?new Color(.6f,.6f,.65f):m.multiplayer.role==SummonRole.Money?new Color(1,.83f,.3f):m.multiplayer.role==SummonRole.Fast?new Color(.3f,.85f,1):m.multiplayer.role==SummonRole.Boss?new Color(1,.3f,.65f):new Color(.85f,.75f,.6f);
            monsterButtons[i].interactable=canBuy&&unlocked&&me.gold>=price;
            monsterIcons[i].sprite=Resources.Load<Sprite>("UI/Monsters/"+m.id);monsterIcons[i].color=monsterIcons[i].sprite!=null?(canBuy&&unlocked?Color.white:new Color(.42f,.46f,.5f)):new Color(.22f,.28f,.32f);
        }
    }

    private string PlayerHint(int id)
    {
        var p=runtime.Summary.players[id];return p.name+" · Click to spectate\nSword → attacking "+(p.target<0?"none":runtime.Summary.players[p.target].name)+"\nShield ← defending against "+(p.incoming<0?"none":runtime.Summary.players[p.incoming].name)+"\nArrows show attack direction; the bottom wraps to the top.";
    }
    private static GameObject Mark(Transform parent,int kind,Vector2 min,Vector2 max)
    {
        var go=new GameObject(kind==2?"Shield":"Portal Mark",typeof(RectTransform),typeof(PortalMark));go.transform.SetParent(parent,false);
        var mark=go.GetComponent<PortalMark>();mark.kind=kind;mark.color=PlaytestUi.Gold;mark.raycastTarget=false;
        Place((RectTransform)go.transform,Vector2.zero,Vector2.zero,min,max);return go;
    }
    private void ArrangePortalOrder(MatchSummary summary,int local)
    {
        var order=new System.Collections.Generic.List<int>();int current=local;
        for(int n=0;n<summary.players.Length;n++)
        {
            if(current<0||order.Contains(current)||summary.players[current].eliminated)break;
            order.Add(current);current=summary.players[current].target;
        }
        // Center the local player in the circular attack order. Each arrow points to the next target.
        if(order.Count>1){int split=(order.Count+1)/2;order=order.Skip(split).Concat(order.Take(split)).ToList();}
        foreach(var player in summary.players)if(!order.Contains(player.id))order.Add(player.id);
        for(int row=0;row<order.Count;row++)
        {
            int id=order[row];float top=-34-row*56;
            Place((RectTransform)cards[id].transform,new Vector2(0,1),Vector2.one,new Vector2(27,top-50),new Vector2(-8,top));
            var p=summary.players[id];
            bool own=id==local&&!p.eliminated&&summary.players.Length>1;
            shields[id].SetActive(own);relations[id].gameObject.SetActive(own);
            if(own)
            {
                Place(targets[id].rectTransform,Vector2.zero,new Vector2(1,0),new Vector2(25,1),new Vector2(-95,20));
                targets[id].text="→ "+(p.target<0?"—":summary.players[p.target].name);
                relations[id].text="← "+(p.incoming<0?"—":summary.players[p.incoming].name);
            }
        }
    }
    private static RectTransform Panel(string name,Transform parent,Color colour){var go=new GameObject(name,typeof(RectTransform),typeof(Image));go.transform.SetParent(parent,false);go.GetComponent<Image>().color=colour;PlaytestUi.Frame(go.GetComponent<Image>());return (RectTransform)go.transform;}
    private static Text Label(string name,Transform parent,int size,TextAnchor alignment){var go=new GameObject(name,typeof(RectTransform),typeof(Text));go.transform.SetParent(parent,false);var label=go.GetComponent<Text>();label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");label.fontSize=size;label.alignment=alignment;label.color=new Color(.95f,.93f,.83f);label.raycastTarget=false;label.resizeTextForBestFit=true;label.resizeTextMinSize=9;label.resizeTextMaxSize=size;return label;}
    private static void Place(RectTransform rect,Vector2 min,Vector2 max,Vector2 offsetMin,Vector2 offsetMax){rect.anchorMin=min;rect.anchorMax=max;rect.offsetMin=offsetMin;rect.offsetMax=offsetMax;}
    private void OnDestroy(){if(root!=null)Destroy(root);}
}

