using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Cached 3D terrain and towers: neighbours nearby, every island at world zoom.</summary>
public sealed class NeighbourBoardViews : IDisposable
{
    private readonly MatchRuntime runtime;
    private readonly HexMap source;
    private readonly ModularTower prefab;
    private readonly HexMap[] maps=new HexMap[6];
    private readonly BoardVisual[] visuals=new BoardVisual[6];
    private readonly bool[] shown=new bool[6];
    private readonly int[] revisions=new int[6];
    private readonly BoardFade[] fades=new BoardFade[6];
    private sealed class BoardFade : IDisposable
    {
        private sealed class RenderState { public Renderer renderer;public Material[] original,fade;public bool enabled; }
        private readonly System.Collections.Generic.Dictionary<Renderer,RenderState> renderers=new System.Collections.Generic.Dictionary<Renderer,RenderState>();
        private readonly System.Collections.Generic.Dictionary<Material,Material> materials=new System.Collections.Generic.Dictionary<Material,Material>();
        private float opacity;
        public float Opacity=>Mathf.SmoothStep(0,1,opacity);
        private bool fading,initialized;
        public void Refresh(HexMap map)
        {
            foreach(var renderer in map.GetComponentsInChildren<Renderer>(true))
            {
                if(renderers.ContainsKey(renderer))continue;
                var original=renderer.sharedMaterials;var fade=new Material[original.Length];
                for(int i=0;i<original.Length;i++)
                {
                    var source=original[i];if(source==null)continue;
                    if(!materials.TryGetValue(source,out var material))
                    {
                        material=new Material(source){name=source.name+" (board fade)",renderQueue=3000};
                        Set(material,"_Surface",1);Set(material,"_SrcBlend",5);Set(material,"_DstBlend",10);Set(material,"_SrcBlendAlpha",1);Set(material,"_DstBlendAlpha",10);Set(material,"_ZWrite",0);
                        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");material.DisableKeyword("_ALPHAPREMULTIPLY_ON");material.DisableKeyword("_ALPHAMODULATE_ON");
                        material.SetOverrideTag("RenderType","Transparent");
                        material.SetShaderPassEnabled("ShadowCaster",false);material.SetShaderPassEnabled("DepthOnly",false);material.SetShaderPassEnabled("DepthNormals",false);
                        materials.Add(source,material);
                    }
                    fade[i]=material;
                }
                var state=new RenderState{renderer=renderer,original=original,fade=fade,enabled=renderer.enabled};renderers.Add(renderer,state);
                if(fading){renderer.sharedMaterials=fade;renderer.enabled=state.enabled;}
                else if(initialized&&opacity==0)renderer.enabled=false;
            }
        }
        private static void Set(Material material,string property,float value){if(material.HasProperty(property))material.SetFloat(property,value);}
        public bool Step(bool visible,float dt)
        {
            float target=visible?1:0;
            if(initialized&&!fading&&opacity==target)return opacity>0;
            if(!fading)
            {
                foreach(var state in renderers.Values)if(state.renderer!=null){state.renderer.sharedMaterials=state.fade;state.renderer.enabled=state.enabled;}
                fading=true;initialized=true;
            }
            opacity=Mathf.MoveTowards(opacity,target,dt/.28f);float alpha=Mathf.SmoothStep(0,1,opacity);
            foreach(var pair in materials)
            {
                if(pair.Value.HasProperty("_BoardFade"))pair.Value.SetFloat("_BoardFade",alpha);
                else foreach(string property in new[]{"_BaseColor","_Color"})if(pair.Key.HasProperty(property))
                {
                    var colour=pair.Key.GetColor(property);colour.a*=alpha;pair.Value.SetColor(property,colour);
                }
            }
            if(opacity==target)
            {
                foreach(var state in renderers.Values)if(state.renderer!=null){state.renderer.sharedMaterials=state.original;state.renderer.enabled=visible&&state.enabled;}
                fading=false;
            }
            return opacity>0;
        }
        public void Dispose(){foreach(var material in materials.Values)UnityEngine.Object.Destroy(material);}
    }
    public int VisibleCount { get; private set; }
    public float VisibleAmount(int player)=>player>=0&&player<fades.Length?(fades[player]?.Opacity??0):0;
    public NeighbourBoardViews(MatchRuntime match,HexMap map,ModularTower tower,HexMap[] authored=null)
    {
        runtime=match;source=map;prefab=tower;
        if(authored!=null)foreach(var old in authored)if(old!=null){old.gameObject.SetActive(false);UnityEngine.Object.Destroy(old.gameObject);}
    }
    private void Prepare(int player)
    {
        if(maps[player]!=null)return;
        var clone=UnityEngine.Object.Instantiate(source.gameObject);SceneManager.MoveGameObjectToScene(clone,source.gameObject.scene);clone.name="Cached board island "+player;
        var copiedRoad=clone.transform.Find("Rerouting dirt road");if(copiedRoad!=null){copiedRoad.gameObject.SetActive(false);UnityEngine.Object.Destroy(copiedRoad.gameObject);}
        var copiedEffects=clone.transform.Find("Portal effects");if(copiedEffects!=null){copiedEffects.gameObject.SetActive(false);UnityEngine.Object.Destroy(copiedEffects.gameObject);}
        // These are presentation objects owned by the detailed board, not authored terrain.
        foreach(var line in clone.GetComponentsInChildren<LineRenderer>(true))
            if(line.gameObject.name.StartsWith("Empowered hex ",StringComparison.Ordinal)){line.gameObject.SetActive(false);UnityEngine.Object.Destroy(line.gameObject);}
        foreach(var tower in clone.GetComponentsInChildren<ModularTower>(true))
            foreach(var behaviour in tower.GetComponentsInChildren<MonoBehaviour>(true))behaviour.enabled=false;
        foreach(var presenter in clone.GetComponents<SixPortalPresentation>()){presenter.enabled=false;UnityEngine.Object.Destroy(presenter);}
        foreach(var detail in clone.GetComponents<V2DetailScene>())UnityEngine.Object.Destroy(detail);
        foreach(var decoration in clone.GetComponentsInChildren<HexDecorations>(true))decoration.gameObject.SetActive(false);
        if(clone.GetComponent<NeighbourBoardMarker>()==null)clone.AddComponent<NeighbourBoardMarker>();
        foreach(var route in clone.GetComponentsInChildren<HexEnemyRoute>(true))route.enabled=false;
        maps[player]=clone.GetComponent<HexMap>();visuals[player]=new BoardVisual(maps[player],prefab,source.gameObject.scene,terrainAndTowersOnly:true);fades[player]=new BoardFade();
    }
    public void UpdateRing(int viewed,int incoming,int target,bool world,Vector3[] centres,Quaternion[] rotations,Vector3 sourceCentre,Camera camera)
    {
        VisibleCount=0;
        for(int player=0;player<6;player++)
        {
            if(player>=runtime.Session.PlayerCount)
            {
                if(world&&maps[player]==null)
                {
                    var terrain=runtime.GetPreview(viewed);
                    if(terrain==null)continue;
                    Prepare(player);
                    visuals[player].Apply(new BoardSnapshot{board=player,sequence=1,heights=terrain.heights,towers=new bool[terrain.heights.Length]});
                }
                if(maps[player]!=null)
                {
                    maps[player].transform.SetPositionAndRotation(centres[player]-rotations[player]*sourceCentre,rotations[player]);
                    maps[player].gameObject.SetActive(world);
                    if(world)maps[player].SetDisabledRendering(true);
                }
                continue;
            }
            bool visible=player!=viewed&&(world||player==incoming||player==target);
            var preview=runtime.GetPreview(player);
            if(visible&&preview!=null)
            {
                Prepare(player);
                maps[player].transform.SetPositionAndRotation(centres[player]-rotations[player]*sourceCentre,rotations[player]);
                if(revisions[player]!=preview.revision)
                {
                    visuals[player].Apply(new BoardSnapshot{board=player,sequence=preview.revision,routeRevision=preview.revision,heights=preview.heights,towers=preview.towers,towerKinds=preview.towerKinds,enemyRoute=preview.route});
                    revisions[player]=preview.revision;
                    fades[player].Refresh(maps[player]);
                }
                VisibleCount++;
            }
            else visible=false;
            if(maps[player]!=null)
            {
                maps[player].transform.SetPositionAndRotation(centres[player]-rotations[player]*sourceCentre,rotations[player]);
                if(visible&&!shown[player])visuals[player].SetVisible(true);
                // The detailed board replaces its own cached copy immediately, avoiding overlapping surfaces.
                bool drawing=fades[player].Step(visible,player==viewed?1f:Time.unscaledDeltaTime);
                if(!drawing)visuals[player].SetVisible(false);
                shown[player]=visible;
            }
        }
    }
    public void Update(bool visible,int incoming,int target,Vector3 left,Quaternion leftRotation,Vector3 right,Quaternion rightRotation,Vector3 centre,Camera camera)
    {
        var centres=new Vector3[6];var rotations=new Quaternion[6];
        if(incoming>=0){centres[incoming]=left;rotations[incoming]=leftRotation;}
        if(target>=0){centres[target]=right;rotations[target]=rightRotation;}
        UpdateRing(runtime.View.ViewedPlayer,visible?incoming:-1,visible?target:-1,false,centres,rotations,centre,camera);
    }
    public int PlayerAt(Ray ray)
    {
        float nearest=float.MaxValue;int selected=-1;
        for(int player=0;player<maps.Length;player++)
        {
            if(!shown[player])continue;
            foreach(var tile in maps[player].GetComponentsInChildren<HexTile>())
            {
                var plane=new Plane(Vector3.up,tile.transform.TransformPoint(Vector3.up*tile.SurfaceHeight));
                if(!plane.Raycast(ray,out float distance)||distance>=nearest)continue;
                Vector3 point=tile.transform.InverseTransformPoint(ray.GetPoint(distance));
                if(Mathf.Abs(point.x)>1f||Mathf.Abs(point.z)>.8661f||Mathf.Abs(point.x)*.8660254f+Mathf.Abs(point.z)*.5f>.8661f)continue;
                nearest=distance;selected=player;
            }
        }
        return selected;
    }
    public void Dispose()
    {
        for(int i=0;i<maps.Length;i++){visuals[i]?.Dispose();fades[i]?.Dispose();if(maps[i]!=null)UnityEngine.Object.Destroy(maps[i].gameObject);}
    }
}
