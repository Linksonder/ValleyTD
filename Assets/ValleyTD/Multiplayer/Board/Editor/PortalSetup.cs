// Compatibility entry points for existing validation helpers. Normal multiplayer owns setup/build menus.
public static class PortalV2Setup
{
    public const string BoardScene=MultiplayerSceneSetup.Detail;
    public const string MenuScene=MatchSetup.MenuScene;
    public static void Open()
    {
        if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(MenuScene);
    }
    public static void Generate()=>MultiplayerSceneSetup.Generate();
    public static void BuildPlayer()=>BuildHelpers.BuildPlayer();
}
