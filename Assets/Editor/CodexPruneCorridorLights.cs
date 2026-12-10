using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CodexPruneCorridorLights
{
    private const string ScenePath = "Assets/ThirdParty_第三方资源/JP_School corridor_V2/Scenes/School_Corridor.unity";

    [MenuItem("Tools/Codex/Prune Corridor Point Lights and Bake")]
    private static void PruneAndBake()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
        var remove = lights.Where(light => light.type == LightType.Point && light.intensity < 0.5f).ToArray();
        foreach (var light in remove) Undo.DestroyObjectImmediate(light);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"Codex: kept {lights.Length - remove.Length} lights and removed {remove.Length} point lights below intensity 0.5.");
        bool baked = Lightmapping.Bake();
        Debug.Log("Codex: lighting bake completed = " + baked);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }
}