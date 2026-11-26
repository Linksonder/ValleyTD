// Copy into isolated Assets/Editor. Run HordeRuntimeChecks.Start without -quit.
using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ValleyTD.Match;

public static class HordeRuntimeChecks
{
    private const string Key="ValleyTD.HordeRuntimeChecks";
    private static MatchRuntime runtime;
    private static int tick,leaks,peak;
    private static double deadline;
    public static void Start(){SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/ValleyTD/Multiplayer/Board/Scenes/TowerDefense.unity");Register();EditorApplication.EnterPlaymode();}
    [InitializeOnLoadMethod] private static void Register(){if(!SessionState.GetBool(Key,false))return;deadline=EditorApplication.timeSinceStartup+180;EditorApplication.update-=Tick;EditorApplication.update+=Tick;}
    private static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try
        {
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Horde runtime timeout");
            if(runtime==null)
            {
                runtime=UnityEngine.Object.FindFirstObjectByType<MatchRuntime>();if(runtime?.Engine==null||runtime.View==null||!runtime.View.IsReady){runtime=null;return;}
                runtime.enabled=false;var board=runtime.Engine.Boards[0];Array.Clear(board.Towers,0,board.Towers.Length);board.Lives=10000;
                board.Observed+=e=>{if(e.kind=="leak")leaks++;};var ids=runtime.Catalog.CreateRuntimeCatalog().Ids;
                for(int i=0;i<500;i++)board.Spawn(100000+i,-1,1,ids[i%ids.Length],1);
            }
            var b=runtime.Engine.Boards[0];
            for(int i=0;i<25;i++){b.Tick(.1f);tick++;peak=Math.Max(peak,b.Minions.Count);}
            if(tick==150)
            {
                var visual=(BoardVisual)typeof(MatchBoardView).GetField("visual",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(runtime.View);
                visual.ApplyLive(b,0,100000,.05f);if(visual.ActorCount!=b.Minions.Count)throw new Exception("Live horde presentation mismatch");
                var snapshot=new BoardSnapshot{matchId="horde-smoke",board=1,sequence=100001,lives=b.Lives,gold=b.Gold,riverStyle=0,heights=b.Heights,towers=b.Towers,towerKinds=b.TowerKinds.Select(k=>(int)k).ToArray(),offers=b.Offers.Select(k=>(int)k).ToArray(),sold=b.Sold,shots=Array.Empty<BoardSnapshot.Shot>(),beams=Array.Empty<BoardSnapshot.Beam>(),orcs=b.Minions.Select(m=>new BoardSnapshot.Orc{id=m.id,p=m.position,yaw=m.yaw,speed=m.speed,hp=m.hp,maxHp=m.maxHp,monsterId=m.monsterId}).ToArray()};
                snapshot=JsonUtility.FromJson<BoardSnapshot>(JsonUtility.ToJson(snapshot));if(!snapshot.IsValid())throw new Exception("Invalid horde snapshot");visual.Apply(snapshot,.05f);
                if(visual.ActorCount!=snapshot.orcs.Length)throw new Exception("Remote horde presentation mismatch");
                Debug.Log($"HORDE_RUNTIME_PRESENTATION_OK active={b.Minions.Count} pending={b.PendingSpawns}");
            }
            if(b.Minions.Count==0&&b.PendingSpawns==0)
            {
                if(leaks!=500)throw new Exception("Lost horde creatures: "+leaks);
                Debug.Log($"HORDE_RUNTIME_OK mixed500,actual-map,live-view,remote-snapshot peak={peak} simulatedSeconds={tick*.1f:F1}");Finish(0);
            }
            else if(tick>=12000)throw new Exception($"Stalled actual-map horde: leaks={leaks} active={b.Minions.Count} pending={b.PendingSpawns}");
        }
        catch(Exception e){Debug.LogException(e);Finish(1);}
    }
    private static void Finish(int code){SessionState.SetBool(Key,false);EditorApplication.update-=Tick;EditorApplication.Exit(code);}
}
