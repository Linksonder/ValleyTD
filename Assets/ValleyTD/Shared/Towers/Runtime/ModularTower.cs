using System;
using UnityEngine;
using ValleyTD.ProjectileLab;
#if UNITY_EDITOR
using UnityEditor;
#endif

[DisallowMultipleComponent]
public sealed class ModularTower : MonoBehaviour
{
    [SerializeField, Tooltip("Optional shared tower definition. When assigned, its gameplay stats override the weapon component values. Leave empty to use local fallback values.")]
    private ValleyTD.Towers.TowerFormAsset definition;
    public ValleyTD.Towers.TowerFormAsset Definition=>definition;
    public ValleyTD.Match.TowerFormDefinition Stats=>definition!=null?definition.Stats:null;

    [SerializeField] private TowerModule foundationPrefab;
    [SerializeField] private TowerModule wallsPrefab;
    [SerializeField] private TowerModule topPrefab;
    [SerializeField] private GameObject doorPrefab;
    [SerializeField] private GameObject stairsPrefab;
    [SerializeField] private GameObject occupantPrefab;
    [SerializeField] private Vector3 occupantOffset;
    [SerializeField] private Vector3 occupantRotation;
    [Tooltip("Drag a projectile prefab exported from Projectile Lab here.")]
    [SerializeField] private ProjectileLauncher projectilePrefab;
    [Tooltip("Optional preset used directly by the tower and Projectile Lab. Takes priority over the launcher's preset.")]
    [SerializeField] private ProjectilePreset projectilePreset;
    [Tooltip("Optional shot origin. Otherwise use the weapon muzzle or occupant socket.")]
    [SerializeField] private Transform projectileMuzzle;

    [SerializeField, HideInInspector] private Transform generatedRoot;
    [SerializeField, HideInInspector] private Transform occupantSocket;
    [SerializeField, HideInInspector] private GameObject occupantInstance;

    public Transform OccupantSocket => occupantSocket;
    public GameObject OccupantInstance => occupantInstance;
    public ProjectilePreset ProjectilePreset => projectilePreset != null ? projectilePreset : projectilePrefab != null ? projectilePrefab.preset : null;
    public Transform ProjectileMuzzle
    {
        get
        {
            if (projectileMuzzle != null) return projectileMuzzle;
            if (TryGetComponent<TowerWeaponView>(out var weapon) && weapon.Muzzle != null) return weapon.Muzzle;
            return occupantSocket;
        }
    }

    private void Awake()
    {
        TowerBuffReceiver.Ensure(gameObject);
        if (generatedRoot == null)
            Rebuild();
    }

    public void Rebuild()
    {
        if (foundationPrefab == null || foundationPrefab.NextSocket == null ||
            wallsPrefab == null || wallsPrefab.NextSocket == null ||
            topPrefab == null || topPrefab.OccupantSocket == null ||
            (doorPrefab != null && wallsPrefab.DoorSocket == null))
        {
            Debug.LogWarning("Assign foundation, walls and top prefabs with their attachment sockets.", this);
            return;
        }

#if UNITY_EDITOR
        if (EditorUtility.IsPersistent(this))
            return;
#endif

        var nextRoot = new GameObject("Tower Parts");
        nextRoot.SetActive(false);
        nextRoot.transform.SetParent(transform, false);
        Transform nextOccupantSocket;
        GameObject nextOccupant;
        try
        {
            TowerModule foundation = Create(foundationPrefab.gameObject, nextRoot.transform).GetComponent<TowerModule>();
            TowerModule walls = Create(wallsPrefab.gameObject, foundation.NextSocket).GetComponent<TowerModule>();
            TowerModule top = Create(topPrefab.gameObject, walls.NextSocket).GetComponent<TowerModule>();
            Create(doorPrefab, walls.DoorSocket);
            Create(stairsPrefab, foundation.transform);
            nextOccupantSocket = top.OccupantSocket;
            nextOccupant = CreateOccupant(occupantPrefab, nextOccupantSocket);
        }
        catch
        {
            Remove(nextRoot);
            throw;
        }

#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            nextRoot.SetActive(true);
            Undo.RegisterCreatedObjectUndo(nextRoot, "Rebuild Tower");
            Undo.RecordObject(this, "Rebuild Tower");
            if (generatedRoot != null)
                Undo.DestroyObjectImmediate(generatedRoot.gameObject);
        }
        else
#endif
        if (generatedRoot != null)
            Remove(generatedRoot.gameObject);

        generatedRoot = nextRoot.transform;
        occupantSocket = nextOccupantSocket;
        occupantInstance = nextOccupant;
        nextRoot.SetActive(true);
#if UNITY_EDITOR
        if (!Application.isPlaying)
            PrefabUtility.RecordPrefabInstancePropertyModifications(this);
#endif
    }

    public void SetOccupant(GameObject prefab)
    {
        if (!Application.isPlaying)
            throw new InvalidOperationException("Use the Occupant Prefab field and Rebuild Tower in the editor.");
        if (occupantSocket == null)
            throw new InvalidOperationException("Build the tower before assigning an occupant.");

        GameObject next = CreateOccupant(prefab, occupantSocket);
        if (occupantInstance != null)
            Remove(occupantInstance);
        occupantPrefab = prefab;
        occupantInstance = next;
    }

    private GameObject CreateOccupant(GameObject prefab, Transform socket)
    {
        GameObject instance = Create(prefab, socket);
        if (instance != null)
        {
            instance.transform.localPosition = occupantOffset;
            instance.transform.localRotation = Quaternion.Euler(occupantRotation);
        }
        return instance;
    }

    private static GameObject Create(GameObject prefab, Transform parent)
    {
        if (prefab == null)
            return null;
        GameObject instance;
#if UNITY_EDITOR
        if (!Application.isPlaying && PrefabUtility.IsPartOfPrefabAsset(prefab))
            instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        else
#endif
            instance = Instantiate(prefab, parent, false);
        instance.name = prefab.name;
        instance.transform.localPosition = Vector3.zero;
        instance.transform.localRotation = Quaternion.identity;
        return instance;
    }

    private static void Remove(GameObject instance)
    {
        instance.SetActive(false);
        if (Application.isPlaying)
            Destroy(instance);
        else
            DestroyImmediate(instance);
    }
}
