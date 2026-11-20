using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using ValleyTD.Match;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
#endif

[DisallowMultipleComponent]
public sealed partial class TowerShop : MonoBehaviour
{
    public enum ShopItem { ArrowTower, RaiseHex, WildfangTower, RunekeeperTower, CannonTower, BallistaTower, JusticarWatchtower, SunArbalestUpgrade, VotiveChapelUpgrade, DawnMortar, Judgment, HighJusticar, SolarBastion, ThornPiercer, Snarefang, BriarVolley, Huntmaster, Elderfang, Worldthorn, ArcaneBurst, FrostRune, StormGlyph, ArcaneLance, PrismBeam, Cataclysm, SporebornTower, SunspireBeacon, SanctuaryOfGrace, FangBallista, FalconRoost, SpiralTotem, SporeMortar, JusticarShard, WildfangShard, RunekeeperShard, SporebornShard }
    [SerializeField] private ModularTower arrowTowerPrefab;
    [SerializeField, Min(0)] private int startingGold = 30;
    [SerializeField, Min(1)] private int arrowTowerPrice = 10;
    [SerializeField, Min(1)] private int raiseHexPrice = 5;
    [SerializeField, Min(1)] private int refreshPrice = 5;
    private readonly ShopItem[] offers = new ShopItem[TowerStats.OfferCount];
    private readonly bool[] sold = new bool[TowerStats.OfferCount];
    private readonly Button[] buttons = new Button[TowerStats.OfferCount];
    private readonly Image[] cardIcons = new Image[TowerStats.OfferCount];
    private readonly Text[] labels = new Text[TowerStats.OfferCount];
    private int selected = -1;
    private Text goldLabel, statusLabel;
    private Button refreshButton;
    private RectTransform shopPanel;
    private GameObject uiRoot;
    private GameObject ownedEventSystem;
    private HexTile[] tiles;
    private LineRenderer marker;
    private Material markerMaterial;
    private Mesh placementHexMesh;
    private Material buildHexMaterial,upgradeHexMaterial,buildEdgeMaterial,upgradeEdgeMaterial;
    private readonly System.Collections.Generic.List<GameObject> placementHexes=new System.Collections.Generic.List<GameObject>();
    private int highlightedOffer=-2,highlightSequence=-1;
    public int HighlightedBuildCount { get; private set; }
    public int HighlightedUpgradeCount { get; private set; }
    private MatchRuntime match;
    public void BindMatch(MatchRuntime value) { match = value; }
    public void ApplyMatchBoard(BoardSimulation board)
    {
        if (match.Summary != null) { arrowTowerPrice = match.Summary.towerPrice; raiseHexPrice = match.Summary.raisePrice; refreshPrice = match.Summary.refreshPrice; }
        earnedAffinities=board.UnlockedAffinities;Gold = board.Gold;liveProgressionBoard=board;progressionSnapshot=null;affinity=board.JusticarAffinity;unlockedAffinity=board.UnlockedJusticarAffinity;
        for (int i = 0; i < offers.Length; i++) { offers[i] = (ShopItem)board.Offers[i]; sold[i] = board.Sold[i]; }
        if (selected >= 0 && (sold[selected] || !match.LocalCanBuild)) CancelPlacement();
        Refresh();
    }
    public void ApplyMatchState(BoardSnapshot snapshot)
    {
        if (match.Summary != null) { arrowTowerPrice = match.Summary.towerPrice; raiseHexPrice = match.Summary.raisePrice; refreshPrice = match.Summary.refreshPrice; }
        earnedAffinities=snapshot.unlockedAffinities??new[]{snapshot.unlockedJusticarAffinity,0,0,0};Gold = snapshot.gold;liveProgressionBoard=null;progressionSnapshot=snapshot;affinity=snapshot.justicarAffinity;unlockedAffinity=snapshot.unlockedJusticarAffinity;
        for (int i = 0; i < offers.Length; i++) { offers[i] = (ShopItem)snapshot.offers[i]; sold[i] = snapshot.sold[i]; }
        if (selected >= 0 && (sold[selected] || !match.LocalCanBuild)) CancelPlacement();
        Refresh();
    }
    public int Gold { get; private set; }
    private int OpeningRaisesRemaining=>liveProgressionBoard?.OpeningRaisesRemaining??progressionSnapshot?.openingRaisesRemaining??0;
    public bool IsSpectating { get; private set; }
    public ModularTower ArrowTowerPrefab => arrowTowerPrefab;
    private ModularTower wildfangPrefab,runekeeperPrefab,cannonPrefab,ballistaPrefab;
    public ModularTower PrefabFor(ShopItem item)
    {
        var form=progression.Card((OfferKind)item);if(form!=null)return ValleyTD.Towers.TowerProgressionAsset.LoadPrefab(form.prefabResource)?.GetComponent<ModularTower>();
        if (item == ShopItem.CannonTower) { if (cannonPrefab == null) cannonPrefab = Resources.Load<ModularTower>("Towers/CannonTower"); return cannonPrefab; }
        if (item == ShopItem.BallistaTower) { if (ballistaPrefab == null) ballistaPrefab = Resources.Load<ModularTower>("Towers/BallistaTower"); return ballistaPrefab; }
        if (item == ShopItem.RunekeeperTower) { if (runekeeperPrefab == null) runekeeperPrefab = ValleyTD.Towers.TowerProgressionAsset.LoadPrefab("Towers/RunekeeperTower")?.GetComponent<ModularTower>(); return runekeeperPrefab; }
        if (item != ShopItem.WildfangTower) return arrowTowerPrefab;
        if (wildfangPrefab == null) wildfangPrefab = ValleyTD.Towers.TowerProgressionAsset.LoadPrefab("Towers/WildfangTower")?.GetComponent<ModularTower>();
        return wildfangPrefab;
    }
    public void SetSpectating(bool value)
    {
        IsSpectating = value;
        CancelPlacement();
        if (uiRoot != null) uiRoot.SetActive(!value);
    }
    public int SelectedOffer => selected;
    public int Price => arrowTowerPrice;
    public int RefreshPrice => refreshPrice;
    public ShopItem GetOffer(int index) => offers[index];
    public int GetPrice(int index) => liveProgressionBoard!=null?liveProgressionBoard.OfferPrice((OfferKind)offers[index]):progressionSnapshot?.offerPrices!=null?progressionSnapshot.offerPrices[index]:progression.Card((OfferKind)offers[index])?.price??(offers[index] != ShopItem.RaiseHex ? arrowTowerPrice : raiseHexPrice);
    public bool IsSold(int index) => index >= 0 && index < sold.Length && sold[index];

    private void Awake()
    {
        LoadProgression();Gold = startingGold;
        RollOffers();
    }

    private void RollOffers()
    {
        // Match the multiplayer shop: four starter traits and one rotating finished tower.
        var extras=new[]{ShopItem.SunspireBeacon,ShopItem.SanctuaryOfGrace,ShopItem.FangBallista,ShopItem.FalconRoost,ShopItem.SpiralTotem,ShopItem.SporeMortar};
        var basics=new[]{ShopItem.JusticarWatchtower,ShopItem.WildfangTower,ShopItem.RunekeeperTower,ShopItem.SporebornTower,extras[Random.Range(0,extras.Length)]};
        for (int i = 0; i < offers.Length; i++)
        {
            sold[i] = false;
            offers[i] = basics[i % basics.Length];
        }
        for (int i = offers.Length - 1; i > 0; i--)
        {
            int other = Random.Range(0, i + 1);
            ShopItem swap = offers[i]; offers[i] = offers[other]; offers[other] = swap;
        }
    }

    public bool TryRefreshShop()
    {
        if (IsSpectating || HexPlacementRequired || Gold < refreshPrice) return false;
        if (match != null) return match.LocalCanBuild && match.Command(new PlayerCommand { kind = CommandKind.Refresh });
        Gold -= refreshPrice;
        RollOffers();
        CancelPlacement();
        return true;
    }
    private void OnEnable() => EnemyHealth.Killed += OnEnemyKilled;
    private void OnDisable() => EnemyHealth.Killed -= OnEnemyKilled;
    private void OnEnemyKilled(int reward)
    {
        if (match != null) return;
        Gold += reward;
        Refresh();
    }

    private void Start()
    {
        tiles = FindObjectsByType<HexTile>(FindObjectsSortMode.None).OrderBy(t=>t.GridPosition.x).ThenBy(t=>t.GridPosition.y).ToArray();
        BuildUI();
        var indicator = new GameObject("Placement outline");
        indicator.transform.SetParent(transform, false);
        marker = indicator.AddComponent<LineRenderer>();
        markerMaterial = new Material(Resources.Load<Material>("GameplayUnlit"));
        marker.sharedMaterial = markerMaterial;
        marker.useWorldSpace = true;
        marker.loop = true;
        marker.positionCount = 6;
        marker.startWidth = marker.endWidth = 0.045f;
        marker.enabled = false;
        Refresh();
    }

    public bool SelectOffer(int index)
    {
        if (match != null && !match.LocalCanBuild) return false;
        if(index>=0&&index<offers.Length&&BoardSimulation.IsShard((OfferKind)offers[index]))
        {
            if(HexPlacementRequired||IsSpectating||sold[index]||!CardReady(index)||Gold<GetPrice(index)||match==null)return false;
            return match.Command(new PlayerCommand{kind=CommandKind.Buy,offer=index});
        }
        if (HexPlacementRequired || IsSpectating || index < 0 || index >= sold.Length || sold[index] || !CardReady(index) || Gold < GetPrice(index) ||
            (offers[index] != ShopItem.RaiseHex && PrefabFor(offers[index]) == null)) return false;
        if(quickUpgradePanel!=null)quickUpgradePanel.SetActive(false);
        selected = index;
        Refresh();
        return true;
    }

    public void CancelPlacement()
    {
        if(quickUpgradePanel!=null)quickUpgradePanel.SetActive(false);
        selected = -1;
        ClearPlacementHexes();
        if (marker != null) marker.enabled = false;
        Refresh();
    }

    public bool TryPurchase(HexTowerSlot slot)
    {
        return slot != null && TryPurchaseTile(slot.GetComponentInParent<HexTile>());
    }

    public bool TryPurchaseTile(HexTile tile)
    {
        if (HexPlacementRequired || IsSpectating || selected < 0 || sold[selected] || Gold < GetPrice(selected) || tile == null || tile.gameObject.scene != gameObject.scene) return false;
        if (match != null)
        {
            if (!match.LocalCanBuild || !ValidTarget(tile)) return false;
            bool accepted = match.Command(new PlayerCommand { kind = CommandKind.Buy, offer = selected, x = tile.GridPosition.x, y = tile.GridPosition.y });
            if (accepted) CancelPlacement();
            return accepted;
        }
        if (offers[selected] == ShopItem.RaiseHex)
        {
            if (!tile.TryRaise()) return false;
        }
        else if (tile.TowerSlot == null || tile.TowerSlot.BuildTower(PrefabFor(offers[selected])) == null) return false;
        Gold -= GetPrice(selected);
        sold[selected] = true;
        CancelPlacement();
        return true;
    }

    private void Update()
    {
        if(UpdateHexLootInput())return;
        UpdatePlacementHexes();RefreshQuickUpgrade();
        if(treePanel!=null&&treePanel.activeSelf)
        {
#if ENABLE_INPUT_SYSTEM
            if(Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame)treePanel.SetActive(false);
#else
            if(Input.GetKeyDown(KeyCode.Escape))treePanel.SetActive(false);
#endif
            return;
        }
        if (IsSpectating) return;
        Vector2 pointer;
        bool click, cancel;
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current == null) return;
        pointer = Mouse.current.position.ReadValue();
        click = Mouse.current.leftButton.wasPressedThisFrame;
        cancel = Mouse.current.rightButton.wasPressedThisFrame || (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame);
#else
        pointer = Input.mousePosition;
        click = Input.GetMouseButtonDown(0);
        cancel = Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape);
#endif
        if (cancel) { CancelPlacement(); return; }
        if (RectTransformUtility.RectangleContainsScreenPoint(shopPanel, pointer) ||
            (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()))
        {
            marker.enabled = false;
            return;
        }
        Camera camera = Camera.main;
        HexTile hovered = camera == null ? null : PickTile(camera.ScreenPointToRay(pointer));
        marker.enabled = hovered != null;
        if (click && selected < 0)
        {
            ModularTower clickedTower = hovered != null && hovered.TowerSlot != null ? hovered.TowerSlot.Tower : null;
            if(clickedTower!=null)OpenQuickUpgrade(hovered);
            ArrowTower.SetRangeSelected(clickedTower != null ? clickedTower.GetComponent<ArrowTower>() : null);
        }
        if (hovered == null) return;
        if(selected<0){marker.enabled=false;return;}
        bool valid = ValidTarget(hovered);
        var hint=TargetHint(hovered);if(hint!=null)statusLabel.text=valid?hint:"Not a compatible target · see card requirements";
        markerMaterial.color = valid ? new Color(0.35f, 1f, 0.55f) : new Color(1f, 0.25f, 0.2f);
        for (int i = 0; i < 6; i++)
        {
            float angle = i * Mathf.PI / 3f;
            marker.SetPosition(i, hovered.transform.TransformPoint(new Vector3(Mathf.Cos(angle) * 0.92f, hovered.SurfaceHeight + 0.04f, Mathf.Sin(angle) * 0.92f)));
        }
        if (click && !TryPurchaseTile(hovered)) statusLabel.text = offers[selected] == ShopItem.RaiseHex ?
            "Choose a hex away from the orc route. The road must stay clear." : "Blue: build on an empty raised hex.";
    }

    private void ClearPlacementHexes()
    {
        foreach(var hex in placementHexes)hex.SetActive(false);
        HighlightedBuildCount=HighlightedUpgradeCount=0;highlightedOffer=-2;
    }
    private Material PlacementMaterial(string resource,Color color)
    {
        var template=Resources.Load<Material>(resource);var material=template!=null?new Material(template):new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        material.SetFloat("_Surface",1);material.SetFloat("_Blend",0);material.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha);material.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);material.SetFloat("_ZWrite",0);material.SetFloat("_Cull",0);material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");material.SetOverrideTag("RenderType","Transparent");material.renderQueue=3000;material.SetColor("_BaseColor",color);return material;
    }
    private void UpdatePlacementHexes()
    {
        if(selected<0||IsSpectating||tiles==null||(treePanel!=null&&treePanel.activeSelf)||match!=null&&!match.LocalCanBuild)
        {if(highlightedOffer!=-2)ClearPlacementHexes();return;}
        int sequence=match?.Sequence??0;
        if(highlightedOffer==selected&&highlightSequence==sequence)return;
        highlightedOffer=selected;highlightSequence=sequence;HighlightedBuildCount=HighlightedUpgradeCount=0;
        if(placementHexMesh==null)
        {
            placementHexMesh=new Mesh{name="Placement hex surface"};var vertices=new Vector3[7];var triangles=new int[18];
            for(int i=0;i<6;i++){float angle=i*Mathf.PI/3;vertices[i+1]=new Vector3(Mathf.Cos(angle)*.91f,0,Mathf.Sin(angle)*.91f);triangles[i*3]=0;triangles[i*3+1]=(i+1)%6+1;triangles[i*3+2]=i+1;}
            placementHexMesh.vertices=vertices;placementHexMesh.triangles=triangles;placementHexMesh.RecalculateNormals();
            buildHexMaterial=PlacementMaterial("PlacementBuild",new Color(.08f,.55f,1,.3f));upgradeHexMaterial=PlacementMaterial("PlacementUpgrade",new Color(.65f,.18f,1,.36f));
            buildEdgeMaterial=new Material(Resources.Load<Material>("GameplayUnlit")){color=new Color(.2f,.7f,1)};upgradeEdgeMaterial=new Material(buildEdgeMaterial){color=new Color(.76f,.35f,1)};
        }
        int used=0;
        for(int cell=0;cell<tiles.Length;cell++)
        {
            var tile=tiles[cell];if(tile==null||!ValidTarget(tile))continue;bool upgrade=offers[selected]!=ShopItem.RaiseHex&&Occupied(cell);
            GameObject hex;
            if(used<placementHexes.Count)hex=placementHexes[used];
            else
            {
                hex=new GameObject("Valid placement hex",typeof(MeshFilter),typeof(MeshRenderer));hex.transform.SetParent(transform,false);hex.GetComponent<MeshFilter>().sharedMesh=placementHexMesh;
                var renderer=hex.GetComponent<MeshRenderer>();renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
                var outline=hex.AddComponent<LineRenderer>();outline.loop=true;outline.positionCount=6;outline.useWorldSpace=false;outline.startWidth=outline.endWidth=.028f;outline.sharedMaterial=buildEdgeMaterial;
                for(int i=0;i<6;i++){float angle=i*Mathf.PI/3;outline.SetPosition(i,new Vector3(Mathf.Cos(angle)*.93f,.009f,Mathf.Sin(angle)*.93f));}
                placementHexes.Add(hex);
            }
            hex.SetActive(true);hex.transform.position=tile.transform.TransformPoint(Vector3.up*(tile.SurfaceHeight+.025f));hex.transform.rotation=tile.transform.rotation;hex.transform.localScale=tile.transform.lossyScale;
            hex.GetComponent<MeshRenderer>().sharedMaterial=upgrade?upgradeHexMaterial:buildHexMaterial;
            var edge=hex.GetComponent<LineRenderer>();edge.sharedMaterial=upgrade?upgradeEdgeMaterial:buildEdgeMaterial;edge.startColor=edge.endColor=upgrade?new Color(.76f,.35f,1):new Color(.2f,.7f,1);
            if(upgrade)HighlightedUpgradeCount++;else HighlightedBuildCount++;used++;
        }
        for(int i=used;i<placementHexes.Count;i++)placementHexes[i].SetActive(false);
    }

    private HexTile PickTile(Ray ray)
    {
        // Resolve a tower model click to its ground hex for placement validation.
        HexTile towerTile=null;float nearestTower=float.PositiveInfinity;
        foreach(var hit in Physics.RaycastAll(ray,1000))
        {
            var tower=hit.collider.GetComponentInParent<ModularTower>();
            if(tower==null||hit.distance>=nearestTower)continue;
            var tile=tower.GetComponentInParent<HexTile>();
            if(tile!=null&&tile.gameObject.scene==gameObject.scene){towerTile=tile;nearestTower=hit.distance;}
        }
        if(towerTile!=null)return towerTile;
        HexTile closest = null;
        float nearest = float.PositiveInfinity;
        foreach (HexTile tile in tiles)
        {
            if (tile == null || !tile.isActiveAndEnabled) continue;
            var plane = new Plane(tile.transform.up, tile.transform.TransformPoint(Vector3.up * tile.SurfaceHeight));
            if (!plane.Raycast(ray, out float distance) || distance >= nearest) continue;
            Vector3 local = tile.transform.InverseTransformPoint(ray.GetPoint(distance));
            float x = Mathf.Abs(local.x), z = Mathf.Abs(local.z);
            if (x > 1f || z > 0.866026f || 1.732051f * x + z > 1.732051f) continue;
            nearest = distance;
            closest = tile;
        }
        return closest;
    }

    private void Refresh()
    {
        if (goldLabel == null) return;
        goldLabel.text = $"GOLD  {Gold}";
        statusLabel.text = selected < 0 ? "Build from shop · Choose an empty raised hex" :
            offers[selected] == ShopItem.RaiseHex ? "Raise a hex +1  |  Right-click / Esc to cancel" :
            "Blue: build · Right-click / Esc cancels";
        refreshButton.interactable = !HexPlacementRequired && Gold >= refreshPrice && (match == null || match.LocalCanBuild);
        refreshButton.GetComponentInChildren<Text>().text=$"REFRESH / {refreshPrice} GOLD";
        for (int i = 0; i < sold.Length; i++)
        {
            buttons[i].gameObject.SetActive(true);
            float slot=i;Layout((RectTransform)buttons[i].transform,new Vector2(slot/offers.Length,0),new Vector2((slot+1)/offers.Length,.8f),new Vector2(3,5),new Vector2(-3,-5));
            labels[i].text = sold[i] ? "SOLD" : CardTitle(i);
            cardIcons[i].sprite=TowerPresentation.Icon((OfferKind)offers[i]);
            cardIcons[i].color=sold[i]?new Color(.25f,.25f,.25f):CardReady(i)?Color.white:new Color(.4f,.4f,.4f);
            buttons[i].interactable = (match == null || match.LocalCanBuild) && !sold[i] && CardReady(i) && Gold >= GetPrice(i) &&
                (BoardSimulation.IsShard((OfferKind)offers[i]) || offers[i] == ShopItem.RaiseHex || PrefabFor(offers[i]) != null);
            var form=progression.Card((OfferKind)offers[i]);
            buttons[i].GetComponent<Image>().color=sold[i]?new Color(.08f,.1f,.13f):i==selected?new Color(.29f,.39f,.27f):form?.trait==0?new Color(.27f,.23f,.14f):form?.trait==1?new Color(.18f,.29f,.13f):form?.trait==2?new Color(.12f,.22f,.35f):form?.trait==3?new Color(.29f,.12f,.37f):new Color(.2f,.26f,.22f);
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
        Layout(shopPanel, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(-400, 12), new Vector2(400, 162));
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
            Layout(card,new Vector2(i/(float)offers.Length,0),new Vector2((i+1)/(float)offers.Length,.8f),new Vector2(3,5),new Vector2(-3,-5));
            buttons[i] = card.gameObject.AddComponent<Button>();
            buttons[i].onClick.AddListener(() => SelectOffer(index));
            labels[i] = Label("Tower Card", card, 16, TextAnchor.MiddleCenter);
            Layout(labels[i].rectTransform, Vector2.zero, new Vector2(1,.28f), new Vector2(5, 2), new Vector2(-5, 0));
            var portrait=new GameObject("Tower Portrait",typeof(RectTransform),typeof(Image));portrait.transform.SetParent(card,false);
            cardIcons[i]=portrait.GetComponent<Image>();cardIcons[i].preserveAspect=true;cardIcons[i].raycastTarget=false;
            Layout((RectTransform)portrait.transform,new Vector2(0,.3f),Vector2.one,new Vector2(3,2),new Vector2(-3,-3));
            var hover=card.gameObject.AddComponent<TowerHover>();hover.Content=()=>CardDetails(index);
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
    private void OnDestroy()
    {
        foreach(var ghost in pieceGhosts)if(ghost!=null&&ghost.sharedMaterial!=null)Destroy(ghost.sharedMaterial);
        if(placementHexMesh!=null)Destroy(placementHexMesh);if(buildHexMaterial!=null)Destroy(buildHexMaterial);if(upgradeHexMaterial!=null)Destroy(upgradeHexMaterial);if(buildEdgeMaterial!=null)Destroy(buildEdgeMaterial);if(upgradeEdgeMaterial!=null)Destroy(upgradeEdgeMaterial);
        foreach(var hex in placementHexes)if(hex!=null)Destroy(hex);
        if (greyMaterial != null) Destroy(greyMaterial);
        if (markerMaterial != null) Destroy(markerMaterial);
        if (ownedEventSystem != null) Destroy(ownedEventSystem);
    }
}






