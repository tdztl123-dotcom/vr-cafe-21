using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Linq;
using System.IO;
public static class ReviewBackyardBathroom {
 static void Rebake(){
 if(SessionState.GetBool("BathroomMirrorV2",false))return;var g=GameObject.Find("Backyard Bathroom - 2 cubicles");if(!g)return;
 foreach(var r in g.GetComponentsInChildren<Renderer>())GameObjectUtility.SetStaticEditorFlags(r.gameObject,GameObjectUtility.GetStaticEditorFlags(r.gameObject)|StaticEditorFlags.ReflectionProbeStatic);
 var p=g.GetComponentInChildren<ReflectionProbe>();p.mode=UnityEngine.Rendering.ReflectionProbeMode.Baked;p.nearClipPlane=.05f;p.importance=10;
 bool ok=Lightmapping.BakeReflectionProbe(p,"Assets/BackyardBathroom/WCInterior.exr");AssetDatabase.Refresh();p.mode=UnityEngine.Rendering.ReflectionProbeMode.Custom;p.customBakedTexture=AssetDatabase.LoadAssetAtPath<Cubemap>("Assets/BackyardBathroom/WCInterior.exr");
 EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());AssetDatabase.SaveAssets();SessionState.SetBool("BathroomMirrorV2",true);View();File.AppendAllText(@"C:\Users\ADMIN\Documents\ChatGPT\Duan\bathroom-qa.txt","\nInterior reflection geometry baked: "+ok);
 }
 [MenuItem("Tools/Backyard/View bathroom interior")]
 static void View(){var g=GameObject.Find("Backyard Bathroom - 2 cubicles");if(!g)return;var t=g.transform;var from=t.TransformPoint(new Vector3(-2.75f,1.75f,-1.58f));var to=t.TransformPoint(new Vector3(-3.2f,1.20f,-3.40f));var v=SceneView.lastActiveSceneView;if(v){v.cameraSettings.fieldOfView=85;v.LookAtDirect((from+to)*.5f,Quaternion.LookRotation(to-from),.78f);v.drawGizmos=false;Selection.activeGameObject=null;}}
 static void Review(){
 var g=GameObject.Find("Backyard Bathroom - 2 cubicles");if(!g||g.transform.Find("Bathroom verified"))return;
 var t=g.transform;
 foreach(var h in t.GetComponentsInChildren<Transform>())if(h.name.StartsWith("Cubicle door hinge"))h.localEulerAngles=new Vector3(0,90,0);
 var probe=t.GetComponentInChildren<ReflectionProbe>();probe.mode=UnityEngine.Rendering.ReflectionProbeMode.Baked;
 bool baked=Lightmapping.BakeReflectionProbe(probe,"Assets/BackyardBathroom/WCInterior.exr");
 AssetDatabase.Refresh();var tex=AssetDatabase.LoadAssetAtPath<Cubemap>("Assets/BackyardBathroom/WCInterior.exr");if(tex){probe.mode=UnityEngine.Rendering.ReflectionProbeMode.Custom;probe.customBakedTexture=tex;}
 new GameObject("Bathroom verified").transform.SetParent(t,false);
 EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());AssetDatabase.SaveAssets();View();
 File.WriteAllText(@"C:\Users\ADMIN\Documents\ChatGPT\Duan\bathroom-qa.txt","Scene saved. Mirror probe baked: "+baked+"\n"+string.Join("\n",t.GetComponentsInChildren<Transform>().Where(a=>a.name.StartsWith("Cubicle ")||a.name.StartsWith("Washbasin")||a.name=="Exhaust fan"||a.name=="Warm interior light"||a.name.Contains("switch")).Select(a=>a.name)));
 }
}

