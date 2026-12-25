using UnityEngine;

// Hides the mouse pointer while the game is running. Every menu freezes the game, so it is back there.
public class CursorHider : MonoBehaviour
{
    void LateUpdate() => Cursor.visible = Time.timeScale == 0f;

    void OnDisable() => Cursor.visible = true;   // back to the main menu
}
