using UnityEditor;
using UnityEngine;
using System.Reflection;

/// <summary>Use the Game view's available pixels rather than enlarging a low-resolution preview.</summary>
[InitializeOnLoad]
public static class SharpGameView
{
    private const string Applied="ValleyTD.SharpPreview.v4";
    static SharpGameView(){EditorApplication.delayCall+=ApplyOnce;}
    private static void ApplyOnce()
    {
        if(SessionState.GetBool(Applied,false))return;
        SessionState.SetBool(Applied,true);Apply();
    }
    [MenuItem("Tools/Tower Defense/View/Use Sharp Game View")]
    public static void Apply()
    {
        var type=typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");if(type==null)return;
        foreach(var window in Resources.FindObjectsOfTypeAll(type))
        {
            var data=new SerializedObject(window);
            var lowResolution=data.FindProperty("m_LowResolutionForAspectRatios");
            if(lowResolution!=null&&lowResolution.isArray)
                for(int i=0;i<lowResolution.arraySize;i++)lowResolution.GetArrayElementAtIndex(i).boolValue=false;
            var textureFilter=data.FindProperty("m_TextureFilterMode");
            if(textureFilter!=null)textureFilter.intValue=(int)FilterMode.Bilinear;
            data.ApplyModifiedPropertiesWithoutUndo();
            // Let the editor account for monitor DPI and recenter the resized render surface.
            var flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
            type.GetMethod("UpdateZoomAreaAndParent",flags)?.Invoke(window,null);
            type.GetMethod("SnapZoom",flags)?.Invoke(window,new object[]{1f});
            ((EditorWindow)window).Repaint();
        }
    }
}
