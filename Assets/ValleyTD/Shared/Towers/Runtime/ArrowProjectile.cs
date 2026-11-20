using UnityEngine;
using UnityEngine.Rendering;

public sealed class ArrowProjectile : MonoBehaviour
{
    private EnemyHealth target;
    private int damage;
    private float speed;
    private float lifetime;
    private LineRenderer line;
    private Material material;
    private Transform owner;

    public static void Launch(Vector3 origin, EnemyHealth target, int damage, float speed, Transform owner)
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
        projectile.line = arrow.AddComponent<LineRenderer>();
        projectile.line.useWorldSpace = true;
        projectile.line.positionCount = 5;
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
        if (target == null || !target.IsAlive || lifetime > 10f)
        {
            Destroy(gameObject);
            return;
        }
        Vector3 destination = target.AimPosition;
        Vector3 direction = destination - transform.position;
        float travel = speed * Time.deltaTime;
        if (direction.sqrMagnitude <= travel * travel)
        {
            target.TakeDamage(damage, owner);
            Destroy(gameObject);
            return;
        }
        transform.position = Vector3.MoveTowards(transform.position, destination, travel);
        Draw(direction);
    }

    private void Draw(Vector3 direction)
    {
        Vector3 forward = direction.normalized;
        Vector3 side = Vector3.Cross(forward, Vector3.up).normalized * 0.07f;
        Vector3 tip = transform.position;
        line.SetPosition(0, tip - forward * 0.3f);
        line.SetPosition(1, tip);
        line.SetPosition(2, tip - forward * 0.1f + side);
        line.SetPosition(3, tip);
        line.SetPosition(4, tip - forward * 0.1f - side);
    }

    private void OnDestroy()
    {
        if (material != null) Destroy(material);
    }
}

