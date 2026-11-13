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
    private Text clock,detail;
    private Text summonLabel;
    private Button summon;
    private GameObject readonlyBanner;
    private MatchSummary displayedSummary;
    private int displayedPlayer=-1;
    private bool displayedReady;
    public void Initialize(MatchRuntime value,MatchBoardView boardView)
    {
        runtime=value;view=boardView;
        root=new GameObject("Match HUD",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));root.transform.SetParent(transform,false);
        var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=20;
        var scale=root.GetComponent<CanvasScaler>();scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scale.referenceResolution=new Vector2(1280,720);scale.matchWidthOrHeight=.5f;
        var phase=Panel("Match Clock",root.transform,new Color(.055f,.08f,.1f,.96f));Place(phase,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(-210,-58),new Vector2(210,-8));
        clock=Label("Phase",phase,20,TextAnchor.MiddleCenter);Place(clock.rectTransform,Vector2.zero,Vector2.one,new Vector2(6,20),new Vector2(-6,0));
        detail=Label("Portals",phase,12,TextAnchor.MiddleCenter);Place(detail.rectTransform,Vector2.zero,Vector2.one,new Vector2(6,1),new Vector2(-6,-26));
        var players=Panel("Players",root.transform,new Color(.055f,.08f,.10f,.97f));Place(players,Vector2.one,Vector2.one,new Vector2(-248,-106-runtime.Session.PlayerCount*52),new Vector2(-12,-64));
        var title=Label("Title",players,17,TextAnchor.MiddleLeft);title.text="SPELERS";Place(title.rectTransform,new Vector2(0,1),Vector2.one,new Vector2(12,-30),new Vector2(-10,0));
        for(int row=0;row<8;row++)
        {
            int id=row;var card=Panel("Player "+id,players,id==runtime.Session.LocalBoard?new Color(.11f,.23f,.21f):new Color(.17f,.18f,.22f));cards[id]=card.gameObject;
            float top=-34-row*52;Place(card,new Vector2(0,1),Vector2.one,new Vector2(8,top-48),new Vector2(-8,top));
            var button=card.gameObject.AddComponent<Button>();button.navigation=new Navigation{mode=Navigation.Mode.None};button.onClick.AddListener(()=>view.ViewPlayer(id));
            selected[id]=card.gameObject.AddComponent<Outline>();selected[id].effectColor=new Color(.94f,.79f,.38f);selected[id].effectDistance=new Vector2(2,-2);
            names[id]=Label("Name",card,15,TextAnchor.MiddleLeft);Place(names[id].rectTransform,Vector2.zero,Vector2.one,new Vector2(9,24),new Vector2(-80,0));
            lives[id]=Label("Lives",card,12,TextAnchor.MiddleRight);Place(lives[id].rectTransform,Vector2.zero,Vector2.one,new Vector2(110,24),new Vector2(-8,0));
            var track=Panel("Life Track",card,new Color(.03f,.04f,.05f));Place(track,Vector2.zero,new Vector2(1,0),new Vector2(9,18),new Vector2(-9,23));
            var fill=Panel("Life Fill",track,id==runtime.Session.LocalBoard?new Color(.27f,.82f,.59f):new Color(.94f,.39f,.37f));Place(fill,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);bars[id]=fill.GetComponent<Image>();
            targets[id]=Label("Portal",card,11,TextAnchor.MiddleLeft);Place(targets[id].rectTransform,Vector2.zero,new Vector2(1,0),new Vector2(9,1),new Vector2(-6,17));
        }
        var summonPanel=Panel("Summon",root.transform,new Color(.25f,.19f,.12f));Place(summonPanel,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-130,182),new Vector2(130,218));
        summon=summonPanel.gameObject.AddComponent<Button>();summon.onClick.AddListener(()=>runtime.Command(new PlayerCommand{kind=CommandKind.Summon,count=1}));
        summonLabel=Label("Summon Label",summonPanel,16,TextAnchor.MiddleCenter);Place(summonLabel.rectTransform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
        var banner=Panel("Watching",root.transform,new Color(.08f,.12f,.15f,.95f));Place(banner,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-250,20),new Vector2(250,65));readonlyBanner=banner.gameObject;
        var text=Label("Read Only",banner,16,TextAnchor.MiddleCenter);text.text="Je bekijkt dit bord · Alleen kijken";Place(text.rectTransform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
    }
    private void Update()
    {
        var summary=runtime.Summary;if(summary==null||runtime.Session.Phase!=MatchSession.SessionPhase.Playing||runtime.Session.LocalBoard<0)return;
        // UI state changes with summaries or selection, not every rendered frame.
        if(ReferenceEquals(summary,displayedSummary)&&displayedPlayer==view.ViewedPlayer&&displayedReady==view.IsReady)return;
        displayedSummary=summary;displayedPlayer=view.ViewedPlayer;displayedReady=view.IsReady;
        string phase=summary.phase==RoundPhase.Build?"BOUWFASE":summary.phase==RoundPhase.PortalRotation?"PORTALROTATIE":summary.phase==RoundPhase.Combat?"VECHTFASE":"BOUWPAUZE";
        clock.text=phase+"  ·  "+Mathf.CeilToInt(summary.remaining)+"s  ·  Ronde "+summary.round;
        int local=runtime.Session.LocalBoard;var me=summary.players[local];detail.text="Aanval → "+(me.target+1)+"   |   Verdedig tegen "+(me.incoming+1)+"   |   Wachtrij: "+me.queued;
        for(int i=0;i<8;i++)
        {
            cards[i].SetActive(i<summary.players.Length);if(i>=summary.players.Length)continue;var player=summary.players[i];
            names[i].text=i==local&&!player.bot?"JIJ":player.name;lives[i].text=player.lives+" LEVENS";
            bars[i].rectTransform.anchorMax=new Vector2(Mathf.Clamp01((float)player.lives/summary.maxLives),1);selected[i].enabled=view.ViewedPlayer==i;
            targets[i].text="→ "+(player.target+1)+"   ← "+(player.incoming+1)+"   ·   "+player.minions+" orcs";
        }
        bool watching=view.ViewedPlayer!=local||me.bot;readonlyBanner.SetActive(watching);
        summonLabel.text="Orc summon · "+summary.summonPrice+" gold";
        summon.gameObject.SetActive(!watching);summon.interactable=runtime.LocalCanSummon&&me.gold>=summary.summonPrice;
    }
    private static RectTransform Panel(string name,Transform parent,Color colour){var go=new GameObject(name,typeof(RectTransform),typeof(Image));go.transform.SetParent(parent,false);go.GetComponent<Image>().color=colour;return (RectTransform)go.transform;}
    private static Text Label(string name,Transform parent,int size,TextAnchor alignment){var go=new GameObject(name,typeof(RectTransform),typeof(Text));go.transform.SetParent(parent,false);var label=go.GetComponent<Text>();label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");label.fontSize=size;label.alignment=alignment;label.color=new Color(.95f,.93f,.83f);label.raycastTarget=false;return label;}
    private static void Place(RectTransform rect,Vector2 min,Vector2 max,Vector2 offsetMin,Vector2 offsetMax){rect.anchorMin=min;rect.anchorMax=max;rect.offsetMin=offsetMin;rect.offsetMax=offsetMax;}
    private void OnDestroy(){if(root!=null)Destroy(root);}
}

