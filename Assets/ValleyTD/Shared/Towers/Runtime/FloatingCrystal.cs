using UnityEngine;

/// <summary>Cosmetic motion only; remains enabled on spectator tower proxies.</summary>
[DisallowMultipleComponent]
public sealed class FloatingCrystal : MonoBehaviour
{
    [SerializeField] private Transform crystal;
    [SerializeField, Min(0)] private float bobHeight=.09f;
    [SerializeField, Min(.1f)] private float bobPeriod=3.5f;
    [SerializeField] private float degreesPerSecond=30f;
    private Vector3 home,bobAxis,spinAxis;
    private Quaternion homeRotation;
    private bool captured;
    public Transform Crystal=>crystal;
    private void Awake()=>Capture();
    private void OnEnable(){Capture();Sample(Time.unscaledTime);}
    private void Capture()
    {
        if(crystal==null||!crystal.gameObject.activeInHierarchy)
        {
            if(captured&&crystal!=null){crystal.localPosition=home;crystal.localRotation=homeRotation;}
            var parts=GetComponentsInChildren<Transform>(true);
            crystal=System.Array.Find(parts,p=>p.gameObject.activeInHierarchy&&p.name=="FloatingCrystal");
            captured=false;
        }
        if(captured||crystal==null||crystal.parent==null)return;
        home=crystal.localPosition;homeRotation=crystal.localRotation;
        bobAxis=crystal.parent.InverseTransformVector(transform.up);spinAxis=crystal.parent.InverseTransformDirection(transform.up);
        captured=true;
    }
    public void Sample(float seconds)
    {
        Capture();if(!captured)return;
        crystal.localPosition=home+bobAxis*(Mathf.Sin(seconds*Mathf.PI*2/Mathf.Max(.1f,bobPeriod))*bobHeight);
        crystal.localRotation=Quaternion.AngleAxis(seconds*degreesPerSecond,spinAxis)*homeRotation;
    }
    private void Update()=>Sample(Time.unscaledTime);
    private void OnDisable(){if(captured&&crystal!=null){crystal.localPosition=home;crystal.localRotation=homeRotation;}}
}
