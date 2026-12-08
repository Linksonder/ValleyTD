using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ValleyTD.Match
{
    [Serializable] public sealed class MazeHex { public int x,y; public float height=1.5f; }
    [Serializable] public sealed class MazeLayout
    {
        public string id,name,description;
        public MazeHex[] raisedHexes=Array.Empty<MazeHex>();
    }
    [Serializable] public sealed class MazeLibrary
    {
        public const string ResourcePath="Mazes/CommonMazes";
        public const string AssetPath="Assets/ValleyTD/Shared/Resources/Mazes/CommonMazes.json";
        public int version=1;
        public string map="tower_defense_v2";
        public MazeLayout[] mazes=Array.Empty<MazeLayout>();
        public static MazeLibrary Parse(string json)
        {
            var library=JsonUtility.FromJson<MazeLibrary>(json);
            if(library==null||library.version!=1||library.map!="tower_defense_v2"||library.mazes==null||library.mazes.Any(m=>m==null||string.IsNullOrWhiteSpace(m.id)||string.IsNullOrWhiteSpace(m.name)||m.raisedHexes==null)||library.mazes.Select(m=>m.id).Distinct().Count()!=library.mazes.Length)
                throw new ArgumentException("Expected a version 1 tower_defense_v2 maze library with unique maze IDs.");
            return library;
        }
    }

    /// <summary>Terrain-only editor: preserves the actual hex grid, rivers and endpoints.</summary>
    public sealed class MazeDraft
    {
        public BoardDefinition Map {get;}
        private readonly Dictionary<int,float> raised=new Dictionary<int,float>();
        public int[] Raised=>raised.Keys.OrderBy(c=>c).ToArray();
        public float HeightAt(int cell)=>raised.TryGetValue(cell,out float height)?height:Map.Cells[cell].height;
        public int[] Path {get;private set;}=Array.Empty<int>();
        public MazeDraft(BoardDefinition map){Map=map;Rebuild();}
        private bool Editable(int cell)=>cell>=0&&cell<Map.Cells.Length&&cell!=Map.Spawn&&cell!=Map.Goal&&!Map.Cells[cell].river&&!Map.Cells[cell].tower&&Mathf.Approximately(Map.Cells[cell].height,1)&&(!Map.Portals.Contains(cell)||Map.FixedPortalRoute);
        private bool Walkable(int cell)=>!raised.ContainsKey(cell)&&!Map.Cells[cell].tower&&Mathf.Approximately(Map.Cells[cell].height,1)&&(!Map.Cells[cell].river||Map.Cells[cell].crossing);
        public bool CanPaint(int cell,bool raise)
        {
            if(!Editable(cell))return false;
            bool existed=raised.TryGetValue(cell,out float previous);var previousPath=Path;
            bool valid=TryPaint(cell,raise,out _);
            if(existed)raised[cell]=previous;else raised.Remove(cell);
            Path=previousPath;return valid;
        }
        public bool TryPaint(int cell,bool raise,out string reason)
        {
            reason="";
            if(!Editable(cell)){reason="Keep rivers, bridges, entry, exit and existing terrain unchanged.";return false;}
            bool existed=raised.TryGetValue(cell,out float previous);
            if(raise)raised[cell]=BoardSimulation.RaiseHeightIncrement+1;else raised.Remove(cell);
            if(Rebuild())return true;
            if(existed)raised[cell]=previous;else raised.Remove(cell);
            Rebuild();reason="That would block the enemy route or disconnect a portal.";return false;
        }
        public bool TryLoad(MazeLayout layout,out string reason)
        {
            var old=raised.ToArray();raised.Clear();reason="";
            foreach(var hex in layout?.raisedHexes??Array.Empty<MazeHex>())
            {
                int cell=hex==null?-1:Map.Index(hex.x,hex.y);
                if(!Editable(cell)||raised.ContainsKey(cell)||float.IsNaN(hex.height)||float.IsInfinity(hex.height)||hex.height<=1.01f||hex.height>1000)
                {reason="Maze contains an invalid, duplicate or protected hex.";break;}
                raised.Add(cell,hex.height);
            }
            if(reason.Length==0&&!Rebuild())reason="Maze blocks a required route.";
            if(reason.Length==0)return true;
            raised.Clear();foreach(var pair in old)raised.Add(pair.Key,pair.Value);Rebuild();return false;
        }
        public void Clear(){raised.Clear();Rebuild();}
        public MazeLayout Export(string name,string description="",string id=null)=>new MazeLayout
        {
            id=id??Guid.NewGuid().ToString("N"),name=name,description=description,
            raisedHexes=raised.OrderBy(p=>p.Key).Select(p=>new MazeHex{x=Map.Cells[p.Key].x,y=Map.Cells[p.Key].y,height=p.Value}).ToArray()
        };
        private bool Rebuild()
        {
            var distances=Enumerable.Repeat(-1,Map.Cells.Length).ToArray();var queue=new Queue<int>();
            Path=Array.Empty<int>();if(!Walkable(Map.Goal))return false;
            distances[Map.Goal]=0;queue.Enqueue(Map.Goal);
            while(queue.Count>0){int cell=queue.Dequeue();foreach(int next in Map.Neighbours[cell])if(distances[next]<0&&Walkable(next)){distances[next]=distances[cell]+1;queue.Enqueue(next);}}
            if(distances[Map.Spawn]<0||!Map.FixedPortalRoute&&Map.Portals.Any(p=>distances[p]<0))return false;
            var path=new List<int>();int current=Map.Spawn;
            while(current!=Map.Goal)
            {
                path.Add(current);
                current=Map.Neighbours[current].Where(n=>distances[n]>=0&&distances[n]<distances[current]).OrderBy(n=>distances[n]).ThenBy(Hash).First();
            }
            path.Add(Map.Goal);Path=path.ToArray();return true;
        }
        // Same deterministic equal-distance preference as HordeMovement.
        private static uint Hash(int cell){uint n=unchecked((uint)cell+0x9e3779b9u);n^=n>>16;n*=0x7feb352du;n^=n>>15;n*=0x846ca68bu;return n^(n>>16);}
    }
}
