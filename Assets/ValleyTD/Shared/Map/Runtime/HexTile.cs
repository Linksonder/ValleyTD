using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Serialization;

[ExecuteAlways]
[DisallowMultipleComponent]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public sealed partial class HexTile : MonoBehaviour
{
    internal const int SideCount = 6;
    private const int SegmentsPerSide = 12;
    internal const float Radius = 1f;
    private const float MinimumHeight = 0.05f;
    private const float MinimumEdgeDepth = 0.005f;
    private const float MaximumEdgeDepth = 0.15f;

    [SerializeField, Tooltip("X is the column, Y is the row. Odd columns are offset by half a row.")]
    private Vector2Int gridPosition;
    [SerializeField, Min(MinimumHeight)] private float height = 0.5f;
    [SerializeField, FormerlySerializedAs("edgeSize"), Range(MinimumEdgeDepth, MaximumEdgeDepth)]
    private float grassEdgeDepth = 0.025f;
    [SerializeField, Range(0f,.07f), Tooltip("Small visual overhang on exposed raised edges. Placement dimensions do not change.")]
    private float raisedGrassOverhang=.06f;
    [SerializeField, Range(.04f,.22f), Tooltip("Depth of the irregular turf fringe on elevated hexes.")]
    private float raisedGrassFringeDepth=.14f;
    [SerializeField, Range(0,1), Tooltip("One retains the original pointed turf fringe; lower values soften its outline.")]
    private float grassFringeIrregularity=1;
    [SerializeField, Range(0,1), Tooltip("Additional broad stone relief on exposed cliff walls. The buildable top stays unchanged.")]
    private float cliffRelief;
    [SerializeField, Range(1,4), Tooltip("More perimeter segments per turf notch gives fewer, broader teeth.")]
    private int grassFringeNotchWidth=1;
    private MaterialPropertyBlock terrainProperties;
    [SerializeField, Tooltip("Direct child that follows the tile surface. Parent decoration prefabs to it.")]
    private Transform decorationRoot;
    [SerializeField, HideInInspector] private HexTowerSlot towerSlot;

    private MeshFilter meshFilter;
    private Mesh originalMesh;
    private Mesh generatedMesh;
    private Vector2Int generatedGridPosition;
    private float generatedHeight;
    private float generatedEdgeDepth;

    internal Vector2Int GridPosition => gridPosition;
    internal float SurfaceHeight => Mathf.Max(MinimumHeight, height);
    public HexTowerSlot TowerSlot => towerSlot;
    public bool IsRiver => GetComponent<RiverHex>() != null;
    internal void ApplyViewHeight(float value)
    {
        float nextHeight = Mathf.Max(MinimumHeight, value);
        if (Mathf.Approximately(height, nextHeight)) return;
        ClearRoadGroove();
        height = nextHeight;
        if (generatedMesh != null) Rebuild(height, Mathf.Clamp(grassEdgeDepth, MinimumEdgeDepth, MaximumEdgeDepth));
        ApplySurfaceHeight(height);
    }
    internal float WalkSurfaceHeight => TryGetComponent(out RiverHex river) && river.isCrossing ? river.crossingHeight : SurfaceHeight;
    internal bool SupportsWalking => !TryGetComponent(out RiverHex river) || river.isCrossing;

    public bool CanRaise
    {
        get
        {
            if (!isActiveAndEnabled || IsRiver) return false;
            foreach (HexEnemyRoute route in FindObjectsByType<HexEnemyRoute>(FindObjectsSortMode.None))
                if (route.IsRouteTile(this)) return false;
            return true;
        }
    }

    public bool TryRaise()
    {
        if (!Application.isPlaying || !CanRaise) return false;
        height = SurfaceHeight + ValleyTD.Match.BoardSimulation.RaiseHeightIncrement;
        if (generatedMesh != null)
            Rebuild(height, Mathf.Clamp(grassEdgeDepth, MinimumEdgeDepth, MaximumEdgeDepth));
        EnsureTowerSlot();
        ApplySurfaceHeight(height);
        return true;
    }

    internal void SetGridPosition(Vector2Int position)
    {
        gridPosition = position;
        ApplyGridPosition();
    }

    private void OnEnable()
    {
        meshFilter = GetComponent<MeshFilter>();
        EnsureTowerSlot();
        originalMesh = meshFilter.sharedMesh;
        generatedMesh = new Mesh { name = "Hex Tile", hideFlags = HideFlags.DontSave };

        Rebuild(SurfaceHeight, Mathf.Clamp(grassEdgeDepth, MinimumEdgeDepth, MaximumEdgeDepth));
        meshFilter.sharedMesh = generatedMesh;
        ApplyDefaultMaterials();
        ApplyGridPosition();
        ApplySurfaceHeight(generatedHeight);
    }

    private void ApplyDefaultMaterials()
    {
        var meshRenderer = GetComponent<MeshRenderer>();
        Material[] materials = meshRenderer.sharedMaterials;
        if (materials.Length == 2 && materials[0] != null && materials[1] != null)
            return;

        Material grass = materials.Length > 0 ? materials[0] : null;
        Material rock = materials.Length > 1 ? materials[1] : null;

        // Migrate the single gray material used by the first version of the tile.
        if (materials.Length == 1 && grass == GraphicsSettings.currentRenderPipeline?.defaultMaterial)
            grass = null;

        if (grass == null)
            grass = Resources.Load<Material>("HexTile/HexGrass");
        if (rock == null)
            rock = Resources.Load<Material>("HexTile/HexRock");

        meshRenderer.sharedMaterials = new[] { grass, rock };
    }

#if UNITY_EDITOR
    private void Update()
    {
        if (Application.isPlaying) return;
        ApplyGridPosition();
        float tileHeight = SurfaceHeight;
        float edgeDepth = Mathf.Clamp(grassEdgeDepth, MinimumEdgeDepth, MaximumEdgeDepth);
        if (generatedMesh != null &&
            (gridPosition != generatedGridPosition || tileHeight != generatedHeight || edgeDepth != generatedEdgeDepth))
            Rebuild(tileHeight, edgeDepth);
        EnsureTowerSlot();
        ApplySurfaceHeight(tileHeight);
    }
#endif

    internal void RefreshOccupancy() => ApplySurfaceHeight(SurfaceHeight);

    private void EnsureTowerSlot()
    {
        if (towerSlot != null && towerSlot.transform.parent == transform)
            return;

        foreach (Transform child in transform)
        {
            if (child.TryGetComponent(out HexTowerSlot existing))
            {
                towerSlot = existing;
                return;
            }
        }

        var slot = new GameObject("Tower Slot");
        slot.transform.SetParent(transform, false);
        towerSlot = slot.AddComponent<HexTowerSlot>();
    }

    private void ApplySurfaceHeight(float tileHeight)
    {
        if(terrainProperties==null)terrainProperties=new MaterialPropertyBlock();
        var surfaceRenderer=GetComponent<MeshRenderer>();surfaceRenderer.GetPropertyBlock(terrainProperties);terrainProperties.SetFloat("_TerrainHeight",tileHeight);surfaceRenderer.SetPropertyBlock(terrainProperties);
        if (decorationRoot != null && decorationRoot.parent == transform)
        {
            Vector3 position = decorationRoot.localPosition;
            if (position.y != tileHeight)
                decorationRoot.localPosition = new Vector3(position.x, tileHeight, position.z);
            if (decorationRoot.TryGetComponent(out HexDecorations decorations))
                decorations.ApplyTowerOccupancy(towerSlot != null && towerSlot.Tower != null);
        }
        if (towerSlot != null)
            towerSlot.transform.localPosition = Vector3.up * tileHeight;
    }

    private Vector2 GetGridOffset()
    {
        float x = gridPosition.x * (1.5f * Radius);
        // The low bit also identifies odd columns at negative coordinates.
        float rowOffset = (gridPosition.x & 1) * 0.5f;
        float z = (gridPosition.y + rowOffset) * (Mathf.Sqrt(3f) * Radius);
        return new Vector2(x, z);
    }

    private void ApplyGridPosition()
    {
        Vector2 offset = GetGridOffset();
        Vector3 position = transform.localPosition;
        if (position.x != offset.x || position.z != offset.y)
            transform.localPosition = new Vector3(offset.x, position.y, offset.y);
    }

    private void OnDisable()
    {
        ClearRoadGroove();
        if (generatedMesh == null)
            return;

        if (meshFilter != null && meshFilter.sharedMesh == generatedMesh)
            meshFilter.sharedMesh = originalMesh;

        if (Application.IsPlaying(gameObject))
            Destroy(generatedMesh);
        else
            DestroyImmediate(generatedMesh);

        generatedMesh = null;
    }

    private void Rebuild(float tileHeight, float edgeDepth)
    {
        const int perimeterCount = SideCount * SegmentsPerSide;
        const int capSize = 1 + perimeterCount;
        const int wallSize = 3 * (SegmentsPerSide + 1);
        var vertices = new Vector3[2 * capSize + SideCount * wallSize];
        var grassTriangles = new int[perimeterCount * 9];
        var rockTriangles = new int[perimeterCount * 9];
        Vector3 topOffset = Vector3.up * tileHeight;
        float baseDepth = Mathf.Min(tileHeight>1.1f?Mathf.Max(edgeDepth,raisedGrassFringeDepth):edgeDepth, tileHeight * 0.3f);
        var exposed=ExposedTerrainEdges(tileHeight);
        vertices[capSize] = topOffset;

        for (int side = 0; side < SideCount; side++)
        {
            Vector3 start = CornerPosition(side);
            Vector3 end = CornerPosition((side + 1) % SideCount);
            for (int segment = 0; segment < SegmentsPerSide; segment++)
            {
                int rim = 1 + side * SegmentsPerSide + segment;
                vertices[rim] = Vector3.Lerp(start, end, (float)segment / SegmentsPerSide);
                vertices[capSize + rim] = vertices[rim] + topOffset;
            }
        }

        int grassIndex = 0;
        int rockIndex = 0;
        for (int sample = 0; sample < perimeterCount; sample++)
        {
            int rim = 1 + sample;
            int nextRim = 1 + (sample + 1) % perimeterCount;
            rockTriangles[rockIndex++] = 0;
            rockTriangles[rockIndex++] = rim;
            rockTriangles[rockIndex++] = nextRim;

            grassTriangles[grassIndex++] = capSize;
            grassTriangles[grassIndex++] = capSize + nextRim;
            grassTriangles[grassIndex++] = capSize + rim;
        }

        for (int side = 0; side < SideCount; side++)
        {
            int wall = 2 * capSize + side * wallSize;
            for (int segment = 0; segment <= SegmentsPerSide; segment++)
            {
                int sample = (side * SegmentsPerSide + segment) % perimeterCount;
                int column = wall + 3 * segment;
                float angle = sample * (2f * Mathf.PI / perimeterCount);
                float wave = 1f + 0.25f * Mathf.Sin(7f * angle) + 0.15f * Mathf.Sin(11f * angle + 0.7f);

                // Keep the buildable cap fixed; only the hanging turf fringe projects outward.
                vertices[column] = vertices[1 + sample];
                vertices[column + 2] = vertices[capSize + 1 + sample];
                vertices[column + 1] = vertices[column + 2] - Vector3.up * (baseDepth * wave);
                if(tileHeight>1.1f&&exposed[side])
                {
                    // Alternating short and long points give a cut turf silhouette, not a smooth ribbon.
                    float tuft=FacetNoise(gridPosition.x*197+gridPosition.y*349+sample*71);
                    float pointed=(sample&1)==0?.5f+tuft*.3f:1.05f+tuft*.55f;
                    if(grassFringeNotchWidth>1)
                    {
                        float phase=Mathf.Repeat(sample/(float)grassFringeNotchWidth,1);
                        float broadTooth=1-Mathf.Abs(phase*2-1);
                        pointed=.65f+broadTooth*.65f;
                    }
                    float depth=baseDepth*Mathf.Lerp(.8f+tuft*.18f,pointed,grassFringeIrregularity);
                    vertices[column+1]=vertices[column+2]-Vector3.up*depth;
                    var outward=vertices[column+2];outward.y=0;outward.Normalize();
                    vertices[column+1]+=outward*(raisedGrassOverhang*(.7f+tuft*.3f));
                }
            }

            for (int segment = 0; segment < SegmentsPerSide; segment++)
            {
                int column = wall + 3 * segment;
                AppendQuad(rockTriangles, ref rockIndex, column, column + 3);
                AppendQuad(grassTriangles, ref grassIndex, column + 1, column + 4);
            }
        }

        // Project from above in grid space so neighbouring tiles share the same pattern.
        Vector2 gridOffset = GetGridOffset();
        var uvs = new Vector2[vertices.Length];
        for (int i = 0; i < vertices.Length; i++)
            uvs[i] = gridOffset + new Vector2(vertices[i].x, vertices[i].z);

        // Rock strata follow wall height rather than the top-down grass projection.
        for (int side = 0; side < SideCount; side++)
        {
            int wall = 2 * capSize + side * wallSize;
            for (int segment = 0; segment <= SegmentsPerSide; segment++)
            {
                int column = wall + 3 * segment;
                float alongWall = side + (float)segment / SegmentsPerSide;
                for (int level = 0; level < 3; level++)
                    uvs[column + level] = new Vector2(alongWall, vertices[column + level].y);
            }
        }

        AddLargeCliffFacets(ref vertices,ref uvs,ref rockTriangles,tileHeight,baseDepth);
        generatedMesh.vertices = vertices;
        generatedMesh.uv = uvs;
        generatedMesh.subMeshCount = 2;
        generatedMesh.SetTriangles(grassTriangles, 0, false);
        generatedMesh.SetTriangles(rockTriangles, 1);
        generatedMesh.RecalculateNormals();
        generatedMesh.RecalculateTangents();
        generatedGridPosition = gridPosition;
        generatedHeight = tileHeight;
        generatedEdgeDepth = edgeDepth;
    }

    private bool[] ExposedTerrainEdges(float tileHeight)
    {
        var exposed=new[]{true,true,true,true,true,true};var owner=GetComponentInParent<HexMap>();if(owner==null)return exposed;
        var origin=GetGridOffset();var neighbours=owner.GetComponentsInChildren<HexTile>(true);
        for(int side=0;side<6;side++)
        {
            float a=(side+.5f)*Mathf.PI/3;var target=origin+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*Mathf.Sqrt(3);
            foreach(var other in neighbours)if(other!=this&&(other.GetGridOffset()-target).sqrMagnitude<.001f&&other.SurfaceHeight>=tileHeight-.001f){exposed[side]=false;break;}
        }
        return exposed;
    }
    private static float FacetNoise(int seed)=>Mathf.Repeat(Mathf.Sin(seed*12.9898f)*43758.5453f,1);
    private void AddLargeCliffFacets(ref Vector3[] vertices,ref Vector2[] uvs,ref int[] rockTriangles,float tileHeight,float lipDepth)
    {
        var positions=new System.Collections.Generic.List<Vector3>(vertices);var mapping=new System.Collections.Generic.List<Vector2>(uvs);
        var exposed=ExposedTerrainEdges(tileHeight);
        var triangles=new System.Collections.Generic.List<int>();for(int i=0;i<SideCount*SegmentsPerSide*3;i++)triangles.Add(rockTriangles[i]);
        for(int side=0;side<6;side++)
        {
            var grid=new Vector3[4,3];
            for(int row=0;row<4;row++)for(int column=0;column<3;column++)
            {
                int corner=(side+(column==2?1:0))%SideCount;
                int seed=gridPosition.x*197+gridPosition.y*349+(column==1?side*53+19:corner*53)+row*71;
                float along=column*.5f;if(column==1&&row>0&&row<3)along+=(FacetNoise(seed)-.5f)*.2f;
                var point=Vector3.Lerp(CornerPosition(side),CornerPosition((side+1)%6),along);
                // Shared hex corners and the top rim must stay on the grid boundary.
                // Recess only the interior of exposed faces, so neighboring walls stay closed.
                float inset=0;
                if(column==1 && exposed[side] && (row==1||row==2))
                    inset=.015f+FacetNoise(seed+11)*.035f+cliffRelief*(.035f+FacetNoise(seed+11)*.075f);
                point-=point.normalized*inset;
                point.y=row==0?0:row==3?tileHeight-lipDepth*.55f:tileHeight*(row==1?.33f+FacetNoise(seed+31)*.12f:.66f+FacetNoise(seed+47)*.12f);grid[row,column]=point;
            }
            for(int row=0;row<3;row++)for(int column=0;column<2;column++)
            {
                var a=grid[row,column];var b=grid[row+1,column];var c=grid[row,column+1];var d=grid[row+1,column+1];
                if((side+row+column)%2==0){AppendCliffTriangle(a,b,c,side,positions,mapping,triangles);AppendCliffTriangle(c,b,d,side,positions,mapping,triangles);}
                else{AppendCliffTriangle(a,b,d,side,positions,mapping,triangles);AppendCliffTriangle(a,d,c,side,positions,mapping,triangles);}
            }
        }
        vertices=positions.ToArray();uvs=mapping.ToArray();rockTriangles=triangles.ToArray();
    }
    private static void AppendCliffTriangle(Vector3 a,Vector3 b,Vector3 c,int side,System.Collections.Generic.List<Vector3> vertices,System.Collections.Generic.List<Vector2> uvs,System.Collections.Generic.List<int> triangles)
    {
        foreach(var p in new[]{a,b,c}){triangles.Add(vertices.Count);vertices.Add(p);uvs.Add(new Vector2(side+p.x+p.z,p.y));}
    }
    internal static Vector3 CornerPosition(int corner)
    {
        float angle = corner * (2f * Mathf.PI / SideCount);
        return new Vector3(Mathf.Cos(angle) * Radius, 0f, Mathf.Sin(angle) * Radius);
    }

    private static void AppendQuad(int[] triangles, ref int index, int left, int right)
    {
        triangles[index++] = left;
        triangles[index++] = left + 1;
        triangles[index++] = right;

        triangles[index++] = right;
        triangles[index++] = left + 1;
        triangles[index++] = right + 1;
    }
}



public sealed partial class HexTile
{
    private Mesh roadGrooveMesh;
    private Matrix4x4 tileToRoad;
    private Vector2[] cachedRoadSegments;
    private float cachedRoadHeight;
    // This is a render-only copy. SurfaceHeight, river data and placement/path rules remain authoritative.
    internal void ApplyRoadGroove(System.Collections.Generic.List<Vector2> segments,Transform roadSpace)
    {
        if(roadGrooveMesh!=null&&cachedRoadHeight==SurfaceHeight&&cachedRoadSegments!=null&&cachedRoadSegments.Length==segments.Count)
        {
            bool same=true;
            for(int i=0;i<segments.Count;i++)if(cachedRoadSegments[i]!=segments[i]){same=false;break;}
            if(same)return;
        }
        ClearRoadGroove();if(generatedMesh==null||segments.Count==0)return;
        cachedRoadSegments=segments.ToArray();cachedRoadHeight=SurfaceHeight;
        tileToRoad=roadSpace.worldToLocalMatrix*transform.localToWorldMatrix;
        var sourceVertices=generatedMesh.vertices;var sourceUvs=generatedMesh.uv;
        var vertices=new System.Collections.Generic.List<Vector3>(sourceVertices);
        var uvs=new System.Collections.Generic.List<Vector2>(sourceUvs);
        for(int i=0;i<vertices.Count;i++)
        {
            var point=vertices[i];if(point.y<SurfaceHeight-.12f)continue;
            point.y-=RoadDepression(point,segments,roadSpace);vertices[i]=point;
        }
        var sourceTriangles=generatedMesh.GetTriangles(0);var triangles=new System.Collections.Generic.List<int>();
        for(int t=0;t<sourceTriangles.Length;t+=3)
        {
            int ia=sourceTriangles[t],ib=sourceTriangles[t+1],ic=sourceTriangles[t+2];
            var a=sourceVertices[ia];var b=sourceVertices[ib];var c=sourceVertices[ic];
            if(a.y<SurfaceHeight-.06f||b.y<SurfaceHeight-.06f||c.y<SurfaceHeight-.06f)
            {triangles.Add(ia);triangles.Add(ib);triangles.Add(ic);continue;}
            int steps=Mathf.Max(1,Mathf.CeilToInt(Mathf.Max(Vector3.Distance(a,b),Mathf.Max(Vector3.Distance(b,c),Vector3.Distance(c,a)))/.12f));
            // Share the subdivision vertices within each source triangle. Previously
            // every triangle evaluated the same road depression at all three corners.
            var indices=new int[steps+1,steps+1];
            for(int i=0;i<=steps;i++)for(int j=0;j<=steps-i;j++)
            {
                indices[i,j]=vertices.Count;
                float u=i/(float)steps,v=j/(float)steps;
                Vector3 point=a+(b-a)*u+(c-a)*v;
                point.y-=RoadDepression(point,segments,roadSpace);
                vertices.Add(point);uvs.Add(sourceUvs[ia]+(sourceUvs[ib]-sourceUvs[ia])*u+(sourceUvs[ic]-sourceUvs[ia])*v);
            }
            for(int i=0;i<steps;i++)for(int j=0;j<steps-i;j++)
            {
                triangles.Add(indices[i,j]);triangles.Add(indices[i+1,j]);triangles.Add(indices[i,j+1]);
                if(i+j<steps-1){triangles.Add(indices[i+1,j]);triangles.Add(indices[i+1,j+1]);triangles.Add(indices[i,j+1]);}
            }
        }
        roadGrooveMesh=new Mesh{name="Hex shallow road groove",hideFlags=HideFlags.DontSave};roadGrooveMesh.SetVertices(vertices);roadGrooveMesh.SetUVs(0,uvs);roadGrooveMesh.subMeshCount=2;
        roadGrooveMesh.SetTriangles(triangles,0);roadGrooveMesh.SetTriangles(generatedMesh.GetTriangles(1),1);roadGrooveMesh.RecalculateNormals();roadGrooveMesh.RecalculateTangents();roadGrooveMesh.RecalculateBounds();meshFilter.sharedMesh=roadGrooveMesh;
    }
    private float RoadDepression(Vector3 point,System.Collections.Generic.List<Vector2> segments,Transform roadSpace)
    {
        Vector3 inRoad=tileToRoad.MultiplyPoint3x4(point);var planar=new Vector2(inRoad.x,inRoad.z);float nearest=float.MaxValue;
        for(int n=0;n<segments.Count;n+=2)
        {
            var direction=segments[n+1]-segments[n];float t=Mathf.Clamp01(Vector2.Dot(planar-segments[n],direction)/Mathf.Max(.000001f,direction.sqrMagnitude));
            nearest=Mathf.Min(nearest,(planar-(segments[n]+direction*t)).sqrMagnitude);
        }
        float bank=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.46f,.68f,Mathf.Sqrt(nearest)));
        // Keep the tessellated grass below the road's wavy sloped banks.
        return .11f*(1-bank);
    }
    internal void ClearRoadGroove()
    {
        if(roadGrooveMesh==null)return;
        if(meshFilter!=null&&meshFilter.sharedMesh==roadGrooveMesh)meshFilter.sharedMesh=generatedMesh;
        if(Application.IsPlaying(gameObject))Destroy(roadGrooveMesh);else DestroyImmediate(roadGrooveMesh);roadGrooveMesh=null;
    }
}
