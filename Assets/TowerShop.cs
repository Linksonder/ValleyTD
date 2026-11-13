using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using ValleyTD.Match;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
#endif

[DisallowMultipleComponent]
public sealed class TowerShop : MonoBehaviour
{
    public enum ShopItem { ArrowTower, RaiseHex, WildfangTower, RunekeeperTower }
    [SerializeField] private ModularTower arrowTowerPrefab;
    [SerializeField, Min(0)] private int startingGold = 30;
    [SerializeField, Min(1)] private int arrowTowerPrice = 10;
    [SerializeField, Min(1)] private int raiseHexPrice = 5;
    [SerializeField, Min(1)] private int refreshPrice = 5;
    private readonly ShopItem[] offers = new ShopItem[5];
    private readonly bool[] sold = new bool[5];
    private readonly Button[] buttons = new Button[5];
    private readonly Text[] labels = new Text[5];
    private int selected = -1;
    private Text goldLabel, statusLabel;
    private Button refreshButton;
    private RectTransform shopPanel;
    private GameObject uiRoot;
    private GameObject ownedEventSystem;
    private HexTile[] tiles;
    private LineRenderer marker;
    private Material markerMaterial;
    private MatchRuntime match;
    public void BindMatch(MatchRuntime value) { match = value; }
    public void ApplyMatchBoard(BoardSimulation board)
    {
        if (match.Summary != null) { arrowTowerPrice = match.Summary.towerPrice; raiseHexPrice = match.Summary.raisePrice; refreshPrice = match.Summary.refreshPrice; }
        Gold = board.Gold;
        for (int i = 0; i < 5; i++) { offers[i] = (ShopItem)board.Offers[i]; sold[i] = board.Sold[i]; }
        if (selected >= 0 && (sold[selected] || !match.LocalCanBuild)) CancelPlacement();
        Refresh();
    }
    public void ApplyMatchState(BoardSnapshot snapshot)
    {
        if (match.Summary != null) { arrowTowerPrice = match.Summary.towerPrice; raiseHexPrice = match.Summary.raisePrice; refreshPrice = match.Summary.refreshPrice; }
        Gold = snapshot.gold;
        for (int i = 0; i < 5; i++) { offers[i] = (ShopItem)snapshot.offers[i]; sold[i] = snapshot.sold[i]; }
        if (selected >= 0 && (sold[selected] || !match.LocalCanBuild)) CancelPlacement();
        Refresh();
    }
    public int Gold { get; private set; }
    public bool IsSpectating { get; private set; }
    public ModularTower ArrowTowerPrefab => arrowTowerPrefab;
    private ModularTower wildfangPrefab,runekeeperPrefab;
    public ModularTower PrefabFor(ShopItem item)
    {
        if (item == ShopItem.RunekeeperTower) { if (runekeeperPrefab == null) runekeeperPrefab = Resources.Load<ModularTower>("Towers/RunekeeperTower"); return runekeeperPrefab; }
        if (item != ShopItem.WildfangTower) return arrowTowerPrefab;
        if (wildfangPrefab == null) wildfangPrefab = Resources.Load<ModularTower>("Towers/WildfangTower");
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
    public int GetPrice(int index) => offers[index] != ShopItem.RaiseHex ? arrowTowerPrice : raiseHexPrice;
    public bool IsSold(int index) => index >= 0 && index < sold.Length && sold[index];

    private void Awake()
    {
        Gold = startingGold;
        RollOffers();
    }

    private void RollOffers()
    {
        // Every refresh includes both types, with the remaining offers and order randomized.
        for (int i = 0; i < offers.Length; i++)
        {
            sold[i] = false;
            offers[i] = i == 0 ? ShopItem.ArrowTower : i == 1 ? ShopItem.RaiseHex : i == 2 ? ShopItem.WildfangTower : i == 3 ? ShopItem.RunekeeperTower :
                (ShopItem)Random.Range(0, 4);
        }
        for (int i = offers.Length - 1; i > 0; i--)
        {
            int other = Random.Range(0, i + 1);
            ShopItem swap = offers[i]; offers[i] = offers[other]; offers[other] = swap;
        }
    }

    public bool TryRefreshShop()
    {
        if (IsSpectating || Gold < refreshPrice) return false;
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
        tiles = FindObjectsByType<HexTile>(FindObjectsSortMode.None);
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
        if (IsSpectating || index < 0 || index >= sold.Length || sold[index] || Gold < GetPrice(index) ||
            (offers[index] != ShopItem.RaiseHex && PrefabFor(offers[index]) == null)) return false;
        selected = index;
        Refresh();
        return true;
    }

    public void CancelPlacement()
    {
        selected = -1;
        if (marker != null) marker.enabled = false;
        Refresh();
    }

    public bool TryPurchase(HexTowerSlot slot)
    {
        return slot != null && TryPurchaseTile(slot.GetComponentInParent<HexTile>());
    }

    public bool TryPurchaseTile(HexTile tile)
    {
        if (IsSpectating || selected < 0 || sold[selected] || Gold < GetPrice(selected) || tile == null || tile.gameObject.scene != gameObject.scene) return false;
        if (match != null)
        {
            if (!match.LocalCanBuild) return false;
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
        if (IsSpectating || selected < 0) return;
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
        if (hovered == null) return;
        bool valid = offers[selected] == ShopItem.RaiseHex ? hovered.CanRaise :
            hovered.TowerSlot != null && hovered.TowerSlot.CanBuild;
        markerMaterial.color = valid ? new Color(0.35f, 1f, 0.55f) : new Color(1f, 0.25f, 0.2f);
        for (int i = 0; i < 6; i++)
        {
            float angle = i * Mathf.PI / 3f;
            marker.SetPosition(i, hovered.transform.TransformPoint(new Vector3(Mathf.Cos(angle) * 0.92f, hovered.SurfaceHeight + 0.04f, Mathf.Sin(angle) * 0.92f)));
        }
        if (click && !TryPurchaseTile(hovered)) statusLabel.text = offers[selected] == ShopItem.RaiseHex ?
            "Choose a hex away from the orc route. The road must stay clear." : "Choose an empty raised hex to build.";
    }

    private HexTile PickTile(Ray ray)
    {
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
        statusLabel.text = selected < 0 ? "SHOP  |  Choose an item, then a hex" :
            offers[selected] == ShopItem.RaiseHex ? "Raise a hex +1  |  Right-click / Esc to cancel" :
            "Build on a raised hex  |  Right-click / Esc to cancel";
        refreshButton.interactable = Gold >= refreshPrice && (match == null || match.LocalCanBuild);
        for (int i = 0; i < sold.Length; i++)
        {
            labels[i].text = sold[i] ? "" : offers[i] == ShopItem.ArrowTower ?
                $"PALADIN ARROW\n20 damage / 1 shot per sec\n{arrowTowerPrice} GOLD" : offers[i] == ShopItem.WildfangTower ?
                $"WILDFANG\nNature / 10 dmg / 2.5 per sec\n{arrowTowerPrice} GOLD" :
                offers[i] == ShopItem.RunekeeperTower ? $"RUNEKEEPER\nLaser / 2 dmg per 0.25 sec\n{arrowTowerPrice} GOLD" :
                $"RAISE HEX\n+1 height\n{raiseHexPrice} GOLD";
            buttons[i].interactable = (match == null || match.LocalCanBuild) && !sold[i] && Gold >= GetPrice(i) &&
                (offers[i] == ShopItem.RaiseHex || PrefabFor(offers[i]) != null);
            buttons[i].GetComponent<Image>().color = sold[i] ? new Color(0.08f, 0.10f, 0.13f) : i == selected ? new Color(0.29f, 0.39f, 0.27f) :
                offers[i] == ShopItem.RunekeeperTower ? new Color(0.12f, 0.23f, 0.39f) : offers[i] == ShopItem.WildfangTower ? new Color(0.22f, 0.31f, 0.13f) : offers[i] == ShopItem.RaiseHex ? new Color(0.20f, 0.29f, 0.22f) : new Color(0.19f, 0.23f, 0.27f);
        }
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
        uiRoot.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = uiRoot.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = 0.5f;
        shopPanel = Panel("Shop", uiRoot.transform, new Color(0.07f, 0.09f, 0.12f, 0.96f));
        Layout(shopPanel, new Vector2(0, 0), new Vector2(1, 0), new Vector2(12, 12), new Vector2(-12, 178));
        goldLabel = Label("Gold", shopPanel, 24, TextAnchor.MiddleRight);
        Layout(goldLabel.rectTransform, new Vector2(0.65f, 0.75f), new Vector2(0.81f, 1), Vector2.zero, new Vector2(-12, -4));
        statusLabel = Label("Instructions", shopPanel, 16, TextAnchor.MiddleLeft);
        Layout(statusLabel.rectTransform, new Vector2(0, 0.75f), new Vector2(0.65f, 1), new Vector2(18, 0), new Vector2(0, -4));
        RectTransform refreshCard = Panel("Refresh Shop", shopPanel, new Color(0.35f, 0.28f, 0.15f));
        Layout(refreshCard, new Vector2(0.81f, 0.75f), Vector2.one, new Vector2(0, 3), new Vector2(-10, -6));
        refreshButton = refreshCard.gameObject.AddComponent<Button>();
        refreshButton.onClick.AddListener(() => TryRefreshShop());
        Text refreshText = Label("Refresh", refreshCard, 17, TextAnchor.MiddleCenter);
        refreshText.text = $"REFRESH  /  {refreshPrice} GOLD";
        Layout(refreshText.rectTransform, Vector2.zero, Vector2.one, new Vector2(4, 0), new Vector2(-4, 0));
        for (int i = 0; i < 5; i++)
        {
            int index = i;
            RectTransform card = Panel($"Offer {i + 1}", shopPanel, Color.white);
            Layout(card, new Vector2(i / 5f, 0), new Vector2((i + 1) / 5f, 0.75f), new Vector2(10, 12), new Vector2(-10, -4));
            buttons[i] = card.gameObject.AddComponent<Button>();
            buttons[i].onClick.AddListener(() => SelectOffer(index));
            labels[i] = Label("Arrow Tower", card, 18, TextAnchor.MiddleCenter);
            Layout(labels[i].rectTransform, Vector2.zero, Vector2.one, new Vector2(6, 6), new Vector2(-6, -6));
        }
    }

    private static RectTransform Panel(string name, Transform parent, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        go.GetComponent<Image>().color = color;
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
        if (markerMaterial != null) Destroy(markerMaterial);
        if (ownedEventSystem != null) Destroy(ownedEventSystem);
    }
}






