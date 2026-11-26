// Compatibility entry points for existing validation helpers. Normal multiplayer owns setup/build menus.
public static class PortalV2Setup
{
    public const string BoardScene=V2SceneSetup.Detail;
    public const string MenuScene=MatchSetup.MenuScene;
    public static void Open()=>MatchSetup.Open();
    public static void Generate()=>V2SceneSetup.Generate();
    public static void BuildPlayer()=>MatchSetup.BuildPlayer();
}
