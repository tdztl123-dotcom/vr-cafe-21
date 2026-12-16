using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.Collections.Generic;
// Requests the buffers used by the bathroom water only for the duration of rendering.
// Project assets and all camera transforms/settings are restored before rendering returns.
[ExecuteAlways, DisallowMultipleComponent]
public sealed class ToiletWaterSceneTextures : MonoBehaviour {
 struct State { public UniversalRenderPipelineAsset asset; public bool depth,color; }
 readonly Stack<State> states=new Stack<State>();
 public static int completedRenders { get; private set; }
 void OnEnable(){RenderPipelineManager.beginContextRendering+=Begin;RenderPipelineManager.endContextRendering+=End;}
 void OnDisable(){RenderPipelineManager.beginContextRendering-=Begin;RenderPipelineManager.endContextRendering-=End;while(states.Count>0)Restore();}
 void Begin(ScriptableRenderContext context,List<Camera> cameras){
 var asset=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
 states.Push(new State{asset=asset,depth=asset && asset.supportsCameraDepthTexture,color=asset && asset.supportsCameraOpaqueTexture});
 if(asset){asset.supportsCameraDepthTexture=true;asset.supportsCameraOpaqueTexture=true;}
 }
 void End(ScriptableRenderContext context,List<Camera> cameras){if(states.Count>0){Restore();completedRenders++;}}
 void Restore(){var s=states.Pop();if(s.asset){s.asset.supportsCameraDepthTexture=s.depth;s.asset.supportsCameraOpaqueTexture=s.color;}}
}
