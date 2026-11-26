// Headless validation only. Copy into the isolated project's Assets/Editor.
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ValleyTD.Match;

public static class PortalV2Smoke
{
    private const string Key="PortalV2Smoke.Active";
    private static double deadline;
    private static int stage,round;
    private static MatchSession session;
    private static int firstSpawn,previewPlayer,previewCell,rebuilds;
    private static float stableUntil;
    public static void Start()
    {
        SessionState.SetBool(Key,true);
        EditorSceneManager.OpenScene(PortalV2Setup.MenuScene);
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(PortalV2Setup.MenuScene,true),new EditorBuildSettingsScene(PortalV2Setup.BoardScene,true)};
        Register();EditorApplication.EnterPlaymode();
    }
    [InitializeOnLoadMethod] private static void Register()
    {
        if(!SessionState.GetBool(Key,false))return;
        deadline=EditorApplication.timeSinceStartup+90;stage=0;
        EditorApplication.update-=Tick;EditorApplication.update+=Tick;
        Application.logMessageReceived-=Log;Application.logMessageReceived+=Log;
    }
    private static void Require(bool condition,string message){if(!condition)throw new Exception(message);}
    private static void Log(string text,string stack,LogType type)
    {
        if(type==LogType.Exception||type==LogType.Error||type==LogType.Assert)Finish(false,text);
    }
    private static void Finish(bool success,string message)
    {
        SessionState.SetBool(Key,false);EditorApplication.update-=Tick;Application.logMessageReceived-=Log;
        System.IO.File.WriteAllText("../../artifacts/PortalV2-Smoke.result",(success?"PASS ":"FAIL ")+message);
        if(success)Debug.Log("PORTAL_V2_SMOKE_OK "+message);else Debug.LogError("PORTAL_V2_SMOKE_FAILED "+message);
        EditorApplication.Exit(success?0:1);
    }
    private static void Tick()
    {
        if(EditorApplication.timeSinceStartup>deadline){Finish(false,"Timed out at stage "+stage);return;}
        if(!EditorApplication.isPlaying)return;
        try
        {
            if(stage==0)
            {
                session=UnityEngine.Object.FindFirstObjectByType<MatchSession>();if(session==null)return;
                session.Rules.buildSeconds=6;session.Rules.botThinkSeconds=1000;session.Rules.rotationSeconds=.3f;session.Rules.combatSeconds=2;session.Rules.restSeconds=.5f;session.Rules.startingLives=10000;
                Require(session.StartSimulation(6),"Cannot start local six-player session");stage=1;return;
            }
            var runtime=session.Runtime;if(runtime==null||runtime.View==null||!runtime.View.IsReady)return;
            var map=UnityEngine.Object.FindObjectsByType<SixPortalMap>(FindObjectsSortMode.None).FirstOrDefault(m=>m.GetComponent<NeighbourBoardMarker>()==null);Require(map!=null,"V2 map missing");
            Require(map.portals.Length==6,"Six sockets missing");Require(map.GetComponentsInChildren<HexTile>().Length==217,"Wrong board shape");
            Require(runtime.Engine.Boards.Length==6,"Six boards not simulated");
            var summary=JsonUtility.FromJson<MatchSummary>(JsonUtility.ToJson(runtime.Summary));Require(summary.IsValid(6),"Summary fails round trip");
            if(stage==1)
            {
                foreach(var b in runtime.Engine.Boards)b.BotTimer=1000;
                Require(UnityEngine.Object.FindObjectsByType<SixPortalPresentation>(FindObjectsSortMode.None).Length==1,"Must have one neighbourhood presenter");
                var previews=UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).Where(m=>m.sharedMesh!=null&&m.sharedMesh.name.StartsWith("V2 terrain and tower silhouette ")).ToArray();
                if(previews.Length!=5)return; // Let the presentation consume its first summary.
                var controls=UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(b=>b.name.StartsWith("Portal ")).ToArray();
                Require(controls.Length==6,"Six portal labels missing");
                Require(controls.Count(b=>b.GetComponent<UnityEngine.UI.Image>().raycastTarget)==2,"Only connected portal controls should intercept input");
                var presentation=map.GetComponent<SixPortalPresentation>();
                if(presentation.DetailedNeighbours!=2)return;
                var crossing=map.GetComponentsInChildren<RiverHex>().Single(r=>r.isCrossing);
                Require(map.GetComponentsInChildren<RiverHex>().Length==17,"River must divide the board");
                Require(crossing.transform.position.z<map.Centre.z-3,"Bridge should be below the centre");
                Require(runtime.Engine.Boards.All(b=>b.IncomingPortal==3&&b.OutgoingPortal==1),"Portals should be fixed");
                var sideMaps=UnityEngine.Object.FindObjectsByType<NeighbourBoardMarker>(FindObjectsSortMode.None);
                Require(sideMaps.Length==2,"Expected two detailed neighbour maps");
                foreach(var side in sideMaps)Require(Mathf.Abs(Quaternion.Angle(side.transform.rotation,Quaternion.identity)-60)<.01f,"Side board must be rotated by sixty degrees");
                for(int slot=0;slot<6;slot++)Require(Mathf.Abs(Vector3.Distance(presentation.SlotCentre(slot),presentation.RingCentre)-28)<.001f,"Ring seat radius incorrect");
                Require(Enumerable.Range(0,6).Select(presentation.DisplayedPlayer).Distinct().Count()==6,"Ring must show six distinct players");
                var camera=UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).First(c=>c.CompareTag("MainCamera"));
                var pan=camera.GetComponent<MapCameraController>();Require(pan.UsesThreeLevelZoom,"Discrete zoom not enabled");
                var animate=typeof(MapCameraController).GetMethod("ApplyZoom",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
                foreach(int level in new[]{0,1,2})
                {
                    pan.SetZoomLevel(level);
                    for(int step=0;step<60;step++)animate.Invoke(pan,new object[]{.05f});
                    Require(Mathf.Abs(camera.orthographicSize-new[]{8f,19f,46f}[level])<.01f,"Zoom size incorrect: "+level);
                }
                pan.SetZoomLevel(1);
                for(int i=0;i<6;i++)
                {
                    Require(runtime.View.ViewPlayer(i),"Travel failed: "+i);
                    var state=runtime.GetBoard(i);Require(state.IsValid(),"Board snapshot invalid: "+i);
                    var board=runtime.Engine.Boards[i];Require(board.Definition.Portals.All(p=>board.Distances[p]>=0),"Disconnected socket");
                }
                Require(runtime.View.ShowDefense(),"Return home failed");Require(pan.ZoomLevel==1,"Travel changed the selected zoom level");
                var batch=JsonUtility.FromJson<BoardPreviewBatch>(JsonUtility.ToJson(runtime.PreviewBatch));Require(batch.IsValid(6),"Preview packet fails JSON validation");
                batch.boards[0].heights[0]=float.NaN;Require(!batch.IsValid(6),"Invalid preview height accepted");
                previewPlayer=runtime.Summary.players[0].target;var remote=runtime.Engine.Boards[previewPlayer];
                remote.Gold=1000;
                if(!remote.HexBoxPending)Require(remote.OpenHexBox(),"Cannot open preview hex box");
                if(remote.PendingHexPiece<0)Require(remote.ChooseHexPiece(remote.HexBoxChoices.First(remote.HasHexPiecePlacement)),"Cannot choose preview hex piece");
                int anchor=Enumerable.Range(0,remote.Heights.Length).First(remote.CanPlaceHexPiece);
                previewCell=remote.HexPieceCells(remote.PendingHexPiece,anchor)[0];
                Require(remote.PlaceHexPiece(anchor),"Cannot raise preview terrain");
                remote.Sold[0]=false;remote.Offers[0]=OfferKind.JusticarWatchtower;Require(remote.Buy(0,previewCell),"Cannot build preview tower");
                round=summary.round;firstSpawn=runtime.Engine.Boards[0].SpawnCell;stage=2;
            }
            else if(stage==2)
            {
                var data=runtime.GetPreview(previewPlayer);if(data==null||!data.towers[previewCell])return;
                Require(data.heights[previewCell]>1,"Raised hex missing from preview data");
                var presentation=map.GetComponent<SixPortalPresentation>();
                int slot=Enumerable.Range(0,6).First(i=>presentation.DisplayedPlayer(i)==previewPlayer);
                var mesh=UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).First(m=>m.sharedMesh!=null&&m.sharedMesh.name=="V2 terrain and tower silhouette "+slot).sharedMesh;
                if(mesh.GetIndexCount(1)==0)return;
                Require(mesh.GetIndexCount(1)>0,"Raised terrain silhouette missing");
                Require(mesh.GetIndexCount(2)>0&&mesh.GetIndexCount(3)>0,"Overview river or bridge missing");
                rebuilds=presentation.PreviewMeshRebuilds;stableUntil=Time.unscaledTime+1.3f;stage=3;
            }
            else if(stage==3&&Time.unscaledTime>=stableUntil)
            {
                Require(map.GetComponent<SixPortalPresentation>().PreviewMeshRebuilds==rebuilds,"Unchanged previews rebuilt their meshes");stage=4;
            }
            else if(stage==4&&summary.round>round)
            {
                Require(runtime.Engine.Boards[0].SpawnCell==firstSpawn,"Fixed entrance moved during portal rotation");
                Require(runtime.Summary.players.All(p=>p.incomingPortal!=p.outgoingPortal),"Portal pair invalid");
                if(runtime.Engine.TotalSpawned>0)
                {
                    var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
                    var neighbours=(NeighbourBoardViews)typeof(SixPortalPresentation).GetField("neighbours",flags).GetValue(map.GetComponent<SixPortalPresentation>());
                    var maps=(HexMap[])typeof(NeighbourBoardViews).GetField("maps",flags).GetValue(neighbours);
                    var visuals=(BoardVisual[])typeof(NeighbourBoardViews).GetField("visuals",flags).GetValue(neighbours);
                    for(int i=0;i<2;i++)
                    {
                        if(visuals[i].ActorCount==0)return;
                        Require(maps[i].TryGetWorldBounds(out var bounds),"Neighbour terrain bounds missing");bounds.Expand(new Vector3(2,20,2));
                        var actors=(Transform)typeof(BoardVisual).GetField("actorRoot",flags).GetValue(visuals[i]);
                        foreach(Transform actor in actors)
                            if(actor.gameObject.activeInHierarchy&&actor.name.StartsWith("Minion "))Require(bounds.Contains(actor.position),"Creature escaped rotated neighbour coordinates");
                    }
                    Finish(true,"fixed portals, lower bridge, river, 60-degree full neighbours, terrain-only overview, three zoom sizes, preview updates and travel; spawned="+runtime.Engine.TotalSpawned);
                }
            }
        }
        catch(Exception e){Finish(false,e.ToString());}
    }
}

