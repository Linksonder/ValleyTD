using System;
using System.Linq;

[Serializable] public sealed class BoardPreview
{
    public int board,revision;
    public float[] heights;
    public bool[] towers;
    public int[] route;
    public int[] towerKinds;
    public bool IsValid(int count)=>board>=0&&board<count&&revision>0&&heights!=null&&heights.Length>0&&heights.Length<=1024&&towers!=null&&towers.Length==heights.Length&&(towerKinds==null||towerKinds.Length==heights.Length&&towerKinds.All(k=>k>=0&&k<ValleyTD.Match.TowerStats.KindCount))&&(route==null||route.Length<=heights.Length&&route.All(c=>c>=0&&c<heights.Length))&&heights.All(h=>!float.IsNaN(h)&&!float.IsInfinity(h)&&h>=.05f&&h<=1000);
}
[Serializable] public sealed class BoardPreviewBatch
{
    public string matchId;
    public int sequence;
    public BoardPreview[] boards;
    public bool IsValid(int count)=>!string.IsNullOrEmpty(matchId)&&matchId.Length<=64&&sequence>0&&boards!=null&&boards.Length==count&&boards.All(b=>b!=null&&b.IsValid(count))&&boards.Select(b=>b.board).Distinct().Count()==count;
}
