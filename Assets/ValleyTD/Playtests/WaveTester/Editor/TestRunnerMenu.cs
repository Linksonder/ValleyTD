using System;
using System.IO;
using System.Linq;
using ValleyTD.Match;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;


[CustomEditor(typeof(TestBoardRunner))]
internal sealed class TestBoardRunnerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUILayout.PropertyField(serializedObject.FindProperty("runJson"), new GUIContent("Run JSON"));
        serializedObject.ApplyModifiedProperties();
        var runner = (TestBoardRunner)target;
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Selected Run", EditorStyles.boldLabel);
        if(GUILayout.Button("Open Maze Builder"))MazeBuilderWindow.Open();
        if (!string.IsNullOrEmpty(WaveScenarioPreview.Error)) EditorGUILayout.HelpBox(WaveScenarioPreview.Error, MessageType.Warning);
        EditorGUILayout.LabelField(runner.SetupLabel, EditorStyles.wordWrappedLabel);
        try
        {
            var setup = runner.ReadSetup();
            if (setup == null)
            {
                EditorGUILayout.HelpBox("Press Play once to create the starter JSON, or assign an existing JSON asset above.", MessageType.Info);
                return;
            }
            if (setup.version != 1 || !TestRunScenario.IsSupportedMap(setup.map))
            {
                EditorGUILayout.HelpBox("Expected version 1 and map tower_defense_v2 or tower_defense_map (legacy).", MessageType.Error);
                return;
            }
            int groups = setup.customWave?.Length ?? 0;
            string wave = groups > 0 ? $"Custom wave ({groups} spawn groups)" : $"Game wave {setup.waveNumber}";
            EditorGUILayout.LabelField("Wave", wave);
            EditorGUILayout.LabelField("Map", "Shared TowerDefenseMap prefab");
            EditorGUILayout.LabelField("Seed", setup.seed.ToString());
            EditorGUILayout.LabelField("Towers", (setup.towers?.Length ?? 0).ToString());
            EditorGUILayout.LabelField("Time Limit", $"{setup.maxSeconds:0.##} s");
            EditorGUILayout.HelpBox("The shared board is part of this scene. Press Play, then click Run Wave.", MessageType.Info);
        }
        catch (Exception error)
        {
            EditorGUILayout.HelpBox("Could not read run JSON. " + error.Message, MessageType.Error);
        }
    }
}

public sealed class MazeBuilderWindow : EditorWindow
{
    private MazeDraft draft;
    private MazeLibrary library;
    private int selected=-1,lastPainted=-1;
    private bool erase;
    private string mazeName="New maze",description="",notice="";
    private Vector2 scroll;
    [MenuItem("Tools/Valley TD/Maze Builder")]
    public static void Open()=>GetWindow<MazeBuilderWindow>("2D Maze Builder");
    private void OnEnable(){minSize=new Vector2(700,600);Load();}
    private void Load()
    {
        try
        {
            var map=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ValleyTD/Shared/Map/Prefabs/TowerDefenseMap.prefab").GetComponent<HexMap>();
            draft=new MazeDraft(SceneBoardDefinition.Read(map,map.GetComponent<HexEnemyRoute>()));
            library=File.Exists(MazeLibrary.AssetPath)?MazeLibrary.Parse(File.ReadAllText(MazeLibrary.AssetPath)):new MazeLibrary();
            selected=-1;notice="Paint raised hexes. The gold hexes show the road; blocked routes are rejected.";
        }
        catch(Exception error){draft=null;library=null;notice=error.Message;}
    }
    private void OnGUI()
    {
        if(draft==null||library==null){EditorGUILayout.HelpBox(notice,MessageType.Error);if(GUILayout.Button("Reload map and library"))Load();return;}
        EditorGUILayout.LabelField("2D MAZE BUILDER",EditorStyles.boldLabel);
        EditorGUILayout.LabelField("Same map and coordinates as the journal. Left-drag to paint; right-drag to erase.",EditorStyles.wordWrappedLabel);
        GUILayout.BeginHorizontal();
        int choice=EditorGUILayout.Popup("Saved maze",selected+1,new[]{"New / unsaved"}.Concat(library.mazes.Select(m=>m.name)).ToArray())-1;
        if(choice!=selected)
        {
            if(choice<0){selected=-1;draft.Clear();mazeName="New maze";description="";}
            else if(draft.TryLoad(library.mazes[choice],out notice)){selected=choice;mazeName=library.mazes[choice].name;description=library.mazes[choice].description;}
        }
        if(GUILayout.Button("New",GUILayout.Width(60))){selected=-1;draft.Clear();mazeName="New maze";description="";}
        if(GUILayout.Button("Clear",GUILayout.Width(60)))draft.Clear();
        if(GUILayout.Button("Import JSON…",GUILayout.Width(100)))Import();
        GUILayout.EndHorizontal();
        erase=GUILayout.Toolbar(erase?1:0,new[]{"Raise hex","Erase hex"})==1;
        var rect=GUILayoutUtility.GetRect(200,Mathf.Max(260,position.height-305),GUILayout.ExpandWidth(true));
        DrawMap(rect);
        EditorGUILayout.LabelField($"{draft.Map.Cells.Length} hexes · {draft.Raised.Length} placed · Road: {draft.Path.Length} hexes");
        mazeName=EditorGUILayout.TextField("Maze name",mazeName);description=EditorGUILayout.TextField("Description / tip",description);
        GUILayout.BeginHorizontal();
        using(new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(mazeName)||draft.Path.Length==0))
        {
            if(GUILayout.Button(selected<0?"Add to journal JSON":"Save maze"))Save(false);
            if(GUILayout.Button("Save as new maze"))Save(true);
            if(GUILayout.Button("Export wave tester JSON…"))ExportScenario();
        }
        GUILayout.EndHorizontal();
        scroll=EditorGUILayout.BeginScrollView(scroll,GUILayout.Height(46));EditorGUILayout.LabelField(notice,EditorStyles.wordWrappedLabel);EditorGUILayout.EndScrollView();
    }
    private void DrawMap(Rect rect)
    {
        var map=draft.Map;float minX=map.Cells.Min(c=>c.position.x)-1,maxX=map.Cells.Max(c=>c.position.x)+1,minY=map.Cells.Min(c=>c.position.z)-1,maxY=map.Cells.Max(c=>c.position.z)+1;
        float size=Mathf.Min(rect.width/(maxX-minX),rect.height/(maxY-minY));
        Vector2 Center(int cell)=>rect.center+new Vector2(map.Cells[cell].position.x-(minX+maxX)*.5f,(-map.Cells[cell].position.z+(minY+maxY)*.5f)*.82f)*size;
        EditorGUI.DrawRect(rect,new Color(.035f,.09f,.095f));var raised=draft.Raised;var e=Event.current;
        if(e.type==EventType.Repaint)
        {
            Handles.BeginGUI();
            for(int cell=0;cell<map.Cells.Length;cell++)
            {
                var c=map.Cells[cell];var color=c.river?new Color(.14f,.38f,.46f):c.height>1.01f?Color.gray:new Color(.15f,.23f,.18f);
                if(c.crossing)color=new Color(.36f,.61f,.58f);if(draft.Path.Contains(cell))color=new Color(.85f,.67f,.25f);if(raised.Contains(cell))color=new Color(.5f,.5f,.53f);
                if(cell==map.Spawn)color=new Color(.3f,.85f,.4f);else if(cell==map.Goal)color=new Color(.95f,.3f,.3f);
                var centre=Center(cell);var polygon=Enumerable.Range(0,6).Select(i=>(Vector3)(centre+new Vector2(Mathf.Cos(i*Mathf.PI/3),Mathf.Sin(i*Mathf.PI/3)*.82f)*size*.92f)).ToArray();
                Handles.color=color*.55f;Handles.DrawAAConvexPolygon(polygon);
                float lift=raised.Contains(cell)||c.height>1.01f?size*.28f:0;
                Handles.color=color;Handles.DrawAAConvexPolygon(polygon.Select(p=>p+Vector3.down*lift).ToArray());
            }
            Handles.EndGUI();
        }
        if(e.type==EventType.MouseUp){lastPainted=-1;return;}
        if((e.type!=EventType.MouseDown&&e.type!=EventType.MouseDrag)||!rect.Contains(e.mousePosition)||e.button>1)return;
        if(e.type==EventType.MouseDown)lastPainted=-1;
        int hit=Enumerable.Range(0,map.Cells.Length).OrderBy(c=>(Center(c)-e.mousePosition).sqrMagnitude).First();
        Vector2 delta=e.mousePosition-Center(hit);float x=Mathf.Abs(delta.x)/size,y=Mathf.Abs(delta.y)/(size*.82f);
        if(hit!=lastPainted&&y<=.8660254f&&1.7320508f*x+y<=1.7320508f)
        {
            lastPainted=hit;
            if(draft.TryPaint(hit,!erase&&e.button!=1,out string error))notice="Road updated. Save to publish this layout to the journal JSON.";else notice=error;
        }
        e.Use();Repaint();
    }
    private void Save(bool asNew)
    {
        try
        {
            var list=library.mazes.ToList();var maze=draft.Export(mazeName.Trim(),description,asNew||selected<0?null:list[selected].id);
            int nextSelected=selected;
            if(asNew||selected<0){list.Add(maze);nextSelected=list.Count-1;}else list[selected]=maze;
            var next=new MazeLibrary{mazes=list.ToArray()};string json=JsonUtility.ToJson(next,true);
            Directory.CreateDirectory(Path.GetDirectoryName(MazeLibrary.AssetPath));File.WriteAllText(MazeLibrary.AssetPath,json);
            library=next;selected=nextSelected;AssetDatabase.ImportAsset(MazeLibrary.AssetPath);notice="Saved: "+MazeLibrary.AssetPath+". Reopen the journal to see it.";
        }
        catch(Exception error){notice="Save failed: "+error.Message;}
    }
    private void ExportScenario()
    {
        string path=EditorUtility.SaveFilePanel("Export maze for wave tester","PlaytestData","maze-scenario","json");if(string.IsNullOrEmpty(path))return;
        try
        {
            var maze=draft.Export(mazeName,description);
            var scenario=new TestRunScenario{raisedHexes=maze.raisedHexes.Select(h=>new TestRunScenario.Hex{x=h.x,y=h.y,height=h.height}).ToArray()};
            File.WriteAllText(path,JsonUtility.ToJson(scenario,true));notice="Exported "+path+". Choose this JSON in the wave tester; add towers through its scenario setup.";
        }
        catch(Exception error){notice="Export failed: "+error.Message;}
    }
    private void Import()
    {
        string path=EditorUtility.OpenFilePanel("Import maze library JSON","","json");if(string.IsNullOrEmpty(path))return;
        try
        {
            var incoming=MazeLibrary.Parse(File.ReadAllText(path));if(incoming.mazes.Length==0)throw new ArgumentException("No mazes in this file.");
            if(!draft.TryLoad(incoming.mazes[0],out string error))throw new ArgumentException(error);
            selected=-1;mazeName=incoming.mazes[0].name;description=incoming.mazes[0].description;
            notice="Loaded the first maze as an unsaved draft. Save to add it to the common journal layouts.";
        }
        catch(Exception error){notice="Import failed: "+error.Message;}
    }
}
