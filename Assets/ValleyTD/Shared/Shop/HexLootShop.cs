using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using ValleyTD.Match;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public sealed partial class TowerShop
{
    RectTransform inventoryPanel;
    readonly Button[] inventoryCells=new Button[36];
    readonly Text[] inventoryCounts=new Text[36];
    readonly HudIcon[] inventoryIcons=new HudIcon[36];
    readonly HexPieceGraphic[] inventoryPieces=new HexPieceGraphic[36];
    int[] StoredPieces=>liveProgressionBoard?.StoredHexPieces.ToArray()??progressionSnapshot?.storedHexPieces??localLootBoard?.StoredHexPieces.ToArray()??Array.Empty<int>();
    Button hexBoxButton;
    Text hexBoxCaption;
    GameObject hexChoicePanel;
    readonly List<LineRenderer> pieceGhosts=new List<LineRenderer>();
    BoardSimulation localLootBoard,clientPlacementBoard;
    int clientPlacementSequence=-1,shownBox=-1;
    bool hexCommandPending;
    float hexCommandTime;
    int BoxCount=>liveProgressionBoard?.HexBoxes??progressionSnapshot?.hexBoxes??localLootBoard?.HexBoxes??0;
    int GiftCount=>liveProgressionBoard?.GiftsGranted??progressionSnapshot?.giftsGranted??localLootBoard?.GiftsGranted??0;
    int ClaimedCount=>liveProgressionBoard?.GiftsClaimed??progressionSnapshot?.giftsClaimed??localLootBoard?.GiftsClaimed??0;
    GameObject giftBox;
    RectTransform flyingGift;
    float giftFlight;
    int presentedGift;
    int HexOpened=>liveProgressionBoard?.HexBoxesOpened??progressionSnapshot?.hexBoxesOpened??localLootBoard?.HexBoxesOpened??0;
    bool HexPending=>liveProgressionBoard?.HexBoxPending??progressionSnapshot?.hexBoxPending??localLootBoard?.HexBoxPending??false;
    int HexSelected=>liveProgressionBoard?.PendingHexPiece??progressionSnapshot?.pendingHexPiece??localLootBoard?.PendingHexPiece??-1;
    int[] HexChoices=>liveProgressionBoard?.HexBoxChoices??progressionSnapshot?.hexBoxChoices??localLootBoard?.HexBoxChoices??Array.Empty<int>();
    bool HexPlacementRequired=>HexSelected>=0;
    bool CanUseHexLoot=>(!IsSpectating||match!=null&&match.View!=null&&match.View.SendingPanelOpen&&match.View.ViewedPlayer==match.Session.LocalBoard)&&(match==null||match.LocalCanBuild);
    BoardSimulation PlacementBoard()
    {
        if(liveProgressionBoard!=null)return liveProgressionBoard;
        if(match==null&&localLootBoard!=null)return localLootBoard;
        if(clientPlacementBoard!=null&&clientPlacementSequence==(match?.Sequence??0))return clientPlacementBoard;
        var map=FindObjectsByType<HexMap>(FindObjectsSortMode.None).FirstOrDefault(m=>m.gameObject.scene==gameObject.scene);
        var route=FindObjectsByType<HexEnemyRoute>(FindObjectsSortMode.None).FirstOrDefault(r=>r.gameObject.scene==gameObject.scene);
        if(map==null||route==null)return null;
        // Network gift state is gated by the snapshot UI; a preview must not invent an unclaimed gift.
        var board=new BoardSimulation(SceneBoardDefinition.Read(map,route),new MatchRules{maze=MazeConfig.Copy(),openingFreeRaises=0,startingGold=Gold},1,grantStartingGift:match==null);
        if(progressionSnapshot?.inventory!=null)for(int i=0;i<board.Inventory.Length;i++)board.Inventory[i]=progressionSnapshot.inventory[i]?.Copy();
        if(match==null){localLootBoard=board;return board;}
        clientPlacementBoard=board;clientPlacementSequence=match.Sequence;return board;
    }
    bool HexCommand(PlayerCommand command)
    {
        if(!CanUseHexLoot||hexCommandPending&&command.kind!=CommandKind.PlaceInventoryItem&&command.kind!=CommandKind.BuyNormalHex)return false;
        if(match!=null)
        {
            hexCommandPending=match.Command(command);hexCommandTime=Time.unscaledTime;return hexCommandPending;
        }
        var board=PlacementBoard();if(board==null)return false;board.Gold=Gold;
        bool ok=command.kind==CommandKind.BuyPlaceNormalHex?board.BuyPlaceNormalHex(board.Definition.Index(command.x,command.y)):command.kind==CommandKind.BuyNormalHex?board.BuyNormalHex():command.kind==CommandKind.ChooseGiftPiece?board.ChooseGiftPiece(command.offer):command.kind==CommandKind.PlaceInventoryItem?board.PlaceInventory(command.offer,board.Definition.Index(command.x,command.y)):command.kind==CommandKind.OpenGift?board.OpenGift():command.kind==CommandKind.StoreHexPiece?board.StoreHexPiece(command.offer):command.kind==CommandKind.EquipHexPiece?board.EquipHexPiece(command.offer):command.kind==CommandKind.ReturnHexPiece?board.ReturnHexPiece():command.kind==CommandKind.ClaimGift?board.ClaimGift():command.kind==CommandKind.OpenHexBox?board.OpenHexBox():command.kind==CommandKind.ChooseHexPiece?board.ChooseHexPiece(command.offer):board.PlaceHexPiece(board.Definition.Index(command.x,command.y));
        if(!ok)return false;
        Gold=board.Gold;
        if(command.kind==CommandKind.BuyPlaceNormalHex||command.kind==CommandKind.PlaceHexPiece||command.kind==CommandKind.PlaceInventoryItem)
            foreach(var tile in tiles){int cell=board.Definition.Index(tile.GridPosition.x,tile.GridPosition.y);if(cell>=0)tile.ApplyViewHeight(board.Heights[cell]);}
        Refresh();return true;
    }
    void BuildHexLootUI()
    {
        if(MazeEnabled){BuildMazeInventoryUI();return;}
        inventoryPanel=Panel("Inventory 3 x 3",uiRoot.transform,new Color(.035f,.055f,.075f,.96f));
        Layout(inventoryPanel,Vector2.zero,Vector2.zero,new Vector2(16,16),new Vector2(154,154));
        for(int i=0;i<BoardSimulation.InventorySlotCount;i++)
        {
            int slot=i;int column=i%3,row=i/3;
            var cell=Panel("Inventory slot "+i,inventoryPanel,new Color(.09f,.13f,.16f));
            Layout(cell,new Vector2(0,1),new Vector2(0,1),new Vector2(6+column*42,-44-row*42),new Vector2(44+column*42,-6-row*42));
            inventoryCells[i]=cell.gameObject.AddComponent<Button>();
            inventoryCells[i].onClick.AddListener(()=>{if(slot==0)OpenHexLoot();else if(slot>=5&&slot-5<StoredPieces.Length){CancelPlacement();if(HexCommand(new PlayerCommand{kind=CommandKind.EquipHexPiece,offer=slot-5})&&match!=null)match.View.SendingPanelOpen=false;}});
            inventoryIcons[i]=HudIcon.Add(cell,i==0?HudIconKind.Gift:HudIconKind.Crystal,i>0&&i<5?TowerPresentation.TraitColour(i-1):new Color(1,.82f,.42f),4);
            var piece=new GameObject("Stored hex footprint",typeof(RectTransform),typeof(HexPieceGraphic));piece.transform.SetParent(cell,false);
            inventoryPieces[i]=piece.GetComponent<HexPieceGraphic>();inventoryPieces[i].raycastTarget=false;inventoryPieces[i].color=new Color(.45f,.9f,.7f);
            Layout((RectTransform)piece.transform,Vector2.zero,Vector2.one,new Vector2(3,3),new Vector2(-3,-3));
            inventoryCounts[i]=Label("Stack count",cell,10,TextAnchor.LowerRight);Layout(inventoryCounts[i].rectTransform,Vector2.zero,Vector2.one,Vector2.zero,new Vector2(-1,1));
            cell.gameObject.AddComponent<TowerHover>().Content=()=>slot==0?"Hex loot boxes ×"+BoxCount+"\nClick to open and choose a map piece.":slot<5?TowerPresentation.TraitName(slot-1)+" shards ×"+ShardBalance(slot-1)+"\nClick a tower to spend its matching shards.":slot-5<StoredPieces.Length?HexPieces.Name(StoredPieces[slot-5])+"\nClick to place. Right-click or Esc returns it to the bag.":"Empty inventory slot";
        }
        hexBoxButton=inventoryCells[0];
        hexBoxCaption=inventoryCounts[0];
        RefreshHexLootUI();
    }
    void OpenHexLoot()
    {
        if(!CanUseHexLoot||HexPlacementRequired)return;
        CancelPlacement();
        if(HexPending)ShowHexChoices();
        else if(!HexCommand(new PlayerCommand{kind=CommandKind.OpenHexBox}))statusLabel.text="No boxes available, or no room for a hex piece.";
    }
    void RefreshHexLootUI()
    {
        if(MazeEnabled){RefreshMazeInventoryUI();return;}
        if(hexBoxButton==null)return;
        if(hexCommandPending&&Time.unscaledTime-hexCommandTime>1)hexCommandPending=false;
        if(match==null)PlacementBoard();
        UpdateGiftPresentation();
        hexBoxCaption.text=BoxCount>0?BoxCount.ToString():"";
        var stored=StoredPieces;
        for(int i=0;i<BoardSimulation.InventorySlotCount;i++)
        {
            bool piece=i>=5&&i-5<stored.Length;
            inventoryPieces[i].gameObject.SetActive(piece);
            if(piece&&inventoryPieces[i].Variant!=stored[i-5]){inventoryPieces[i].Variant=stored[i-5];inventoryPieces[i].SetVerticesDirty();}
            inventoryIcons[i].gameObject.SetActive(i==0&&BoxCount>0||i>0&&i<5&&ShardBalance(i-1)>0);
            inventoryCounts[i].text=i==0?(BoxCount>0?BoxCount.ToString():""):i<5&&ShardBalance(i-1)>0?ShardBalance(i-1).ToString():"";
            if(i!=0)inventoryCells[i].interactable=CanUseHexLoot&&!HexPending&&(piece||i<5&&ShardBalance(i-1)>0);
        }
        hexBoxButton.interactable=CanUseHexLoot&&!HexPlacementRequired&&!hexCommandPending&&(HexPending||BoxCount>0&&ClaimedCount>=GiftCount);
        if(HexPending&&!HexPlacementRequired&&shownBox!=HexOpened){hexCommandPending=false;ShowHexChoices();}
        if(HexPlacementRequired)
        {
            hexCommandPending=false;
            if(hexChoicePanel!=null)hexChoicePanel.SetActive(false);
            statusLabel.text=HexPieces.Name(HexSelected)+" Â· Place the entire piece on empty ground";
            foreach(var button in buttons)button.interactable=false;
            refreshButton.interactable=false;
        }
        else foreach(var ghost in pieceGhosts)if(ghost!=null)ghost.gameObject.SetActive(false);
    }
    void UpdateGiftPresentation()
    {
        if(flyingGift!=null)
        {
            inventoryPanel.gameObject.SetActive(true);giftFlight+=Time.unscaledDeltaTime;
            float t=Mathf.SmoothStep(0,1,Mathf.Clamp01(giftFlight/.65f));
            flyingGift.position=Vector3.Lerp(((RectTransform)uiRoot.transform).TransformPoint(Vector3.zero),inventoryCells[Mathf.Min(5+Mathf.Max(0,StoredPieces.Length-1),BoardSimulation.InventorySlotCount-1)].transform.position,t);
            flyingGift.localScale=Vector3.one*Mathf.Lerp(1,.25f,t);
            if(t>=1){Destroy(flyingGift.gameObject);flyingGift=null;}
        }
        if(GiftCount<=ClaimedCount||GiftCount<=presentedGift||giftBox!=null||flyingGift!=null||!CanUseHexLoot)return;
        var panel=Panel("Gift box",uiRoot.transform,new Color(.32f,.20f,.09f));giftBox=panel.gameObject;
        Layout(panel,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(-100,-85),new Vector2(100,85));
        var ribbon=Panel("Ribbon",panel,new Color(1,.72f,.25f));Layout(ribbon,new Vector2(.44f,0),new Vector2(.56f,1),Vector2.zero,Vector2.zero);ribbon.GetComponent<Image>().raycastTarget=false;
        var cross=Panel("Ribbon cross",panel,new Color(1,.72f,.25f));Layout(cross,new Vector2(0,.64f),new Vector2(1,.76f),Vector2.zero,Vector2.zero);cross.GetComponent<Image>().raycastTarget=false;
        var text=Label("Collect gift",panel,20,TextAnchor.MiddleCenter);text.text="";HudIcon.Add(panel,HudIconKind.Gift,new Color(1,.82f,.35f),32);panel.gameObject.AddComponent<TowerHover>().Content=()=>"Gift round · Click to choose a hex piece";Layout(text.rectTransform,Vector2.zero,Vector2.one,new Vector2(8,8),new Vector2(-8,-8));
        var button=panel.gameObject.AddComponent<Button>();button.onClick.AddListener(()=>{
            if(!HexCommand(new PlayerCommand{kind=CommandKind.OpenGift}))return;
            presentedGift=GiftCount;button.interactable=false;Destroy(panel.gameObject);giftBox=null;
        });
    }
    void ShowHexChoices()
    {
        if(MazeEnabled){ShowEmpoweredChoices();return;}
        if(!HexPending||HexPlacementRequired)return;
        if(treePanel!=null)treePanel.SetActive(false);
        if(hexChoicePanel!=null)Destroy(hexChoicePanel);
        shownBox=HexOpened;
        var panel=Panel("Choose a hex piece",uiRoot.transform,new Color(.035f,.055f,.09f,.99f));hexChoicePanel=panel.gameObject;
        Layout(panel,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(-370,-210),new Vector2(370,210));
        var title=Label("Choose one",panel,26,TextAnchor.MiddleCenter);title.text="";title.gameObject.SetActive(false);
        Layout(title.rectTransform,new Vector2(0,1),Vector2.one,new Vector2(12,-60),new Vector2(-12,-12));
        var board=PlacementBoard();var choices=HexChoices;
        for(int i=0;i<choices.Length;i++)
        {
            int variant=choices[i];bool fits=StoredPieces.Length<BoardSimulation.InventoryPieceCapacity;
            var card=Panel(HexPieces.Name(variant),panel,new Color(.12f,.22f,.26f));
            Layout(card,new Vector2(i/3f,0),new Vector2((i+1)/3f,1),new Vector2(14,90),new Vector2(-14,-80));
            var button=card.gameObject.AddComponent<Button>();button.interactable=fits;
            button.onClick.AddListener(()=>{
                if(HexCommand(new PlayerCommand{kind=CommandKind.StoreHexPiece,offer=variant}))
                {
                    if(hexChoicePanel!=null)hexChoicePanel.SetActive(false);inventoryPanel.gameObject.SetActive(true);
                    var reward=new GameObject("Collected hex piece",typeof(RectTransform),typeof(CanvasRenderer),typeof(HexPieceGraphic));reward.transform.SetParent(uiRoot.transform,false);
                    var shape=reward.GetComponent<HexPieceGraphic>();shape.Variant=variant;shape.color=new Color(.45f,.9f,.7f);shape.raycastTarget=false;
                    flyingGift=(RectTransform)reward.transform;flyingGift.anchorMin=flyingGift.anchorMax=new Vector2(.5f,.5f);flyingGift.sizeDelta=new Vector2(110,90);giftFlight=0;
                    ClearPlacementHexes();
                }
            });
            var graphic=new GameObject("Fixed shape",typeof(RectTransform),typeof(HexPieceGraphic));graphic.transform.SetParent(card,false);
            graphic.GetComponent<HexPieceGraphic>().Variant=variant;graphic.GetComponent<HexPieceGraphic>().color=fits?new Color(.45f,.85f,.65f):Color.gray;graphic.GetComponent<HexPieceGraphic>().raycastTarget=false;
            Layout((RectTransform)graphic.transform,new Vector2(0,.25f),Vector2.one,new Vector2(12,12),new Vector2(-12,-12));
            var caption=Label("Piece name",card,18,TextAnchor.MiddleCenter);caption.text="";caption.gameObject.SetActive(false);card.gameObject.AddComponent<TowerHover>().Content=()=>HexPieces.Name(variant)+"\nCollect in your inventory.";
            Layout(caption.rectTransform,Vector2.zero,new Vector2(1,.25f),new Vector2(4,2),new Vector2(-4,0));
        }
        var help=Label("Place immediately",panel,17,TextAnchor.MiddleCenter);help.text="";help.gameObject.SetActive(false);
        Layout(help.rectTransform,Vector2.zero,new Vector2(1,0),new Vector2(12,12),new Vector2(-12,78));
    }
    bool UpdateHexLootInput()
    {
        if(MazeEnabled)return UpdateMazePlacement();
        RefreshHexLootUI();
        if(HexPending&&!HexPlacementRequired)return true;
        if(!HexPlacementRequired)return false;
#if ENABLE_INPUT_SYSTEM
        bool cancel=Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame||Mouse.current!=null&&Mouse.current.rightButton.wasPressedThisFrame;
#else
        bool cancel=Input.GetKeyDown(KeyCode.Escape)||Input.GetMouseButtonDown(1);
#endif
        if(cancel&&HexCommand(new PlayerCommand{kind=CommandKind.ReturnHexPiece})){HidePieceGhosts();return true;}
        ClearPlacementHexes();if(marker!=null)marker.enabled=false;
        if(!CanUseHexLoot)return true;
        Vector2 pointer;bool click;
#if ENABLE_INPUT_SYSTEM
        if(Mouse.current==null)return true;
        pointer=Mouse.current.position.ReadValue();click=Mouse.current.leftButton.wasPressedThisFrame;
#else
        pointer=Input.mousePosition;click=Input.GetMouseButtonDown(0);
#endif
        if(EventSystem.current!=null&&EventSystem.current.IsPointerOverGameObject()){HidePieceGhosts();return true;}
        var camera=Camera.main;var hovered=camera==null?null:PickTile(camera.ScreenPointToRay(pointer));
        var board=PlacementBoard();if(hovered==null||board==null){HidePieceGhosts();return true;}
        int anchor=board.Definition.Index(hovered.GridPosition.x,hovered.GridPosition.y);
        bool valid=board.CanPlaceHexPiece(HexSelected,anchor);
        DrawPieceGhost(hovered,valid);
        statusLabel.text=valid?"Click to place "+HexPieces.Name(HexSelected):"Piece must fit on empty ground and leave the creature route open";
        if(click&&valid&&HexCommand(new PlayerCommand{kind=CommandKind.PlaceHexPiece,x=hovered.GridPosition.x,y=hovered.GridPosition.y}))HidePieceGhosts();
        return true;
    }
    void HidePieceGhosts(){foreach(var ghost in pieceGhosts)if(ghost!=null)ghost.gameObject.SetActive(false);}
    void DrawPieceGhost(HexTile anchor,bool valid)
    {
        var positions=HexPieces.Coordinates(HexSelected,anchor.GridPosition);
        var color=valid?new Color(.25f,1,.55f):new Color(1,.25f,.2f);
        for(int i=0;i<positions.Length;i++)
        {
            if(pieceGhosts.Count<=i)
            {
                var go=new GameObject("Hex piece preview",typeof(LineRenderer));go.transform.SetParent(transform,false);var line=go.GetComponent<LineRenderer>();
                line.loop=true;line.positionCount=6;line.useWorldSpace=false;line.startWidth=line.endWidth=.075f;
                line.sharedMaterial=new Material(Resources.Load<Material>("GameplayUnlit"));pieceGhosts.Add(line);
            }
            var ghost=pieceGhosts[i];ghost.gameObject.SetActive(true);ghost.startColor=ghost.endColor=MazeEnabled&&valid&&GiftChoice>=0&&i==GiftEmpowered[GiftChoice]?EmpowerColour(GiftChoice):color;ghost.sharedMaterial.color=ghost.startColor;
            var tile=tiles.FirstOrDefault(t=>t.GridPosition==positions[i]);
            if(tile!=null){ghost.transform.position=tile.transform.TransformPoint(Vector3.up*(tile.SurfaceHeight+.08f));ghost.transform.rotation=tile.transform.rotation;ghost.transform.localScale=tile.transform.lossyScale;}
            else
            {
                var p=positions[i];var a=anchor.GridPosition;
                ghost.transform.position=anchor.transform.TransformPoint(new Vector3((p.x-a.x)*1.5f,anchor.SurfaceHeight+.08f,(p.y-a.y+((p.x&1)-(a.x&1))*.5f)*Mathf.Sqrt(3)));
                ghost.transform.rotation=anchor.transform.rotation;ghost.transform.localScale=anchor.transform.lossyScale;
            }
            for(int v=0;v<6;v++){float angle=v*Mathf.PI/3;ghost.SetPosition(v,new Vector3(Mathf.Cos(angle)*.93f,0,Mathf.Sin(angle)*.93f));}
        }
        for(int i=positions.Length;i<pieceGhosts.Count;i++)pieceGhosts[i].gameObject.SetActive(false);
    }
}

/// <summary>Displays the actual fixed axial footprint offered by the box.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class HexPieceGraphic : MaskableGraphic
{
    public int Variant;
    public int EmpoweredIndex=-1;
    public Color EmpoweredColor=new Color(1,.75f,.2f);
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();var cells=HexPieces.Offsets(Variant);if(cells.Length==0)return;
        var points=cells.Select(p=>new Vector2(p.x*1.5f,(p.y+p.x*.5f)*Mathf.Sqrt(3))).ToArray();
        var min=new Vector2(points.Min(p=>p.x)-1,points.Min(p=>p.y)-.87f);var max=new Vector2(points.Max(p=>p.x)+1,points.Max(p=>p.y)+.87f);
        float scale=Mathf.Min(rectTransform.rect.width/(max.x-min.x),rectTransform.rect.height/(max.y-min.y));
        for(int cell=0;cell<points.Length;cell++)
        {
            var point=points[cell];var tint=cell==EmpoweredIndex?EmpoweredColor:color;
            int start=vh.currentVertCount;Vector2 centre=rectTransform.rect.center+(point-(min+max)*.5f)*scale;
            vh.AddVert(centre,tint,Vector2.zero);
            for(int i=0;i<6;i++){float a=i*Mathf.PI/3;vh.AddVert(centre+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*.91f*scale,tint,Vector2.zero);}
            for(int i=0;i<6;i++)vh.AddTriangle(start,start+1+i,start+1+(i+1)%6);
        }
    }
}

public sealed partial class TowerShop
{
    bool MazeEnabled=>MazeConfig.enabled;
    MazeSettings MazeConfig=>liveProgressionBoard?.MazeRules??progressionSnapshot?.mazeSettings??match?.Maze??new MazeSettings();
    InventoryStack[] MazeInventory=>liveProgressionBoard?.Inventory??progressionSnapshot?.inventory??localLootBoard?.Inventory??Array.Empty<InventoryStack>();
    readonly Image[] inventoryPortraits=new Image[36];
    readonly Outline[] inventoryOutlines=new Outline[36];
    int selectedInventory=-1,shownSkippedGifts;
    OfferKind selectedInventoryItem;
    Text inventoryCapacity,placementQuantity;
    Button normalHexBuy;
    bool placingNormalHex;
    LineRenderer routePreview;
    GameObject mazeToast;
    float toastUntil;
    int GiftChoice=>liveProgressionBoard?.PendingGiftChoice??progressionSnapshot?.pendingGiftChoice??localLootBoard?.PendingGiftChoice??-1;
    int[] GiftEmpowered=>liveProgressionBoard?.GiftEmpoweredCells??progressionSnapshot?.giftEmpoweredCells??localLootBoard?.GiftEmpoweredCells??new int[3];
    static Color EmpowerColour(int option)=>option==0?new Color(1,.65f,.18f):option==1?new Color(.25f,.7f,1):new Color(.35f,1,.6f);
    string EmpowerDescription(int option)
    {
        float bonus=option==0?MazeConfig.powerBonus:option==1?MazeConfig.reachBonus:MazeConfig.hasteBonus;
        return new[]{"Power","Reach","Haste"}[option]+" +"+Mathf.RoundToInt(bonus*100)+"% "+new[]{"damage","range","attack speed"}[option];
    }
    void BuildMazeInventoryUI()
    {
        int count=MazeConfig.capacity,columns=Mathf.CeilToInt(Mathf.Sqrt(count)),rows=Mathf.CeilToInt(count/(float)columns);
        inventoryPanel=Panel("Item inventory",uiRoot.transform,new Color(.035f,.055f,.075f,.96f));
        Layout(inventoryPanel,Vector2.zero,Vector2.zero,new Vector2(16,16),new Vector2(28+columns*42,40+rows*42));
        inventoryCapacity=Label("Inventory capacity",inventoryPanel,12,TextAnchor.UpperRight);Layout(inventoryCapacity.rectTransform,new Vector2(0,1),Vector2.one,new Vector2(5,-22),new Vector2(-7,-3));
        placementQuantity=Label("Selected stack quantity",uiRoot.transform,14,TextAnchor.MiddleCenter);
        Layout(placementQuantity.rectTransform,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-230,194),new Vector2(230,220));
        for(int i=0;i<count;i++)
        {
            int slot=i,column=i%columns,row=i/columns;
            var cell=Panel("Inventory slot "+i,inventoryPanel,new Color(.09f,.13f,.16f));
            Layout(cell,new Vector2(0,1),new Vector2(0,1),new Vector2(6+column*42,-62-row*42),new Vector2(44+column*42,-24-row*42));
            inventoryCells[i]=cell.gameObject.AddComponent<Button>();inventoryCells[i].onClick.AddListener(()=>{
                var stacks=MazeInventory;if(HexPending||GiftCount>ClaimedCount||slot>=stacks.Length||stacks[slot]==null)return;
                CancelPlacement();selectedInventory=slot;selectedInventoryItem=stacks[slot].item;if(match!=null)match.View.SendingPanelOpen=false;
            });
            inventoryIcons[i]=HudIcon.Add(cell,HudIconKind.Build,new Color(.45f,.9f,.65f),8);
            inventoryPortraits[i]=HudIcon.Portrait(cell,null,2);
            inventoryCounts[i]=Label("Stack quantity",cell,12,TextAnchor.LowerRight);Layout(inventoryCounts[i].rectTransform,Vector2.zero,Vector2.one,Vector2.zero,new Vector2(-2,1));
            inventoryOutlines[i]=cell.gameObject.AddComponent<Outline>();inventoryOutlines[i].effectColor=new Color(1,.85f,.35f);inventoryOutlines[i].effectDistance=new Vector2(2,2);
            cell.gameObject.AddComponent<TowerHover>().Content=()=>{
                var stacks=MazeInventory;if(slot>=stacks.Length||stacks[slot]==null)return "Empty inventory slot";
                var item=stacks[slot];return (item.item==OfferKind.RaiseHex?"Normal hex":TowerPresentation.Name(TowerPresentation.Kind(item.item,progression),progression))+" ×"+item.count+"\nClick to place repeatedly. Right-click / Esc cancels.\nPermanent placement; invalid clicks consume nothing.";
            };
        }
        var buy=Panel("Buy normal hex",shopPanel,new Color(.12f,.28f,.2f));Layout(buy,new Vector2(1,0),new Vector2(1,0),new Vector2(8,50),new Vector2(50,92));
        normalHexBuy=buy.gameObject.AddComponent<Button>();normalHexBuy.onClick.AddListener(()=>{
            if(MazeConfig.inventoryVisible){HexCommand(new PlayerCommand{kind=CommandKind.BuyNormalHex});return;}
            CancelPlacement();placingNormalHex=true;if(match!=null)match.View.SendingPanelOpen=false;
        });
        HudIcon.Portrait(buy,Resources.Load<Sprite>("UI/Towers/RaiseHex"),3);
        buy.gameObject.AddComponent<TowerHover>().Content=()=>"Buy normal hex · "+MazeConfig.normalHexPrice+" gold\n"+(MazeConfig.inventoryVisible?"Adds one to your inventory. Maximum "+MazeConfig.stackLimit+" per stack.":"Select, then click valid ground to buy and place one hex. Right-click / Esc cancels. Gold is charged on placement.");
        RefreshMazeInventoryUI();
    }
    void RefreshMazeInventoryUI()
    {
        if(inventoryPanel==null)return;
        // Scene Start can run before BindMatch. Replace the old inventory once match rules arrive.
        if(inventoryCapacity==null)
        {
            Destroy(inventoryPanel.gameObject);inventoryPanel=null;
            if(giftBox!=null){Destroy(giftBox);giftBox=null;}
            if(hexChoicePanel!=null){Destroy(hexChoicePanel);hexChoicePanel=null;}
            if(flyingGift!=null){Destroy(flyingGift.gameObject);flyingGift=null;}
            shownBox=-1;presentedGift=0;BuildMazeInventoryUI();return;
        }
        if(match==null)PlacementBoard();
        if(hexCommandPending&&Time.unscaledTime-hexCommandTime>.25f)hexCommandPending=false;
        inventoryPanel.gameObject.SetActive(MazeConfig.inventoryVisible);if(!MazeConfig.inventoryVisible)selectedInventory=-1;
        var stacks=MazeInventory;int used=stacks.Count(s=>s!=null&&s.count>0);
        inventoryCapacity.text=used+" / "+MazeConfig.capacity;
        for(int i=0;i<MazeConfig.capacity;i++)
        {
            var stack=i<stacks.Length?stacks[i]:null;bool filled=stack!=null&&stack.count>0;
            inventoryCounts[i].text=filled?stack.count.ToString():"";
            inventoryPortraits[i].gameObject.SetActive(filled&&stack.item!=OfferKind.RaiseHex);
            inventoryIcons[i].gameObject.SetActive(filled&&stack.item==OfferKind.RaiseHex);
            if(filled)inventoryPortraits[i].sprite=TowerPresentation.Icon(stack.item);
            inventoryOutlines[i].enabled=filled&&i==selectedInventory;
            inventoryCells[i].interactable=filled&&!HexPending&&GiftCount<=ClaimedCount&&CanUseHexLoot;
        }
        if(selectedInventory>=stacks.Length||selectedInventory>=0&&(stacks[selectedInventory]==null||stacks[selectedInventory].item!=selectedInventoryItem))selectedInventory=-1;
        placementQuantity.text=HexPlacementRequired&&GiftChoice>=0?EmpowerDescription(GiftChoice)+" · Place gift piece first":placingNormalHex?"Place normal hex · "+MazeConfig.normalHexPrice+" gold":selectedInventory>=0?"Placing "+(stacks[selectedInventory].item==OfferKind.RaiseHex?"hexes":"towers")+" · "+stacks[selectedInventory].count+" remaining":"";
        var hexStack=stacks.FirstOrDefault(s=>s!=null&&s.item==OfferKind.RaiseHex);
        bool room=hexStack!=null?hexStack.count<MazeConfig.stackLimit:used<MazeConfig.capacity;
        normalHexBuy.interactable=CanUseHexLoot&&!HexPending&&GiftCount<=ClaimedCount&&(!MazeConfig.inventoryVisible||room)&&Gold>=MazeConfig.normalHexPrice;
        if(HexPending)
        {
            selectedInventory=-1;placingNormalHex=false;
            foreach(var button in buttons)button.interactable=false;
            refreshButton.interactable=false;
            if(HexPlacementRequired){if(hexChoicePanel!=null)hexChoicePanel.SetActive(false);}
            else if(shownBox!=HexOpened){shownBox=HexOpened;ShowEmpoweredChoices();}
        }
        UpdateGiftPresentation();
        int skipped=liveProgressionBoard?.GiftsSkipped??progressionSnapshot?.giftsSkipped??0;
        if(skipped>shownSkippedGifts)
        {
            shownSkippedGifts=skipped;if(mazeToast!=null)Destroy(mazeToast);
            var toast=Panel("Gift fallback",uiRoot.transform,new Color(.08f,.12f,.16f,.98f));mazeToast=toast.gameObject;
            Layout(toast,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(-230,-30),new Vector2(230,30));
            var text=Label("No piece fits",toast,18,TextAnchor.MiddleCenter);text.text="No gift piece fits · +"+MazeConfig.noFitGold+" gold";Layout(text.rectTransform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);toastUntil=Time.unscaledTime+3;
        }
        if(mazeToast!=null&&Time.unscaledTime>toastUntil)Destroy(mazeToast);
    }
    void ShowEmpoweredChoices()
    {
        if(!HexPending||HexPlacementRequired)return;
        if(hexChoicePanel!=null)Destroy(hexChoicePanel);if(treePanel!=null)treePanel.SetActive(false);
        var panel=Panel("Empowered gift choices",uiRoot.transform,new Color(.035f,.055f,.09f,.99f));hexChoicePanel=panel.gameObject;
        Layout(panel,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(-360,-170),new Vector2(360,170));
        for(int i=0;i<3;i++)
        {
            int option=i;var card=Panel(new[]{"Power","Reach","Haste"}[i],panel,new Color(.1f,.16f,.2f));
            Layout(card,new Vector2(i/3f,0),new Vector2((i+1)/3f,1),new Vector2(10,10),new Vector2(-10,-10));
            var button=card.gameObject.AddComponent<Button>();button.onClick.AddListener(()=>HexCommand(new PlayerCommand{kind=CommandKind.ChooseGiftPiece,offer=option}));
            var shapeObject=new GameObject("Empowered footprint",typeof(RectTransform),typeof(CanvasRenderer),typeof(HexPieceGraphic));shapeObject.transform.SetParent(card,false);
            var shape=shapeObject.GetComponent<HexPieceGraphic>();shape.Variant=HexChoices[i];shape.EmpoweredIndex=GiftEmpowered[i];shape.EmpoweredColor=EmpowerColour(i);shape.color=new Color(.45f,.72f,.6f);shape.raycastTarget=false;
            Layout(shape.rectTransform,new Vector2(0,.2f),Vector2.one,new Vector2(12,12),new Vector2(-12,-12));
            var caption=Label("Empowerment",card,17,TextAnchor.MiddleCenter);caption.text=EmpowerDescription(i);caption.color=EmpowerColour(i);
            Layout(caption.rectTransform,Vector2.zero,new Vector2(1,.2f),Vector2.zero,Vector2.zero);
            card.gameObject.AddComponent<TowerHover>().Content=()=>EmpowerDescription(option)+"\nOnly the tower on the highlighted hex receives this bonus.\nFree gift. Place the whole fixed piece immediately. It cannot be stored or rotated.";
        }
    }
    bool UpdateMazePlacement()
    {
        RefreshMazeInventoryUI();
        if(GiftCount>ClaimedCount||HexPending&&!HexPlacementRequired){HideMazePreview();return true;}
        if(!HexPlacementRequired&&!placingNormalHex&&selectedInventory<0){HideMazePreview();return false;}
        ClearPlacementHexes();if(marker!=null)marker.enabled=false;
        if(!CanUseHexLoot){HideMazePreview();return true;}
        Vector2 pointer;bool click,cancel;
#if ENABLE_INPUT_SYSTEM
        if(Mouse.current==null)return true;pointer=Mouse.current.position.ReadValue();click=Mouse.current.leftButton.wasPressedThisFrame;
        cancel=Mouse.current.rightButton.wasPressedThisFrame||Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        pointer=Input.mousePosition;click=Input.GetMouseButtonDown(0);cancel=Input.GetMouseButtonDown(1)||Input.GetKeyDown(KeyCode.Escape);
#endif
        if(cancel&&!HexPlacementRequired){selectedInventory=-1;placingNormalHex=false;HideMazePreview();return true;}
        if(EventSystem.current!=null&&EventSystem.current.IsPointerOverGameObject()){HideMazePreview();return true;}
        var camera=Camera.main;var hovered=camera==null?null:PickTile(camera.ScreenPointToRay(pointer));var board=PlacementBoard();
        if(hovered==null||board==null){HideMazePreview();return true;}
        int anchor=board.Definition.Index(hovered.GridPosition.x,hovered.GridPosition.y);bool gift=HexPlacementRequired;
        bool valid=gift?board.CanPlaceHexPiece(HexSelected,anchor):placingNormalHex?board.CanBuyPlaceNormalHex(anchor):board.CanPlaceInventory(selectedInventory,anchor);
        int[] blocked=gift?board.HexPieceCells(HexSelected,anchor):placingNormalHex||MazeInventory[selectedInventory].item==OfferKind.RaiseHex?new[]{anchor}:Array.Empty<int>();
        if(gift)DrawPieceGhost(hovered,valid);else DrawInventoryGhost(hovered,valid);
        DrawRoutePreview(board,valid?board.PreviewRouteAfter(blocked):Array.Empty<int>());
        if(click&&valid)
        {
            bool accepted=HexCommand(new PlayerCommand{kind=gift?CommandKind.PlaceHexPiece:placingNormalHex?CommandKind.BuyPlaceNormalHex:CommandKind.PlaceInventoryItem,offer=selectedInventory,x=hovered.GridPosition.x,y=hovered.GridPosition.y});
            if(accepted&&placingNormalHex)placingNormalHex=false;
            HideMazePreview();
        }
        return true;
    }
    void DrawInventoryGhost(HexTile tile,bool valid)
    {
        HidePieceGhosts();if(marker==null)return;
        marker.enabled=true;marker.startColor=marker.endColor=valid?new Color(.25f,1,.6f):new Color(1,.2f,.2f);
        for(int i=0;i<6;i++){float a=i*Mathf.PI/3;marker.SetPosition(i,tile.transform.TransformPoint(new Vector3(Mathf.Cos(a)*.92f,tile.SurfaceHeight+.07f,Mathf.Sin(a)*.92f)));}
    }
    void DrawRoutePreview(BoardSimulation board,int[] path)
    {
        if(routePreview==null)
        {
            var go=new GameObject("Resulting enemy route",typeof(LineRenderer));go.transform.SetParent(transform,false);routePreview=go.GetComponent<LineRenderer>();routePreview.useWorldSpace=true;routePreview.startWidth=routePreview.endWidth=.055f;routePreview.sharedMaterial=new Material(Resources.Load<Material>("GameplayUnlit")){color=new Color(1,.85f,.25f)};
        }
        routePreview.gameObject.SetActive(path.Length>1);routePreview.positionCount=path.Length;
        for(int i=0;i<path.Length;i++)
        {
            var cell=board.Definition.Cells[path[i]];var tile=tiles.FirstOrDefault(t=>t.GridPosition==new Vector2Int(cell.x,cell.y));
            if(tile!=null)routePreview.SetPosition(i,tile.transform.TransformPoint(Vector3.up*(tile.SurfaceHeight+.1f)));
        }
    }
    void HideMazePreview(){HidePieceGhosts();if(marker!=null)marker.enabled=false;if(routePreview!=null)routePreview.gameObject.SetActive(false);}
}
