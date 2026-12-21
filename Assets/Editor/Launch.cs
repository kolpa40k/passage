using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class Launch {
 [MenuItem("Passage/Build Windows")]
 public static void Build(){
    if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
    var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
    EditorSceneManager.SaveScene(scene,"Assets/PassageBoot.unity");
    System.IO.Directory.CreateDirectory("Build");
    var report=BuildPipeline.BuildPlayer(new[]{"Assets/PassageBoot.unity"},"Build/Passage.exe",BuildTarget.StandaloneWindows64,BuildOptions.None);
    Debug.Log(report.summary.result);
    if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new System.Exception("Windows build failed");
 }
}
