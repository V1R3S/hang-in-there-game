using UnityEditor;
using UnityEditor.SceneManagement;

namespace Slap.EditorTools
{
    /// Starts the game in Play mode for the capture tool (tools/shots.py). It stops by itself when the script is finished.
    public static class Shots
    {
        public static void Go()
        {
            CollectAssets.Run();
            EditorSettings.enterPlayModeOptionsEnabled = true; EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
            EditorSceneManager.OpenScene(ProjectSetup.ScenePath); EditorApplication.EnterPlaymode();
        }
    }
}
