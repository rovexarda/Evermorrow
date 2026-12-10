using UnityEngine;
using UnityEngine.Tilemaps;

// Creates a few fireflies that roam the ground tilemap.
public class FireflySpawner : MonoBehaviour
{
    public Tilemap ground;
    public int count = 2;
    public Sprite coreSprite;
    public Sprite haloSprite;
    public Material coreMaterial;
    public Material haloMaterial;
    public int sortingOrder = 100;

    void Start()
    {
        for (int i = 0; i < count; i++) Spawn(i);
    }

    void Spawn(int index)
    {
        var go = new GameObject($"Firefly_{index}");
        go.transform.SetParent(transform, false);

        var halo = CreateLayer(go.transform, "Halo", haloSprite, haloMaterial, sortingOrder);
        var core = CreateLayer(go.transform, "Core", coreSprite, coreMaterial, sortingOrder + 1);

        var fly = go.AddComponent<Firefly>();
        fly.ground = ground;
        fly.core = core;
        fly.halo = halo;
    }

    static SpriteRenderer CreateLayer(Transform parent, string name, Sprite sprite, Material mat, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var r = go.AddComponent<SpriteRenderer>();
        r.sprite = sprite;
        r.sharedMaterial = mat;
        r.sortingOrder = order;
        r.color = new Color(1f, 1f, 1f, 0f);
        return r;
    }
}
