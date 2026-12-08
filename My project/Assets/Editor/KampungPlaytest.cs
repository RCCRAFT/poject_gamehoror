using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Opens the Kampung map and enters Play Mode with the automated walkthrough enabled.
public static class KampungPlaytest
{
    [MenuItem("Tools/Kampung/Playtest Map")]
    public static void Run()
    {
        Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/KampungMap.unity");
        Debug.Log("PLAYTEST scene opened=" + scene.name + " playMode=" + EditorApplication.isPlaying);
        SessionState.SetBool("KampungAutoPlaytest", true);
        EditorApplication.isPlaying = true;
    }
}
