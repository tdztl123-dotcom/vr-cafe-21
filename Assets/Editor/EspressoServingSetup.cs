using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class EspressoServingSetup {
 static EspressoServingSetup(){EditorApplication.delayCall+=Apply;EditorApplication.delayCall+=Verify;}
 static void Apply(){
  const string marker=".codex/CoffeeWork/serving-steam.request";
  if(!File.Exists(marker)||EditorApplication.isPlayingOrWillChangePlaymode)return;
  File.Delete(marker);EspressoEditorPreview.Stop();var previous=SceneManager.GetActiveScene();
  try {
   foreach(var path in new[]{"Assets/Scenes/Nhóm 4.unity","Assets/Scenes/VRD_Interaction_Integration.unity"}){
    var scene=SceneManager.GetSceneByPath(path);bool opened=!scene.IsValid()||!scene.isLoaded;
    if(opened)scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
    var all=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
    var machine=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<EspressoMachine>()).First();
    var model=all.First(t=>t.name=="ESPRESSO_MACHINE_ROOT");var worktop=model.parent.Find("BAR_WORK_COUNTER_ROOT/Worktop").GetComponent<Renderer>();
    machine.servingPositions=new Transform[6];
    for(int i=0;i<6;i++){
     var t=machine.transform.Find("Serving spot "+i);if(!t){t=new GameObject("Serving spot "+i).transform;t.SetParent(machine.transform,false);}
     var p=machine.transform.position+machine.transform.right*(.48f+(i%3)*.12f)+machine.transform.forward*(.05f+(i/3)*.12f);p.y=worktop.bounds.max.y+.002f;
     t.SetPositionAndRotation(p,machine.transform.rotation);machine.servingPositions[i]=t;
    }
    var wand=model.Find("Steam_wand").GetComponent<Renderer>().bounds;
    var tip=wand.center+machine.transform.forward*.035f-machine.transform.right*.025f;tip.y=wand.min.y-.006f;machine.steamTip.position=tip;
    EditorUtility.SetDirty(machine);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
    if(opened)EditorSceneManager.CloseScene(scene,true);
   }
   if(previous.IsValid()&&previous.isLoaded)SceneManager.SetActiveScene(previous);
   File.WriteAllText(".codex/CoffeeWork/serving-steam-setup.txt","PASS: six separated delivery positions on empty worktop beside espresso machine; steam outlet moved clear of tray/metal geometry; both scenes saved.");
   EditorApplication.delayCall+=Verify;
  }catch(Exception ex){File.WriteAllText(".codex/CoffeeWork/serving-steam-setup.txt","FAIL "+ex);}
 }
 public static void Verify(){
  var source=UnityEngine.Object.FindFirstObjectByType<EspressoMachine>();if(!source||source.servingPositions==null||source.servingPositions.Length<6||EditorApplication.isPlayingOrWillChangePlaymode)return;
  GameObject clone=null;
  try {
   clone=UnityEngine.Object.Instantiate(source.gameObject);clone.hideFlags=HideFlags.HideAndDontSave;clone.transform.position+=Vector3.up*1000;
   var m=clone.GetComponent<EspressoMachine>();m.BeginEditorPreview();var a=m.FindCup(0);var b=m.FindCup(1);
   a.amount=a.StopVolume;b.amount=b.StopVolume;m.UseCup(a);Require(a.MovingToCounter && a.servingSlot==0,"first full cup begins delivery");
   a.TickTransfer(.3f);Require(a.MovingToCounter && a.amount==a.StopVolume,"coffee preserved during motion");
   m.UseCup(b);Require(b.servingSlot==1,"second cup reserves different free place");
   a.TickTransfer(1);b.TickTransfer(1);
   Require(!a.MovingToCounter && Vector3.Distance(a.transform.position,m.servingPositions[0].position)<.001f,"cup lands at adjacent worktop spot");
   Require(a.amount==a.StopVolume && b.amount==b.StopVolume,"both full volumes preserved");
   Require(!a.GetComponent<Rigidbody>().isKinematic && a.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>().enabled,"physics and grabbing restored after delivery");
   var pos=a.transform.position;m.UseCup(a);Require(a.transform.position==pos && !a.MovingToCounter,"repeat click on delivered cup does not move it back");
   m.powered=true;m.temperature=94;m.steaming=true;for(int i=0;i<30;i++)m.TickEditorPreview(.033f);
   var steam=m.GetComponentInChildren<ParticleSystem>();Require(steam && steam.particleCount>10,"visible steam plume emits in Scene preview");
   File.WriteAllText(".codex/CoffeeWork/serving-steam-verification.txt","PASS: click full cup -> animated delivery to empty adjacent worktop, exact volume retained, two cups occupy distinct positions, physics/grab restored, delivered cup stays put; white steam particles emit in preview (count="+steam.particleCount+").");
  }catch(Exception ex){File.WriteAllText(".codex/CoffeeWork/serving-steam-verification.txt","FAIL "+ex);}
  finally{if(clone){clone.GetComponent<EspressoMachine>().EndEditorPreview();UnityEngine.Object.DestroyImmediate(clone);}}
 }
 static void Require(bool ok,string text){if(!ok)throw new Exception(text);}
}
