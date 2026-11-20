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
    Button hexBoxButton;
    Text hexBoxCaption;
    GameObject hexChoicePanel;
    readonly List<LineRenderer> pieceGhosts=new List<LineRenderer>();
    BoardSimulation localLootBoard,clientPlacementBoard;
    int clientPlacementSequence=-1,shownBox=-1;
    bool hexCommandPending;
    float hexCommandTime;
    int HexOpened=>liveProgressionBoard?.HexBoxesOpened??progressionSnapshot?.hexBoxesOpened??localLootBoard?.HexBoxesOpened??0;
    bool HexPending=>liveProgressionBoard?.HexBoxPending??progressionSnapshot?.hexBoxPending??localLootBoard?.HexBoxPending??false;
    int HexSelected=>liveProgressionBoard?.PendingHexPiece??progressionSnapshot?.pendingHexPiece??localLootBoard?.PendingHexPiece??-1;
    int[] HexChoices=>liveProgressionBoard?.HexBoxChoices??progressionSnapshot?.hexBoxChoices??localLootBoard?.HexBoxChoices??Array.Empty<int>();
    bool HexPlacementRequired=>HexSelected>=0;
    bool CanUseHexLoot=>!IsSpectating&&(match==null||match.LocalCanBuild);
    BoardSimulation PlacementBoard()
    {
        if(liveProgressionBoard!=null)return liveProgressionBoard;
        if(match==null&&localLootBoard!=null)return localLootBoard;
        if(clientPlacementBoard!=null&&clientPlacementSequence==(match?.Sequence??0))return clientPlacementBoard;
        var map=FindObjectsByType<HexMap>(FindObjectsSortMode.None).FirstOrDefault(m=>m.gameObject.scene==gameObject.scene);
        var route=FindObjectsByType<HexEnemyRoute>(FindObjectsSortMode.None).FirstOrDefault(r=>r.gameObject.scene==gameObject.scene);
        if(map==null||route==null)return null;
        var board=new BoardSimulation(SceneBoardDefinition.Read(map,route),new MatchRules{openingFreeRaises=0,startingGold=Gold},1);
        if(match==null){localLootBoard=board;return board;}
        clientPlacementBoard=board;clientPlacementSequence=match.Sequence;return board;
    }
    bool HexCommand(PlayerCommand command)
    {
        if(!CanUseHexLoot||hexCommandPending)return false;
        if(match!=null)
        {
            hexCommandPending=match.Command(command);hexCommandTime=Time.unscaledTime;return hexCommandPending;
        }
        var board=PlacementBoard();if(board==null)return false;board.Gold=Gold;
        bool ok=command.kind==CommandKind.OpenHexBox?board.OpenHexBox():command.kind==CommandKind.ChooseHexPiece?board.ChooseHexPiece(command.offer):board.PlaceHexPiece(board.Definition.Index(command.x,command.y));
        if(!ok)return false;
        Gold=board.Gold;
        if(command.kind==CommandKind.PlaceHexPiece)
            foreach(var tile in tiles){int cell=board.Definition.Index(tile.GridPosition.x,tile.GridPosition.y);if(cell>=0)tile.ApplyViewHeight(board.Heights[cell]);}
        Refresh();return true;
    }
    void BuildHexLootUI()
    {
        // Leave room beside the tower shop at the reference 1600px width.
        var box=Panel("Hex Loot Box",uiRoot.transform,new Color(.18f,.28f,.22f));
        Layout(box,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(662,12),new Vector2(792,174));
        hexBoxButton=box.gameObject.AddComponent<Button>();hexBoxButton.onClick.AddListener(OpenHexLoot);
        hexBoxCaption=Label("Box price",box,19,TextAnchor.MiddleCenter);Layout(hexBoxCaption.rectTransform,Vector2.zero,Vector2.one,new Vector2(8,8),new Vector2(-8,-8));
        box.gameObject.AddComponent<TowerHover>().Content=()=>"Choose one fixed hex piece, then place the whole piece.\nFirst box free, then 50 / 100 / 200 gold, doubling each time.\nPieces raise empty ground by one step. The creature route must stay open.";
        RefreshHexLootUI();
    }
    void OpenHexLoot()
    {
        if(!CanUseHexLoot||HexPlacementRequired)return;
        CancelPlacement();
        if(HexPending)ShowHexChoices();
        else if(!HexCommand(new PlayerCommand{kind=CommandKind.OpenHexBox}))statusLabel.text="No room for a hex piece, or not enough gold.";
    }
    void RefreshHexLootUI()
    {
        if(hexBoxButton==null)return;
        if(hexCommandPending&&Time.unscaledTime-hexCommandTime>1)hexCommandPending=false;
        int price=HexPieces.Price(HexOpened);
        hexBoxCaption.text=HexPlacementRequired?"PLACE YOUR\nHEX PIECE":HexPending?"HEX BOX\nChoose piece":HexOpened==0?"HEX BOX\nFREE":$"HEX BOX\n{price:N0} gold";
        hexBoxButton.interactable=CanUseHexLoot&&!HexPlacementRequired&&!hexCommandPending&&(HexPending||Gold>=price);
        if(HexPending&&!HexPlacementRequired&&shownBox!=HexOpened){hexCommandPending=false;ShowHexChoices();}
        if(HexPlacementRequired)
        {
            hexCommandPending=false;
            if(hexChoicePanel!=null)hexChoicePanel.SetActive(false);
            statusLabel.text=HexPieces.Name(HexSelected)+" · Place the entire piece on empty ground";
            foreach(var button in buttons)button.interactable=false;
            refreshButton.interactable=false;
        }
        else foreach(var ghost in pieceGhosts)if(ghost!=null)ghost.gameObject.SetActive(false);
    }
    void ShowHexChoices()
    {
        if(!HexPending||HexPlacementRequired)return;
        if(treePanel!=null)treePanel.SetActive(false);
        if(hexChoicePanel!=null)Destroy(hexChoicePanel);
        shownBox=HexOpened;
        var panel=Panel("Choose a hex piece",uiRoot.transform,new Color(.035f,.055f,.09f,.99f));hexChoicePanel=panel.gameObject;
        Layout(panel,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(-370,-210),new Vector2(370,210));
        var title=Label("Choose one",panel,26,TextAnchor.MiddleCenter);title.text="CHOOSE YOUR HEX PIECE";
        Layout(title.rectTransform,new Vector2(0,1),Vector2.one,new Vector2(12,-60),new Vector2(-12,-12));
        var board=PlacementBoard();var choices=HexChoices;
        for(int i=0;i<choices.Length;i++)
        {
            int variant=choices[i];bool fits=board!=null&&board.HasHexPiecePlacement(variant);
            var card=Panel(HexPieces.Name(variant),panel,new Color(.12f,.22f,.26f));
            Layout(card,new Vector2(i/3f,0),new Vector2((i+1)/3f,1),new Vector2(14,90),new Vector2(-14,-80));
            var button=card.gameObject.AddComponent<Button>();button.interactable=fits;
            button.onClick.AddListener(()=>{
                if(HexCommand(new PlayerCommand{kind=CommandKind.ChooseHexPiece,offer=variant}))
                {
                    ClearPlacementHexes();
                }
            });
            var graphic=new GameObject("Fixed shape",typeof(RectTransform),typeof(HexPieceGraphic));graphic.transform.SetParent(card,false);
            graphic.GetComponent<HexPieceGraphic>().Variant=variant;graphic.GetComponent<HexPieceGraphic>().color=fits?new Color(.45f,.85f,.65f):Color.gray;graphic.GetComponent<HexPieceGraphic>().raycastTarget=false;
            Layout((RectTransform)graphic.transform,new Vector2(0,.25f),Vector2.one,new Vector2(12,12),new Vector2(-12,-12));
            var caption=Label("Piece name",card,18,TextAnchor.MiddleCenter);caption.text=HexPieces.Name(variant)+(fits?"":"\nNo space available");
            Layout(caption.rectTransform,Vector2.zero,new Vector2(1,.25f),new Vector2(4,2),new Vector2(-4,0));
        }
        var help=Label("Place immediately",panel,17,TextAnchor.MiddleCenter);help.text="Choose the shape and orientation shown.\nThen place it immediately. No rotation or swapping.";
        Layout(help.rectTransform,Vector2.zero,new Vector2(1,0),new Vector2(12,12),new Vector2(-12,78));
    }
    bool UpdateHexLootInput()
    {
        RefreshHexLootUI();
        if(HexPending&&!HexPlacementRequired)return true;
        if(!HexPlacementRequired)return false;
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
            var ghost=pieceGhosts[i];ghost.gameObject.SetActive(true);ghost.startColor=ghost.endColor=color;ghost.sharedMaterial.color=color;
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
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();var cells=HexPieces.Offsets(Variant);if(cells.Length==0)return;
        var points=cells.Select(p=>new Vector2(p.x*1.5f,(p.y+p.x*.5f)*Mathf.Sqrt(3))).ToArray();
        var min=new Vector2(points.Min(p=>p.x)-1,points.Min(p=>p.y)-.87f);var max=new Vector2(points.Max(p=>p.x)+1,points.Max(p=>p.y)+.87f);
        float scale=Mathf.Min(rectTransform.rect.width/(max.x-min.x),rectTransform.rect.height/(max.y-min.y));
        foreach(var point in points)
        {
            int start=vh.currentVertCount;Vector2 centre=rectTransform.rect.center+(point-(min+max)*.5f)*scale;
            vh.AddVert(centre,color,Vector2.zero);
            for(int i=0;i<6;i++){float a=i*Mathf.PI/3;vh.AddVert(centre+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*.91f*scale,color,Vector2.zero);}
            for(int i=0;i<6;i++)vh.AddTriangle(start,start+1+i,start+1+(i+1)%6);
        }
    }
}
