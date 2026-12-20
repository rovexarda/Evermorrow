using System.IO; using System.Linq; using System.Text.RegularExpressions; using TMPro; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;

// Creates the GameAudio object, fills its clips and adds the sound credit to the settings window. Safe to run again.
public static class GameAudioBuilder
{
    public static string Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "in play mode";
        AssetDatabase.Refresh();
        foreach (var n in new[] { "day_loop", "night_loop" })
        {
            var imp = (AudioImporter)AssetImporter.GetAtPath($"Assets/Audio/Music/{n}.wav"); var st = imp.defaultSampleSettings;
            st.loadType = AudioClipLoadType.CompressedInMemory; st.compressionFormat = AudioCompressionFormat.Vorbis; st.quality = 0.6f;
            imp.defaultSampleSettings = st; imp.SaveAndReimport();
        }
        var go = GameObject.Find("GameAudio") ?? new GameObject("GameAudio");
        var audio = go.GetComponent<GameAudio>(); if (!audio) audio = go.AddComponent<GameAudio>();
        var so = new SerializedObject(audio); var log = "";
        foreach (Match m in Regex.Matches(File.ReadAllText("ArtSource/Audio/volumes.json"), "\"(\\w+)\": ([\\d.]+)"))
        {
            string file = m.Groups[1].Value, field = Regex.Replace(file, "_(\\w)", x => x.Groups[1].Value.ToUpper());
            var clips = Directory.GetFiles("Assets/Audio/SFX", file + "_?.wav").OrderBy(f => f).Select(f => AssetDatabase.LoadAssetAtPath<AudioClip>(f.Replace('\\', '/'))).ToArray();
            var p = so.FindProperty(field); if (p == null || clips.Length == 0 || clips.Any(c => !c)) throw new System.Exception("problem with " + field);
            var arr = p.FindPropertyRelative("clips"); arr.arraySize = clips.Length;
            for (int i = 0; i < clips.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = clips[i];
            p.FindPropertyRelative("volume").floatValue = float.Parse(m.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture);
            p.FindPropertyRelative("pitchChange").floatValue = file.EndsWith("_start") || file == "game_over" || file == "heal" || file == "button_click" ? 0f : 0.06f;
            log += field + ":" + clips.Length + " ";
        }
        so.FindProperty("cycle").objectReferenceValue = Object.FindFirstObjectByType<DayNightCycle>();
        so.FindProperty("dayMusic").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Music/day_loop.wav");
        so.FindProperty("nightMusic").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Music/night_loop.wav");
        so.FindProperty("musicVolume").floatValue = 0.33f; so.FindProperty("menuMusicVolume").floatValue = 0.17f;
        so.ApplyModifiedPropertiesWithoutUndo();

        var paper = GameObject.Find("Canvas").transform.Find("DuskMenu/DuskPanel/SettingsWindow/Paper");
        var old = paper.Find("CreditsText"); if (old) Object.DestroyImmediate(old.gameObject);
        var text = Object.Instantiate(paper.Find("Header").gameObject, paper).GetComponent<TMP_Text>(); text.name = "CreditsText";
        text.text = "Credits\nSheep sounds: Friendly Free Sounds (YouTube)"; text.fontSize = 48;
        text.rectTransform.anchoredPosition = new Vector2(0, -190); text.rectTransform.sizeDelta = new Vector2(840, 110);
        EditorSceneManager.MarkSceneDirty(go.scene);
        return log + "listeners=" + Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length + " saved=" + EditorSceneManager.SaveScene(go.scene);
    }
}
