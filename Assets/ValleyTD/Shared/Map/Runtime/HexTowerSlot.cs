using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

[DisallowMultipleComponent]
public sealed class HexTowerSlot : MonoBehaviour
{
    [SerializeField] private ModularTower towerPrefab;

    private void OnTransformChildrenChanged()
    {
        if (!Application.isPlaying) return;
        var tile = GetComponentInParent<HexTile>();
        if (tile != null) tile.RefreshOccupancy();
    }

    public bool CanBuild
    {
        get
        {
            HexTile tile = GetComponentInParent<HexTile>();
            return isActiveAndEnabled && Tower == null && tile != null && !tile.IsRiver && tile.SurfaceHeight > 1.01f;
        }
    }

    public ModularTower BuildTower(ModularTower prefab)
    {
        if (!Application.isPlaying || !CanBuild || prefab == null) return null;
        ModularTower instance = Instantiate(prefab, transform, false);
        instance.transform.localPosition = Vector3.zero;
        instance.transform.localRotation = Quaternion.identity;
        HexTile tile = GetComponentInParent<HexTile>();
        foreach (HexDecorations decorations in tile.GetComponentsInChildren<HexDecorations>(true))
            decorations.ApplyTowerOccupancy(true);
        return instance;
    }

    /// <summary>Swap a test tower immediately without the shop's build restrictions.</summary>
    public void ReplaceTowerRuntime(ModularTower prefab)
    {
        if (!Application.isPlaying) return;
        ModularTower previous = Tower;
        if (previous != null)
        {
            previous.transform.SetParent(null, false);
            previous.gameObject.SetActive(false);
            Destroy(previous.gameObject);
        }
        if (prefab != null)
        {
            ModularTower instance = Instantiate(prefab, transform, false);
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
        }
        HexTile tile = GetComponentInParent<HexTile>();
        if (tile != null) tile.RefreshOccupancy();
    }
    public ModularTower Tower
    {
        get
        {
            foreach (Transform child in transform)
                if (child.TryGetComponent(out ModularTower tower))
                    return tower;
            return null;
        }
    }

#if UNITY_EDITOR
    /// <summary>Replace the displayed tower in Edit Mode as one undoable action.</summary>
    public void ReplaceTower(ModularTower prefab)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorUtility.IsPersistent(this) ||
            (prefab != null && !PrefabUtility.IsPartOfPrefabAsset(prefab))) return;

        const string action = "Change Test Lane Tower";
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(action);
        if (Tower != null) Undo.DestroyObjectImmediate(Tower.gameObject);
        if (prefab != null)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab.gameObject, transform);
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = prefab.transform.localScale;
            Undo.RegisterCreatedObjectUndo(instance, action);
        }
        RefreshTrees();
        Undo.CollapseUndoOperations(group);
    }

    public void PlaceTower()
    {
        if (Tower != null || towerPrefab == null || EditorUtility.IsPersistent(this) ||
            !PrefabUtility.IsPartOfPrefabAsset(towerPrefab))
            return;

        const string action = "Place Tower In Hex Slot";
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(action);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(towerPrefab.gameObject, transform);
        instance.transform.localPosition = Vector3.zero;
        instance.transform.localRotation = Quaternion.identity;
        instance.transform.localScale = towerPrefab.transform.localScale;
        Undo.RegisterCreatedObjectUndo(instance, action);
        RefreshTrees();
        Undo.FlushUndoRecordObjects();
        Undo.CollapseUndoOperations(group);
    }

    public void RemoveTower()
    {
        ModularTower tower = Tower;
        if (tower == null || EditorUtility.IsPersistent(this))
            return;
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Remove Tower From Hex Slot");
        Undo.DestroyObjectImmediate(tower.gameObject);
        RefreshTrees();
        Undo.FlushUndoRecordObjects();
        Undo.CollapseUndoOperations(group);
    }

    private void RefreshTrees()
    {
        HexTile tile = GetComponentInParent<HexTile>();
        if (tile == null)
            return;
        foreach (HexDecorations decorations in tile.GetComponentsInChildren<HexDecorations>(true))
            decorations.ApplyTowerOccupancy(Tower != null, recordUndo: true);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Tower != null ? new Color(1f, .7f, .2f) : new Color(.4f, 1f, .5f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(Vector3.up * .015f, new Vector3(.95f, .03f, .95f));
    }
#endif
}

