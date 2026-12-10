using UnityEditor;
using UnityEngine;

// Fireflies: slow random drift (noise) and a breathing glow (alpha/size pulses over lifetime).
public static class Fireflies
{
    const string TexPath = "Assets/Sprites/Effects/Firefly.png";
    const string MatPath = "Assets/Materials/Firefly.mat";

    // Edit mode: texture import settings + additive particle material
    public static string CreateAssets()
    {
        AssetDatabase.ImportAsset(TexPath, ImportAssetOptions.ForceSynchronousImport);
        var imp = (TextureImporter)AssetImporter.GetAtPath(TexPath);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = 64;
        imp.filterMode = FilterMode.Point;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.alphaIsTransparency = true;
        imp.mipmapEnabled = false;
        imp.SaveAndReimport();

        if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            AssetDatabase.CreateAsset(mat, MatPath);
        }
        mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath));
        mat.SetColor("_BaseColor", Color.white);
        mat.SetFloat("_Surface", 1f);   // transparent
        mat.SetFloat("_Blend", 2f);     // additive
        mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
        mat.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
        mat.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
        mat.SetFloat("_ZWrite", 0f);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();
        return $"texture {imp.spritePixelsPerUnit}ppu point, material {mat.shader.name}";
    }

    // Spawns clusters around the camera (offsets in world units). Works in Play Mode.
    public static string Spawn()
    {
        var old = GameObject.Find("Fireflies");
        if (old != null) Object.DestroyImmediate(old);
        var root = new GameObject("Fireflies");
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        var c = Camera.main.transform.position;
        Vector2[] offsets = { new(3.3f, 4.2f), new(10f, 1f), new(-4.2f, 1.5f), new(2f, -1.6f), new(6.5f, -1.2f) };
        int i = 0;
        foreach (var o in offsets)
        {
            var go = new GameObject($"FireflyCluster_{i++}");
            go.transform.SetParent(root.transform);
            go.transform.position = new Vector3(c.x + o.x, c.y + o.y, 0f);
            Setup(go.AddComponent<ParticleSystem>(), mat);
        }
        return $"{offsets.Length} clusters around {c}";
    }

    static void Setup(ParticleSystem ps, Material mat)
    {
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true;
        main.prewarm = true;
        main.duration = 5f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 7f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.38f, 0.55f);
        main.maxParticles = 16;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        // HDR colour so the glow survives the night darkening and feeds bloom
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(10f, 9.5f, 0.2f), new Color(7f, 10f, 0.3f));

        var em = ps.emission;
        em.rateOverTime = 2.2f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(5f, 3.2f, 0f);

        // Random wandering
        var noise = ps.noise;
        noise.enabled = true;
        noise.separateAxes = true;
        noise.strengthX = 0.45f; noise.strengthY = 0.35f; noise.strengthZ = 0f;
        noise.frequency = 0.35f;
        noise.scrollSpeed = 0.15f;
        noise.damping = true;

        // Breathing: fade in, two soft pulses, fade out
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.2f, 0.35f),
                          new GradientAlphaKey(1f, 0.55f), new GradientAlphaKey(0.25f, 0.75f), new GradientAlphaKey(0.9f, 0.88f),
                          new GradientAlphaKey(0f, 1f) });
        col.color = g;

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.5f), new Keyframe(0.15f, 1f), new Keyframe(0.35f, 0.7f),
            new Keyframe(0.55f, 1f), new Keyframe(0.75f, 0.7f), new Keyframe(0.88f, 1f), new Keyframe(1f, 0.4f)));

        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.sortingOrder = 100;   // above Y-sorted map objects

        ps.Play();
    }

    // Persistent setup: halo asset + materials, and a "Fireflies" object with FireflySpawner in the scene
    public static string Install(int count = 2)
    {
        CreateAssets();
        const string haloTex = "Assets/Sprites/Effects/FireflyHalo.png";
        AssetDatabase.ImportAsset(haloTex, ImportAssetOptions.ForceSynchronousImport);
        var imp = (TextureImporter)AssetImporter.GetAtPath(haloTex);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = 64;
        imp.filterMode = FilterMode.Point;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.alphaIsTransparency = true;
        imp.mipmapEnabled = false;
        imp.SaveAndReimport();

        var coreMat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        coreMat.SetColor("_BaseColor", new Color(9f, 9f, 0.8f, 1f));   // HDR: survives the night filter, feeds bloom
        const string haloMatPath = "Assets/Materials/FireflyHalo.mat";
        var haloMat = AssetDatabase.LoadAssetAtPath<Material>(haloMatPath);
        if (haloMat == null) { haloMat = new Material(coreMat); AssetDatabase.CreateAsset(haloMat, haloMatPath); }
        haloMat.CopyPropertiesFromMaterial(coreMat);
        haloMat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(haloTex));
        haloMat.SetColor("_BaseColor", new Color(1.7f, 2.1f, 0.35f, 1f));
        EditorUtility.SetDirty(coreMat); EditorUtility.SetDirty(haloMat);
        AssetDatabase.SaveAssets();

        var old = GameObject.Find("Fireflies");
        if (old != null) Object.DestroyImmediate(old);
        var root = new GameObject("Fireflies");
        var spawner = root.AddComponent<FireflySpawner>();
        spawner.ground = GameObject.Find("Grid/Ground").GetComponent<UnityEngine.Tilemaps.Tilemap>();
        spawner.count = count;
        spawner.coreSprite = AssetDatabase.LoadAssetAtPath<Sprite>(TexPath);
        spawner.haloSprite = AssetDatabase.LoadAssetAtPath<Sprite>(haloTex);
        spawner.coreMaterial = coreMat;
        spawner.haloMaterial = haloMat;
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(root.scene);
        return $"Fireflies installed: {count} roaming, ground {spawner.ground.name}";
    }
}
