using UnityEngine;
using UnityEngine.UI;

// Shows the worn gear on a picture of the warrior. The animations keep using the pack's frames;
// after they have run, the frame is replaced by the same one from Outfit.
[DefaultExecutionOrder(100)]
public class WarriorOutfit : MonoBehaviour
{
    [SerializeField] private bool startsRun;      // the player and the main menu begin with the starting gear

    private SpriteRenderer spriteRenderer;
    private Image image;

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        image = GetComponent<Image>();
        if (startsRun) Gear.StartRun();
    }

    void LateUpdate()
    {
        if (spriteRenderer != null)
        {
            Sprite ours = Outfit.Dress(spriteRenderer.sprite);
            if (ours != spriteRenderer.sprite) spriteRenderer.sprite = ours;
        }
        if (image != null)
        {
            Sprite ours = Outfit.Dress(image.sprite);
            if (ours != image.sprite) image.sprite = ours;
        }
    }
}
