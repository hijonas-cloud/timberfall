using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Timberfall.EditorTools
{
    // Creates and opens the demo scene the first time the project loads,
    // and adds a Timberfall menu to the menu bar.
    [InitializeOnLoad]
    public static class TimberfallSetup
    {
        const string ScenePath = "Assets/Timberfall/Scenes/TimberfallDemo.unity";

        static TimberfallSetup()
        {
            EditorApplication.delayCall += FirstRun;
        }

        static void FirstRun()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (SessionState.GetBool("timberfall_setup_done", false)) return;
            SessionState.SetBool("timberfall_setup_done", true);
            if (!File.Exists(ScenePath)) CreateScene();
        }

        [MenuItem("Timberfall/Open Demo Scene", false, 1)]
        public static void OpenScene()
        {
            if (!File.Exists(ScenePath)) { CreateScene(); return; }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("Timberfall/Play Demo", false, 2)]
        public static void PlayDemo()
        {
            OpenScene();
            EditorApplication.isPlaying = true;
        }

        [MenuItem("Timberfall/Rebuild Demo Scene", false, 20)]
        public static void CreateScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Timberfall World").AddComponent<Bootstrap>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!list.Exists(s => s.path == ScenePath)) list.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
            Debug.Log("Timberfall: demo scene ready at " + ScenePath + ". Press Play.");
        }
    }
}
