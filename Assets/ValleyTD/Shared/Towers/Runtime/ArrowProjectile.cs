using UnityEngine;
using UnityEngine.Rendering;
using ValleyTD.Match;
using System.Collections.Generic;
using ValleyTD.ProjectileLab;

public sealed class ArrowProjectile : MonoBehaviour
{
    private EnemyHealth target;
    private int damage;
    private float speed;
    private float lifetime;
    private LineRenderer line;
    private Material material;
    private Transform owner;
    private TowerAttack attack;
    private float splashRadius,splashFraction=1;
    private bool arcaneBurst;
    private ProjectilePreset fangBolt;
    private Vector3 fixedDestination;
    private readonly HashSet<EnemyHealth> pierced = new HashSet<EnemyHealth>();
    private readonly List<EnemyHealth> hits = new List<EnemyHealth>();

    public static void Launch(Vector3 origin, EnemyHealth target, int damage, float speed, Transform owner, TowerFormDefinition form = null)
    {
        var arrow = new GameObject("Arrow");
        // Parent to the tower so disabling/reloading the scene also cleans up arrows.
        arrow.transform.SetParent(owner, true);
        arrow.transform.position = origin;
        var projectile = arrow.AddComponent<ArrowProjectile>();
        projectile.target = target;
        projectile.owner = owner;
        projectile.damage = damage;
        projectile.speed = Mathf.Max(0.1f, speed);
        projectile.attack = form?.attack ?? TowerAttack.Arrow;
        projectile.splashRadius = form?.splashRadius ?? 1.15f;
        projectile.arcaneBurst=form?.kind==TowerKind.ArcaneBurst;
        projectile.splashFraction=projectile.arcaneBurst?form.splashDamageFraction:1;
        bool pierce = projectile.attack == TowerAttack.Pierce;
        projectile.fixedDestination = target.AimPosition;
        if (pierce)
        {
            // Measure reach on the board, independent of muzzle height and tilt.
            Vector3 axis = Vector3.ProjectOnPlane(target.transform.position - owner.position, Vector3.up).normalized;
            float reach = HexRange.WorldReach(owner.GetComponent<ArrowTower>()?.MaximumRange ?? form.range);
            projectile.fixedDestination = owner.position + axis * reach;
            projectile.fixedDestination.y = target.AimPosition.y;
        }
        var tower=owner.GetComponent<ModularTower>();
        var preset=tower!=null?tower.ProjectilePreset:null;
        if(preset!=null)
        {
            if (pierce && form.kind == TowerKind.FangBallista) projectile.fangBolt = preset;
            projectile.speed=Mathf.Max(.1f,preset.speed);
            Vector3 aim=projectile.fixedDestination;
            float groundHeight=target.transform.position.y+preset.groundHeight;
            if(preset.groundImpact)aim.y=groundHeight;
            if(projectile.attack!=TowerAttack.Arrow)projectile.fixedDestination=aim;
            bool fixedImpact = pierce || (projectile.attack == TowerAttack.Splash && !projectile.arcaneBurst);
            ProjectileLabShot.Launch(owner,preset,origin,aim,fixedImpact ? null : target.transform,
                endpointResolved:projectile.attack==TowerAttack.Pierce,groundHeight:groundHeight,
                flightDuration:Mathf.Max(.01f,Vector3.Distance(origin,aim)/projectile.speed));
            return;
        }
        projectile.line = arrow.AddComponent<LineRenderer>();
        projectile.line.useWorldSpace = true;
        projectile.line.positionCount = 5;
        if(projectile.attack==TowerAttack.Pierce)projectile.line.positionCount=49;
        projectile.line.startWidth = projectile.line.endWidth = 0.035f;
        projectile.line.shadowCastingMode = ShadowCastingMode.Off;
        projectile.line.receiveShadows = false;
        projectile.material = new Material(Resources.Load<Material>("GameplayUnlit"));
        projectile.material.color = new Color(0.85f, 0.65f, 0.28f);
        if (TowerIdentity.Read(owner.GetComponent<ModularTower>()) == ValleyTD.Match.TowerKind.Runekeeper) projectile.material.color = new Color(.12f,.8f,1f);
        projectile.line.sharedMaterial = projectile.material;
        projectile.Draw(target.AimPosition - origin);
    }

    private void Update()
    {
        lifetime += Time.deltaTime;
        if ((attack==TowerAttack.Arrow&&(target == null || !target.IsAlive)) || lifetime > 10f)
        {
            Destroy(gameObject);
            return;
        }
        Vector3 destination = (attack==TowerAttack.Arrow||arcaneBurst&&target!=null&&target.IsAlive) ? target.AimPosition : fixedDestination;
        Vector3 direction = destination - transform.position;
        float travel = speed * Time.deltaTime;
        if(attack==TowerAttack.Pierce)Sweep(transform.position,Vector3.MoveTowards(transform.position,destination,travel));
        if (direction.sqrMagnitude <= travel * travel)
        {
            if(EnemyHealth.ProjectileShielded(destination,gameObject.scene)){Destroy(gameObject);return;}
            if(attack==TowerAttack.Splash)Explode(destination);
            else if(attack==TowerAttack.Arrow)target.TakeDamage(damage, owner);
            Destroy(gameObject);
            return;
        }
        transform.position = Vector3.MoveTowards(transform.position, destination, travel);
        Draw(direction);
    }

    private void Draw(Vector3 direction)
    {
        if(line==null)return; // A configured preset owns the visual; this component resolves damage only.
        Vector3 forward = direction.normalized;
        Vector3 side = Vector3.Cross(forward, Vector3.up).normalized * 0.07f;
        Vector3 tip = transform.position;
        if(attack==TowerAttack.Pierce)
        {
            Vector3 right=side.normalized,up=Vector3.Cross(forward,right).normalized;
            for(int i=0;i<49;i++){float angle=i*Mathf.PI*2/48+lifetime*20;float radius=i%4<2?.14f:.18f;line.SetPosition(i,tip+(right*Mathf.Cos(angle)+up*Mathf.Sin(angle))*radius);}
            return;
        }
        line.SetPosition(0, tip - forward * 0.3f);
        line.SetPosition(1, tip);
        line.SetPosition(2, tip - forward * 0.1f + side);
        line.SetPosition(3, tip);
        line.SetPosition(4, tip - forward * 0.1f - side);
    }

    private void Explode(Vector3 position)
    {
        hits.Clear();
        foreach(var enemy in EnemyHealth.ActiveEnemies)
            if(enemy!=null&&enemy.IsAlive&&Vector3.ProjectOnPlane(enemy.AimPosition-position,Vector3.up).sqrMagnitude<=splashRadius*splashRadius)hits.Add(enemy);
        foreach(var enemy in hits)
        {
            Vector3 outward = Vector3.ProjectOnPlane(enemy.AimPosition - position, Vector3.up);
            float fraction = outward.magnitude / Mathf.Max(.01f, splashRadius);
            // A direct hit has no radial direction. Follow the incoming shot instead.
            if (outward.sqrMagnitude < .01f) outward = position - owner.position;
            enemy.ReactToImpact(outward, Mathf.Lerp(30f, 10f, fraction));
            enemy.TakeDamage(arcaneBurst&&enemy!=target?Mathf.RoundToInt(damage*splashFraction):damage,owner);
        }
    }

    private void Sweep(Vector3 from,Vector3 to)
    {
        from.y=to.y=0;Vector3 delta=to-from;float length=delta.sqrMagnitude;hits.Clear();
        foreach(var enemy in EnemyHealth.ActiveEnemies)
        {
            if(enemy==null||!enemy.IsAlive||pierced.Contains(enemy))continue;
            if(!TowerRange.Contains(owner,enemy.transform.position,owner.GetComponent<ArrowTower>()?.MaximumRange??4))continue;
            Vector3 point=enemy.transform.position;point.y=0;
            float t=length>0?Mathf.Clamp01(Vector3.Dot(point-from,delta)/length):0;
            if((point-from-delta*t).sqrMagnitude<=TowerStats.PierceHalfWidth*TowerStats.PierceHalfWidth)hits.Add(enemy);
        }
        foreach(var enemy in hits)
        {
            if(EnemyHealth.ProjectileShielded(enemy.transform.position,gameObject.scene)){Destroy(gameObject);return;}
            pierced.Add(enemy);
            if(fangBolt != null)
            {
                enemy.ReactToImpact(delta);
                ProjectileLabShot.CreateImpact(owner,fangBolt,enemy.AimPosition,delta.normalized);
            }
            enemy.TakeDamage(damage,owner);
        }
    }

    private void OnDestroy()
    {
        if (material != null) Destroy(material);
    }
}

