using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Test: night look with a color-filter post-process volume (not saved to the scene).
public static class NightPreview
{
    const string Name = "NightPreviewVolume";

    public static string On(float exposure = -1.3f, float saturation = -35f)
    {
        Off();
        var cam = Camera.main;
        var data = cam.GetUniversalAdditionalCameraData();
        bool hadPost = data.renderPostProcessing;
        data.renderPostProcessing = true;

        var go = new GameObject(Name) { hideFlags = HideFlags.DontSave };
        var vol = go.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.priority = 100;
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        profile.hideFlags = HideFlags.DontSave;

        var ca = profile.Add<ColorAdjustments>(true);
        ca.colorFilter.Override(new Color(0.55f, 0.62f, 1f));   // moonlight blue
        ca.postExposure.Override(exposure);
        ca.saturation.Override(saturation);
        ca.contrast.Override(10f);

        var vig = profile.Add<Vignette>(true);
        vig.intensity.Override(0.35f);
        vig.smoothness.Override(0.5f);
        vig.color.Override(new Color(0.02f, 0.03f, 0.1f));

        var bloom = profile.Add<Bloom>(true);           // lets bright things (fireflies) glow
        bloom.threshold.Override(0.8f);
        bloom.intensity.Override(2.6f);
        bloom.scatter.Override(0.65f);

        vol.sharedProfile = profile;
        return $"night on (camera post-processing was {hadPost})";
    }

    public static string Off()
    {
        var go = GameObject.Find(Name);
        if (go != null) Object.DestroyImmediate(go);
        return "night off";
    }
}
