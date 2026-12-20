using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;

// Slices Warrior_Dash.png like the other Warrior sheets and adds Player_Dash to Warrior_Idle_0.controller. Safe to rerun.
public static class DashAnimationBuilder
{
    const string Folder = "Assets/Sprites/Units/Blue Units/Warrior/";
    const int FrameCount = 8;
    const int FrameSize = 192;
    const float FrameRate = 16f;

    public static string Build()
    {
        string sheet = Folder + "Warrior_Dash.png";
        string clipPath = Folder + "Player_Dash.anim";

        AssetDatabase.ImportAsset(sheet, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(sheet);
        EditorUtility.CopySerialized(AssetImporter.GetAtPath(Folder + "Warrior_Attack1.png"), importer);
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.spritePixelsPerUnit = 64f;

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var data = factory.GetSpriteEditorDataProviderFromObject(importer);
        data.InitSpriteEditorDataProvider();

        var rects = Enumerable.Range(0, FrameCount).Select(i => new SpriteRect
        {
            name = "Warrior_Dash_" + i,
            rect = new Rect(i * FrameSize, 0, FrameSize, FrameSize),
            alignment = SpriteAlignment.Custom,
            pivot = new Vector2(0.5f, 0.3125f),
            spriteID = GUID.Generate()
        }).ToArray();

        data.SetSpriteRects(rects);
        var names = data.GetDataProvider<ISpriteNameFileIdDataProvider>();
        if (names != null)
        {
            names.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)).ToList());
        }
        data.Apply();
        importer.SaveAndReimport();

        var sprites = AssetDatabase.LoadAllAssetsAtPath(sheet).OfType<Sprite>().OrderBy(s => s.rect.x).ToArray();
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, clipPath);
        }

        clip.frameRate = FrameRate;
        var clipSettings = AnimationUtility.GetAnimationClipSettings(clip);
        clipSettings.loopTime = false;
        AnimationUtility.SetAnimationClipSettings(clip, clipSettings);

        AnimationUtility.SetObjectReferenceCurve(
            clip,
            EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"),
            sprites.Select((s, i) => new ObjectReferenceKeyframe { time = i / FrameRate, value = s }).ToArray()
        );
        EditorUtility.SetDirty(clip);

        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Folder + "Warrior_Idle_0.controller");
        if (controller.parameters.All(p => p.name != "Dash"))
            controller.AddParameter("Dash", AnimatorControllerParameterType.Trigger);

        var machine = controller.layers[0].stateMachine;
        if (machine.states.All(s => s.state.name != "Player_Dash"))
        {
            var dashState = machine.AddState("Player_Dash", new Vector3(510, 360));
            dashState.motion = clip;

            var enter = machine.AddAnyStateTransition(dashState);
            enter.AddCondition(AnimatorConditionMode.If, 0, "Dash");
            enter.hasExitTime = false;
            enter.duration = 0f;
            enter.canTransitionToSelf = false;

            var idleState = machine.states.First(s => s.state.name == "Player_Idle").state;
            var exit = dashState.AddTransition(idleState);
            exit.hasExitTime = true;
            exit.exitTime = 1f;
            exit.duration = 0f;
        }
        else
        {
            var dashState = machine.states.First(s => s.state.name == "Player_Dash").state;
            dashState.motion = clip;
        }

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();

        return $"{sprites.Length} frames, clip {clip.length:F3}s @ {FrameRate}fps, loop={clipSettings.loopTime}, pivot {sprites[0].pivot}, ppu {sprites[0].pixelsPerUnit}, filter {sprites[0].texture.filterMode}, states {machine.states.Length}";
    }
}
