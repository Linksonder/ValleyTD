// Copy into an isolated Unity project's Assets/Editor; run MapCameraControlChecks.Run.
using System;
using System.Reflection;
using UnityEngine;

public static class MapCameraControlChecks
{
    static readonly BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    static void Set(object o,string name,object value)=>o.GetType().GetField(name,Flags).SetValue(o,value);
    static object Call(object o,string name,params object[] args)=>o.GetType().GetMethod(name,Flags).Invoke(o,args);
    static void Check(bool pass,string message){if(!pass)throw new Exception(message);}
    public static void SceneStart()
    {
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/ValleyTD/Multiplayer/Board/Scenes/TowerDefense.unity");
        var map=UnityEngine.Object.FindFirstObjectByType<HexMap>();var camera=Camera.main;
        Check(map!=null&&camera!=null,"Missing scene map or Main Camera");
        Check(map.GetComponent<Camera>()==null&&map.GetComponent<MapCameraController>()==null,"Map still owns camera components");
        var controller=camera.GetComponent<MapCameraController>();Call(controller,"Awake");
        controller.SetMap(map);controller.EnableMatchControls();
        var start=camera.transform.position;var rotation=camera.transform.rotation;var mapStart=map.transform.position;
        Check(map.TryGetWorldBounds(out var bounds),"Actual scene map bounds unavailable");
        Debug.Log("ACTUAL_CAMERA_START position="+start+" rotation="+rotation.eulerAngles+" bounds="+bounds);
        foreach(var direction in new[]{Vector2.up,Vector2.down,Vector2.left,Vector2.right})
        {
            camera.transform.position=start;
            Call(controller,"Pan",direction,1f/60);
            Check(Vector3.Distance(camera.transform.position,start)<=8f/60+.001f,"First movement input jumps camera: "+direction);
            Check(Quaternion.Angle(rotation,camera.transform.rotation)<.001f,"Movement flips camera rotation");
            Check(Mathf.Abs(camera.transform.position.y-start.y)<.001f,"Movement changed camera height");
            Check(map.transform.position==mapStart,"Camera input moved the map");
            Debug.Log("ACTUAL_CAMERA_FIRST_INPUT "+direction+" -> "+camera.transform.position);
        }
        Debug.Log("ACTUAL_SCENE_CAMERA_OK: four first-input directions, unchanged angle/height, stationary map, no map Camera");
        Run();
    }
    public static void Run()
    {
        var go=new GameObject("Camera control test");
        var camera=go.AddComponent<Camera>();
        var texture=new RenderTexture(800,600,0);camera.targetTexture=texture;
        var controller=go.AddComponent<MapCameraController>();
        try
        {
            controller.EnableMatchControls();
            Check(controller.enabled&&(bool)typeof(MapCameraController).GetField("arrowKeys",Flags).GetValue(controller),"Match keyboard controls disabled");
            Check(!(bool)typeof(MapCameraController).GetField("mouseEdgeScrolling",Flags).GetValue(controller),"Unexpected automatic edge movement in match");
            var still=go.transform.position;camera.enabled=false;Call(controller,"Update");
            Check(go.transform.position==still,"Disabled camera processed movement");camera.enabled=true;
            Set(controller,"hasBounds",true);Set(controller,"mapBounds",new Bounds(Vector3.zero,new Vector3(100,1,100)));
            foreach(bool orthographic in new[]{true,false})
            {
                camera.orthographic=orthographic;
                controller.SetInspectionView(new Vector3(0,10,-10),Quaternion.LookRotation(new Vector3(0,-10,10)),8);
                Set(controller,"zoomAtPointer",true);Set(controller,"zoomPointer",new Vector2(570,370));
                var before=Ground(camera,new Vector2(570,370),.0f);
                Set(controller,"targetZoom",.5f);Call(controller,"ApplyZoom",1f);
                var after=Ground(camera,new Vector2(570,370),.0f);
                Check(Vector3.Distance(before,after)<.001f,"Cursor anchor moved while zooming: "+orthographic);
                var position=go.transform.position;Call(controller,"Pan",Vector2.right, .1f);
                Check(go.transform.position.x>position.x,"Pan did not move camera");
                var oldPoint=Ground(camera,new Vector2(400,300),0);
                var newPoint=Ground(camera,new Vector2(450,330),0);
                Call(controller,"MoveGround",oldPoint-newPoint);
                Check(Vector3.Distance(Ground(camera,new Vector2(450,330),0),oldPoint)<.001f,"Drag did not follow pointer");
                Call(controller,"MoveGround",new Vector3(10000,0,10000));
                var focus=Ground(camera,new Vector2(400,300),0);
                Check(focus.x<=49.501f&&focus.z<=49.501f,"Camera escaped map bounds");
                var saved=controller.CaptureView();
                Set(controller,"targetZoom",1.2f);Call(controller,"ApplyZoom",1f);
                controller.RestoreView(saved);
                Check(go.transform.position==saved.position,"Board switch lost camera position");
                Check(Mathf.Abs((float)typeof(MapCameraController).GetField("targetZoom",Flags).GetValue(controller)-saved.zoom)<.0001f,"Board switch retained pending zoom");
                // Restoring a wider framing outside bounds must not snap on a small input.
                go.transform.position+=new Vector3(25,0,0);
                var outside=go.transform.position;
                Call(controller,"MoveGround",new Vector3(-.1f,0,0));
                Check(Vector3.Distance(go.transform.position,outside)<.101f,"Outside framing snapped back to map");
                outside=go.transform.position;
                Call(controller,"MoveGround",new Vector3(.1f,0,0));
                Check(Vector3.Distance(go.transform.position,outside)<.001f,"Camera moved farther outside bounds");
            }
            var method=typeof(MapCameraController).GetMethod("GetEdgeInput",BindingFlags.Static|BindingFlags.NonPublic);
            Check((Vector2)method.Invoke(null,new object[]{new Vector2(-1,10),new Rect(0,0,800,600),18f})==Vector2.zero,"Outside pointer causes edge scrolling");
            Debug.Log("MAP_CAMERA_CONTROLS_OK: match controls, cursor zoom (ortho + perspective), pan, grab-drag, bounds, viewport edges");
        }
        finally{UnityEngine.Object.DestroyImmediate(go);UnityEngine.Object.DestroyImmediate(texture);}
    }
    static Vector3 Ground(Camera camera,Vector2 screen,float y)
    {
        var ray=camera.ScreenPointToRay(screen);var plane=new Plane(Vector3.up,new Vector3(0,y,0));
        Check(plane.Raycast(ray,out float distance),"Camera misses ground");return ray.GetPoint(distance);
    }
}
