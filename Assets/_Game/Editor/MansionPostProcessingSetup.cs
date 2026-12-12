using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class MansionPostProcessingSetup
{
    private const string Folder = "Assets/_Game/Settings/PostProcessing";
    [MenuItem("Tools/Mansion/Setup Post Processing")]
    public static void Setup()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("Exit Play Mode before setup."); return; }
        var scene = SceneManager.GetActiveScene();
        if (scene.path != "Assets/_Game/Scenes/GameScene.unity") { Debug.LogWarning("Open GameScene before setup."); return; }
        Directory.CreateDirectory(Folder); AssetDatabase.Refresh();
        var normal = CreateQuality("MansionVolumeProfile", 1);
        var low = CreateQuality("MansionLowProfile", 0);
        var medium = CreateQuality("MansionMediumProfile", 1);
        var high = CreateQuality("MansionHighProfile", 2);
        var light = CreateRole("MansionLightLocalProfile", true);
        var dark = CreateRole("MansionDarkLocalProfile", false);
        var neutral = CreateRole("MansionNeutralLocalProfile", null);
        var global = Find(scene, "Global Volume");
        if (global == null) { global = new GameObject("Global Volume"); Undo.RegisterCreatedObjectUndo(global, "Create Global Volume"); }
        var globalVolume = global.GetComponent<Volume>();
        if (globalVolume == null) { globalVolume = Undo.AddComponent<Volume>(global); globalVolume.isGlobal = true; }
        if (globalVolume.sharedProfile == null) { Undo.RecordObject(globalVolume, "Assign profile"); globalVolume.sharedProfile = normal; }
        // Previous versions placed the role controller directly on the global volume.
        var previousController = global.GetComponent<PostProcessingController>();
        var previousRole = global.GetComponent<MansionRolePostProcessing>();
        if (previousController != null && previousController.enabled) { Undo.RecordObject(previousController, "Disable old role controller"); previousController.enabled = false; }
        if (previousRole != null && previousRole.enabled) { Undo.RecordObject(previousRole, "Disable old role selector"); previousRole.enabled = false; }
        var roleObject = Find(scene, "Mansion Local Role Volume");
        bool newRole = roleObject == null;
        if (newRole) { roleObject = new GameObject("Mansion Local Role Volume"); Undo.RegisterCreatedObjectUndo(roleObject, "Create role volume"); }
        var roleVolume = roleObject.GetComponent<Volume>();
        if (roleVolume == null) { roleVolume = Undo.AddComponent<Volume>(roleObject); roleVolume.isGlobal = true; roleVolume.priority = globalVolume.priority + 100; roleVolume.weight = 0; roleVolume.sharedProfile = neutral; }
        var controller = roleObject.GetComponent<PostProcessingController>();
        bool newController = controller == null;
        if (newController) { controller = Undo.AddComponent<PostProcessingController>(roleObject); controller.Initialize(roleVolume, neutral, light, dark); EditorUtility.SetDirty(controller); }
        var names = new[] { "Entrance Hall", "Library", "Mirror Room", "Separation", "Eclipse Chamber" };
        var centers = new[] { new Vector3(0, 3, 6), new Vector3(0, 3, 18), new Vector3(0, 3, 30), new Vector3(0, 2, 45), new Vector3(0, 3, 61) };
        var sizes = new[] { new Vector3(11, 6, 10), new Vector3(11, 6, 10), new Vector3(11, 6, 10), new Vector3(9, 5, 16), new Vector3(14, 7, 12) };
        var colors = new[] { new Color(.97f,.98f,1f), new Color(1f,.98f,.95f), new Color(.98f,.96f,1f), new Color(.96f,.97f,1f), new Color(1f,.97f,1f) };
        var rooms = new Volume[names.Length];
        for (int i = 0; i < names.Length; i++)
        {
            var profile = CreateRoom("MansionRoom" + i, colors[i]);
            string objectName = "Mansion Volume - " + names[i];
            var go = Find(scene, objectName);
            if (go == null)
            {
                go = new GameObject(objectName); Undo.RegisterCreatedObjectUndo(go, "Create room volume");
                go.transform.position = centers[i];
                var box = Undo.AddComponent<BoxCollider>(go); box.isTrigger = true; box.size = sizes[i];
                var volume = Undo.AddComponent<Volume>(go); volume.isGlobal = false; volume.priority = globalVolume.priority + 10; volume.blendDistance = 3; volume.weight = .65f; volume.sharedProfile = profile;
            }
            rooms[i] = go.GetComponent<Volume>();
            if (rooms[i] == null) Debug.LogWarning(objectName + " exists without a Volume; left unchanged.", go);
        }
        var selector = roleObject.GetComponent<MansionRolePostProcessing>();
        if (selector == null) { selector = Undo.AddComponent<MansionRolePostProcessing>(roleObject); selector.Configure(globalVolume, low, medium, high, rooms); EditorUtility.SetDirty(selector); }
        AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) Debug.LogWarning("Could not save GameScene; save it manually.");
        else Debug.Log("Mansion post-processing setup complete. Existing profiles and room settings were preserved.");
    }
    private static GameObject Find(Scene scene, string name)
    {
        foreach (var root in scene.GetRootGameObjects()) foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t.gameObject;
        return null;
    }
    private static VolumeProfile NewProfile(string name, out bool created)
    {
        string path = Folder + "/" + name + ".asset";
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        created = profile == null;
        if (created) { profile = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(profile, path); }
        return profile;
    }
    private static void Save(VolumeProfile profile)
    { foreach (var c in profile.components) AssetDatabase.AddObjectToAsset(c, profile); EditorUtility.SetDirty(profile); }
    private static VolumeProfile CreateQuality(string name, int level)
    {
        var p = NewProfile(name, out bool created); if (!created) return p;
        var tone = p.Add<Tonemapping>(true); tone.mode.Override(TonemappingMode.ACES);
        var bloom = p.Add<Bloom>(true); bloom.threshold.Override(1.6f); bloom.intensity.Override(level == 0 ? 0f : level == 1 ? .07f : .1f); bloom.scatter.Override(.45f); bloom.clamp.Override(3f);
        var c = p.Add<ColorAdjustments>(true); c.postExposure.Override(0); c.contrast.Override(4); c.saturation.Override(-4);
        var split = p.Add<SplitToning>(true); split.shadows.Override(new Color(.47f,.48f,.51f)); split.highlights.Override(new Color(.52f,.50f,.47f));
        var white = p.Add<WhiteBalance>(true); white.temperature.Override(-2);
        var v = p.Add<Vignette>(true); v.intensity.Override(.08f); v.smoothness.Override(.5f);
        p.Add<FilmGrain>(false).active = false; p.Add<DepthOfField>(false).active = false; p.Add<ChromaticAberration>(false).active = false; p.Add<MotionBlur>(false).active = false; p.Add<ScreenSpaceLensFlare>(false).active = false;
        Save(p); return p;
    }
    private static VolumeProfile CreateRole(string name, bool? light)
    {
        var p = NewProfile(name, out bool created); if (!created) return p;
        var c = p.Add<ColorAdjustments>(false); c.colorFilter.value = Color.white; c.saturation.value = -4f;
        var b = p.Add<Bloom>(false); b.intensity.value = .08f;
        var white = p.Add<WhiteBalance>(false); white.temperature.Override(light == null ? 0f : light.Value ? 4f : -4f);
        Save(p); return p;
    }
    private static VolumeProfile CreateRoom(string name, Color tint)
    {
        var p = NewProfile(name, out bool created); if (!created) return p;
        var c = p.Add<ColorAdjustments>(false); c.colorFilter.Override(tint);
        Save(p); return p;
    }
}
