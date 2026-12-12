using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class MansionLightingFixer
{
    private const string ScenePath = "Assets/_Game/Scenes/GameScene.unity";
    private const string MaterialFolder = "Assets/_Game/Art/MansionGenerated/LightingFix";
    private static readonly Vector3[] Viewpoints = {
        new Vector3(0, 1.7f, 1.5f),
        new Vector3(0, 1.7f, 13.3f),
        new Vector3(0, 1.7f, 25.2f),
        new Vector3(-2.5f, 1.7f, 37.2f),
        new Vector3(2.5f, 1.7f, 37.2f),
        new Vector3(0, 1.7f, 56f)
    };
    private static readonly Vector3[] Targets = {
        new Vector3(0, 2f, 10f),
        new Vector3(0, 1.7f, 22f),
        new Vector3(0, 2f, 33f),
        new Vector3(-2.5f, 1.7f, 52f),
        new Vector3(2.5f, 1.7f, 52f),
        new Vector3(0, 2.5f, 62f)
    };

    [MenuItem("Tools/Mansion/Fix Lighting")]
    public static void FixLighting()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("MansionLightingFixer: Exit Play Mode before fixing GameScene.");
            return;
        }
        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            Debug.LogWarning("MansionLightingFixer: Open GameScene before running this tool.");
            return;
        }

        var roots = scene.GetRootGameObjects();
        var effects = roots.SelectMany(g => g.GetComponentsInChildren<Behaviour>(true)).Where(b => b != null && b.enabled).ToArray();
        var flares = effects.Where(b => b.GetType().Name.IndexOf("LensFlare", StringComparison.OrdinalIgnoreCase) >= 0).ToArray();
        var particles = roots.SelectMany(g => g.GetComponentsInChildren<ParticleSystemRenderer>(true))
            .Where(r => r.enabled && r.gameObject.activeInHierarchy).Cast<Renderer>().ToArray();
        var renderers = roots.SelectMany(g => g.GetComponentsInChildren<Renderer>(true))
            .Where(r => r.enabled && r.gameObject.activeInHierarchy).ToArray();
        var glow = renderers.Where(IsGlowRenderer).Except(particles).ToArray();
        var lights = roots.SelectMany(g => g.GetComponentsInChildren<Light>(true))
            .Where(l => l.enabled && l.gameObject.activeInHierarchy).ToArray();
        var haloLights = lights.Where(HasHalo).ToArray();
        var volumes = roots.SelectMany(g => g.GetComponentsInChildren<Volume>(true))
            .Where(v => v.enabled && v.gameObject.activeInHierarchy && v.sharedProfile != null).ToArray();
        var blooms = volumes.Select(v => v.sharedProfile).Distinct()
            .Select(profile => profile.TryGet<Bloom>(out var bloom) ? bloom : null)
            .Where(b => b != null && b.active && b.intensity.value > 0).ToArray();

        string output = Path.GetFullPath("Temp/MansionLightingDiagnostics");
        Directory.CreateDirectory(output);
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Fix Mansion Lighting");
        var changes = new List<string>();
        var report = new List<string>();
        try
        {
            var baseline = Capture(output, "00-before");
            report.Add($"Before white pixels: {baseline:P2}");

            float withoutBloom = Compare(output, "01-no-bloom", blooms.Cast<VolumeComponent>().ToArray(), baseline);
            var screenFlares = volumes.Select(v => v.sharedProfile).Distinct()
                .SelectMany(profile => profile.components)
                .Where(component => component != null && component.active &&
                    component.GetType().Name.IndexOf("ScreenSpaceLensFlare", StringComparison.OrdinalIgnoreCase) >= 0)
                .ToArray();
            float withoutScreenFlare = Compare(output, "02a-no-screen-flare", screenFlares, baseline);
            float withoutPostProcessing = Capture(output, "02b-no-post-processing", false);
            float withoutFlares = Compare(output, "02-no-flares", flares, baseline);
            float withoutGlow = CompareRenderers(output, "03-no-glow", glow, baseline);
            float withoutParticles = CompareRenderers(output, "04-no-particles", particles, baseline);
            float withoutHalo = CompareHalos(output, "05-no-halo", haloLights, baseline);
            float withoutEmission = CompareEmission(output, "06-no-emission", renderers, baseline);

            report.Add($"Isolation white pixels: bloom={withoutBloom:P2}, flare={withoutFlares:P2}, glow={withoutGlow:P2}, particle={withoutParticles:P2}, halo={withoutHalo:P2}, emission={withoutEmission:P2}");
            report.Add($"Screen-space flare disabled={withoutScreenFlare:P2}, all post-processing disabled={withoutPostProcessing:P2}.");
            report.Add($"Inventory: lights={lights.Length}, volumes={volumes.Length}, bloom={blooms.Length}, flares={flares.Length}, glow renderers={glow.Length}, particle renderers={particles.Length}, halos={haloLights.Length}");

            if (Improves(baseline, withoutFlares))
                foreach (var flare in flares) { Undo.RecordObject(flare, "Disable oversized flare"); flare.enabled = false; changes.Add("Disabled flare: " + PathOf(flare.transform)); }

            if (Improves(baseline, withoutGlow))
                DisableOffendingRenderers(output, glow, changes, "glow");
            if (Improves(baseline, withoutParticles))
                DisableOffendingRenderers(output, particles, changes, "particle");
            if (Improves(baseline, withoutHalo))
                foreach (var light in haloLights)
                {
                    Undo.RecordObject(light, "Disable halo");
                    var so = new SerializedObject(light);
                    var halo = so.FindProperty("m_DrawHalo");
                    if (halo != null) { halo.boolValue = false; so.ApplyModifiedProperties(); changes.Add("Disabled halo: " + PathOf(light.transform)); }
                }

            if (Improves(baseline, withoutEmission))
                ReduceOffendingEmission(output, renderers, changes);

            if (Improves(baseline, withoutScreenFlare))
                report.Add("Screen-space lens flare is a likely source. Disable the effect on a scene-specific Volume Profile after confirming diagnostic images.");
            if (Improves(baseline, withoutPostProcessing) && !Improves(baseline, withoutBloom) && !Improves(baseline, withoutScreenFlare))
                report.Add("Another post-processing effect is implicated. Review the no-post-processing captures.");
            if (Improves(baseline, withoutBloom))
                foreach (var volume in volumes)
                {
                    if (!volume.sharedProfile.TryGet<Bloom>(out var original) || !original.active) continue;
                    Undo.RecordObject(volume, "Use scene-specific bloom profile");
                    if (!AssetDatabase.IsValidFolder(MaterialFolder))
                        AssetDatabase.CreateFolder("Assets/_Game/Art/MansionGenerated", "LightingFix");
                    var profile = Object.Instantiate(volume.sharedProfile);
                    profile.name = volume.sharedProfile.name + " (Mansion Lighting Fix)";
                    foreach (var component in profile.components.ToArray())
                    {
                        int index = profile.components.IndexOf(component);
                        profile.components[index] = Object.Instantiate(component);
                    }
                    string profilePath = AssetDatabase.GenerateUniqueAssetPath(MaterialFolder + "/MansionBloomFix.asset");
                    AssetDatabase.CreateAsset(profile, profilePath);
                    foreach (var component in profile.components) AssetDatabase.AddObjectToAsset(component, profile);
                    volume.sharedProfile = profile;
                    if (profile.TryGet<Bloom>(out var bloom))
                    {
                        bloom.intensity.Override(Mathf.Min(bloom.intensity.value, .18f));
                        bloom.threshold.Override(Mathf.Max(bloom.threshold.value, 1.35f));
                        bloom.scatter.Override(Mathf.Min(bloom.scatter.value, .55f));
                        bloom.clamp.Override(Mathf.Min(bloom.clamp.value, 8f));
                        changes.Add("Controlled bloom on " + PathOf(volume.transform));
                    }
                }

            var after = Capture(output, "07-after");
            report.Add($"After white pixels: {after:P2}");
            report.AddRange(changes);
            if (changes.Count == 0)
                report.Add("No tested effect produced a clear reduction. No lighting components were changed.");
            else
                EditorSceneManager.MarkSceneDirty(scene);
            Undo.CollapseUndoOperations(group);
            Debug.Log("MansionLightingFixer\n" + string.Join("\n", report) + "\nDiagnostic images: " + output);
        }
        catch (Exception ex)
        {
            Undo.RevertAllDownToGroup(group);
            Debug.LogException(ex);
        }
    }

    private static bool Improves(float baseline, float after) => baseline - after > .01f && after < baseline * .7f;

    private static string PathOf(Transform t)
    {
        string path = t.name;
        while (t.parent != null) { t = t.parent; path = t.name + "/" + path; }
        return path;
    }

    private static bool IsGlowRenderer(Renderer renderer)
    {
        string name = (renderer.name + " " + PathOf(renderer.transform)).ToLowerInvariant();
        bool namedGlow = name.Contains("glow") || name.Contains("halo") || name.Contains("flare") || name.Contains("billboard");
        bool sprite = renderer is SpriteRenderer || renderer is BillboardRenderer;
        bool additive = renderer.sharedMaterials.Any(m => m != null &&
            (m.shader.name.ToLowerInvariant().Contains("additive") || m.name.ToLowerInvariant().Contains("additive")));
        return namedGlow || (sprite && additive);
    }

    private static bool HasHalo(Light light)
    {
        var halo = new SerializedObject(light).FindProperty("m_DrawHalo");
        return halo != null && halo.boolValue;
    }

    private static float Compare(string folder, string name, VolumeComponent[] effects, float baseline)
    {
        foreach (var effect in effects) effect.active = false;
        try { return Capture(folder, name); }
        finally { foreach (var effect in effects) effect.active = true; }
    }

    private static float Compare(string folder, string name, Behaviour[] effects, float baseline)
    {
        foreach (var effect in effects) effect.enabled = false;
        try { return Capture(folder, name); }
        finally { foreach (var effect in effects) if (effect != null) effect.enabled = true; }
    }

    private static float CompareRenderers(string folder, string name, Renderer[] renderers, float baseline)
    {
        foreach (var renderer in renderers) renderer.enabled = false;
        try { return Capture(folder, name); }
        finally { foreach (var renderer in renderers) if (renderer != null) renderer.enabled = true; }
    }

    private static float CompareHalos(string folder, string name, Light[] lights, float baseline)
    {
        foreach (var light in lights) SetHalo(light, false);
        try { return Capture(folder, name); }
        finally { foreach (var light in lights) if (light != null) SetHalo(light, true); }
    }

    private static void SetHalo(Light light, bool enabled)
    {
        var so = new SerializedObject(light);
        var property = so.FindProperty("m_DrawHalo");
        if (property == null) return;
        property.boolValue = enabled;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static float CompareEmission(string folder, string name, Renderer[] renderers, float baseline)
    {
        var materials = renderers.SelectMany(r => r.sharedMaterials).Where(m => m != null && m.IsKeywordEnabled("_EMISSION")).Distinct().ToArray();
        foreach (var material in materials) material.DisableKeyword("_EMISSION");
        try { return Capture(folder, name); }
        finally { foreach (var material in materials) if (material != null) material.EnableKeyword("_EMISSION"); }
    }

    private static void DisableOffendingRenderers(string folder, Renderer[] renderers, List<string> changes, string category)
    {
        foreach (var renderer in renderers)
        {
            float before = Capture(folder, null);
            renderer.enabled = false;
            float after;
            try { after = Capture(folder, null); }
            finally { renderer.enabled = true; }
            if (!Improves(before, after)) continue;
            Undo.RecordObject(renderer, "Disable excessive " + category);
            renderer.enabled = false;
            changes.Add("Disabled " + category + ": " + PathOf(renderer.transform));
        }
    }

    private static void ReduceOffendingEmission(string folder, Renderer[] renderers, List<string> changes)
    {
        if (!AssetDatabase.IsValidFolder(MaterialFolder))
            AssetDatabase.CreateFolder("Assets/_Game/Art/MansionGenerated", "LightingFix");
        var replacements = new Dictionary<Material, Material>();
        foreach (var renderer in renderers)
        {
            var source = renderer.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < source.Length; i++)
            {
                var old = source[i];
                if (old == null || !old.IsKeywordEnabled("_EMISSION") || !old.HasProperty("_EmissionColor")) continue;
                var emission = old.GetColor("_EmissionColor");
                float peak = Mathf.Max(emission.r, emission.g, emission.b);
                if (peak <= 2f) continue;
                if (!replacements.TryGetValue(old, out var copy))
                {
                    string assetPath = MaterialFolder + "/" + old.name + "_" + AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(old)) + ".mat";
                    copy = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
                    if (copy == null) { copy = new Material(old); AssetDatabase.CreateAsset(copy, assetPath); }
                    copy.SetColor("_EmissionColor", emission * (2f / peak));
                    EditorUtility.SetDirty(copy);
                    replacements.Add(old, copy);
                }
                source[i] = copy;
                changed = true;
            }
            if (!changed) continue;
            Undo.RecordObject(renderer, "Use reduced emission material");
            renderer.sharedMaterials = source;
            changes.Add("Reduced emission: " + PathOf(renderer.transform));
        }
    }

    private static float Capture(string directory, string prefix, bool postProcessing = true)
    {
        var go = new GameObject("Temporary Lighting Diagnostic Camera", typeof(Camera));
        go.hideFlags = HideFlags.HideAndDontSave;
        var camera = go.GetComponent<Camera>();
        camera.enabled = false;
        camera.fieldOfView = 68;
        camera.allowHDR = true;
        camera.farClipPlane = 100;
        camera.GetUniversalAdditionalCameraData().renderPostProcessing = postProcessing;
        var rt = new RenderTexture(640, 360, 24, RenderTextureFormat.ARGB32);
        var texture = new Texture2D(640, 360, TextureFormat.RGB24, false);
        var previous = RenderTexture.active;
        long clipped = 0;
        try
        {
            for (int i = 0; i < Viewpoints.Length; i++)
            {
                camera.transform.position = Viewpoints[i];
                camera.transform.LookAt(Targets[i]);
                RenderPipeline.SubmitRenderRequest(camera, new UniversalRenderPipeline.SingleCameraRequest { destination = rt });
                RenderTexture.active = rt;
                texture.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                texture.Apply();
                foreach (var pixel in texture.GetPixels32())
                    if (pixel.r > 248 && pixel.g > 248 && pixel.b > 248) clipped++;
                if (prefix != null) File.WriteAllBytes(Path.Combine(directory, prefix + "-" + i + ".png"), texture.EncodeToPNG());
            }
            return (float)clipped / (rt.width * rt.height * Viewpoints.Length);
        }
        finally
        {
            RenderTexture.active = previous;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(texture);
            Object.DestroyImmediate(go);
        }
    }
}