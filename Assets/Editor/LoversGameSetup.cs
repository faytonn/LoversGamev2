using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;

// Keeps Assets/Scenes/Game.unity as the first scene in Build Settings,
// and adds Tools > Open Game Scene.
[InitializeOnLoad]
static class LoversGameSetup
{
    const string ScenePath = "Assets/Scenes/Game.unity";

    static LoversGameSetup()
    {
        EditorApplication.delayCall += EnsureBuildScene;
    }

    static void EnsureBuildScene()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null) return;
        var scenes = EditorBuildSettings.scenes.ToList();
        if (scenes.Count > 0 && scenes[0].path == ScenePath && scenes[0].enabled) return;
        scenes.RemoveAll(s => s.path == ScenePath);
        scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    [MenuItem("Tools/Open Game Scene")]
    static void OpenGameScene()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            EditorSceneManager.OpenScene(ScenePath);
    }
}
