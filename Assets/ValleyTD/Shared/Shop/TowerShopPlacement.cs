using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using ValleyTD.Match;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
#endif

// Pointer input, tile picking and placement highlights.
public sealed partial class TowerShop
{
    TowerRange selectedRange;
    TowerRangeIndicator placementRange;
    void ClearRangeSelection(){if(selectedRange!=null)selectedRange.Show(false);selectedRange=null;placementRange?.Hide();}

    private void UpdateMenuInput()
    {
        Vector2 pointer;bool click,refresh;float wheel;
#if ENABLE_INPUT_SYSTEM
        pointer=Mouse.current!=null?Mouse.current.position.ReadValue():Vector2.zero;
        click=Mouse.current!=null&&Mouse.current.leftButton.wasPressedThisFrame;
        wheel=Mouse.current!=null?Mouse.current.scroll.ReadValue().y/120f:0;
        refresh=Keyboard.current!=null&&Keyboard.current.rKey.wasPressedThisFrame;
#else
        pointer=Input.mousePosition;click=Input.GetMouseButtonDown(0);wheel=Input.mouseScrollDelta.y;refresh=Input.GetKeyDown(KeyCode.R);
#endif
        if(placedDetailsCell>=0)
        {
#if ENABLE_INPUT_SYSTEM
            bool close=Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame||Mouse.current!=null&&Mouse.current.rightButton.wasPressedThisFrame;
#else
            bool close=Input.GetKeyDown(KeyCode.Escape)||Input.GetMouseButtonDown(1);
#endif
            if(close||click&&!RectTransformUtility.RectangleContainsScreenPoint(buyHover,pointer))ClosePlacedDetails();
        }
        if(refresh&&!SoloDraft&&shopPanel!=null&&shopPanel.gameObject.activeInHierarchy&&!PlaytestUi.IsTyping)TryRefreshShop();
        foreach(var menu in new[]{treePanel,quickUpgradePanel})
        {
            if(menu==null||!menu.activeSelf)continue;
            if(click&&!RectTransformUtility.RectangleContainsScreenPoint((RectTransform)menu.transform,pointer))
            {menu.SetActive(false);HideTraitTowerHover();continue;}
            if(menu==treePanel&&wheel!=0&&!RectTransformUtility.RectangleContainsScreenPoint((RectTransform)menu.transform,pointer))
            {var scroll=menu.GetComponentInChildren<ScrollRect>();if(scroll!=null)scroll.verticalNormalizedPosition=Mathf.Clamp01(scroll.verticalNormalizedPosition+wheel*.12f);}
        }
    }

    private void Update()
    {
        UpdatePhaseSound();
        if(GameSoundSettings.MenuOpen)return;
        UpdateMenuInput();
        if(menuJournalMode){UpdateMenuJournal();return;}
        int hotkey=PlaytestUi.ShopSlotHotkey();
        if(hotkey>=0&&!BlocksShopHotkeys&&!IsSpectating&&shopPanel!=null&&(SoloDraft?hotkey<3&&draftPanel!=null&&draftPanel.gameObject.activeInHierarchy:shopPanel.gameObject.activeInHierarchy)&&
            (match==null||match.View!=null&&!match.View.SendingPanelOpen&&!match.View.IsOffense&&match.View.ViewedPlayer==match.Session.LocalBoard))SelectOffer(hotkey);
        UpdateShopAnimations();
        RefreshBuyHover();
        placementRange?.Hide();
        if(IsSpectating||HexPlacementRequired||(treePanel!=null&&treePanel.activeSelf))ClearRangeSelection();
        UpdateSanctuaryCoverage();
        if(SoloDraft)
        {
            if(routePreview!=null)routePreview.gameObject.SetActive(false);
            if(selected<0){ClearPlacementHexes();marker.enabled=false;return;}
        }
        else if(UpdateHexLootInput())return;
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
        if (!SoloDraft&&RectTransformUtility.RectangleContainsScreenPoint(shopPanel, pointer) ||
            (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()))
        {
            if(click&&selected>=0&&offers[selected]==ShopItem.RaiseHex)CancelPlacement();
            marker.enabled = false;
            return;
        }
        Camera camera = Camera.main;
        HexTile hovered = camera == null ? null : PickTile(camera.ScreenPointToRay(pointer));
        UpdateSanctuaryCoverage(hovered);
        marker.enabled = hovered != null;
        if(movingPlacedCell>=0)
        {
            marker.enabled=false;
            if(click&&hovered!=null&&match!=null&&match.LocalCanBuild)
            {
                var source=tiles[movingPlacedCell];
                if(match.Command(new PlayerCommand{kind=CommandKind.MovePlacedObject,x=source.GridPosition.x,y=source.GridPosition.y,offer=CellFor(hovered)})){movingPlacedCell=-1;ClearRangeSelection();}
                else statusLabel.text="Cannot move here. Choose a valid destination with the route open.";
            }
            return;
        }
        if(click&&selected>=0&&offers[selected]==ShopItem.RaiseHex&&hovered!=null&&Occupied(CellFor(hovered)))CancelPlacement();
        if (click && selected < 0)
        {
            sanctuarySelectedCell=-1;
            ModularTower clickedTower = hovered != null && hovered.TowerSlot != null ? hovered.TowerSlot.Tower : null;
            if(clickedTower!=null)ShowPlacedDetails(hovered);
            else if(quickUpgradePanel!=null)quickUpgradePanel.SetActive(false);
            int clickedCell=hovered!=null?CellFor(hovered):-1;
            if(clickedCell>=0&&Occupied(clickedCell)&&PlacedInfluence(clickedCell)!=null)sanctuarySelectedCell=clickedCell;
            ClearRangeSelection();
            if(clickedTower!=null){selectedRange=TowerRange.Ensure(clickedTower);selectedRange.Show(true);}
        }
        if (hovered == null) return;
        if(selected<0){marker.enabled=false;return;}
        bool valid = ValidTarget(hovered);
        if(SoloDraft&&valid&&Mathf.Approximately(hovered.SurfaceHeight,1))
            DrawRoutePreview(liveProgressionBoard,liveProgressionBoard.PreviewRouteAfter(new[]{CellFor(hovered)}));
        var prefab=PrefabFor(offers[selected]);
        if(prefab!=null)
        {
            TowerRange.ReadPlacement(prefab,progression,liveProgressionBoard,progressionSnapshot,CellFor(hovered),out int maximum,out int minimum);
            if(placementRange==null)placementRange=new TowerRangeIndicator(transform);
            placementRange.Show(hovered,maximum,minimum);
        }
        var hint=TargetHint(hovered);if(hint!=null)statusLabel.text=valid?hint:"Not a compatible target · see card requirements";
        markerMaterial.color = valid ? OfferInfluence(selected)!=null?new Color(.2f,.7f,1):new Color(0.35f, 1f, 0.55f) : new Color(1f, 0.25f, 0.2f);
        for (int i = 0; i < 6; i++)
        {
            float angle = i * Mathf.PI / 3f;
            marker.SetPosition(i, hovered.transform.TransformPoint(new Vector3(Mathf.Cos(angle) * 0.92f, hovered.SurfaceHeight + 0.04f, Mathf.Sin(angle) * 0.92f)));
        }
        if (click && !TryPurchaseTile(hovered)) statusLabel.text = offers[selected] == ShopItem.RaiseHex ?
            "Keep a route open from entry to exit and leave space around living enemies." : "Blue: build on an empty raised hex.";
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
        if(selected<0||SoloDraft&&progression.shardUpgrades.Offer((OfferKind)offers[selected])==null||IsSpectating||tiles==null||(treePanel!=null&&treePanel.activeSelf)||match!=null&&!match.LocalCanBuild)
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
        bool applyingUpgrade=progression.shardUpgrades.Offer((OfferKind)offers[selected])!=null;
        if(applyingUpgrade&&invalidUpgradeMaterial==null)invalidUpgradeMaterial=PlacementMaterial("Incompatible upgrade",new Color(.7f,.06f,.03f,.25f));
        for(int cell=0;cell<tiles.Length;cell++)
        {
            var tile=tiles[cell];if(tile==null)continue;bool valid=ValidTarget(tile);if(!valid&&(!applyingUpgrade||!Occupied(cell)))continue;bool upgrade=offers[selected]!=ShopItem.RaiseHex&&Occupied(cell);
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
            hex.GetComponent<MeshRenderer>().sharedMaterial=!valid?invalidUpgradeMaterial:upgrade?upgradeHexMaterial:buildHexMaterial;
            var edge=hex.GetComponent<LineRenderer>();edge.sharedMaterial=upgrade?upgradeEdgeMaterial:buildEdgeMaterial;edge.startColor=edge.endColor=upgrade?new Color(.76f,.35f,1):new Color(.2f,.7f,1);
            if(valid){if(upgrade)HighlightedUpgradeCount++;else HighlightedBuildCount++;}used++;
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
            if(tile!=null&&tile.GetComponentInParent<NeighbourBoardMarker>()==null&&tile.gameObject.scene==gameObject.scene){towerTile=tile;nearestTower=hit.distance;}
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

}
