using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[InitializeOnLoad]
public static class EspressoTwoHandVerification {
 sealed class Button : IXRInputButtonReader {
  public int frame=-100;
  public bool ReadIsPerformed()=>Time.frameCount==frame;
  public bool ReadWasPerformedThisFrame()=>Time.frameCount==frame;
  public bool ReadWasCompletedThisFrame()=>Time.frameCount==frame+1;
  public float ReadValue()=>ReadIsPerformed()?1:0;
  public bool TryReadValue(out float value){value=ReadValue();return true;}
 }
 sealed class Hand {public XRRayInteractor ray;public Transform oldOrigin;public IXRInputButtonReader oldActivate,oldSelect;public GameObject origin;public Button trigger=new Button(),grip=new Button();}
 static Hand[] hands;
 static EspressoMachine machine;
 static EspressoControl power;
 static bool beforePower; static float beforeTemperature; static string beforeMessage;
 static int stage;
 static EspressoCup[] heldCups;
 static Vector3[] cupPositions;
 static Quaternion[] cupRotations;
 static bool[] gripSeen;
 static UnityEngine.Events.UnityAction<SelectEnterEventArgs>[] gripListeners;
 static double since;
 static EspressoTwoHandVerification(){EditorApplication.update+=Update;EditorApplication.playModeStateChanged+=s=>{
  if(s==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("CoffeeTwoHandsAwaitPlay",false)){SessionState.SetBool("CoffeeTwoHandsAwaitPlay",false);Start();}
  if(s==PlayModeStateChange.ExitingPlayMode)Restore();
 };}
 [MenuItem("Tools/Coffee/Verify Both Controller Triggers")]
 public static void Run(){EspressoEditorPreview.Stop();if(EditorApplication.isPlaying)Start();else{SessionState.SetBool("CoffeeTwoHandsAwaitPlay",true);EditorApplication.isPlaying=true;}}
 static void Start(){SessionState.SetBool("CoffeeTwoHands",true);stage=0;since=EditorApplication.timeSinceStartup;}
 static void Update(){
  if(!SessionState.GetBool("CoffeeTwoHands",false)||!EditorApplication.isPlaying)return;
  if(EditorApplication.timeSinceStartup-since<.5)return;
  try{
   if(stage==0){
    machine=UnityEngine.Object.FindFirstObjectByType<EspressoMachine>();Require(machine,"machine exists");beforePower=machine.powered;beforeTemperature=machine.temperature;beforeMessage=machine.message;machine.powered=false;
    power=machine.GetComponentsInChildren<EspressoControl>().First(c=>c.action==0);
    var rays=UnityEngine.Object.FindObjectsByType<XRRayInteractor>(FindObjectsSortMode.None).Where(r=>r.gameObject.scene==machine.gameObject.scene && r.isActiveAndEnabled).ToArray();
    var left=rays.First(r=>r.name.IndexOf("left",StringComparison.OrdinalIgnoreCase)>=0);var right=rays.First(r=>r.name.IndexOf("right",StringComparison.OrdinalIgnoreCase)>=0);
    hands=new[]{Prepare(left),Prepare(right)};stage=1;since=EditorApplication.timeSinceStartup;
   }else if(stage==1){
    CheckAim(hands[0]);hands[0].trigger.frame=Time.frameCount+1;stage=2;since=EditorApplication.timeSinceStartup;
   }else if(stage==2){
    Require(machine.powered && power.LastXRSource==hands[0].ray.name,"left trigger through actual XR ray turns machine on");
    CheckAim(hands[1]);hands[1].trigger.frame=Time.frameCount+1;stage=3;since=EditorApplication.timeSinceStartup;
   }else if(stage==3){
    Require(!machine.powered && power.LastXRSource==hands[1].ray.name,"right trigger through actual XR ray turns machine off");
    heldCups=new[]{machine.FindCup(0),machine.FindCup(1)};cupPositions=heldCups.Select(c=>c.transform.position).ToArray();cupRotations=heldCups.Select(c=>c.transform.rotation).ToArray();gripSeen=new bool[2];gripListeners=new UnityEngine.Events.UnityAction<SelectEnterEventArgs>[2];
    for(int i=0;i<2;i++){
     int hand=i;var approach=machine.transform.forward*.3f+Vector3.up*.035f;
     hands[i].origin.transform.position=heldCups[i].transform.position+Vector3.up*.035f+approach;hands[i].origin.transform.rotation=Quaternion.LookRotation(-approach);
     gripListeners[i]=args=>{if(args.interactorObject==hands[hand].ray)gripSeen[hand]=true;};heldCups[i].GetComponent<XRGrabInteractable>().selectEntered.AddListener(gripListeners[i]);
    }
    stage=4;since=EditorApplication.timeSinceStartup;
   }else if(stage==4){
    for(int i=0;i<2;i++){Require(hands[i].ray.TryGetCurrent3DRaycastHit(out var hit)&&hit.collider.GetComponentInParent<EspressoCup>()==heldCups[i],"hand ray hits its cup");hands[i].grip.frame=Time.frameCount+1;}
    stage=5;since=EditorApplication.timeSinceStartup;
   }else if(stage==5){
    Require(gripSeen.All(v=>v),"both actual ray interactors grip-select their cups");
    File.WriteAllText(".codex/CoffeeWork/two-hand-verification.txt","PASS: original Left Ray Interactor trigger switched I/O ON; original Right Ray Interactor trigger switched I/O OFF; Grip through each original ray selected its own cup. Tested via XR input-reader simulation and actual ray/selection processing, not direct machine-method calls. Original ray origins, readers and cup poses restored.");
    Restore();
   }
  }catch(Exception ex){File.WriteAllText(".codex/CoffeeWork/two-hand-verification.txt","FAIL "+ex);Restore();}
 }
 static Hand Prepare(XRRayInteractor ray){
  Require(ray.GetComponent<EspressoControllerInput>(),ray.name+" has coffee trigger bridge");
  var h=new Hand{ray=ray,oldOrigin=ray.rayOriginTransform,oldActivate=ray.activateInput.bypass,oldSelect=ray.selectInput.bypass};
  h.origin=new GameObject("Temporary controller test origin");h.origin.hideFlags=HideFlags.HideAndDontSave;
  var approach=machine.transform.forward*.4f+Vector3.up*.03f;h.origin.transform.position=power.transform.position+approach;h.origin.transform.rotation=Quaternion.LookRotation(-approach);
  ray.rayOriginTransform=h.origin.transform;ray.activateInput.bypass=h.trigger;ray.selectInput.bypass=h.grip;return h;
 }
 static void CheckAim(Hand hand){Require(hand.ray.TryGetCurrent3DRaycastHit(out var hit) && hit.collider.GetComponentInParent<EspressoControl>()==power,hand.ray.name+" hits physical power collider");}
 static void Restore(){
  SessionState.SetBool("CoffeeTwoHands",false);
  if(heldCups!=null)for(int i=0;i<heldCups.Length;i++)if(heldCups[i]){
   var grab=heldCups[i].GetComponent<XRGrabInteractable>();if(gripListeners!=null&&gripListeners[i]!=null)grab.selectEntered.RemoveListener(gripListeners[i]);
   heldCups[i].transform.SetPositionAndRotation(cupPositions[i],cupRotations[i]);heldCups[i].dock=i;
   if(machine)machine.docked[i]=heldCups[i];
   var body=heldCups[i].GetComponent<Rigidbody>();body.linearVelocity=Vector3.zero;body.angularVelocity=Vector3.zero;
  }
  heldCups=null;gripListeners=null;gripSeen=null;
  if(hands!=null)foreach(var h in hands)if(h!=null){if(h.ray){h.ray.rayOriginTransform=h.oldOrigin;h.ray.activateInput.bypass=h.oldActivate;h.ray.selectInput.bypass=h.oldSelect;}if(h.origin)UnityEngine.Object.DestroyImmediate(h.origin);}
  hands=null;if(machine){machine.powered=beforePower;machine.temperature=beforeTemperature;machine.message=beforeMessage;}machine=null;
 }
 static void Require(bool ok,string text){if(!ok)throw new Exception(text);}
}

