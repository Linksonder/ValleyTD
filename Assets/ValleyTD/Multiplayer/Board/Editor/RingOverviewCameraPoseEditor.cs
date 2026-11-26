using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[CustomEditor(typeof(RingOverviewCameraPose))]
public sealed class RingOverviewCameraPoseEditor : Editor
{
    private const string PreviewRootName="V2 Ring Overview Edit Preview";

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        EditorGUILayout.Space();
        EditorGUILayout.HelpBox("Builds six Edit Mode preview territories from the authored V2 board. This uses the same source map for each territory, not live player match data.",MessageType.Info);
        using(new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
        {
            if(GUILayout.Button("Render Player Hex Maps"))
                RenderPreview((RingOverviewCameraPose)target);
            if(GUILayout.Button("Clear Player Hex Map Preview"))
                ClearPreview((RingOverviewCameraPose)target);
        }
    }

    private static void RenderPreview(RingOverviewCameraPose pose)
    {
        var sourceScene=EditorSceneManager.OpenPreviewScene(MultiplayerSceneSetup.Detail);
        try
        {
            var map=sourceScene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<HexMap>(true)).FirstOrDefault();
            if(map==null)throw new InvalidOperationException("No HexMap was found in "+MultiplayerSceneSetup.Detail+".");
            Camera camera=pose.GetComponent<Camera>();
            if(camera==null)throw new InvalidOperationException("The overview camera has no Camera component.");
            var root=FindPreviewRoot(pose.gameObject.scene);
            if(root==null)
            {
                root=new GameObject(PreviewRootName);
                SceneManager.MoveGameObjectToScene(root,pose.gameObject.scene);
                Undo.RegisterCreatedObjectUndo(root,"Create V2 ring overview preview");
            }
            root.hideFlags|=HideFlags.DontSaveInBuild;
            Undo.RegisterFullObjectHierarchyUndo(root,"Render V2 ring overview preview");
            var preview=root.GetComponent<V2RingOverview>();
            if(preview==null)preview=Undo.AddComponent<V2RingOverview>(root);
            Undo.RecordObject(camera.transform,"Frame V2 ring overview preview");
            Undo.RecordObject(camera,"Frame V2 ring overview preview");
            preview.RenderEditorPreview(map,camera);
            EditorSceneManager.MarkSceneDirty(pose.gameObject.scene);
            SceneView.RepaintAll();
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(sourceScene);
        }
    }

    private static void ClearPreview(RingOverviewCameraPose pose)
    {
        var root=FindPreviewRoot(pose.gameObject.scene);
        if(root!=null)Undo.DestroyObjectImmediate(root);
    }

    private static GameObject FindPreviewRoot(Scene scene)
    {
        return scene.GetRootGameObjects().FirstOrDefault(root=>root.name==PreviewRootName);
    }
}
