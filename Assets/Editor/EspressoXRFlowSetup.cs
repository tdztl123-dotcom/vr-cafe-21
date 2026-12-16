using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

[InitializeOnLoad]
public static class EspressoXRFlowSetup {
 static EspressoXRFlowSetup(){EditorApplication.delayCall+=Apply;}
 static void Apply(){
  const string marker=".codex/CoffeeWork/xr-flow.request";
  if(!File.Exists(marker)||EditorApplication.isPlayingOrWillChangePlaymode)return;
  File.Delete(marker);EspressoEditorPreview.Stop();var original=SceneManager.GetActiveScene();
  try {
   foreach(var path in new[]{"Assets/Scenes/Nhóm 4.unity","Assets/Scenes/VRD_Interaction_Integration.unity"}){
    var scene=SceneManager.GetSceneByPath(path);bool opened=!scene.IsValid()||!scene.isLoaded;
    if(opened)scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
    var transforms=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
    var m=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<EspressoMachine>(true)).First();
    var model=transforms.First(t=>t.name=="ESPRESSO_MACHINE_ROOT");
    m.outlets=new[]{m.transform.Find("Outlet 0"),m.transform.Find("Outlet 1")};m.docks=new[]{m.transform.Find("Cup position 0"),m.transform.Find("Cup position 1")};
    m.steamTip=m.transform.Find("Steam nozzle");m.servingPositions=new[]{m.transform.Find("Serving spot 0"),m.transform.Find("Serving spot 1")};
    m.cups=m.GetComponentsInChildren<EspressoCup>(true).OrderBy(c=>c.name).ToArray();
    m.powerLamp=m.transform.Find("Power switch/Power indicator").GetComponent<Renderer>();m.stateLabel=m.transform.Find("Boiler status display").GetComponent<TextMesh>();
    m.docked=new EspressoCup[2];m.remaining=new float[2];
    var rays=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<XRRayInteractor>(true)).ToArray();var manager=rays.Select(r=>r.interactionManager).FirstOrDefault(r=>r);
    foreach(var ray in rays){if(!ray.GetComponent<EspressoControllerInput>())ray.gameObject.AddComponent<EspressoControllerInput>();EditorUtility.SetDirty(ray);}
    foreach(var control in m.GetComponentsInChildren<EspressoControl>(true)){
     control.machine=m;
     var interactable=control.GetComponent<XRSimpleInteractable>();interactable.interactionManager=manager;interactable.colliders.Clear();interactable.colliders.Add(control.GetComponent<BoxCollider>());EditorUtility.SetDirty(interactable);EditorUtility.SetDirty(control);
    }
    foreach(var cup in m.cups){
     cup.machine=m;cup.liquid=cup.transform.Find("Coffee fill");cup.amount=0;cup.RefreshLiquid();
     var grab=cup.GetComponent<XRGrabInteractable>();grab.interactionManager=manager;grab.colliders.Clear();grab.colliders.Add(cup.GetComponent<BoxCollider>());EditorUtility.SetDirty(grab);EditorUtility.SetDirty(cup);
    }
    for(int i=0;i<2;i++){var c=m.cups[i+4];c.transform.rotation=m.docks[i].rotation;c.transform.position+=m.docks[i].position-c.Rim;m.docked[i]=c;c.dock=i;}
    // Use absolute elevations, so repair is safe after an interrupted earlier setup.
    var heads=model.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Group_head")).ToArray();
    var filters=model.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Portafilter")&&!t.name.StartsWith("Portafilter_handle")).OrderBy(t=>t.name).ToArray();
    foreach(var part in heads){var p=part.position;p.y=model.position.y+.234f;part.position=p;}
    foreach(var part in filters){var p=part.position;p.y=model.position.y+.211f;part.position=p;}
    foreach(var part in model.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Portafilter_handle"))){var p=part.position;p.y=model.position.y+.045f;part.position=p;}
    for(int i=0;i<2;i++){
     var bounds=filters[i].GetComponent<Renderer>().bounds;m.outlets[i].position=new Vector3(bounds.center.x,bounds.min.y-.004f,bounds.center.z);
     var nozzle=m.outlets[i].Find("Brew spout "+i);
     if(!nozzle){nozzle=GameObject.CreatePrimitive(PrimitiveType.Cylinder).transform;nozzle.name="Brew spout "+i;nozzle.SetParent(m.outlets[i],false);Object.DestroyImmediate(nozzle.GetComponent<Collider>());}
     nozzle.localPosition=Vector3.up*.004f;nozzle.localScale=new Vector3(.007f,.004f,.007f);nozzle.GetComponent<Renderer>().sharedMaterial=filters[i].GetComponent<Renderer>().sharedMaterial;
    }
    if(!m.transform.Find("Visible brew outlets v4"))new GameObject("Visible brew outlets v4").transform.SetParent(m.transform,false);
    EditorUtility.SetDirty(m);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
    File.AppendAllText(".codex/CoffeeWork/xr-flow-setup.txt",path+": "+rays.Length+" XR ray trigger bridges, shared manager, explicit hit colliders, repaired cup/outlet references and visible spout gap.\n");
    if(opened)EditorSceneManager.CloseScene(scene,true);
   }
   if(original.IsValid()&&original.isLoaded)SceneManager.SetActiveScene(original);
   EditorApplication.delayCall+=EspressoNinetyVerification.Run;
  }catch(System.Exception ex){File.WriteAllText(".codex/CoffeeWork/xr-flow-error.txt",ex.ToString());Debug.LogException(ex);}
 }
}
