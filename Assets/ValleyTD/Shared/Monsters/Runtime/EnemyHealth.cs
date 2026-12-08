using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class EnemyHealth : MonoBehaviour
{
    private static readonly HashSet<EnemyHealth> activeEnemies = new HashSet<EnemyHealth>();
    public static event System.Action<int> Killed;
    public static event System.Action<EnemyHealth> ReachedGoal;
    public static event System.Action<Transform, int, bool> TowerHit;
    [SerializeField, Min(0)] private int goldReward = 1;
    public static IEnumerable<EnemyHealth> ActiveEnemies => activeEnemies;
    [SerializeField, Min(1)] private int maxHealth = 50;
    public int CurrentHealth { get; private set; }
    public bool IsAlive => CurrentHealth > 0 && isActiveAndEnabled;
    private readonly List<int> runes=new List<int>();
    private LineRenderer runeMark;private Material runeMaterial;private float runePop=1;
    public int RuneCount=>runes.Count;
    public void ApplyRune(int damage,int maximum)
    {
        if(!IsAlive||runes.Count>=maximum)return;runes.Add(Mathf.Max(0,damage));runePop=0;
        if(runeMark==null)
        {
            var go=new GameObject("Enemy Runes",typeof(LineRenderer));go.layer=gameObject.layer;go.transform.SetParent(transform,false);
            runeMark=go.GetComponent<LineRenderer>();runeMaterial=new Material(Resources.Load<Material>("GameplayUnlit")){color=new Color(.1f,1.1f,1.4f)};
            runeMark.sharedMaterial=runeMaterial;runeMark.useWorldSpace=false;runeMark.loop=false;runeMark.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;runeMark.receiveShadows=false;
        }
    }
    void LateUpdate()
    {
        if(runeMark==null)return;runeMark.gameObject.SetActive(runes.Count>0);if(runes.Count==0)return;
        runePop+=Time.deltaTime;float pop=Mathf.Sin(Mathf.Clamp01(runePop/.4f)*Mathf.PI);
        var camera=Camera.main;runeMark.transform.position=AimPosition+Vector3.up*.3f;if(camera!=null)runeMark.transform.rotation=camera.transform.rotation;
        runeMark.transform.localScale=Vector3.one*(1+pop*.65f);runeMark.startWidth=runeMark.endWidth=.027f+pop*.025f;
        int count=Mathf.Min(runes.Count,6);runeMark.positionCount=count*5;
        for(int i=0;i<count;i++)for(int p=0;p<5;p++){float a=p*Mathf.PI*.5f;runeMark.SetPosition(i*5+p,new Vector3((i-(count-1)*.5f)*.15f+Mathf.Sin(a)*.065f,Mathf.Cos(a)*.09f,0));}
    }
    void OnDestroy(){if(runeMaterial!=null)Destroy(runeMaterial);}
    public Vector3 AimPosition => transform.position + Vector3.up * 0.45f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRegistry() { activeEnemies.Clear(); Killed = null; ReachedGoal = null; TowerHit = null; }
    private void Awake() => CurrentHealth = maxHealth;
    private void OnEnable() => activeEnemies.Add(this);
    private void OnDisable() => activeEnemies.Remove(this);

    public void TakeDamage(int damage) => TakeDamage(damage, null);

    public void TakeDamage(int damage, Transform source)
    {
        if (!IsAlive || damage <= 0) return;
        int runeDamage=0;var tower=source!=null?source.GetComponentInParent<ModularTower>():null;
        bool magic=tower!=null&&(tower.Stats?.trait??TowerPresentation.Trait(TowerIdentity.Read(tower)))==2;
        if(!magic&&source!=null&&runes.Count>0){runeDamage=runes[0];runes.RemoveAt(0);}
        damage=Mathf.RoundToInt(damage*SunspireBeaconTower.DamageMultiplierFor(this,source));
        ApplyHealthDamage(damage,source);
        if(IsAlive&&runeDamage>0)ApplyHealthDamage(runeDamage,source);
    }
    private void ApplyHealthDamage(int damage,Transform source)
    {
        if(!IsAlive||damage<=0)return;
        int applied = Mathf.Min(CurrentHealth, damage);
        CurrentHealth = Mathf.Max(0, CurrentHealth - damage);
        if (source != null) TowerHit?.Invoke(source, applied, CurrentHealth == 0);
        if (CurrentHealth != 0) return;
        Killed?.Invoke(goldReward);
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    public void ReachGoal()
    {
        if (!IsAlive) return;
        CurrentHealth = 0;
        ReachedGoal?.Invoke(this);
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    private void OnGUI()
    {
        Camera camera = Camera.main;
        if (!IsAlive || camera == null || CurrentHealth == maxHealth) return;
        Vector3 screen = camera.WorldToScreenPoint(AimPosition + Vector3.up * 0.55f);
        if (screen.z <= 0f) return;
        Color previous = GUI.color;
        var rect = new Rect(screen.x - 18f, Screen.height - screen.y, 36f, 4f);
        GUI.color = new Color(0.12f, 0.12f, 0.12f);
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        rect.width *= (float)CurrentHealth / maxHealth;
        GUI.color = new Color(0.3f, 0.9f, 0.25f);
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }
}

