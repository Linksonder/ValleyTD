using UnityEngine;
using System.Collections.Generic;

[ExecuteAlways, DisallowMultipleComponent]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class LayeredIslandGenerator : MonoBehaviour
{
    [System.Serializable]
    public class RockLayer
    {
        public string name;
        public int count = 24;
        public float radius = 25;
        public float y = 0;
        public float width = 7, depth = 6, height = 4;
        [Range(3, 8)] public int sides = 6;
        [Range(0, 1)] public float taper = .1f;
        [Range(0, 1)] public float variation = .2f;
        [Range(0, 1)] public float outlierChance = .15f;
        public float outlierStrength = .6f;
        public float offset = 0;
        public float tilt = 0;
        [Range(0, 1)] public float hexAlignment = .5f;
    }

    [Header("Global Controls")]
    [Range(.25f, 2.5f)] public float rockDensity = 1f;
    [Range(.5f, 2f)] public float rockSize = 1f;
    [Range(.5f, 2f)] public float islandHeight = 1f;
    [Range(.5f, 2f)] public float islandWidth = 1f;
    [Range(0f, 2f)] public float taperStrength = 1f;
    [Range(0f, 2f)] public float randomness = 1f;
    [Range(0f, 3f)] public float outlierFrequency = 1f;
    [Range(0f, 3f)] public float outlierStrength = 1f;

    [Header("Island Settings")]
    public float innerRadius = 10f;
    public float rotation = 0;
    public int seed = 42;
    public Material rockMaterial;
    [Header("Advanced Layer Settings")]
    public RockLayer[] layers = {
        new RockLayer { name="Upper blocks", count=28, radius=27, y=0, width=7, depth=7, height=4, sides=6, taper=.08f, variation=.13f, hexAlignment=1, tilt=3 },
        new RockLayer { name="Middle boulders", count=20, radius=24, y=-2.5f, width=9, depth=10, height=6, sides=5, taper=.35f, variation=.25f, hexAlignment=.35f, tilt=9 },
        new RockLayer { name="Lower wedges", count=14, radius=20, y=-6, width=10, depth=11, height=9, sides=5, taper=.95f, variation=.3f, hexAlignment=0, tilt=15 },
        new RockLayer { name="Inner upper cliff", count=18, radius=13, y=0, width=5, depth=6, height=5, sides=6, taper=.1f, variation=.15f, hexAlignment=1, tilt=3 },
        new RockLayer { name="Inner lower cliff", count=14, radius=15, y=-3, width=7, depth=7, height=7, sides=5, taper=.7f, variation=.2f, hexAlignment=.4f, tilt=8 }
    };
    Mesh mesh;
    bool dirty = true;
    System.Random rng;
    readonly List<Vector3> v = new List<Vector3>();
    readonly List<Vector2> uv = new List<Vector2>();
    readonly List<int> tris = new List<int>();

    void OnEnable() { dirty = true; }
    void OnValidate() { dirty = true; }
    void Update() { if (dirty || mesh == null) Generate(); }
    void OnDisable() { Cleanup(); }
    void Reset() { rockMaterial = Resources.Load<Material>("HexTile/HexRock"); dirty = true; }
    float R() { return (float)rng.NextDouble(); }
    float S() { return R()*2-1; }

    [ContextMenu("Generate Island")]
    public void Generate()
    {
        dirty = false;
        rng = new System.Random(seed);
        v.Clear(); uv.Clear(); tris.Clear();
        if (layers != null) foreach (var l in layers)
        {
            if (l == null) continue;
            int count = Mathf.Clamp(Mathf.RoundToInt(l.count * rockDensity), 1, 500);
            float variation = Mathf.Clamp01(l.variation * randomness);
            for (int i=0; i<count; i++)
            {
                float a = (i + l.offset + S()*variation*.35f)*360f/count + rotation;
                float rad = a*Mathf.Deg2Rad;
                Vector3 outward = new Vector3(Mathf.Cos(rad),0,Mathf.Sin(rad));
                float sector = Mathf.Repeat(a-rotation,60)-30;
                float hexFactor = Mathf.Cos(30*Mathf.Deg2Rad)/Mathf.Cos(sector*Mathf.Deg2Rad);
                float radius = l.radius*islandWidth*Mathf.Lerp(1,hexFactor,l.hexAlignment);
                bool odd = R()<Mathf.Clamp01(l.outlierChance*outlierFrequency);
                float extra = odd ? Mathf.Max(0,l.outlierStrength*outlierStrength) : 0;
                float width = Mathf.Max(.1f,l.width*rockSize*islandWidth*(1+S()*variation+extra*R()));
                float depth = Mathf.Max(.1f,l.depth*rockSize*islandWidth*(1+S()*variation+extra*R()));
                float height = Mathf.Max(.1f,l.height*rockSize*islandHeight*(1+S()*variation+extra*R()));
                radius += rockSize*islandWidth*l.depth*(S()*variation*.45f + extra*(.3f+R()*.4f));
                Vector3 center = outward*radius;
                center.y = l.y*islandHeight + S()*l.height*rockSize*islandHeight*(variation+extra*.3f)*.35f;
                Quaternion orientation = Quaternion.LookRotation(outward)*Quaternion.Euler(S()*l.tilt*randomness, S()*25*randomness, S()*l.tilt*randomness);
                Rock(center,orientation,width,depth,height,l);
            }
        }
        Cleanup();
        mesh = new Mesh { name="Layered rock island", hideFlags=HideFlags.DontSave, indexFormat=UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.SetVertices(v); mesh.SetUVs(0,uv); mesh.SetTriangles(tris,0);
        mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
        GetComponent<MeshFilter>().sharedMesh=mesh;
        if(rockMaterial != null) GetComponent<MeshRenderer>().sharedMaterials=new[]{rockMaterial};
    }

    void Rock(Vector3 center, Quaternion orientation, float w, float d, float h, RockLayer l)
    {
        int n = Mathf.Clamp(l.sides,3,8);
        Vector3[] top=new Vector3[n], shoulder=new Vector3[n], bottom=new Vector3[n];
        float taper=Mathf.Clamp01(l.taper*taperStrength);
        float variation=Mathf.Clamp01(l.variation*randomness);
        Vector3 drift=new Vector3(S()*w*.15f,0,S()*d*.15f)*taper;
        for(int i=0;i<n;i++)
        {
            float a=(i+.5f)*Mathf.PI*2/n;
            float noise=1+S()*variation*.3f;
            Vector3 p=new Vector3(Mathf.Cos(a)*w*.5f,0,Mathf.Sin(a)*d*.5f)*noise;
            top[i]=Protect(center+orientation*(p+Vector3.up*(S()*h*variation*.08f)));
            shoulder[i]=Protect(center+orientation*(p*(1+S()*variation*.25f)+Vector3.down*h*.3f));
            bottom[i]=Protect(center+orientation*(p*Mathf.Max(.025f,1-taper)+drift+Vector3.down*(h*(1+S()*variation*.1f))));
        }
        Vector3 tc=Mean(top), bc=Mean(bottom);
        for(int i=0;i<n;i++)
        {
            int j=(i+1)%n;
            Face(tc,top[i],top[j],Vector3.up);
            Vector3 normal=(top[i]+top[j])*.5f-tc;
            normal.y=0;
            Quad(top[i],top[j],shoulder[j],shoulder[i],normal);
            Quad(shoulder[i],shoulder[j],bottom[j],bottom[i],normal);
            Face(bc,bottom[j],bottom[i],Vector3.down);
        }
    }
    Vector3 Mean(Vector3[] a) { Vector3 p=Vector3.zero; foreach(var x in a)p+=x; return p/a.Length; }
    Vector3 Protect(Vector3 p)
    {
        // Keep rock vertices outside the opening; approximate protection for individual faces.
        Vector3 x=new Vector3(p.x,0,p.z);
        if(x.sqrMagnitude<.000001f) x=Vector3.right;
        float a=Mathf.Atan2(x.z,x.x)*Mathf.Rad2Deg;
        float sector=Mathf.Repeat(a-rotation,60)-30;
        float boundary=Mathf.Max(0,innerRadius)*islandWidth*Mathf.Cos(30*Mathf.Deg2Rad)/Mathf.Cos(sector*Mathf.Deg2Rad);
        if(x.magnitude<boundary){x=x.normalized*boundary;p.x=x.x;p.z=x.z;}
        return p;
    }
    void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 normal){Face(a,b,c,normal);Face(a,c,d,normal);}
    void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 normal)
    {
        Vector3 n=Vector3.Cross(b-a,c-a);
        if(n.sqrMagnitude<.00000001f)return;
        if(Vector3.Dot(n,normal)<0){Vector3 tmp=b;b=c;c=tmp;n=-n;}
        int k=v.Count;v.Add(a);v.Add(b);v.Add(c);
        uv.Add(UV(a,n));uv.Add(UV(b,n));uv.Add(UV(c,n));
        tris.Add(k);tris.Add(k+1);tris.Add(k+2);
    }
    Vector2 UV(Vector3 p,Vector3 n)
    {
        float x=Mathf.Abs(n.x),y=Mathf.Abs(n.y),z=Mathf.Abs(n.z);
        if(y>=x&&y>=z)return new Vector2(p.x,p.z);
        return x>=z?new Vector2(p.z,p.y):new Vector2(p.x,p.y);
    }
    void Cleanup()
    {
        if(mesh==null)return;
        var f=GetComponent<MeshFilter>();if(f!=null&&f.sharedMesh==mesh)f.sharedMesh=null;
        if(Application.isPlaying)Destroy(mesh);else DestroyImmediate(mesh);mesh=null;
    }
}
 