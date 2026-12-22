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
    private AudioSource interactionAudio;
    private float nextInteractionSound;
    private RoundPhase? heardPhase;
    private int heardRound;
    private int heardHexPlacements=-1;
    private int heardCountdownSecond=-1;
    private void UpdatePhaseSound()
    {
        var summary=match?.Summary;
        if(summary==null||match.Session.LocalBoard<0)return;
        bool changed=heardPhase.HasValue&&(heardPhase.Value!=summary.phase||heardRound!=summary.round);
        if(summary.finished){heardPhase=null;heardCountdownSecond=-1;return;}
        int seconds=Mathf.CeilToInt(summary.remaining);
        if(!match.CombatPaused&&Time.timeScale>0f&&seconds>=1&&seconds<=4&&
            (seconds!=heardCountdownSecond||changed))
            PlayInteractionSound(seconds==1?"CountdownPong":"CountdownPing",true);
        heardCountdownSecond=seconds;
        int placements=summary.players[match.Session.LocalBoard].hexPlacements;
        if(heardHexPlacements>=0&&placements>heardHexPlacements)PlayInteractionSound("HexPlace",true);
        heardHexPlacements=placements;
        heardPhase=summary.phase;heardRound=summary.round;
    }
    private void PlayInteractionSound(string cue,bool priority=false)
    {
        if (!gameObject.activeInHierarchy || !priority&&Time.unscaledTime < nextInteractionSound) return;
        var clip = Resources.Load<AudioClip>("Audio/Interactions/" + cue);
        if (clip == null) return;
        if (interactionAudio == null)
        {
            interactionAudio = gameObject.AddComponent<AudioSource>();
            interactionAudio.playOnAwake = false;
            interactionAudio.spatialBlend = 0f;
            interactionAudio.volume = .25f;
        }
        nextInteractionSound = Time.unscaledTime + .06f;
        bool round=cue=="CountdownPing"||cue=="CountdownPong"||cue=="Countdown"||cue=="RoundEnd"||cue=="Phase";
        interactionAudio.volume=.25f;
        interactionAudio.PlayOneShot(clip,round?GameSoundSettings.RoundCues:GameSoundSettings.Interface);
    }
    public enum ShopItem { ArrowTower, RaiseHex, WildfangTower, RunekeeperTower, CannonTower, BallistaTower, JusticarWatchtower, SunArbalestUpgrade, VotiveChapelUpgrade, DawnMortar, Judgment, HighJusticar, SolarBastion, ThornPiercer, Snarefang, BriarVolley, Huntmaster, Elderfang, Worldthorn, ArcaneBurst, FrostRune, StormGlyph, ArcaneLance, PrismBeam, Cataclysm, SporebornTower, SunspireBeacon, SanctuaryOfGrace, FangBallista, FalconRoost, SpiralTotem, SporeMortar, JusticarShard, WildfangShard, RunekeeperShard, SporebornShard, HexBox, ScraplingBoltwatch, ScraplingsShard, ScraplingBoomcannon, ScraplingSawspitter, RuneWeaver=86 }
    [SerializeField] private ModularTower arrowTowerPrefab;
    [SerializeField, Min(0)] private int startingGold = 30;
    [SerializeField, Min(1)] private int arrowTowerPrice = 10;
    [SerializeField, Min(1)] private int raiseHexPrice = 5;
    [SerializeField, Min(1)] private int refreshPrice = 5;
    private readonly ShopItem[] offers = new ShopItem[TowerStats.OfferCount];
    private readonly bool[] sold = new bool[TowerStats.OfferCount];
    private readonly HudIcon[] shopSymbols=new HudIcon[TowerStats.OfferCount];
    private readonly Image[] shopUpgradePortraits=new Image[TowerStats.OfferCount];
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
    private Material invalidUpgradeMaterial;
    private Material buildHexMaterial,upgradeHexMaterial,buildEdgeMaterial,upgradeEdgeMaterial;
    private readonly System.Collections.Generic.List<GameObject> placementHexes=new System.Collections.Generic.List<GameObject>();
    private int highlightedOffer=-2,highlightSequence=-1;
    public int HighlightedBuildCount { get; private set; }
    public int HighlightedUpgradeCount { get; private set; }
    private MatchRuntime match;
    public void BindMatch(MatchRuntime value) { match = value; }
    public void ApplyMatchBoard(BoardSimulation board)
    {
        ObserveShopRevision(board.ShopRevision);
        if (match?.Summary != null) { arrowTowerPrice = match.Summary.towerPrice; raiseHexPrice = match.Summary.raisePrice; refreshPrice = match.Summary.refreshPrice; }
        ObserveFreeRefreshes(board.FreeRefreshes);if(board.FreeRefreshes>0)refreshPrice=0;
        earnedAffinities=board.UnlockedAffinities;Gold = board.Gold;liveProgressionBoard=board;progressionSnapshot=null;affinity=board.JusticarAffinity;unlockedAffinity=board.UnlockedJusticarAffinity;
        for (int i = 0; i < offers.Length; i++) { offers[i] = (ShopItem)board.Offers[i]; sold[i] = board.Sold[i]; }
        if (selected >= 0 && (sold[selected] || match != null && !match.LocalCanBuild)) CancelPlacement();
        Refresh();
    }
    public void ApplyMatchState(BoardSnapshot snapshot)
    {
        ObserveShopRevision(snapshot.shopRevision);
        if (match?.Summary != null) { arrowTowerPrice = match.Summary.towerPrice; raiseHexPrice = match.Summary.raisePrice; refreshPrice = match.Summary.refreshPrice; }
        ObserveFreeRefreshes(snapshot.freeRefreshes);if(snapshot.freeRefreshes>0)refreshPrice=0;
        earnedAffinities=snapshot.unlockedAffinities??new[]{snapshot.unlockedJusticarAffinity,0,0,0,0};Gold = snapshot.gold;liveProgressionBoard=null;progressionSnapshot=snapshot;affinity=snapshot.justicarAffinity;unlockedAffinity=snapshot.unlockedJusticarAffinity;
        for (int i = 0; i < offers.Length; i++) { offers[i] = (ShopItem)snapshot.offers[i]; sold[i] = snapshot.sold[i]; }
        if (selected >= 0 && (sold[selected] || match != null && !match.LocalCanBuild)) CancelPlacement();
        Refresh();
    }
    public int Gold { get; private set; }
    private int OpeningRaisesRemaining=>liveProgressionBoard?.OpeningRaisesRemaining??progressionSnapshot?.openingRaisesRemaining??0;
    public bool IsSpectating { get; private set; }
    public ModularTower ArrowTowerPrefab => arrowTowerPrefab;
    public void SetSpectating(bool value)
    {
        if(value)ClosePlacedDetails();
        IsSpectating = value;
        CancelPlacement();
        if (uiRoot != null) uiRoot.SetActive(!value || match!=null&&match.View!=null&&match.View.SendingPanelOpen&&match.View.ViewedPlayer==match.Session.LocalBoard);
        if(shopPanel!=null)shopPanel.gameObject.SetActive(!value&&!SoloDraft);
    }
    public int SelectedOffer => selected;
    public bool BlocksShopHotkeys=>menuJournalMode||treePanel!=null&&treePanel.activeInHierarchy||quickUpgradePanel!=null&&quickUpgradePanel.activeInHierarchy||placedDetailsCell>=0||hexChoicePanel!=null&&hexChoicePanel.activeInHierarchy||HexPlacementRequired||GiftOpening;
    public int Price => arrowTowerPrice;
    public int RefreshPrice => refreshPrice;
    public ShopItem GetOffer(int index) => offers[index];
    public int GetPrice(int index)
    {
        var offer = (OfferKind)offers[index];
        if (liveProgressionBoard != null) return liveProgressionBoard.OfferPrice(offer);
        if (progressionSnapshot?.offerPrices != null) return progressionSnapshot.offerPrices[index];
        return progression.shardUpgrades.Offer(offer)?.goldCost ?? progression.Card(offer)?.price ?? (offer == OfferKind.RaiseHex ? raiseHexPrice : arrowTowerPrice);
    }
    public bool IsSold(int index) => index >= 0 && index < sold.Length && sold[index];

    private void Awake()
    {
        if(menuJournalMode)return;
        LoadProgression();Gold = startingGold;
        RollOffers();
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
    private void OnEnable(){if(!menuJournalMode)EnemyHealth.Killed += OnEnemyKilled;}
    private void OnDisable(){match?.Command(new PlayerCommand { kind = CommandKind.SetShopPlacement, count = 0 });EnemyHealth.Killed -= OnEnemyKilled;ClearRangeSelection();placingNormalHex=false;destroyingHex=false;UpdateHexPlacementButtonLock();}
    private void OnEnemyKilled(int reward)
    {
        if (match != null) return;
        Gold += reward;
        Refresh();
    }

    private void Start()
    {
        if(menuJournalMode)return;
        tiles = FindObjectsByType<HexTile>(FindObjectsSortMode.None).Where(t=>t.GetComponentInParent<NeighbourBoardMarker>()==null).OrderBy(t=>t.GridPosition.x).ThenBy(t=>t.GridPosition.y).ToArray();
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

    private bool CanSelectOffer(int index)
    {
        if (index < 0 || index >= offers.Length || IsSpectating || HexPlacementRequired || sold[index]) return false;
        if (match != null && !match.LocalCanBuild) return false;
        return CardReady(index) && Gold >= GetPrice(index);
    }

    public bool SelectOffer(int index)
    {
        bool accepted = SelectOfferCore(index);
        PlayInteractionSound(accepted ? "Select" : "Deny");
        return accepted;
    }

    private bool SelectOfferCore(int index)
    {
        if (!CanSelectOffer(index)) return false;
        var offer = offers[index];
        bool shard = BoardSimulation.IsShard((OfferKind)offer);
        if (offer == ShopItem.HexBox || shard)
            return match != null && match.Command(new PlayerCommand { kind = CommandKind.Buy, offer = index });
        if (progression.shardUpgrades.Offer((OfferKind)offer)==null && offer != ShopItem.RaiseHex && PrefabFor(offer) == null) return false;

        if (MazeEnabled)
        {
            selectedInventory = -1;
            placingNormalHex = false;destroyingHex=false;
            HideMazePreview();
        }
        if (quickUpgradePanel != null) quickUpgradePanel.SetActive(false);
        ClearRangeSelection();
        if (match != null && !match.Command(new PlayerCommand { kind = CommandKind.SetShopPlacement, count = 1 })) return false;
        selected = index;
        sanctuarySelectedCell = -1;
        Refresh();
        return true;
    }

    public void CancelPlacement()
    {
        movingPlacedCell=-1;
        ClearRangeSelection();
        placingNormalHex=false;destroyingHex=false;selectedInventory=-1;
        UpdateHexPlacementButtonLock();
        HideMazePreview();
        sanctuarySelectedCell=-1;
        if(quickUpgradePanel!=null)quickUpgradePanel.SetActive(false);
        bool hadSelection = selected >= 0;
        selected = -1;
        if (hadSelection) match?.Command(new PlayerCommand { kind = CommandKind.SetShopPlacement, count = 0 });
        UpdateSanctuaryCoverage();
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
        bool upgrade = selected >= 0 && progression.shardUpgrades.Offer((OfferKind)offers[selected]) != null;
        bool hex=selected>=0&&offers[selected]==ShopItem.RaiseHex;
        bool accepted = TryPurchaseTileCore(tile);
        if(!accepted||!hex||match==null)PlayInteractionSound(accepted ? hex ? "HexPlace" : upgrade ? "Upgrade" : "Place" : "Deny");
        return accepted;
    }

    private bool TryPurchaseTileCore(HexTile tile)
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

    private void OnDestroy()
    {
        if(routePreview!=null){if(routePreview.sharedMaterial!=null)Destroy(routePreview.sharedMaterial);Destroy(routePreview.gameObject);}
        DisposeSanctuaryCoverage();
        placementRange?.Dispose();
        foreach(var ghost in pieceGhosts)if(ghost!=null&&ghost.sharedMaterial!=null)Destroy(ghost.sharedMaterial);
        if(placementHexMesh!=null)Destroy(placementHexMesh);if(buildHexMaterial!=null)Destroy(buildHexMaterial);if(upgradeHexMaterial!=null)Destroy(upgradeHexMaterial);if(buildEdgeMaterial!=null)Destroy(buildEdgeMaterial);if(upgradeEdgeMaterial!=null)Destroy(upgradeEdgeMaterial);
        foreach(var hex in placementHexes)if(hex!=null)Destroy(hex);
        if (greyMaterial != null) Destroy(greyMaterial);
        if (markerMaterial != null) Destroy(markerMaterial);
        if (ownedEventSystem != null) Destroy(ownedEventSystem);
    }
}






