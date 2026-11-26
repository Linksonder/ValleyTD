// Copy into isolated Assets/Editor. Run CameraClarityChecks.Run without -nographics.
using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public static class CameraClarityChecks
{
    public static void Probe()
    {
        var type=typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
        foreach(var method in type.GetMethods(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance))if(method.Name.Contains("Zoom")||method.Name.Contains("lowResolution"))Debug.Log("GAME_VIEW_API "+method);
    }
    public static void Run()
    {
        var pipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
        if(pipeline.msaaSampleCount!=4||pipeline.renderScale!=1)throw new Exception("Expected full-resolution 4x MSAA.");
        var renderer=AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/PC_Renderer.asset");
        foreach(var feature in renderer.rendererFeatures)if(feature!=null&&feature.name=="Diorama Tilt Shift"&&feature.isActive)throw new Exception("Tilt shift still enabled.");
        EditorSceneManager.OpenScene("Assets/ValleyTD/Multiplayer/Board/Scenes/TowerDefense.unity");
        var camera=Camera.main;if(camera==null)throw new Exception("No main camera");
        Capture(camera,"CameraClarity-overview.png");
        var controller=camera.GetComponent<MapCameraController>();var flags=BindingFlags.Instance|BindingFlags.NonPublic;
        typeof(MapCameraController).GetMethod("Awake",flags).Invoke(controller,null);controller.RefreshBounds();
        var bounds=(Bounds)typeof(MapCameraController).GetField("mapBounds",flags).GetValue(controller);
        var plane=new Plane(Vector3.up,new Vector3(0,bounds.center.y,0));var ray=camera.ViewportPointToRay(new Vector3(.5f,.5f,0));
        if(!plane.Raycast(ray,out float distance))throw new Exception("No focus intersection");var focus=ray.GetPoint(distance);
        float before=Vector3.Distance(camera.transform.position,focus);var rotation=camera.transform.rotation;
        typeof(MapCameraController).GetField("targetZoom",flags).SetValue(controller,.5f);
        typeof(MapCameraController).GetMethod("ApplyZoom",flags).Invoke(controller,new object[]{1f});
        if(Mathf.Abs(Vector3.Distance(camera.transform.position,focus)/before-.5f)>.001f||Quaternion.Angle(rotation,camera.transform.rotation)>.001f)throw new Exception("Zoom changed focus/angle incorrectly.");
        Capture(camera,"CameraClarity-zoom.png");
        Debug.Log("CAMERA_CLARITY_OK tilt-off,4x-msaa,native-render-scale,zoom-focus-and-angle");
    }
    private static void Capture(Camera camera,string name)
    {
        var texture=new RenderTexture(1920,1080,24){antiAliasing=4};texture.Create();var previousTarget=camera.targetTexture;camera.targetTexture=texture;camera.Render();
        var previous=RenderTexture.active;RenderTexture.active=texture;var image=new Texture2D(texture.width,texture.height,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,texture.width,texture.height),0,0);image.Apply();RenderTexture.active=previous;camera.targetTexture=previousTarget;
        File.WriteAllBytes(Path.GetFullPath("../../artifacts/"+name),image.EncodeToPNG());UnityEngine.Object.DestroyImmediate(image);texture.Release();UnityEngine.Object.DestroyImmediate(texture);
    }
}
