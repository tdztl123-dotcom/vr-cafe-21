using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using System.IO;
using System.Text;
public static class InspectBackyard {
 [MenuItem("Tools/Backyard/Inspect")]
 static void Dump(){
 var s=new StringBuilder();
 s.AppendLine("SCENE "+SceneManager.GetActiveScene().path);
 foreach(var root in SceneManager.GetActiveScene().GetRootGameObjects()) {
 s.AppendLine("ROOT "+root.name+" pos "+root.transform.position+" scale "+root.transform.lossyScale);
 foreach(var t in root.GetComponentsInChildren<Transform>(true)) {
 var r=t.GetComponent<Renderer>();
 s.AppendLine(t.name+" | p="+t.position.ToString("F3")+" rot="+t.eulerAngles.ToString("F2")+" scale="+t.lossyScale.ToString("F3")+(r ? " bounds="+r.bounds.center.ToString("F3")+" size="+r.bounds.size.ToString("F3"):""));
 }
 }
 File.WriteAllText(@"C:\Users\ADMIN\Documents\ChatGPT\Duan\unity-scene-inspect.txt",s.ToString());
 }
}
