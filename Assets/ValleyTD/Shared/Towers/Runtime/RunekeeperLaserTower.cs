using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(ModularTower))]
public sealed class RunekeeperLaserTower : MonoBehaviour
{
    [SerializeField, Min(1)] private int damage=2;
    [SerializeField, Min(.01f)] private float tickInterval=.25f;
    [SerializeField, Min(.1f)] private float range=4f;
    private EnemyHealth target;
    private TowerLaserBeam beam;
    private FloatingCrystal floating;
    private float nextTick;
    private void Awake(){floating=GetComponent<FloatingCrystal>();}
    private bool InRange(EnemyHealth enemy)
    {
        if(enemy==null||!enemy.IsAlive)return false;
        var offset=enemy.transform.position-transform.position;offset.y=0;return offset.sqrMagnitude<=range*range;
    }
    private void Update()
    {
        if(!InRange(target))
        {
            target=null;float nearest=range*range;
            foreach(var enemy in EnemyHealth.ActiveEnemies)if(InRange(enemy))
            {
                var offset=enemy.transform.position-transform.position;offset.y=0;
                if(offset.sqrMagnitude<=nearest){nearest=offset.sqrMagnitude;target=enemy;}
            }
        }
        if(target==null){nextTick=Time.time;beam?.Hide();return;}
        while(Time.time>=nextTick&&target.IsAlive){target.TakeDamage(damage,transform);nextTick+=tickInterval;}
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
