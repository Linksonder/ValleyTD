// Copy into isolated Assets/Editor. Run HordePackVisualChecks.Start without -quit or -nographics.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ValleyTD.Match;

public static class HordePackVisualChecks
{
    private const string Key="ValleyTD.HordePackVisualChecks";
    private static double deadline;
    public static void Start(){SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/ValleyTD/Multiplayer/Board/Scenes/TowerDefense.unity");Register();EditorApplication.EnterPlaymode();}
    [InitializeOnLoadMethod] private static void Register(){if(!SessionState.GetBool(Key,false))return;deadline=EditorApplication.timeSinceStartup+120;EditorApplication.update-=Tick;EditorApplication.update+=Tick;}
    private static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try
        {
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Pack visual timeout");
            var runtime=UnityEngine.Object.FindFirstObjectByType<MatchRuntime>();if(runtime?.Engine==null||runtime.View==null||!runtime.View.IsReady)return;
            runtime.enabled=false;var engine=runtime.Engine;var board=engine.Boards[0];Array.Clear(board.Towers,0,board.Towers.Length);
            while(engine.Clock.Phase!=RoundPhase.Combat)engine.Tick(.05f);
            for(int i=0;i<120;i++)engine.Tick(.05f);
            if(board.Spawned!=12||board.Minions.Count+board.PendingSpawns!=12)throw new Exception("Opening pack count changed");
            float spread=0;foreach(var a in board.Minions)foreach(var b in board.Minions)spread=Mathf.Max(spread,Vector3.Distance(a.position,b.position));
            if(spread>3.5f)throw new Exception("Opening pack is still scattered: "+spread);
            var visual=(BoardVisual)typeof(MatchBoardView).GetField("visual",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(runtime.View);
            visual.ApplyLive(board,0,100000,.05f);visual.Update(.2f);
            if(visual.ActorCount!=board.Minions.Count)throw new Exception("Pack actor mismatch");
            var camera=Camera.main;var center=Vector3.zero;foreach(var m in board.Minions)center+=m.position;center/=board.Minions.Count;center+=runtime.View.ViewedMap.transform.position;
            camera.transform.rotation=Quaternion.Euler(58,-20,0);camera.transform.position=center+Vector3.up*.2f-camera.transform.forward*7f;camera.fieldOfView=40;
            Capture(camera,"HordePack-wave1.png");
            Debug.Log($"HORDE_PACK_VISUAL_OK count={board.Minions.Count} maxPairDistance={spread:F2} sharedPathHexes={board.PreferredHordePath.Count}");Finish(0);
        }
        catch(Exception e){Debug.LogException(e);Finish(1);}
    }
    private static void Capture(Camera camera,string name)
    {
        var texture=new RenderTexture(1600,1000,24){antiAliasing=4};texture.Create();var old=camera.targetTexture;camera.targetTexture=texture;camera.Render();
        var previous=RenderTexture.active;RenderTexture.active=texture;var image=new Texture2D(texture.width,texture.height,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,texture.width,texture.height),0,0);image.Apply();RenderTexture.active=previous;camera.targetTexture=old;
        File.WriteAllBytes(Path.GetFullPath("../../artifacts/"+name),image.EncodeToPNG());UnityEngine.Object.DestroyImmediate(image);texture.Release();UnityEngine.Object.DestroyImmediate(texture);
    }
    private static void Finish(int code){SessionState.SetBool(Key,false);EditorApplication.update-=Tick;EditorApplication.Exit(code);}
}
