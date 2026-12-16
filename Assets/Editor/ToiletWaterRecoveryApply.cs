using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.IO;
using System.Linq;
[InitializeOnLoad]
public static class ToiletWaterRecoveryApply {
 const string Output=@"C:/Users/ADMIN/Documents/Codex/2026-11-08/referenced-chatgpt-conversation-this-is-an/work/recovery";
 static ToiletWaterRecoveryApply(){EditorApplication.delayCall+=Run;}
 static void Run(){
 if(EditorApplication.isPlayingOrWillChangePlaymode || SessionState.GetBool("ToiletWaterRecoveryApplied",false) || !File.Exists(Output+"/apply-ready.txt"))return;
 SessionState.SetBool("ToiletWaterRecoveryApplied",true);
 var scene=EditorSceneManager.OpenScene("Assets/Scenes/Create-with-VR-Starter-Scene.unity",OpenSceneMode.Single);
 var cameras=Object.FindObjectsByType<Camera>(FindObjectsInactive.Include,FindObjectsSortMode.None);
 var main=cameras.FirstOrDefault(c=>c.name=="Main Camera");var review=cameras.FirstOrDefault(c=>c.name=="Review_camera");
 if(!main || !main.enabled || !review || !review.enabled)throw new System.Exception("Original camera state not restored.");
 var v=SceneView.lastActiveSceneView;if(v){v.cameraSettings.fieldOfView=85;v.drawGizmos=false;v.sceneLighting=true;}
 Selection.activeObject=null;
 var pipeline=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
 File.WriteAllText(Output+"/restore-applied.txt","Active scene: "+scene.path+System.Environment.NewLine+string.Join(System.Environment.NewLine,cameras.Select(c=>c.name+" enabled="+c.enabled+" pos="+c.transform.position+" rot="+c.transform.eulerAngles))+System.Environment.NewLine+"Bathroom water objects: "+Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Count(r=>r.name=="Quiet water - Shader Graph")+System.Environment.NewLine+"Default URP textures: depth="+pipeline.supportsCameraDepthTexture+" opaque="+pipeline.supportsCameraOpaqueTexture);
 EditorApplication.delayCall+=Verify;
 }
 static void Verify(){
 var pipeline=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
 File.WriteAllText(Output+"/restore-verified.txt","Active scene: "+SceneManager.GetActiveScene().path+System.Environment.NewLine+"Water texture rendering callbacks completed: "+ToiletWaterSceneTextures.completedRenders+System.Environment.NewLine+"URP depth at rest: "+pipeline.supportsCameraDepthTexture+"; opaque at rest: "+pipeline.supportsCameraOpaqueTexture);
 }
}
