using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Place the origin at the crest. Local +Z points downstream.</summary>
[ExecuteAlways,DisallowMultipleComponent]
[AddComponentMenu("Valley TD/Scenery/Waterfall")]
public sealed class Waterfall : MonoBehaviour
{
    [Min(.2f)] public float width=2.5f;
    [Min(.3f)] public float dropHeight=4.5f;
    [Min(0)] public float flowSpeed=1f;
    [Min(.2f)] public float poolLength=2.2f;
    [Range(0,40)] public float splashRate=12;
    public Color waterColour=new Color(.06f,.45f,.61f,1);
    public Color foamColour=new Color(.84f,.96f,.94f,1);
    private GameObject generated;
    private Mesh sheet,pool;
    private Material water,foam;
    private bool dirty;
    private void OnEnable(){dirty=true;}
    private void OnValidate(){width=Mathf.Max(.2f,width);dropHeight=Mathf.Max(.3f,dropHeight);poolLength=Mathf.Max(.2f,poolLength);dirty=true;}
    private void Update()
    {
        if(dirty){dirty=false;Build();}
        float time=Time.unscaledTime;
#if UNITY_EDITOR
        if(!Application.isPlaying)time=(float)UnityEditor.EditorApplication.timeSinceStartup;
#endif
        if(water!=null)water.SetFloat("_FlowTime",time);if(foam!=null)foam.SetFloat("_FlowTime",time);
    }
    private void Build()
    {
        Clear();var shader=Resources.Load<Shader>("Waterfall");if(shader==null)return;
        // Generated children are never serialized into the reusable prefab.
        var copied=transform.Find("Generated waterfall");if(copied!=null)Release(copied.gameObject);
        generated=new GameObject("Generated waterfall"){hideFlags=HideFlags.DontSave,layer=gameObject.layer};generated.transform.SetParent(transform,false);
        water=new Material(shader){name="Flowing waterfall",hideFlags=HideFlags.DontSave};water.SetColor("_BaseColor",waterColour);water.SetColor("_FoamColor",foamColour);water.SetFloat("_Speed",flowSpeed);
        foam=new Material(water){name="Waterfall foam pool",hideFlags=HideFlags.DontSave};foam.SetFloat("_Foam",1);
        const int columns=4,rows=28;var vertices=new Vector3[(columns+1)*(rows+1)];var uv=new Vector2[vertices.Length];var triangles=new int[columns*rows*6];int index=0;
        for(int row=0;row<=rows;row++)for(int col=0;col<=columns;col++)
        {
            float u=col/(float)columns,v=row/(float)rows;
            float lip=.28f*(1-Mathf.Exp(-v*14));float toe=.55f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.8f,1,v));
            int n=row*(columns+1)+col;vertices[n]=new Vector3((u-.5f)*width*(1+.07f*v),-dropHeight*v,lip+toe);uv[n]=new Vector2(u,v);
            if(row==rows||col==columns)continue;
            triangles[index++]=n;triangles[index++]=n+columns+2;triangles[index++]=n+1;triangles[index++]=n;triangles[index++]=n+columns+1;triangles[index++]=n+columns+2;
        }
        sheet=new Mesh{name="Curved waterfall sheet",hideFlags=HideFlags.DontSave};sheet.vertices=vertices;sheet.uv=uv;sheet.triangles=triangles;sheet.RecalculateNormals();sheet.RecalculateBounds();MeshObject("Water sheet",sheet,water);
        const int segments=32;var points=new Vector3[segments+1];var tex=new Vector2[segments+1];var faces=new int[segments*3];
        points[0]=new Vector3(0,-dropHeight+.025f,.83f+poolLength*.25f);tex[0]=Vector2.one*.5f;
        for(int i=0;i<segments;i++)
        {
            float angle=i*Mathf.PI*2/segments;points[i+1]=points[0]+new Vector3(Mathf.Cos(angle)*width*.72f,0,Mathf.Sin(angle)*poolLength*.6f);tex[i+1]=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*.5f+Vector2.one*.5f;
            faces[i*3]=0;faces[i*3+1]=(i+1)%segments+1;faces[i*3+2]=i+1;
        }
        pool=new Mesh{name="Waterfall foam pool",hideFlags=HideFlags.DontSave};pool.vertices=points;pool.uv=tex;pool.triangles=faces;pool.RecalculateNormals();pool.RecalculateBounds();MeshObject("Foam pool",pool,foam);
        if(Application.isPlaying&&splashRate>0)CreateSplash();
    }
    private void MeshObject(string name,Mesh mesh,Material material)
    {
        var obj=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer)){hideFlags=HideFlags.DontSave,layer=gameObject.layer};obj.transform.SetParent(generated.transform,false);obj.GetComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=obj.GetComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
    }
    private void CreateSplash()
    {
        var obj=new GameObject("Low-poly splash",typeof(ParticleSystem)){hideFlags=HideFlags.DontSave,layer=gameObject.layer};obj.transform.SetParent(generated.transform,false);obj.transform.localPosition=new Vector3(0,-dropHeight+.12f,.83f);
        var system=obj.GetComponent<ParticleSystem>();system.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=system.main;main.loop=true;main.useUnscaledTime=true;main.simulationSpace=ParticleSystemSimulationSpace.Local;main.startLifetime=new ParticleSystem.MinMaxCurve(.3f,.65f);main.startSpeed=new ParticleSystem.MinMaxCurve(.5f,1.2f);main.startSize=new ParticleSystem.MinMaxCurve(.05f,.13f);main.startColor=foamColour;main.gravityModifier=.12f;main.maxParticles=40;
        var emission=system.emission;emission.rateOverTime=splashRate;
        var shape=system.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=55;shape.radius=width*.35f;shape.rotation=new Vector3(-90,0,0);
        var fade=system.colorOverLifetime;fade.enabled=true;var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(.7f,0),new GradientAlphaKey(0,1)});fade.color=gradient;
        var renderer=system.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=foam;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;system.Play();
    }
    private static void Release(Object obj){if(obj==null)return;if(Application.isPlaying)Destroy(obj);else DestroyImmediate(obj);}
    private void Clear(){if(generated!=null){generated.SetActive(false);Release(generated);}Release(sheet);Release(pool);Release(water);Release(foam);generated=null;}
    private void OnDisable(){Clear();}
    private void OnDrawGizmosSelected()
    {
        var previous=Gizmos.matrix;Gizmos.matrix=transform.localToWorldMatrix;Gizmos.color=Color.cyan;Gizmos.DrawLine(Vector3.zero,new Vector3(0,-dropHeight,.83f));Gizmos.DrawLine(Vector3.left*width*.5f,Vector3.right*width*.5f);Gizmos.matrix=previous;
    }
}
