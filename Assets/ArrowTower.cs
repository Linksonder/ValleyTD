using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(ModularTower))]
public sealed class ArrowTower : MonoBehaviour
{
    [SerializeField, Min(1)] private int damage = 20;
    [SerializeField, Min(0.1f)] private float range = 4f;
    [SerializeField, Min(0.1f)] private float shotsPerSecond = 1f;
    [SerializeField, Min(0.1f)] private float arrowSpeed = 10f;
    private ModularTower tower;
    private EnemyHealth target;
    private float nextShot;

    private void Awake() => tower = GetComponent<ModularTower>();
    private bool InRange(EnemyHealth enemy)
    {
        if (enemy == null || !enemy.IsAlive) return false;
        Vector3 offset = enemy.transform.position - transform.position;
        offset.y = 0f;
        return offset.sqrMagnitude <= range * range;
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
        if (target == null || Time.time < nextShot) return;
        Vector3 origin = tower.OccupantSocket != null ? tower.OccupantSocket.position : transform.position + Vector3.up;
        ArrowProjectile.Launch(origin + Vector3.up * 0.15f, target, damage, arrowSpeed, transform);
        nextShot = Time.time + 1f / Mathf.Max(0.1f, shotsPerSecond);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.75f, 0.2f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, range);
    }
}
