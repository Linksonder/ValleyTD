using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Freely sized pool using river water and an independent local shoreline.</summary>
[ExecuteAlways,DisallowMultipleComponent,RequireComponent(typeof(MeshFilter),typeof(MeshRenderer))]
[AddComponentMenu("Valley TD/Scenery/Water Surface")]
public sealed class WaterSurface : MonoBehaviour
{
    [Min(.1f)] public float width=2.5f;
    [Min(.1f)] public float length=2;
    [Range(0,1),Tooltip("Zero is nearly rectangular; one is elliptical.")] public float roundness=.45f;
    [Range(0,1)] public float flowSpeed=.2f;
    public Material riverMaterial;
    private Mesh mesh,originalMesh;
    private Material material,originalMaterial;
    private Texture2D shore;
    private MaterialPropertyBlock properties;
    private Matrix4x4 previousMatrix;
    private bool dirty;
    private void OnEnable(){dirty=true;}
    private void OnValidate(){width=Mathf.Max(.1f,width);length=Mathf.Max(.1f,length);dirty=true;}
    private void Update()
    {
        if(dirty){dirty=false;Build();}
        if(material!=null&&previousMatrix!=transform.worldToLocalMatrix)ApplyProperties();
    }
    private void Build()
    {
        Clear();if(riverMaterial==null)return;
        var filter=GetComponent<MeshFilter>();var renderer=GetComponent<MeshRenderer>();originalMesh=filter.sharedMesh;originalMaterial=renderer.sharedMaterial;
        material=new Material(riverMaterial){name="Local river water pool",hideFlags=HideFlags.DontSave};material.SetFloat("_Speed",flowSpeed);renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
        const int segments=40;var outline=new Vector2[segments];var vertices=new Vector3[segments+1];var uv=new Vector2[segments+1];var triangles=new int[segments*3];uv[0]=Vector2.one*.5f;
        float power=2/Mathf.Lerp(12,2,roundness);
        for(int i=0;i<segments;i++)
        {
            float angle=i*Mathf.PI*2/segments,c=Mathf.Cos(angle),s=Mathf.Sin(angle);
            var point=new Vector2(Mathf.Sign(c)*Mathf.Pow(Mathf.Abs(c),power)*width*.5f,Mathf.Sign(s)*Mathf.Pow(Mathf.Abs(s),power)*length*.5f);outline[i]=point;
            vertices[i+1]=new Vector3(point.x,0,point.y);uv[i+1]=new Vector2(point.x/width+.5f,point.y/length+.5f);
            triangles[i*3]=0;triangles[i*3+1]=(i+1)%segments+1;triangles[i*3+2]=i+1;
        }
        mesh=new Mesh{name="Adjustable water pool",hideFlags=HideFlags.DontSave};mesh.vertices=vertices;mesh.uv=uv;mesh.triangles=triangles;mesh.RecalculateNormals();mesh.RecalculateBounds();filter.sharedMesh=mesh;
        const int resolution=64;float range=Mathf.Max(width,length);var pixels=new Color[resolution*resolution];
        for(int y=0;y<resolution;y++)for(int x=0;x<resolution;x++)
        {
            var point=new Vector2(((x+.5f)/resolution-.5f)*width,((y+.5f)/resolution-.5f)*length);float nearest=float.MaxValue;
            for(int i=0;i<segments;i++)
            {
                var a=outline[i];var edge=outline[(i+1)%segments]-a;float t=Mathf.Clamp01(Vector2.Dot(point-a,edge)/Mathf.Max(.00001f,edge.sqrMagnitude));nearest=Mathf.Min(nearest,(point-a-edge*t).sqrMagnitude);
            }
            float distance=Mathf.Sqrt(nearest)/range;pixels[y*resolution+x]=new Color(distance,distance,distance,1);
        }
        shore=new Texture2D(resolution,resolution,TextureFormat.RGBA32,false,true){name="Pool shoreline mask",hideFlags=HideFlags.DontSave,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};shore.SetPixels(pixels);shore.Apply();
        properties=new MaterialPropertyBlock();renderer.GetPropertyBlock(properties);properties.SetTexture("_ShoreMask",shore);properties.SetVector("_ShoreBounds",new Vector4(-width*.5f,-length*.5f,1/width,1/length));properties.SetFloat("_ShoreDistanceRange",range);properties.SetFloat("_ShoreLocal",1);ApplyProperties();
    }
    private void ApplyProperties(){previousMatrix=transform.worldToLocalMatrix;properties.SetMatrix("_ShoreWorldToLocal",previousMatrix);GetComponent<MeshRenderer>().SetPropertyBlock(properties);}
    private static void Release(Object obj){if(obj==null)return;if(Application.isPlaying)Destroy(obj);else DestroyImmediate(obj);}
    private void Clear()
    {
        var filter=GetComponent<MeshFilter>();var renderer=GetComponent<MeshRenderer>();
        if(filter!=null&&filter.sharedMesh==mesh)filter.sharedMesh=originalMesh;
        if(renderer!=null&&renderer.sharedMaterial==material){renderer.sharedMaterial=originalMaterial;renderer.SetPropertyBlock(null);}
        Release(mesh);Release(material);Release(shore);mesh=null;material=null;shore=null;
    }
    private void OnDisable(){Clear();}
}
