using TMPro;
using UnityEngine;

// Pixel outline for a text: the children are dark copies placed around it.
// They follow the source, so only the source text has to be edited.
[ExecuteAlways]
public class TextOutline : MonoBehaviour
{
    [SerializeField] private TMP_Text source;

    private string shown;

    void LateUpdate()
    {
        if (source == null || source.text == shown) return;
        shown = source.text;
        foreach (TMP_Text copy in GetComponentsInChildren<TMP_Text>()) copy.text = shown;
    }
}
