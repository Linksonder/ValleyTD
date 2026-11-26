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
        damage=Mathf.RoundToInt(damage*SunspireBeaconTower.DamageMultiplierFor(this,source));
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

