using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using ValleyTD.Match;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
#endif

// Card rendering, layout and UI construction for the tower shop.
public sealed partial class TowerShop
{
    private ShopRefreshDial refreshDial;
    private Text refreshCountdown;
    private readonly Text[] upgradeBadges=new Text[TowerStats.OfferCount];
    private RectTransform draftPanel;
    private Text draftPrompt;
    private readonly Text[] draftNames=new Text[3],draftDescriptions=new Text[3],draftTypes=new Text[3];
    private bool SoloDraft=>match!=null&&match.SoloDraft;

    private void BuildDraft()
    {
        shopPanel.gameObject.SetActive(false);
        if(inventoryPanel!=null)inventoryPanel.gameObject.SetActive(false);
        draftPanel=Panel("Choose a reward",uiRoot.transform,new Color(.035f,.055f,.065f,.96f));
        var center=new Vector2(.5f,.5f);
        Layout(draftPanel,center,center,new Vector2(-450,-205),new Vector2(450,205));
        PlaytestUi.ShapeShopBody(draftPanel.GetComponent<Image>());
        var heading=Label("Choose one",draftPanel,30,TextAnchor.MiddleCenter);
        heading.text="Choose one";
        Layout(heading.rectTransform,Vector2.up,Vector2.one,new Vector2(0,-54),new Vector2(0,-6));
        draftPrompt=Label("Placement",uiRoot.transform,21,TextAnchor.MiddleCenter);
        draftPrompt.gameObject.AddComponent<Outline>();
        Layout(draftPrompt.rectTransform,Vector2.zero,Vector2.right,new Vector2(0,40),new Vector2(0,92));
        for(int i=0;i<3;i++)
        {
            var card=(RectTransform)buttons[i].transform;
            card.SetParent(draftPanel,false);
            Layout(card,new Vector2(i/3f,0),new Vector2((i+1)/3f,1),new Vector2(12,18),new Vector2(-12,-60));
            foreach(Transform child in card)child.gameObject.SetActive(false);
            buttons[i].GetComponent<TowerHover>().enabled=false;
            buttons[i].transition=Selectable.Transition.ColorTint;
            var colors=buttons[i].colors;colors.highlightedColor=new Color(1.4f,1.4f,1.4f);buttons[i].colors=colors;
            var art=cardIcons[i];art.gameObject.SetActive(true);
            Layout(art.rectTransform,Vector2.zero,Vector2.one,new Vector2(58,160),new Vector2(-58,-42));
            draftTypes[i]=Label("Type",card,16,TextAnchor.MiddleCenter);
            Layout(draftTypes[i].rectTransform,Vector2.up,Vector2.one,new Vector2(4,-42),new Vector2(-4,-6));
            draftNames[i]=Label("Name",card,24,TextAnchor.MiddleCenter);
            Layout(draftNames[i].rectTransform,Vector2.zero,Vector2.right,new Vector2(12,117),new Vector2(-12,159));
            draftDescriptions[i]=Label("Effect",card,18,TextAnchor.UpperCenter);
            Layout(draftDescriptions[i].rectTransform,Vector2.zero,Vector2.right,new Vector2(15,14),new Vector2(-15,110));
            var hex=HudIcon.Add(card,HudIconKind.Hexagon,new Color(.53f,.91f,.64f),0);
            hex.name="Terrain";
            Layout(hex.rectTransform,Vector2.zero,Vector2.one,new Vector2(84,181),new Vector2(-84,-63));
        }
    }

    private void RefreshDraft()
    {
        if(draftPanel==null)BuildDraft();
        bool choosing=liveProgressionBoard!=null&&liveProgressionBoard.Choosing&&match.LocalCanBuild;
        draftPanel.gameObject.SetActive(choosing&&selected<0);
        draftPrompt.gameObject.SetActive(choosing&&selected>=0);
        if(!choosing)return;
        if(selected>=0)
        {
            draftPrompt.text=(progression.shardUpgrades.Offer((OfferKind)offers[selected])!=null?
                "Select a highlighted tower":offers[selected]==ShopItem.RaiseHex?"Raise a hex to redirect the road":"Place your tower · Flat ground rises automatically")+"     /     Right-click to choose again";
            return;
        }
        for(int i=0;i<3;i++)
        {
            var offer=(OfferKind)offers[i];var upgrade=progression.shardUpgrades.Offer(offer);
            var form=progression.Card(offer);bool hex=offer==OfferKind.RaiseHex;
            buttons[i].interactable=CanSelectOffer(i);
            buttons[i].GetComponent<Image>().color=hex?new Color(.12f,.25f,.19f):upgrade!=null?new Color(.23f,.16f,.31f):new Color(.13f,.21f,.27f);
            buttons[i].transform.Find("Terrain").gameObject.SetActive(hex);
            cardIcons[i].gameObject.SetActive(!hex);
            cardIcons[i].sprite=upgrade!=null?TowerPresentation.UpgradeIcon(upgrade):TowerPresentation.Icon(offer);
            cardIcons[i].color=Color.white;
            draftTypes[i].color=new Color(1,.8f,.39f);
            draftTypes[i].text=(i+1)+"    /    "+(hex?"TERRAIN":upgrade!=null?"UPGRADE":TowerPresentation.TraitName(form.trait));
            draftNames[i].text=hex?"Raise a hex":upgrade?.name??form.name;
            draftDescriptions[i].text=hex?"Block a tile to turn the road. You can build on it later.":upgrade?.description??form.description;
        }
    }
    private int shownFreeRefreshes;
    private float freeRefreshAwardUntil;
    private void ObserveFreeRefreshes(int count)
    {
        if(count>shownFreeRefreshes)freeRefreshAwardUntil=Time.unscaledTime+1.2f;
        shownFreeRefreshes=count;
    }
    private int shownShopRevision=-1;
    private void ObserveShopRevision(int revision)
    {
        if(shownShopRevision>=0&&shownShopRevision!=revision)
            for(int i=0;i<offerAnimationAt.Length;i++)offerAnimationAt[i]=Time.unscaledTime+i*.035f;
        if(shownShopRevision>=0&&shownShopRevision!=revision&&selected>=0){selected=-1;ClearPlacementHexes();ClearRangeSelection();}
        shownShopRevision=revision;
    }
    private void UpdateShopCountdown()
    {
        if(refreshCountdown==null)return;
        float remaining=liveProgressionBoard?.ShopRefreshRemaining??progressionSnapshot?.shopRefreshRemaining??BoardSimulation.ShopRefreshInterval;
        refreshCountdown.text=refreshPrice.ToString();
        float left=freeRefreshAwardUntil-Time.unscaledTime;
        refreshButton.transform.localScale=Vector3.one*(left>0?1+.13f*Mathf.Abs(Mathf.Sin(left*10)):1);
        refreshCountdown.color=shownFreeRefreshes>0?new Color(.65f,1,.4f):new Color(1,.83f,.38f);
    }
    private void Refresh()
    {
        if (goldLabel == null) return;
        if(SoloDraft){RefreshDraft();RefreshAffinityUI();return;}
        goldLabel.text = $"GOLD  {Gold}";
        statusLabel.text = selected < 0 ? "Build from shop · Choose an empty raised hex" :
            offers[selected] == ShopItem.RaiseHex ? "Raise a hex +0.5  |  Right-click / Esc to cancel" :
            progression.shardUpgrades.Offer((OfferKind)offers[selected])!=null?"Choose a compatible tower · Right-click / Esc cancels":"Blue: build · Right-click / Esc cancels";
        refreshButton.interactable = !HexPlacementRequired && Gold >= refreshPrice && (match == null || match.LocalCanBuild);
        
        for (int i = 0; i < sold.Length; i++)
        {
            buttons[i].gameObject.SetActive(true);
            float slot=i;Layout((RectTransform)buttons[i].transform,new Vector2((slot+1)/7f,0),new Vector2((slot+2)/7f,1),new Vector2(3,5),new Vector2(-3,-5));
            bool affordable=Gold>=GetPrice(i);
            labels[i].color=sold[i]?Color.gray:affordable?new Color(1,.83f,.38f):new Color(1,.3f,.25f);
            labels[i].text = sold[i] ? "SOLD" : GetPrice(i).ToString();
            labels[i].GetComponentInChildren<HudIcon>(true).gameObject.SetActive(!sold[i]);
            var upgrade=progression.shardUpgrades.Offer((OfferKind)offers[i]);
            bool symbol=upgrade!=null||offers[i]==ShopItem.HexBox||BoardSimulation.IsShard((OfferKind)offers[i]);
            var upgradeSprite=TowerPresentation.UpgradeIcon(upgrade);
            bool usesUpgradePortrait=upgradeSprite!=null;
            var symbolColour=sold[i]?Color.gray:offers[i]==ShopItem.HexBox?new Color(1,.82f,.38f):TowerPresentation.TraitColour(upgrade?.shardTraits[0]??BoardSimulation.ShardTrait((OfferKind)offers[i]));
            if(shopSymbols[i]!=null)
            {
                shopSymbols[i].gameObject.SetActive(symbol&&!usesUpgradePortrait);
                shopSymbols[i].Kind=offers[i]==ShopItem.HexBox?HudIconKind.Gift:upgrade!=null?UpgradeGlyph(upgrade.modifiers.Length>0?upgrade.modifiers[0].stat:UpgradeStat.Damage):HudIconKind.Crystal;
                shopSymbols[i].color=symbolColour;shopSymbols[i].SetVerticesDirty();
                if(upgrade!=null)Layout(shopSymbols[i].rectTransform,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-16,55),new Vector2(16,87));
            }
            shopUpgradePortraits[i].gameObject.SetActive(symbol&&usesUpgradePortrait);
            shopUpgradePortraits[i].sprite=upgradeSprite;
            shopUpgradePortraits[i].color=sold[i]?Color.gray:new Color(1,1,1,affordable?1:.45f);
            shopUpgradePortraits[i].raycastTarget=false;
            cardIcons[i].gameObject.SetActive(!symbol);
            cardIcons[i].sprite=TowerPresentation.Icon((OfferKind)offers[i]);
            cardIcons[i].color=sold[i]?new Color(.25f,.25f,.25f):affordable?Color.white:new Color(1,1,1,.45f);
            buttons[i].interactable = CanSelectOffer(i) &&
                (upgrade!=null || offers[i]==ShopItem.HexBox || BoardSimulation.IsShard((OfferKind)offers[i]) || offers[i] == ShopItem.RaiseHex || PrefabFor(offers[i]) != null);
            if(upgradeBadges[i]!=null)
            {
                upgradeBadges[i].gameObject.SetActive(upgrade!=null);
                if(upgrade!=null){upgradeBadges[i].text=new[]{"I","II","III","IV"}[(int)upgrade.tier];upgradeBadges[i].color=TowerPresentation.TraitColour(upgrade.shardTraits[0]);}
            }
            if(shopSymbols[i]!=null&&!sold[i]&&!affordable){var tint=shopSymbols[i].color;tint.a=.45f;shopSymbols[i].color=tint;}
            var form=progression.Card((OfferKind)offers[i]);
            buttons[i].GetComponent<Image>().color=sold[i]?new Color(0,0,0,.08f):Color.clear;
            ObserveOfferAnimation(i,(int)offers[i],sold[i]);
        }
        RefreshAffinityUI();
        if(treePanel!=null&&treePanel.activeSelf)UpdateTree();
        RefreshHexLootUI();
    }

    private void BuildUI()
    {
        if (EventSystem.current == null)
        {
            ownedEventSystem = new GameObject("Shop Event System", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            ownedEventSystem.AddComponent<InputSystemUIInputModule>();
#else
            ownedEventSystem.AddComponent<StandaloneInputModule>();
#endif
        }
        uiRoot = new GameObject("Tower Shop UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        uiRoot.transform.SetParent(transform, false);
        uiRoot.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;uiRoot.GetComponent<Canvas>().sortingOrder=30;uiRoot.GetComponent<Canvas>().pixelPerfect=true;
        var scaler = uiRoot.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1600, 900);
        scaler.matchWidthOrHeight = 0.5f;
        shopPanel = Panel("Shop", uiRoot.transform, new Color(.075f,.09f,.045f,.84f));
        Layout(shopPanel, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(-395, 26), new Vector2(395, 130));
        goldLabel = Label("Gold", shopPanel, 24, TextAnchor.MiddleRight);
        Layout(goldLabel.rectTransform, new Vector2(0.65f, 0.82f), new Vector2(0.81f, 1), Vector2.zero, new Vector2(-12, -4));
        statusLabel = Label("Instructions", shopPanel, 14, TextAnchor.MiddleLeft);
        statusLabel.resizeTextForBestFit=true;statusLabel.resizeTextMinSize=10;statusLabel.resizeTextMaxSize=14;
        Layout(statusLabel.rectTransform, new Vector2(0, 0.82f), new Vector2(0.47f, 1), new Vector2(18, 0), new Vector2(0, -4));
        RectTransform refreshCard = Panel("Refresh Shop", shopPanel, new Color(0.35f, 0.28f, 0.15f));
        Layout(refreshCard, new Vector2(0.81f, 0.82f), Vector2.one, new Vector2(0, 3), new Vector2(-10, -6));
        refreshButton = refreshCard.gameObject.AddComponent<Button>();
        refreshButton.onClick.AddListener(() => TryRefreshShop());
        Text refreshText = Label("Refresh", refreshCard, 14, TextAnchor.MiddleCenter);
        refreshText.text = $"REFRESH  /  {refreshPrice} GOLD";
        Layout(refreshText.rectTransform, Vector2.zero, Vector2.one, new Vector2(4, 0), new Vector2(-4, 0));
        for (int i = 0; i < offers.Length; i++)
        {
            int index = i;
            RectTransform card = Panel($"Offer {i + 1}", shopPanel, Color.white);
            Layout(card,new Vector2(i/(float)offers.Length,0),new Vector2((i+1)/(float)offers.Length,1),new Vector2(3,5),new Vector2(-3,-5));
            buttons[i] = card.gameObject.AddComponent<Button>();
            buttons[i].transition=Selectable.Transition.None;
            buttons[i].navigation=new Navigation{mode=Navigation.Mode.None};
            buttons[i].onClick.AddListener(() => SelectOffer(index));
            if(i<5)
            {
                var key=Label("Slot hotkey",card,13,TextAnchor.UpperLeft);key.text=(i+1).ToString();key.color=new Color(1,.83f,.38f);
                Layout(key.rectTransform,new Vector2(0,1),new Vector2(0,1),new Vector2(5,-21),new Vector2(26,-3));
                key.transform.SetAsLastSibling();
            }
            labels[i] = Label("Tower Card", card, 16, TextAnchor.MiddleCenter);
            Layout(labels[i].rectTransform, Vector2.zero, new Vector2(1,.28f), new Vector2(5, 2), new Vector2(-5, 0));
            var portrait=new GameObject("Tower Portrait",typeof(RectTransform),typeof(Image));portrait.transform.SetParent(card,false);
            cardIcons[i]=portrait.GetComponent<Image>();cardIcons[i].preserveAspect=true;cardIcons[i].raycastTarget=false;
            Layout((RectTransform)portrait.transform,new Vector2(0,.3f),Vector2.one,new Vector2(3,2),new Vector2(-3,-3));
            var hover=card.gameObject.AddComponent<TowerHover>();hover.Content=()=>CardDetails(index);hover.CustomPopup=true;
            hover.HoverStarted=()=>ShowBuyHover(index);hover.HoverEnded=()=>HideBuyHover(index);hover.DisabledClicked=()=>PlayInteractionSound("Deny");
        }
        goldLabel.gameObject.SetActive(false);statusLabel.gameObject.SetActive(false);
        Layout(refreshCard,Vector2.zero,new Vector2(1f/7,1),new Vector2(3,5),new Vector2(-3,-5));
        Layout(refreshText.rectTransform,Vector2.zero,new Vector2(1,.3f),new Vector2(3,3),new Vector2(-3,0));refreshText.fontSize=12;
        refreshText.gameObject.SetActive(false);
        var refreshIcon=HudIcon.Add(refreshCard,HudIconKind.Refresh,new Color(1,.82f,.38f),9);
        Layout(refreshIcon.rectTransform,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-17,43),new Vector2(17,77));
        var dial=new GameObject("Automatic refresh timer",typeof(RectTransform),typeof(CanvasRenderer),typeof(ShopRefreshDial));dial.transform.SetParent(refreshCard,false);
        refreshDial=dial.GetComponent<ShopRefreshDial>();refreshDial.raycastTarget=false;refreshDial.gameObject.SetActive(false);
        Layout(refreshDial.rectTransform,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-28,27),new Vector2(28,83));
        refreshCountdown=Label("Automatic refresh seconds",refreshCard,14,TextAnchor.MiddleCenter);
        Layout(refreshCountdown.rectTransform,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-25,11),new Vector2(25,30));
        AddPriceCoin(refreshCountdown,15);
        var refreshKey=Label("Refresh hotkey",refreshCard,13,TextAnchor.UpperLeft);refreshKey.text="R";refreshKey.color=new Color(1,.83f,.38f);
        Layout(refreshKey.rectTransform,Vector2.up,Vector2.up,new Vector2(5,-21),new Vector2(26,-3));
        refreshCard.gameObject.AddComponent<TowerHover>().Content=()=>"Click or press R to refresh towers and creatures for "+refreshPrice+" gold. Offers stay until refreshed.";
        for(int i=0;i<offers.Length;i++)
        {
            labels[i].gameObject.SetActive(true);labels[i].color=new Color(1,.83f,.38f);
            var priceStrip=Panel("Offer price strip",buttons[i].transform,Color.clear);
            Layout(priceStrip,Vector2.zero,new Vector2(1,0),new Vector2(0,0),new Vector2(0,34));
            labels[i].transform.SetParent(priceStrip,false);AddPriceCoin(labels[i],15);
            Layout(cardIcons[i].rectTransform,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-47,32),new Vector2(47,88));
            upgradeBadges[i]=Label("Upgrade tier and name",buttons[i].transform,11,TextAnchor.MiddleCenter);
            Layout(upgradeBadges[i].rectTransform,Vector2.one,Vector2.one,new Vector2(-24,-21),new Vector2(-4,-3));
            shopSymbols[i]=HudIcon.Add(buttons[i].transform,HudIconKind.Gift,new Color(1,.82f,.38f),12);
            shopUpgradePortraits[i]=HudIcon.Portrait(buttons[i].transform,null,0);
            Layout(shopUpgradePortraits[i].rectTransform,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-28,32),new Vector2(28,88));
        }
        PlaytestUi.ShapeShopBody(shopPanel.GetComponent<Image>());
        shopPanel.GetComponent<Image>().color=new Color(.045f,.055f,.025f,.72f);
        PlaytestUi.CleanShopSurface(refreshCard.GetComponent<Image>());refreshCard.GetComponent<Image>().color=Color.clear;
        for(int i=0;i<offers.Length;i++)
        {
            PlaytestUi.CleanShopSurface(buttons[i].GetComponent<Image>());
            var divider=Panel("Offer divider",shopPanel,Color.clear);divider.GetComponent<Image>().color=new Color(1,1,1,.18f);divider.GetComponent<Image>().raycastTarget=false;
            float x=(i+1)/7f;
            Layout(divider,new Vector2(x,0),new Vector2(x,1),new Vector2(-2,16),new Vector2(-1,-16));
        }
        BuildProgressionUI();
        if(!SoloDraft)BuildHexLootUI();

        foreach(var button in buttons)button.transform.Find("Slot hotkey")?.SetAsLastSibling();
    }

    private static void AddPriceCoin(Text price,int size)
    {
        price.alignment=TextAnchor.MiddleLeft;price.fontSize=size;price.resizeTextForBestFit=false;price.alignByGeometry=true;
        Layout(price.rectTransform,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-1,8),new Vector2(30,32));
        var coin=HudIcon.Add(price.transform,HudIconKind.Coin,new Color(1,.76f,.15f),0);
        Layout(coin.rectTransform,new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(-18,-6),new Vector2(-8,4));
    }
    private static RectTransform Panel(string name, Transform parent, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        go.GetComponent<Image>().color = color;
        PlaytestUi.Frame(go.GetComponent<Image>());
        return (RectTransform)go.transform;
    }
    private static Text Label(string name, Transform parent, int size, TextAnchor alignment)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var text = go.GetComponent<Text>();
        text.font = PlaytestUi.SoftFont;
        text.fontSize = size;
        text.alignment = alignment;
        text.color = new Color(0.95f, 0.91f, 0.78f);
        text.raycastTarget = false;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 10;
        text.resizeTextMaxSize = size;
        return text;
    }
    private static void Layout(RectTransform rect, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = min; rect.anchorMax = max;
        rect.offsetMin = offsetMin; rect.offsetMax = offsetMax;
    }
}
