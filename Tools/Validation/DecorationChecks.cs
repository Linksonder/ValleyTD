// Copy into isolated Assets/Editor. Run DecorationChecks.Start without -quit.
using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ValleyTD.Match;

public static class DecorationChecks
{
    private const string Key="ValleyTD.DecorationChecks";
    private static double deadline;
    public static void Start(){SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/ValleyTD/Multiplayer/Board/Scenes/TowerDefense.unity");Register();EditorApplication.EnterPlaymode();}
    [InitializeOnLoadMethod] private static void Register(){if(!SessionState.GetBool(Key,false))return;deadline=EditorApplication.timeSinceStartup+90;EditorApplication.update-=Tick;EditorApplication.update+=Tick;}
    private static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try
        {
            var runtime=UnityEngine.Object.FindFirstObjectByType<MatchRuntime>();
            if(runtime?.Engine==null||runtime.View==null||!runtime.View.IsReady){if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Runtime timeout");return;}
            var tiles=runtime.View.ViewedMap.GetComponentsInChildren<HexTile>().OrderBy(t=>new SerializedObject(t).FindProperty("gridPosition").vector2IntValue.x).ThenBy(t=>new SerializedObject(t).FindProperty("gridPosition").vector2IntValue.y).ToArray();
            var board=runtime.Engine.Boards[0];
            int cell=Array.FindIndex(tiles,t=>!t.IsRiver&&t.TowerSlot.Tower==null&&t.GetComponentsInChildren<HexDecorations>(true).Any(d=>d.GetComponentsInChildren<Renderer>().Any()));
            if(cell<0)throw new Exception("No decorated empty hex");
            var decorations=tiles[cell].GetComponentsInChildren<HexDecorations>(true);var visible=decorations.SelectMany(d=>d.GetComponentsInChildren<Renderer>()).ToArray();
            var visual=(BoardVisual)typeof(MatchBoardView).GetField("visual",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(runtime.View);
            board.Heights[cell]=2;int sequence=runtime.Sequence+100;
            foreach(TowerKind kind in Enum.GetValues(typeof(TowerKind)))
            {
                board.Towers[cell]=true;board.TowerKinds[cell]=kind;visual.ApplyLive(board,0,sequence++,.05f);
                if(tiles[cell].TowerSlot.Tower==null||visible.Any(r=>r.gameObject.activeInHierarchy))throw new Exception("Nature remains under "+kind);
                var snapshot=JsonUtility.FromJson<BoardSnapshot>(JsonUtility.ToJson(runtime.GetBoard(0)));snapshot.board=1;snapshot.sequence=sequence++;snapshot.towers[cell]=false;
                visual.Apply(snapshot,.05f);
                if(tiles[cell].TowerSlot.Tower!=null||visible.Any(r=>!r.gameObject.activeInHierarchy))throw new Exception("Nature not restored on empty board");
            }
            Debug.Log("DECORATION_CHECKS_OK all-five-turrets,pooled-placement,remote-board-clear,decoration-restore");Finish(0);
        }
        catch(Exception e){Debug.LogException(e);Finish(1);}
    }
    private static void Finish(int code){SessionState.SetBool(Key,false);EditorApplication.update-=Tick;EditorApplication.Exit(code);}
}
