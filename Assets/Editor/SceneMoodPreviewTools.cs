using System.Collections.Generic;
using System.IO;
using System.Linq;
using DistantLands.Cozy;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Preview only: no SaveAssets, SaveScene or asset creation. All art overrides live in memory.
public static class SceneMoodPreviewTools
{
    static Color C(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var c); return c; }
    [MenuItem("Tools/Scene Mood/Refine Unsaved Preview %#&n")]
    public static void Refine()
    {
        Shader.SetGlobalColor("CZY_ZenithColor", C("176B91"));
        Shader.SetGlobalColor("CZY_HorizonColor", C("81A6B6"));
        Shader.SetGlobalColor("CZY_CloudColor", C("8F9B9E"));
        Shader.SetGlobalColor("CZY_CloudHighlightColor", C("EFE5CD"));
        if (Camera.main)
        {
            Camera.main.allowHDR = true;
            var cameraData = Camera.main.GetComponent<UniversalAdditionalCameraData>();
            if (cameraData) { cameraData.renderPostProcessing = true; cameraData.volumeLayerMask = ~0; }
        }
        RenderSettings.ambientSkyColor = C("A5B8C7") * 0.95f;
        RenderSettings.ambientEquatorColor = C("A2AEA3") * 0.9f;
        RenderSettings.ambientGroundColor = C("7A8593") * 0.75f;
        foreach (var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (light.type == LightType.Directional && light.enabled)
            { light.color = C("FFF1D9"); light.intensity = 1.2f; light.shadowStrength = 0.65f; }
        foreach (var terrain in Terrain.activeTerrains)
        {
            if (!terrain.terrainData.name.Contains("MOOD PREVIEW")) continue;
            var details = terrain.terrainData.detailPrototypes;
            foreach (var d in details) { d.healthyColor = C("405B39"); d.dryColor = C("62754D"); }
            terrain.terrainData.detailPrototypes = details;
        }
        foreach (var m in Resources.FindObjectsOfTypeAll<Material>())
            if (m.name.Contains("MOOD PREVIEW"))
                foreach (var p in new[] { "_Color01", "_Color02" })
                    if (m.HasProperty(p)) m.SetColor(p, C(p == "_Color01" ? "536D47" : "405A3D"));
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = C("8FA8B5"); RenderSettings.fogStartDistance = 100; RenderSettings.fogEndDistance = 650;
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            if (r.name.ToLowerInvariant().Contains("fog") && r.GetComponentInParent<CozyWeather>())
            { Undo.RecordObject(r, "Preview atmosphere clarity"); r.enabled = false; }
        Shader.SetGlobalFloat("CZY_FogDepthMultiplier", 0);
        Shader.SetGlobalFloat("CZY_FogIntensity", 0);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        SceneView.RepaintAll(); EditorApplication.QueuePlayerLoopUpdate();
    }
    [MenuItem("Tools/Scene Mood/Apply Unsaved Reference Preview %#&m")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (GameObject.Find("LOOK PREVIEW - UNSAVED")) { Debug.Log("Preview already applied."); return; }
        var scene = EditorSceneManager.GetActiveScene();
        var roots = scene.GetRootGameObjects();
        var materials = new Dictionary<Material, Material>();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Reference scene mood preview - unsaved");
        foreach (var renderer in roots.SelectMany(r => r.GetComponentsInChildren<Renderer>(true)))
        {
            var mats = renderer.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
            {
                var original = mats[i];
                if (!original) continue;
                string tag = (original.name + " " + original.shader.name).ToLowerInvariant();
                bool foliage = new[] { "grass", "leav", "leaf", "foliage", "shrub", "vegetation", "fern", "plant" }.Any(tag.Contains);
                if (!foliage) continue;
                if (!materials.TryGetValue(original, out var clone))
                {
                    clone = new Material(original) { name = original.name + " [MOOD PREVIEW]", hideFlags = HideFlags.DontSave };
                    foreach (string prop in new[] { "_BaseColor", "_Color", "_TintColor" })
                        if (clone.HasProperty(prop))
                        {
                            var c = clone.GetColor(prop);
                            float a = c.a;
                            c *= new Color(0.68f, 0.73f, 0.66f, 1);
                            c.a = a; clone.SetColor(prop, c);
                        }
                    foreach (string prop in new[] { "_HealthyColor", "_DryColor" })
                        if (clone.HasProperty(prop)) clone.SetColor(prop, C(prop == "_HealthyColor" ? "7B8860" : "A7A079"));
                    materials.Add(original, clone);
                }
                mats[i] = clone; changed = true;
            }
            if (changed) { Undo.RecordObject(renderer, "Preview vegetation palette"); renderer.sharedMaterials = mats; }
        }
        foreach (var terrain in roots.SelectMany(r => r.GetComponentsInChildren<Terrain>(true)))
        {
            if (!terrain.terrainData) continue;
            var data = Object.Instantiate(terrain.terrainData);
            data.name = terrain.terrainData.name + " [MOOD PREVIEW]"; data.hideFlags = HideFlags.DontSave;
            var details = data.detailPrototypes;
            foreach (var d in details) { d.healthyColor = C("74815A"); d.dryColor = C("9D986E"); }
            data.detailPrototypes = details;
            var layers = data.terrainLayers;
            for (int i = 0; i < layers.Length; i++)
            {
                if (!layers[i]) continue;
                layers[i] = Object.Instantiate(layers[i]); layers[i].hideFlags = HideFlags.DontSave;
                layers[i].diffuseRemapMax = new Vector4(0.82f, 0.84f, 0.78f, 1);
                layers[i].smoothness = 0;
            }
            data.terrainLayers = layers;
            Undo.RecordObject(terrain, "Preview terrain palette"); terrain.terrainData = data;
            var collider = terrain.GetComponent<TerrainCollider>();
            if (collider) { Undo.RecordObject(collider, "Preview terrain data"); collider.terrainData = data; }
        }
        // Hold the existing weather dome at a hand-tuned look without editing its shared profiles.
        var cozies = roots.SelectMany(r => r.GetComponentsInChildren<CozyWeather>(true)).ToArray();
        foreach (var cozy in cozies)
        {
            foreach (var module in cozy.GetComponentsInChildren<CozyModule>(true))
            { Undo.RecordObject(module, "Hold weather preview"); module.enabled = false; }
            Undo.RecordObject(cozy, "Preview sky palette");
            CozyWeather.FreezeUpdateInEditMode = false;
            cozy.skyZenithColor = C("297C9E"); cozy.skyHorizonColor = C("A5BCC1");
            cozy.cloudColor = C("929FA5"); cozy.cloudHighlightColor = C("F3E6C8");
            cozy.highAltitudeCloudColor = C("DEDCCC"); cozy.cloudTextureColor = C("E9E3D3");
            cozy.cloudMoonColor = C("8499AA"); cozy.sunColor = C("FFF0C9"); cozy.sunFlareColor = C("E8D7B4");
            cozy.sunlightColor = C("FFEAC5"); cozy.ambientLightZenithColor = C("859CAC");
            cozy.ambientLightHorizonColor = C("A2A99D"); cozy.ambientLightMultiplier = 0.75f;
            cozy.fogColor1 = C("859DA7"); cozy.fogColor2 = C("91A7AF"); cozy.fogColor3 = C("A0B3B9");
            cozy.fogColor4 = C("AABCC0"); cozy.fogColor5 = C("B4C3C5");
            cozy.sunSize = 0.35f; cozy.rainbowIntensity = 0;
            cozy.UpdateShaderVariables(); CozyWeather.FreezeUpdateInEditMode = true; cozy.enabled = false;
        }
        foreach (var light in roots.SelectMany(r => r.GetComponentsInChildren<Light>(true)))
        {
            if (light.type != LightType.Directional || !light.enabled) continue;
            Undo.RecordObject(light, "Preview warm daylight");
            light.color = C("FFE7BE"); light.intensity = 1.15f; light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.85f;
            Undo.RecordObject(light.transform, "Preview daylight direction");
            light.transform.rotation = Quaternion.Euler(38, -35, 0);
        }
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = C("7F97A9") * 0.65f;
        RenderSettings.ambientEquatorColor = C("9A9E8D") * 0.6f;
        RenderSettings.ambientGroundColor = C("5E6767") * 0.5f;
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = C("9DB5BE"); RenderSettings.fogStartDistance = 90; RenderSettings.fogEndDistance = 480;
        foreach (var v in roots.SelectMany(r => r.GetComponentsInChildren<Volume>(true)))
        { Undo.RecordObject(v, "Preview grading override"); v.weight = 0; }
        var go = new GameObject("LOOK PREVIEW - UNSAVED");
        Undo.RegisterCreatedObjectUndo(go, "Create mood preview");
        var volume = go.AddComponent<Volume>(); volume.isGlobal = true; volume.priority = 999;
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        profile.name = "Reference mood - temporary"; profile.hideFlags = HideFlags.DontSave;
        volume.sharedProfile = profile;
        var colors = profile.Add<ColorAdjustments>(true);
        colors.postExposure.Override(-0.25f); colors.contrast.Override(14); colors.saturation.Override(-14);
        colors.colorFilter.Override(C("F5FAFF"));
        var tone = profile.Add<Tonemapping>(true); tone.mode.Override(TonemappingMode.ACES);
        var split = profile.Add<SplitToning>(true);
        split.shadows.Override(new Color(0.43f, 0.48f, 0.54f));
        split.highlights.Override(new Color(0.54f, 0.52f, 0.46f)); split.balance.Override(8);
        var vignette = profile.Add<Vignette>(true); vignette.intensity.Override(0.12f); vignette.smoothness.Override(0.5f);
        var bloom = profile.Add<Bloom>(true); bloom.intensity.Override(0.07f); bloom.threshold.Override(1.2f);
        if (Camera.main)
        {
            var cameraData = Camera.main.GetComponent<UniversalAdditionalCameraData>();
            if (cameraData) { Undo.RecordObject(cameraData, "Preview color grading"); cameraData.renderPostProcessing = true; }
        }
        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = go;
        SceneView.RepaintAll(); EditorApplication.QueuePlayerLoopUpdate();
        File.WriteAllText("Tools/Backups/WaterMaterial/Mood-preview-status.txt", "UNSAVED preview applied. Foliage materials cloned in memory: " + materials.Count + "\nWeather controllers held: " + cozies.Length);
        Debug.Log("Reference scene mood applied in memory. Scene and source assets were NOT saved.");
    }
}

