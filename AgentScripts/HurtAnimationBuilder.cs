using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;

// Slices Warrior_Hurt.png like the other Warrior sheets and adds the Hurt state to the player's Animator. Safe to rerun.
public static class HurtAnimationBuilder
{
    const string Folder = "Assets/Sprites/Units/Blue Units/Warrior/";

    public static string Build()
    {
        string sheet = Folder + "Warrior_Hurt.png", clipPath = Folder + "Player_Hurt.anim";
        AssetDatabase.ImportAsset(sheet);
        var importer = (TextureImporter)AssetImporter.GetAtPath(sheet);
        EditorUtility.CopySerialized(AssetImporter.GetAtPath(Folder + "Warrior_Attack1.png"), importer);
        importer.spriteImportMode = SpriteImportMode.Multiple;

        var factory = new SpriteDataProviderFactories(); factory.Init();
        var data = factory.GetSpriteEditorDataProviderFromObject(importer); data.InitSpriteEditorDataProvider();
        data.SetSpriteRects(Enumerable.Range(0, 4).Select(i => new SpriteRect
        {
            name = "Warrior_Hurt_" + i, rect = new Rect(i * 192, 0, 192, 192),
            alignment = SpriteAlignment.Custom, pivot = new Vector2(0.5f, 0.3125f), spriteID = GUID.Generate()
        }).ToArray());
        data.Apply(); importer.SaveAndReimport();

        var sprites = AssetDatabase.LoadAllAssetsAtPath(sheet).OfType<Sprite>().OrderBy(s => s.rect.x).ToArray();
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
        if (clip == null) { clip = new AnimationClip(); AssetDatabase.CreateAsset(clip, clipPath); }
        clip.frameRate = 12;
        AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"),
            sprites.Select((s, i) => new ObjectReferenceKeyframe { time = i / 12f, value = s }).ToArray());
        EditorUtility.SetDirty(clip);

        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Folder + "Warrior_Idle_0.controller");
        if (controller.parameters.All(p => p.name != "Hurt")) controller.AddParameter("Hurt", AnimatorControllerParameterType.Trigger);
        var machine = controller.layers[0].stateMachine;
        if (machine.states.All(s => s.state.name != "Player_Hurt"))
        {
            var hurt = machine.AddState("Player_Hurt", new Vector3(510, 290));
            hurt.motion = clip;
            var enter = machine.AddAnyStateTransition(hurt);
            enter.AddCondition(AnimatorConditionMode.If, 0, "Hurt");
            enter.hasExitTime = false; enter.duration = 0; enter.canTransitionToSelf = true;
            var exit = hurt.AddTransition(machine.states.First(s => s.state.name == "Player_Idle").state);
            exit.hasExitTime = true; exit.exitTime = 1; exit.duration = 0;
        }
        AssetDatabase.SaveAssets();
        return sprites.Length + " frames, clip " + clip.length + "s, pivot " + sprites[0].pivot + ", ppu " + sprites[0].pixelsPerUnit + ", filter " + sprites[0].texture.filterMode + ", states " + machine.states.Length;
    }
}
