using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Linq;
using System.IO;
[InitializeOnLoad]
public static class EspressoPowerHitAreaSetup {
 static EspressoPowerHitAreaSetup(){EditorApplication.delayCall+=Apply;}
 static void Apply(){
  const string marker=".codex/CoffeeWork/io-hitarea.request";
  if(!File.Exists(marker)||EditorApplication.isPlayingOrWillChangePlaymode)return;
  File.Delete(marker);EspressoEditorPreview.Stop();
  var previous=SceneManager.GetActiveScene();
  foreach(var path in new[]{"Assets/Scenes/Nhóm 4.unity","Assets/Scenes/VRD_Interaction_Integration.unity"}) {
   var scene=SceneManager.GetSceneByPath(path);bool opened=!scene.IsValid()||!scene.isLoaded;
   if(opened)scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
   foreach(var control in scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<EspressoControl>(true)).Where(c=>c.action==0)){
    var box=control.GetComponent<BoxCollider>();box.center=new Vector3(0,-.018f,.004f);box.size=new Vector3(.065f,.085f,.035f);EditorUtility.SetDirty(box);
   }
   EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
   if(opened)EditorSceneManager.CloseScene(scene,true);
  }
  if(previous.IsValid()&&previous.isLoaded)SceneManager.SetActiveScene(previous);
  File.WriteAllText(".codex/CoffeeWork/io-hitarea.result","Saved power hit area covering rocker and I/O label in both scenes.");
 }
}
