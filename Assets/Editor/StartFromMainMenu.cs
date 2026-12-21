using UnityEditor;
using UnityEditor.SceneManagement;

// The Play button of the Editor starts the game in the main menu, whichever scene is open.
// Switch it off with Tools > Start From Main Menu to test the open scene directly.
[InitializeOnLoad]
public static class StartFromMainMenu
{
    private const string MenuPath = "Tools/Start From Main Menu";
    private const string ScenePath = "Assets/Scenes/MainMenu.unity";
    private const string OffKey = "Evermorrow.StartInOpenScene";

    static StartFromMainMenu() => EditorApplication.delayCall += Apply;   // assets are not ready yet

    [MenuItem(MenuPath)]
    static void Toggle()
    {
        EditorPrefs.SetBool(OffKey, !EditorPrefs.GetBool(OffKey, false));
        Apply();
    }

    static void Apply()
    {
        bool off = EditorPrefs.GetBool(OffKey, false);
        EditorSceneManager.playModeStartScene = off ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
        Menu.SetChecked(MenuPath, !off);
    }
}
