using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(ModularTower))]
public sealed class ArrowTower : MonoBehaviour
{
    [SerializeField, Min(1)] private int damage = 20;
    [SerializeField, Min(0)] private int range = 4;
    [SerializeField, Min(0.1f)] private float shotsPerSecond = 1f;
    [SerializeField, Min(0.1f)] private float arrowSpeed = 10f;
    private ModularTower tower;
    private TowerWeaponView weapon;
    private ValleyTD.Match.TowerFormDefinition scraplingAttack;
    [SerializeField, Min(0), Tooltip("Number of inner hex rings excluded from targeting.")] private int minimumRange;
    private ValleyTD.Match.TowerFormDefinition Definition=>(tower!=null?tower:GetComponent<ModularTower>()).Stats;
    public int MaximumRange=>Definition?.range??range;
    public int MinimumRange=>Mathf.Clamp(Definition?.minimumRange??minimumRange,0,MaximumRange);
    private EnemyHealth target;
    private float nextShot;
    private TowerBuffReceiver buffs;
    public float EffectiveShotsPerSecond=>(Definition!=null?1f/Mathf.Max(.01f,Definition.interval):shotsPerSecond)*(1+(buffs!=null?buffs.AttackSpeedBonus:0));
    public int EffectiveDamage=>Mathf.RoundToInt((Definition?.damage??damage)*(1+(buffs!=null?buffs.DamageBonus:0)));

    private void Awake()
    {
        tower=GetComponent<ModularTower>();weapon=GetComponent<TowerWeaponView>();buffs=TowerBuffReceiver.Ensure(gameObject);
        var kind=TowerIdentity.Read(tower);
        if(kind==ValleyTD.Match.TowerKind.ScraplingBoomcannon||kind==ValleyTD.Match.TowerKind.ScraplingSawspitter)
            scraplingAttack=new ValleyTD.Match.TowerProgressionSettings().Find(kind);
    }

    private bool InRange(EnemyHealth enemy)
    {
        if (enemy == null || !enemy.IsAlive) return false;
        return TowerRange.Contains(transform,enemy.transform.position,MaximumRange,MinimumRange);
    }

    private void Update()
    {
        if (!InRange(target))
        {
            target = null;
            float nearest = float.PositiveInfinity;
            foreach (EnemyHealth enemy in EnemyHealth.ActiveEnemies)
            {
                if (!InRange(enemy)) continue;
                float distance = (enemy.transform.position - transform.position).sqrMagnitude;
                if (distance >= nearest) continue;
                nearest = distance;
                target = enemy;
            }
        }
        if (weapon != null) weapon.Step(Time.deltaTime);
        if(target==null){nextShot=Time.time;return;}
        if (weapon != null)
        {
            weapon.Aim(target.transform.position);
        }
        if(Time.time<nextShot)return;
        if(weapon!=null&&weapon.UsesSmoothAim&&!weapon.IsAimed)return;
        Vector3 origin = weapon != null && weapon.Muzzle != null ? weapon.Muzzle.position :
            tower.OccupantSocket != null ? tower.OccupantSocket.position + Vector3.up * .15f : transform.position + Vector3.up * 1.15f;
        ArrowProjectile.Launch(origin, target, EffectiveDamage, arrowSpeed, transform, Definition??scraplingAttack);
        weapon?.PlayShot();
        float interval=1f/Mathf.Max(.1f,EffectiveShotsPerSecond);
        nextShot=nextShot>Time.time-interval?nextShot+interval:Time.time+interval;
    }


}
