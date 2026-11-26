// Headless runtime verification for the two presentation scenes. No desktop automation.
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using ValleyTD.Match;

public static class V2ScenesSmoke
{
    private const string Key="V2ScenesSmoke.Active";
    private static double deadline;
    private static MatchSession session;
    private static MatchEngine engine;
    private static V2ViewScenes views;
    private static int stage,sequence,target,cycles,playerCount;
    private static float until;
    private static float[] heights;
    public static void Start()=>StartWith(6);
    private static void StartWith(int count)
    {
        SessionState.SetInt(Key+".Players",count);
        SessionState.SetBool(Key,true);EditorSceneManager.OpenScene(PortalV2Setup.MenuScene);
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(PortalV2Setup.MenuScene,true),new EditorBuildSettingsScene(MultiplayerSceneSetup.Detail,true),new EditorBuildSettingsScene(MultiplayerSceneSetup.Overview,true)};
        Register();EditorApplication.EnterPlaymode();
    }
    [InitializeOnLoadMethod] private static void Register()
    {
        if(!SessionState.GetBool(Key,false))return;
        deadline=EditorApplication.timeSinceStartup+90;stage=0;cycles=0;playerCount=SessionState.GetInt(Key+".Players",6);
        EditorApplication.update-=Tick;EditorApplication.update+=Tick;Application.logMessageReceived-=Log;Application.logMessageReceived+=Log;
    }
    private static void Check(bool value,string message){if(!value)throw new Exception(message);}
    private static void Log(string text,string stack,LogType type){if(type==LogType.Exception||type==LogType.Error||type==LogType.Assert)Finish(false,text+"\n"+stack);}
    private static void Finish(bool pass,string message)
    {
        SessionState.SetBool(Key,false);EditorApplication.update-=Tick;Application.logMessageReceived-=Log;
        System.IO.File.WriteAllText("../../artifacts/V2ScenePair-Smoke.result",(pass?"PASS ":"FAIL ")+message);
        Debug.Log((pass?"V2_SCENE_SMOKE_OK ":"V2_SCENE_SMOKE_FAILED ")+message);EditorApplication.Exit(pass?0:1);
    }
    private static void CheckSharedRing()
    {
        var ring=UnityEngine.Object.FindFirstObjectByType<V2RingOverview>();Check(ring!=null,"Shared overview missing");
        Check(Enumerable.Range(0,playerCount).All(p=>ring.SlotForPlayer(p)>=0),"A player is missing from the overview");
        Check(ring.TotalHexCount>1000&&ring.TotalHexCount<1600,"Unexpected shared grid size: "+ring.TotalHexCount);
        Check(V2RingOverview.TerritoryAt(Vector3.zero)==-1,"Central hole must be empty");
        Check(V2RingOverview.TerritoryAt(Vector3.right*40)==-1,"Grid escaped outer circle");
        int count=ring.TerritoryCount;Check(count==playerCount,"Wrong territory count");Check(ring.WallHexCount>0,"Wall reservation missing");Check(!ring.WallReservationsVisible,"Grey reservation blocks should be hidden by default");
        var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
        var cells=(System.Collections.IEnumerable)typeof(V2RingOverview).GetField("cells",flags).GetValue(ring);
        var owners=new System.Collections.Generic.Dictionary<Vector2Int,int>();
        var sources=new System.Collections.Generic.Dictionary<Vector2Int,int>();
        var positions=new System.Collections.Generic.Dictionary<int,System.Collections.Generic.List<Vector3>>();
        for(int slot=0;slot<count;slot++)positions[slot]=new System.Collections.Generic.List<Vector3>();
        foreach(var cell in cells)
        {
            var type=cell.GetType();var coordinate=(Vector2Int)type.GetField("coordinate").GetValue(cell);int slot=(int)type.GetField("slot").GetValue(cell);var position=(Vector3)type.GetField("position").GetValue(cell);
            Check(!owners.ContainsKey(coordinate),"Shared hex coordinate duplicated");owners.Add(coordinate,slot);sources.Add(coordinate,(int)type.GetField("source").GetValue(cell));Check(ring.OwnerAt(position+Vector3.up)==slot,"Picking does not match actual tile ownership");if(slot>=0)positions[slot].Add(position);
            Check(position.magnitude>=V2RingOverview.InnerRadius-.001f&&position.magnitude<=V2RingOverview.OuterRadius+.001f,"Cell outside circular band");
        }
        var directions=new[]{new Vector2Int(1,0),new Vector2Int(1,-1),new Vector2Int(0,-1),new Vector2Int(-1,0),new Vector2Int(-1,1),new Vector2Int(0,1)};
        var seen=new System.Collections.Generic.HashSet<Vector2Int>();var queue=new System.Collections.Generic.Queue<Vector2Int>();queue.Enqueue(owners.Keys.First());
        var seams=new System.Collections.Generic.HashSet<int>();
        while(queue.Count>0)
        {
            var coordinate=queue.Dequeue();if(!seen.Add(coordinate))continue;
            foreach(var direction in directions)
            {
                var next=coordinate+direction;if(!owners.ContainsKey(next))continue;queue.Enqueue(next);
                if(owners[next]>=0&&owners[coordinate]>=0&&owners[next]!=owners[coordinate])seams.Add(Math.Min(owners[next],owners[coordinate])*6+Math.Max(owners[next],owners[coordinate]));
            }
        }
        Check(seen.Count==owners.Count,"Ring is not one connected global hex grid");
        Check(seams.Count==0,"Territories touch across their reserved wall strips");
        for(int slot=0;slot<count;slot++)
        {
            Check(ring.TerritoryHexCount(slot)>100,"Territory missing hexes");
            float angle=(270-(count-1-slot)*(360f/count)+90)*Mathf.Deg2Rad;var tangent=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
            var inner=positions[slot].Where(p=>p.magnitude<V2RingOverview.InnerRadius+4).Select(p=>Vector3.Dot(p,tangent)).ToArray();
            var outer=positions[slot].Where(p=>p.magnitude>V2RingOverview.OuterRadius-4).Select(p=>Vector3.Dot(p,tangent)).ToArray();
            Check(outer.Max()-outer.Min()>(inner.Max()-inner.Min())*1.5f,"Wedge should broaden toward outer edge");
        }
        if(count==6)
        {
            Check(ring.TotalHexCount==1362&&ring.WallHexCount==228,"Unexpected six-player ring dimensions");
            var template=new System.Collections.Generic.HashSet<Vector2Int>(owners.Where(p=>p.Value==0).Select(p=>p.Key));
            Check(template.Count==189,"Unexpected canonical wedge size");
            for(int slot=0;slot<6;slot++)
            {
                var actual=new System.Collections.Generic.HashSet<Vector2Int>(owners.Where(p=>p.Value==slot).Select(p=>p.Key));
                Check(actual.SetEquals(template.Select(c=>V2RingOverview.RotateHex(c,slot))),"Territory is not an exact 60-degree copy: "+slot);
                foreach(var coordinate in template)Check(sources[V2RingOverview.RotateHex(coordinate,slot)]==sources[coordinate],"Static terrain projection differs after rotation");
            }
            var grey=new System.Collections.Generic.HashSet<Vector2Int>(owners.Where(p=>p.Value<0).Select(p=>p.Key));
            Check(grey.SetEquals(grey.Select(c=>V2RingOverview.RotateHex(c,1)).ToArray()),"Wall strips are not rotationally symmetrical");
            foreach(var pair in owners.Where(p=>p.Value>=0))foreach(var first in directions)foreach(var second in directions)
                if(owners.TryGetValue(pair.Key+first+second,out int other))Check(other<0||other==pair.Value,"Fewer than two reserved hexes between player territories");
        }
        var camera=SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Camera>()).First();
        var pose=camera.GetComponent<RingOverviewCameraPose>();Check(pose!=null,"Overview camera alignment settings missing");
        Check(Quaternion.Angle(camera.transform.rotation,Quaternion.Euler(pose.pitch,pose.yaw,pose.roll))<.01f,"Camera does not use skew settings");
        float originalYaw=pose.yaw;pose.yaw+=7;ring.SetTopDown(false);Check(Quaternion.Angle(camera.transform.rotation,Quaternion.Euler(pose.pitch,pose.yaw,pose.roll))<.01f,"Camera settings do not update");pose.yaw=originalYaw;ring.SetTopDown(false);
        Check(!ring.IsTopDown,"Overview should start tilted");ring.SetTopDown(true);Check(ring.IsTopDown&&Vector3.Dot(camera.transform.forward,Vector3.down)>.999f,"Top-down toggle incorrect");
        ring.ToggleView();Check(!ring.IsTopDown&&Vector3.Dot(camera.transform.forward,Vector3.down)<.9f,"Tilted view not restored");
        Check(UnityEngine.Object.FindObjectsByType<HexMap>(FindObjectsSortMode.None).Length==0,"Detailed maps leaked into shape study");
    }
    private static void Tick()
    {
        if(EditorApplication.timeSinceStartup>deadline){Finish(false,"Timeout at stage "+stage);return;}
        if(!EditorApplication.isPlaying)return;
        try
        {
            if(stage==0)
            {
                session=UnityEngine.Object.FindFirstObjectByType<MatchSession>();if(session==null)return;
                session.Rules.buildSeconds=.5f;session.Rules.rotationSeconds=.1f;session.Rules.combatSeconds=60;session.Rules.botThinkSeconds=1000;session.Rules.startingLives=10000;
                Check(!session.StartSimulation(8),"Eight-player option should be rejected");
                Check(session.StartSimulation(playerCount),"Cannot start six players");stage=1;return;
            }
            if(stage==6)
            {
                if(session.Phase!=MatchSession.SessionPhase.Menu)return;
                if(SceneManager.GetSceneByName(V2ViewScenes.OverviewName).isLoaded)return;
                Check(!SceneManager.GetSceneByName("TowerDefense").isLoaded,"Detail scene leaked on return");
                Finish(true,"shared connected circular hex grid, identical rotated six-player wedges, hidden two-hex wall reservation, normal multiplayer default, six-player capacity, empty centre, terrain projection, top-down/tilt toggle, unchanged detailed map, preserved simulation and return travel");return;
            }
            var runtime=session.Runtime;if(runtime==null||runtime.View==null||!runtime.View.IsReady)return;
            views=session.GetComponent<V2ViewScenes>();if(views==null||!views.IsReady)return;
            if(stage==1)
            {
                if(views.DetailedNeighbours!=2)return;
                engine=runtime.Engine;Check(engine.Boards.Length==playerCount,"Wrong simulation count");Check(engine.Boards[0].Heights.Length==193,"Hex shape did not load");
                var detail=UnityEngine.Object.FindFirstObjectByType<V2DetailScene>();Check(detail!=null&&detail.neighbours.Length==2,"Authored detail references missing");
                Check(SceneManager.GetSceneByName("TowerDefense").GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<HexMap>(true)).Count()==3,"Must author exactly three maps");
                var boardMap=runtime.View.ViewedMap;
                var allTiles=boardMap.GetComponentsInChildren<HexTile>();float top=allTiles.Max(t=>t.transform.position.z);
                Check(allTiles.Count(t=>Mathf.Abs(t.transform.position.z-top)<.001f)>=3,"Map is still pointed at the north edge");
                var rivers=boardMap.GetComponentsInChildren<RiverHex>();var crossing=rivers.Single(r=>r.isCrossing);
                Check(crossing.transform.position.z<-2,"Bridge is not far enough south");
                Check(rivers.Max(r=>r.transform.position.x)-rivers.Min(r=>r.transform.position.x)>2,"River does not zigzag");
                boardMap.TryGetWorldBounds(out var mapBounds);
                Check(rivers.Max(r=>r.transform.position.z)>mapBounds.max.z-2&&rivers.Min(r=>r.transform.position.z)<mapBounds.min.z+2,"River must span north to south");
                var camera=SceneManager.GetSceneByName("TowerDefense").GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Camera>()).First(c=>c.CompareTag("MainCamera"));
                var cameraControl=camera.GetComponent<MapCameraController>();Check(cameraControl.UsesSceneZoom&&cameraControl.ZoomLevel==0,"Close preset not active");
                var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
                var animate=typeof(MapCameraController).GetMethod("ApplyZoom",flags);var pan=typeof(MapCameraController).GetMethod("Pan",flags);
                cameraControl.SetZoomLevel(1);for(int step=0;step<30;step++)animate.Invoke(cameraControl,new object[]{.05f});
                var locked=camera.transform.position;pan.Invoke(cameraControl,new object[]{Vector2.right,5f});Check(camera.transform.position==locked,"Whole-board shot can still pan");
                cameraControl.SetZoomLevel(0);for(int step=0;step<30;step++)animate.Invoke(cameraControl,new object[]{.05f});
                pan.Invoke(cameraControl,new object[]{new Vector2(1,1),100f});
                var ray=camera.ViewportPointToRay(new Vector3(.5f,.5f,0));var ground=new Plane(Vector3.up,new Vector3(0,mapBounds.center.y,0));Check(ground.Raycast(ray,out float distance),"Camera lost map ground");
                Vector3 focus=ray.GetPoint(distance);var point=new Vector2(focus.x,focus.z);var clipped=(Vector2)typeof(MapCameraController).GetMethod("ClipToHull",flags).Invoke(cameraControl,new object[]{point});
                Check((point-clipped).sqrMagnitude<.001f,"Camera escaped its own map hull");
                var hud=session.GetComponent<MatchHud>();var send=(UnityEngine.UI.Button)typeof(MatchHud).GetField("offenseButton",flags).GetValue(hud);var build=(UnityEngine.UI.Button)typeof(MatchHud).GetField("defenseButton",flags).GetValue(hud);
                var cameraBefore=camera.transform.position;send.onClick.Invoke();Check(runtime.View.SendingPanelOpen&&runtime.View.ViewedPlayer==0&&!runtime.View.IsOffense,"Send tab switched to an enemy board");Check(camera.transform.position==cameraBefore,"Send tab moved camera");build.onClick.Invoke();
                var board=engine.Boards[0];Check(board.OpenHexBox(),"Cannot open test hex piece");Check(board.ChooseHexPiece(board.HexBoxChoices.First(board.HasHexPiecePlacement)),"Cannot choose piece");
                Check(board.PlaceHexPiece(Enumerable.Range(0,board.Heights.Length).First(board.CanPlaceHexPiece)),"Cannot raise test terrain");heights=(float[])board.Heights.Clone();
                target=runtime.Summary.players[0].target;sequence=runtime.Sequence;views.ShowOverview();until=Time.unscaledTime+.6f;stage=2;
            }
            else if(stage==2&&Time.unscaledTime>=until)
            {
                Check(views.IsOverview&&SceneManager.GetActiveScene().name==V2ViewScenes.OverviewName,"Overview scene not active");
                Check(ReferenceEquals(runtime.Engine,engine)&&runtime.Sequence>sequence,"Simulation stopped or reset in overview");Check(engine.Boards[0].Heights.SequenceEqual(heights),"Terrain lost in overview");
                Check(UnityEngine.Object.FindObjectsByType<HexMap>(FindObjectsSortMode.None).Length==0,"Detailed maps should be hidden");
                Check(UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).Count(m=>m.sharedMesh!=null&&m.sharedMesh.name.StartsWith("Overview terrain "))==playerCount,"Overview territory previews missing");
                Check(UnityEngine.EventSystems.EventSystem.current!=null&&UnityEngine.EventSystems.EventSystem.current.isActiveAndEnabled,"Overview UI event system disabled");
                CheckSharedRing();
                views.ShowDetail(target);until=Time.unscaledTime+.2f;stage=3;
            }
            else if(stage==3&&Time.unscaledTime>=until)
            {
                Check(!views.IsOverview&&SceneManager.GetActiveScene().name=="TowerDefense","Detail scene not restored");
                Check(runtime.View.ViewedPlayer==target&&views.DetailedNeighbours==2,"Selected player or neighbours not shown");
                Check(Quaternion.Angle(runtime.View.ViewedMap.transform.rotation,Quaternion.identity)>1,"Other player's board was not rotated");
                Check(ReferenceEquals(runtime.Engine,engine)&&engine.Boards[0].Heights.SequenceEqual(heights),"Match state changed during travel");
                Check(!runtime.View.ViewedMap.GetComponentInChildren<Camera>(),"Map unexpectedly owns a camera");
                var pan=runtime.View.ViewedMap.gameObject.scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Camera>()).First(c=>c.CompareTag("MainCamera")).GetComponent<MapCameraController>();
                Check(pan.UsesSceneZoom&&pan.ZoomLevel==1,"Returning from overview must show whole-board preset");
                pan.SetZoomLevel(2);
                until=Time.unscaledTime+.1f;stage=4;
            }
            else if(stage==4&&Time.unscaledTime>=until)
            {
                if(!views.IsOverview)return;
                views.ShowDetail(0);until=Time.unscaledTime+.1f;stage=5;
            }
            else if(stage==5&&Time.unscaledTime>=until)
            {
                Check(runtime.View.ViewedPlayer==0&&ReferenceEquals(engine,runtime.Engine),"Home return reset match");
                Check(engine.Boards[0].Heights.SequenceEqual(heights),"Built terrain disappeared");
                if(++cycles<3){views.ShowOverview();until=Time.unscaledTime+.1f;stage=4;}
                else
                {
                    var hud=session.GetComponent<MatchHud>();Check(runtime.LocalCanSummon,"Test fight did not open sending");
                    var before=runtime.View.ViewedPlayer;Check(hud.BuyMonster(0),"Cannot send a unit while staying on own board");Check(runtime.View.ViewedPlayer==before&&!runtime.View.IsOffense,"Buying a unit changed board/mode");
                    session.ReturnToMenu();stage=6;
                }
            }
        }
        catch(Exception e){Finish(false,e.ToString());}
    }
}
