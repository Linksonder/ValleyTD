using System;
using UnityEngine;
using UnityEngine.Profiling;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>Lightweight rolling CPU/frame diagnostics; no GPU-time estimate is implied.</summary>
public sealed class MatchPerformanceOverlay : MonoBehaviour
{
    public static bool CheapMinions { get; private set; } = true;
    internal static bool Expanded { get; private set; }
    private void OnDisable()=>Expanded=false;
    private MatchRuntime runtime;
    private float window,frameTotal,framePeak;
    private int frames,gc0,gc1,gc2;
    private double simTotal,simPeak,viewTotal,publishPeak;
    private int ticks,lastCaptures;
    private string report="Meten…";
    private GUIStyle reportStyle;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        if(FindFirstObjectByType<MatchPerformanceOverlay>()!=null)return;
        var root=new GameObject("Performance Overlay");DontDestroyOnLoad(root);root.AddComponent<MatchPerformanceOverlay>();
    }
    private void Awake(){gc0=GC.CollectionCount(0);gc1=GC.CollectionCount(1);gc2=GC.CollectionCount(2);}
    private void Update()
    {
#if ENABLE_INPUT_SYSTEM
        if(Keyboard.current!=null&&Keyboard.current.tabKey.wasPressedThisFrame)Expanded=!Expanded;
#else
        if(Input.GetKeyDown(KeyCode.Tab))Expanded=!Expanded;
#endif
    }
    private void LateUpdate()
    {
        float dt=Time.unscaledDeltaTime;window+=dt;frames++;frameTotal+=dt;framePeak=Mathf.Max(framePeak,dt);
        if(runtime!=null)
        {
            simTotal+=runtime.LastSimulationMilliseconds;simPeak=Math.Max(simPeak,runtime.LastSimulationMilliseconds);
            ticks+=runtime.LastTickCount;viewTotal+=runtime.View!=null?runtime.View.LastViewMilliseconds:0;
            publishPeak=Math.Max(publishPeak,runtime.LastPublishMilliseconds);
        }
        if(window<.5f)return;
        if(runtime==null)runtime=FindFirstObjectByType<MatchRuntime>();
        int minions=0,towers=0;
        if(runtime?.Summary!=null)foreach(var player in runtime.Summary.players){minions+=player.minions;towers+=player.towers;}
        int g0=GC.CollectionCount(0),g1=GC.CollectionCount(1),g2=GC.CollectionCount(2);
        int captures=runtime!=null?runtime.SnapshotCaptures:0;
        string mode=runtime==null?"Solo / menu":runtime.Lockstep!=null?"Lockstep / alle borden":runtime.Session.IsAuthority?"Host / lokale borden + bots":"Client / eigen bordsimulatie";
        report=$"{mode}\nFPS: {frames/frameTotal:F0}   Frame gem.: {frameTotal*1000/frames:F2} ms\nLangste frame (0,5 s): {framePeak*1000:F2} ms\n"+
            $"Sim CPU/frame: {simTotal/frames:F3} ms   piek: {simPeak:F3} ms\nSim/tick: {(ticks>0?simTotal/ticks:0):F3} ms   ticks: {ticks}\n"+
            $"Bordweergave CPU/frame: {viewTotal/frames:F3} ms\nLaatste snapshot/netwerk-publicatie: {publishPeak:F3} ms\n"+
            $"Snapshots gemaakt (0,5 s): {Math.Max(0,captures-lastCaptures)}\nMinions totaal: {minions}   zichtbaar bord: {runtime?.View?.VisibleActors??0}\nTorens totaal: {towers}\n"+
            $"Managed heap gebruikt: {Profiler.GetMonoUsedSizeLong()/1048576f:F1} MB\nGC-collecties (0,5 s): {g0-gc0}/{g1-gc1}/{g2-gc2}\nCPU-metingen; GPU-tijd niet gemeten.";
        if(runtime!=null&&runtime.Lockstep!=null)
            runtime.Lockstep.FrameReport=$"{frames/frameTotal:F0} FPS · frame {frameTotal*1000/frames:F1} ms · peak {framePeak*1000:F1} ms\nSim peak {simPeak:F1} ms · view avg {viewTotal/frames:F1} ms";
        lastCaptures=captures;gc0=g0;gc1=g1;gc2=g2;
        window=frameTotal=framePeak=0;frames=ticks=0;simTotal=simPeak=viewTotal=publishPeak=0;
    }
    private void OnGUI()
    {
        if(!Expanded)return;
        GUI.Box(new Rect(12,100,440,321),GUIContent.none);
        if(reportStyle==null)reportStyle=new GUIStyle(GUI.skin.label){font=PlaytestUi.SoftFont,fontSize=13,wordWrap=false};
        GUI.Label(new Rect(24,110,420,274),report,reportStyle);
        CheapMinions=GUI.Toggle(new Rect(24,389,410,24),CheapMinions,"Goedkopere minions (animaties / blobschaduwen)");
    }
}
