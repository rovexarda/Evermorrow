using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
// Writes the balance values of 2026-12-26: shorter stagger, more enemies, tougher enemies, longer fear, sword and step sounds. SampleScene open and saved.
public static class BuffEnemies
{
    public static string Go()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != "SampleScene" || scene.isDirty || Application.isPlaying) return "open SampleScene, saved, not playing";
        var player = new SerializedObject(Object.FindFirstObjectByType<PlayerController>());
        var stagger = player.FindProperty("hitStagger");
        float[] seconds = { 0.3f, 0.4f, 0.6f };
        for (int i = 0; i < 3; i++) stagger.GetArrayElementAtIndex(i).floatValue = seconds[i];
        player.ApplyModifiedPropertiesWithoutUndo();
        var spawner = new SerializedObject(Object.FindFirstObjectByType<EnemySpawner>());
        void Set(string field, int value) => spawner.FindProperty(field).intValue = value;
        Set("firstNightMin", 14); Set("firstNightMax", 18);
        Set("extraPerNightMin", 8); Set("extraPerNightMax", 12);
        Set("slowGrowthMin", 4); Set("slowGrowthMax", 7);
        Set("firstGnollCount", 5); Set("extraGnollsPerNight", 3);
        spawner.ApplyModifiedPropertiesWithoutUndo();
        var belt = new SerializedObject(Object.FindFirstObjectByType<PotionBelt>());
        belt.FindProperty("fearSeconds").floatValue = 6f;
        belt.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.Refresh();
        var audio = new SerializedObject(Object.FindFirstObjectByType<GameAudio>());
        foreach (var (field, file, count, volume) in new[] { ("hitBronze", "hit_bronze", 3, 0.6f), ("hitIron", "hit_iron", 3, 0.6f), ("hitKnight", "hit_knight", 3, 0.6f), ("hitGuard", "hit_guard", 3, 0.6f), ("step", "step", 4, 0.2f) })
        {
            var sound = audio.FindProperty(field);
            var clips = sound.FindPropertyRelative("clips");
            clips.arraySize = count;
            for (int i = 0; i < count; i++)
                clips.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Audio/SFX/{file}_{i + 1}.wav");
            sound.FindPropertyRelative("volume").floatValue = volume;
            sound.FindPropertyRelative("pitchChange").floatValue = 0.06f;
        }
        audio.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        // name, health, damage, speed
        foreach (var (name, health, damage, speed) in new[] { ("Skull", 60, 11, 1.95f), ("Gnoll", 72, 14, 1.75f), ("Minotaur", 330, 30, 1.5f) })
        {
            string file = "Assets/Prefabs/" + name + ".prefab";
            var enemy = PrefabUtility.LoadPrefabContents(file);
            var values = new SerializedObject(enemy.GetComponent<Skull>());
            values.FindProperty("health").intValue = health;
            values.FindProperty("attackDamage").intValue = damage;
            values.FindProperty("moveSpeed").floatValue = speed;
            values.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(enemy, file);
            PrefabUtility.UnloadPrefabContents(enemy);
        }

        const string path = "Assets/Prefabs/Minotaur.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        var data = new SerializedObject(root.GetComponent<Minotaur>());
        data.FindProperty("stunTime").floatValue = 1.8f;
        data.FindProperty("hitDelay").floatValue = 0.12f;
        data.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
        return "done";
    }
}
