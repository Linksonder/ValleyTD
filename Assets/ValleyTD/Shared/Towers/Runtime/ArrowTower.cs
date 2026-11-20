using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(ModularTower))]
public sealed class ArrowTower : MonoBehaviour
{
    private const int RangeCircleSegments = 64;
    [SerializeField, Min(1)] private int damage = 20;
    [SerializeField, Min(0.1f)] private float range = 4f;
    [SerializeField, Min(0.1f)] private float shotsPerSecond = 1f;
    [SerializeField, Min(0.1f)] private float arrowSpeed = 10f;
    private static ArrowTower selectedForRange;
    private ModularTower tower;
    private EnemyHealth target;
    private float nextShot;
    private LineRenderer rangeCircle;
    private Material rangeMaterial;

    private void Awake() => tower = GetComponent<ModularTower>();

    public static void SetRangeSelected(ArrowTower selected)
    {
        if (selectedForRange == selected) return;
        if (selectedForRange != null) selectedForRange.ShowRange(false);
        selectedForRange = selected;
        if (selectedForRange != null) selectedForRange.ShowRange(true);
    }

    private void LateUpdate()
    {
        if (rangeCircle == null || !rangeCircle.enabled) return;
        Vector3 center = transform.position + Vector3.up * 0.06f;
        for (int i = 0; i < RangeCircleSegments; i++)
        {
            float angle = i * Mathf.PI * 2f / RangeCircleSegments;
            rangeCircle.SetPosition(i, center + new Vector3(Mathf.Cos(angle) * range, 0f, Mathf.Sin(angle) * range));
        }
    }

    private void ShowRange(bool visible)
    {
        if (visible && rangeCircle == null)
        {
            Material template = Resources.Load<Material>("GameplayUnlit");
            if (template == null)
            {
                Debug.LogWarning("The GameplayUnlit material is required to show tower range.", this);
                return;
            }

            var indicator = new GameObject("Tower Range Indicator");
            indicator.transform.SetParent(transform, false);
            rangeCircle = indicator.AddComponent<LineRenderer>();
            rangeCircle.useWorldSpace = true;
            rangeCircle.loop = true;
            rangeCircle.positionCount = RangeCircleSegments;
            rangeCircle.startWidth = rangeCircle.endWidth = 0.035f;
            rangeMaterial = new Material(template) { color = new Color(1f, 0.72f, 0.22f, 0.9f) };
            rangeCircle.sharedMaterial = rangeMaterial;
            rangeCircle.enabled = false;
        }

        if (rangeCircle != null) rangeCircle.enabled = visible;
    }

    private void OnDisable()
    {
        if (selectedForRange == this) SetRangeSelected(null);
    }

    private void OnDestroy()
    {
        if (rangeMaterial != null) Destroy(rangeMaterial);
    }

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
