using UnityEngine;
using UnityEngine.Serialization;

/// <summary>Art alignment controls for the overview; does not move or distort the hex grid.</summary>
[ExecuteAlways]
[RequireComponent(typeof(Camera))]
public sealed class RingOverviewCameraPose : MonoBehaviour
{
    [FormerlySerializedAs("pitch")]
    [Range(30,85)] public float tilt=50;
    [Range(-180,180)] public float yaw=-12;
    [Range(-15,15)] public float roll=-2;
    [Range(.6f,1.6f)] public float scale=1;

    public Vector4 Signature=>new Vector4(tilt,yaw,roll,scale);
    public void Apply(Camera camera,bool topDown,float radius)
    {
        var rotation=topDown?Quaternion.Euler(90,0,0):Quaternion.Euler(tilt,yaw,roll);
        Vector3 focus=Vector3.up;camera.transform.SetPositionAndRotation(focus-rotation*Vector3.forward*100,rotation);camera.orthographic=true;
        // Frame the whole tilted/rolled circle, including raised terrain, at any aspect ratio.
        Quaternion inverse=Quaternion.Inverse(rotation);float halfX=0,halfY=0;
        for(int i=0;i<48;i++)foreach(float height in new[]{0f,4f})
        {
            float angle=i*Mathf.PI*2/48;Vector3 local=inverse*(new Vector3(Mathf.Cos(angle)*(radius+1),height,Mathf.Sin(angle)*(radius+1))-focus);
            halfX=Mathf.Max(halfX,Mathf.Abs(local.x));halfY=Mathf.Max(halfY,Mathf.Abs(local.y));
        }
        camera.orthographicSize=Mathf.Max(halfY+2,(halfX+2)/Mathf.Max(.5f,camera.aspect))*(topDown?1:scale);
    }
    private void OnEnable(){if(!Application.isPlaying)Apply(GetComponent<Camera>(),false,V2RingOverview.OuterRadius);}
    private void OnValidate(){if(!Application.isPlaying)Apply(GetComponent<Camera>(),false,V2RingOverview.OuterRadius);}
}
