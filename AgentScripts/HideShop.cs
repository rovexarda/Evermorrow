using UnityEditor.SceneManagement;
using UnityEngine;

// The archer tower was the only thing in the dusk camp's shop. It is not sold any more, so the Shop button is switched off.
// The shop window, ShopMenu and TowerPlacer stay in the scene: switch DuskMenu/DuskPanel/Window/Content/ShopButton on to bring it back.
public static class HideShop
{
    public static string Go()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != "SampleScene" || scene.isDirty || Application.isPlaying) return "open SampleScene, saved, not playing";
        var button = GameObject.Find("Canvas").transform.Find("DuskMenu/DuskPanel/Window/Content/ShopButton").gameObject;
        button.SetActive(false);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return "shop button active: " + button.activeSelf;
    }
}
