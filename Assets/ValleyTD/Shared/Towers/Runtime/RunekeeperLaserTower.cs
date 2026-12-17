using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(ModularTower))]
public sealed class RunekeeperLaserTower : MonoBehaviour
{
    [SerializeField, Min(1)] private int damage=2;
    [SerializeField, Min(.01f)] private float tickInterval=.25f;
    [SerializeField, Min(0)] private int range = 2;
    [SerializeField, Min(0), Tooltip("Number of inner hex rings excluded from targeting.")] private int minimumRange;
    private ModularTower tower;
    private ValleyTD.Match.TowerFormDefinition Definition=>(tower!=null?tower:GetComponent<ModularTower>()).Stats;
    public int MaximumRange=>Definition?.range??range;
    public int MinimumRange=>Mathf.Clamp(Definition?.minimumRange??minimumRange,0,MaximumRange);
    private EnemyHealth target;
    private TowerLaserBeam beam;
    private FloatingCrystal floating;
    private float nextTick;
    private TowerBuffReceiver buffs;
    public float EffectiveTickInterval=>Mathf.Max(.01f,Definition?.interval??tickInterval)/(1+(buffs!=null?buffs.AttackSpeedBonus:0));
    public int EffectiveDamage=>Mathf.RoundToInt((Definition?.damage??damage)*(1+(buffs!=null?buffs.DamageBonus:0)));
    private void Awake(){tower=GetComponent<ModularTower>();floating=GetComponent<FloatingCrystal>();buffs=TowerBuffReceiver.Ensure(gameObject);}
    private bool InRange(EnemyHealth enemy)
    {
        if(enemy==null||!enemy.IsAlive)return false;
        return TowerRange.Contains(transform,enemy.transform.position,MaximumRange,MinimumRange);
    }
    private void Update()
    {
        if(GetComponent<TowerBuffReceiver>()?.IsStunned==true){nextTick=Time.time;beam?.Hide();return;}
        if(!InRange(target))
        {
            target=null;float nearest=float.PositiveInfinity;
            foreach(var enemy in EnemyHealth.ActiveEnemies)if(InRange(enemy))
            {
                var offset=enemy.transform.position-transform.position;offset.y=0;
                if(offset.sqrMagnitude<=nearest){nearest=offset.sqrMagnitude;target=enemy;}
            }
        }
        if(target==null){nextTick=Time.time;beam?.Hide();return;}
        while(Time.time>=nextTick&&target.IsAlive){target.TakeDamage(EffectiveDamage,transform);nextTick+=EffectiveTickInterval;}
        if(!target.IsAlive){beam?.Hide();return;}
        if(beam==null)beam=new TowerLaserBeam(transform,TowerLaserBeam.StarterWidth,
            intensity:TowerLaserBeam.StarterIntensity,spread:TowerLaserBeam.StarterSpread);
        Vector3 from=floating!=null&&floating.Crystal!=null?floating.Crystal.position:transform.position+Vector3.up*1.1842f;
        beam.Show(from,target.AimPosition,Time.deltaTime);
    }
    private void OnEnable()=>nextTick=Time.time;
    private void OnDisable()=>beam?.Hide();
    private void OnDestroy()=>beam?.Dispose();
}
