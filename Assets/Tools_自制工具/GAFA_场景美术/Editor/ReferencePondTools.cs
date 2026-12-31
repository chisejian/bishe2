using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ReferencePondTools
{
    [MenuItem("Tools/Water Art/Capture Pond Preview %#&p")]
    public static void CapturePreview()
    {
        var camera = Camera.main;
        if (!camera) throw new System.InvalidOperationException("Main Camera not found.");
        var waterMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art_游戏美术/Materials_公共材质/Water_水体/Reference_Pond.mat");
        File.WriteAllText("Tools/Backups/WaterMaterial/Pond-diagnostics.txt",
            "Shader: " + waterMaterial.shader.name + "\nKeywords: " + string.Join(",", waterMaterial.shaderKeywords) +
            "\nShallow: " + waterMaterial.GetColor("_ColorShallow") + "\nDeep: " + waterMaterial.GetColor("_ColorDeep") +
            "\n" + string.Join("\n", ShaderUtil.GetShaderMessages(waterMaterial.shader).Select(m => m.severity + ": " + m.message)));
        var previous = camera.targetTexture;
        var previousActive = RenderTexture.active;
        var target = RenderTexture.GetTemporary(1280, 720, 24, RenderTextureFormat.ARGB32);
        var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        try
        {
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            image.Apply();
            Directory.CreateDirectory("Tools/Backups/WaterMaterial");
            File.WriteAllBytes("Tools/Backups/WaterMaterial/Pond-preview.png", image.EncodeToPNG());
            Debug.Log("Pond preview rendered.");
        }
        finally
        {
            camera.targetTexture = previous;
            RenderTexture.active = previousActive;
            RenderTexture.ReleaseTemporary(target);
            Object.DestroyImmediate(image);
        }
    }

    [MenuItem("Tools/Water Art/Apply Reference Pond %#&w")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Exit Play Mode before applying the pond material.");
            return;
        }
        var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art_游戏美术/Materials_公共材质/Water_水体/Reference_Pond.mat");
        if (!material || (material.shader.name != "FlatKit/Water" && material.shader.name != "Bishe/Reference Pond"))
            throw new System.InvalidOperationException("Reference pond material or FlatKit shader is missing.");
        var scene = EditorSceneManager.GetActiveScene();
        var renderers = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<MeshRenderer>(true))
            .Where(r => r.name.StartsWith("Circular Water") && r.sharedMaterials.Length == 1)
            .ToArray();
        if (renderers.Length == 0)
            throw new System.InvalidOperationException("No Circular Water renderer was found in the active scene.");
        Directory.CreateDirectory("Tools/Backups/WaterMaterial");
        if (File.Exists(scene.path))
            File.Copy(scene.path, "Tools/Backups/WaterMaterial/Scene-before-pond-" + System.DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".unity.txt");
        Undo.SetCurrentGroupName("Apply reference pond water");
        var group = Undo.GetCurrentGroup();
        var report = "Material: " + AssetDatabase.GetAssetPath(material) + "\n";
        foreach (var renderer in renderers)
        {
            report += renderer.name + ": " + (renderer.sharedMaterial ? renderer.sharedMaterial.name : "none") + " -> " + material.name + "\n";
            Undo.RecordObject(renderer, "Replace pond material");
            renderer.sharedMaterial = material;
            PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            // The old plugin's component writes its own shader parameters. FlatKit needs no such component.
            foreach (var behaviour in renderer.GetComponents<MonoBehaviour>())
            {
                if (!behaviour || behaviour.GetType().Name != "StylizedWaterURP") continue;
                Undo.DestroyObjectImmediate(behaviour);
            }
            EditorUtility.SetDirty(renderer);
        }
        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene))
            throw new System.IO.IOException("Could not save pond scene.");
        Selection.activeGameObject = renderers[0].gameObject;
        File.WriteAllText("Tools/Backups/WaterMaterial/ReferencePond-application.txt", report + "Scene saved: " + scene.path);
        Debug.Log("Reference pond applied and saved.\n" + report);
    }
}
