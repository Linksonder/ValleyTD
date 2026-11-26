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
    private void Refresh()
    {
        if (goldLabel == null) return;
        goldLabel.text = $"GOLD  {Gold}";
        statusLabel.text = selected < 0 ? "Build from shop · Choose an empty raised hex" :
            offers[selected] == ShopItem.RaiseHex ? "Raise a hex +0.5  |  Right-click / Esc to cancel" :
            "Blue: build · Right-click / Esc cancels";
        refreshButton.interactable = !HexPlacementRequired && Gold >= refreshPrice && (match == null || match.LocalCanBuild);
        refreshButton.GetComponentInChildren<Text>(true).text=$"REFRESH / {refreshPrice} GOLD";
        for (int i = 0; i < sold.Length; i++)
        {
            buttons[i].gameObject.SetActive(true);
            float slot=i;Layout((RectTransform)buttons[i].transform,new Vector2(slot/offers.Length,0),new Vector2((slot+1)/offers.Length,1),new Vector2(3,5),new Vector2(-3,-5));
            labels[i].text = sold[i] ? "SOLD" : CardTitle(i);
            bool symbol=offers[i]==ShopItem.HexBox||BoardSimulation.IsShard((OfferKind)offers[i]);
            if(shopSymbols[i]!=null){shopSymbols[i].gameObject.SetActive(symbol);shopSymbols[i].Kind=offers[i]==ShopItem.HexBox?HudIconKind.Gift:HudIconKind.Crystal;shopSymbols[i].color=sold[i]?Color.gray:offers[i]==ShopItem.HexBox?new Color(1,.82f,.38f):TowerPresentation.TraitColour(BoardSimulation.ShardTrait((OfferKind)offers[i]));shopSymbols[i].SetVerticesDirty();}
            cardIcons[i].gameObject.SetActive(!symbol);
            cardIcons[i].sprite=TowerPresentation.Icon((OfferKind)offers[i]);
            cardIcons[i].color=sold[i]?new Color(.25f,.25f,.25f):CardReady(i)?Color.white:new Color(.4f,.4f,.4f);
            buttons[i].interactable = CanSelectOffer(i) &&
                (offers[i]==ShopItem.HexBox || BoardSimulation.IsShard((OfferKind)offers[i]) || offers[i] == ShopItem.RaiseHex || PrefabFor(offers[i]) != null);
            var form=progression.Card((OfferKind)offers[i]);
            buttons[i].GetComponent<Image>().color=sold[i]?new Color(.08f,.1f,.13f):i==selected?new Color(.29f,.39f,.27f):form?.trait==0?new Color(.27f,.23f,.14f):form?.trait==1?new Color(.3f,.12f,.12f):form?.trait==2?new Color(.12f,.22f,.35f):form?.trait==3?new Color(.29f,.12f,.37f):new Color(.2f,.26f,.22f);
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
        uiRoot.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;uiRoot.GetComponent<Canvas>().sortingOrder=30;
        var scaler = uiRoot.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1600, 900);
        scaler.matchWidthOrHeight = 0.5f;
        shopPanel = Panel("Shop", uiRoot.transform, new Color(0.07f, 0.09f, 0.12f, 0.96f));
        Layout(shopPanel, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(-350, 14), new Vector2(350, 134));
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
            buttons[i].onClick.AddListener(() => SelectOffer(index));
            labels[i] = Label("Tower Card", card, 16, TextAnchor.MiddleCenter);
            Layout(labels[i].rectTransform, Vector2.zero, new Vector2(1,.28f), new Vector2(5, 2), new Vector2(-5, 0));
            var portrait=new GameObject("Tower Portrait",typeof(RectTransform),typeof(Image));portrait.transform.SetParent(card,false);
            cardIcons[i]=portrait.GetComponent<Image>();cardIcons[i].preserveAspect=true;cardIcons[i].raycastTarget=false;
            Layout((RectTransform)portrait.transform,new Vector2(0,.3f),Vector2.one,new Vector2(3,2),new Vector2(-3,-3));
            var hover=card.gameObject.AddComponent<TowerHover>();hover.Content=()=>CardDetails(index);
        }
        goldLabel.gameObject.SetActive(false);statusLabel.gameObject.SetActive(false);refreshText.gameObject.SetActive(false);
        Layout(refreshCard,new Vector2(1,0),new Vector2(1,0),new Vector2(8,0),new Vector2(50,42));
        HudIcon.Add(refreshCard,HudIconKind.Refresh,new Color(1,.82f,.38f),9);
        refreshCard.gameObject.AddComponent<TowerHover>().Content=()=>"Refresh shop · "+refreshPrice+" gold";
        for(int i=0;i<offers.Length;i++)
        {
            labels[i].gameObject.SetActive(false);
            Layout(cardIcons[i].rectTransform,Vector2.zero,Vector2.one,new Vector2(4,4),new Vector2(-4,-4));
            shopSymbols[i]=HudIcon.Add(buttons[i].transform,HudIconKind.Gift,new Color(1,.82f,.38f),25);
        }
        BuildProgressionUI();
        BuildHexLootUI();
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
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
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
