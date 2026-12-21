using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Adds a Main Menu button next to Try Again on the death screen. Safe to rerun with SampleScene open and saved.
public static class DeathMenuButtonBuilder
{
    public static string Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != "SampleScene" || scene.isDirty) return "STOP: open SampleScene and save it first";
        var screen = Object.FindFirstObjectByType<DeathScreen>(FindObjectsInactive.Include);
        var so = new SerializedObject(screen);
        var retry = (RectTransform)so.FindProperty("retryButton").objectReferenceValue;
        var panel = retry.parent;
        var old = panel.Find("MainMenuButton");
        if (old) Object.DestroyImmediate(old.gameObject);

        float half = retry.sizeDelta.x * 0.5f + 30f;
        retry.anchoredPosition = new Vector2(-half, retry.anchoredPosition.y);
        var menu = (RectTransform)Object.Instantiate(retry.gameObject, panel).transform;
        menu.name = "MainMenuButton";
        menu.anchoredPosition = new Vector2(half, retry.anchoredPosition.y);
        menu.GetComponentInChildren<TMP_Text>().text = "Main Menu";

        var button = menu.GetComponent<Button>();
        for (int i = button.onClick.GetPersistentEventCount() - 1; i >= 0; i--) UnityEventTools.RemovePersistentListener(button.onClick, i);
        UnityEventTools.AddPersistentListener(button.onClick, (UnityAction)screen.GoToMenu);

        so.FindProperty("menuButton").objectReferenceValue = menu;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene);
        return "built, button width " + retry.sizeDelta.x + ", saved " + saved;
    }
}
