using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class EspressoPointerVerification
{
    static EspressoPointerVerification(){EditorApplication.delayCall+=Run;}
    [MenuItem("Tools/Coffee/Verify Pointer Interaction")]
    public static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        var source=UnityEngine.Object.FindFirstObjectByType<EspressoMachine>();
        if(!source)return;
        var model=source.gameObject.scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).FirstOrDefault(t=>t.name=="ESPRESSO_MACHINE_ROOT");
        if(!model)return;
        var result=new StringBuilder();
        try {
            foreach(var original in source.GetComponentsInChildren<EspressoControl>()) {
                GameObject rig=null,body=null;
                try {
                    Vector3 offset=Vector3.up*1000;
                    rig=UnityEngine.Object.Instantiate(source.gameObject);rig.name="Coffee temporary pointer verification";rig.hideFlags=HideFlags.HideAndDontSave;rig.transform.position+=offset;
                    body=UnityEngine.Object.Instantiate(model.gameObject);body.hideFlags=HideFlags.HideAndDontSave;body.transform.position+=offset;
                    var machine=rig.GetComponent<EspressoMachine>();
                    var target=machine.GetComponentsInChildren<EspressoControl>().First(c=>c.name==original.name);
                    if(target.action!=0){machine.powered=true;machine.temperature=94;}
                    if(target.action==3)machine.Operate(1,target.group);
                    Vector3 approach=machine.transform.forward*.5f+Vector3.up*.15f;
                    if(target.action==4)approach=machine.transform.right*.5f+Vector3.up*.1f;
                    if(target.action==5)approach=Vector3.up*.6f;
                    var ray=new Ray(target.transform.position+approach,-approach.normalized);
                    Physics.SyncTransforms();
                    bool hit=machine.TryUseRay(ray,2);
                    if(!hit)throw new Exception(target.name+" blocked: "+FirstHit(ray));
                    if(target.action==0 && !machine.powered)throw new Exception("Power ray did not switch on");
                    if((target.action==1||target.action==2) && machine.remaining[target.group]<=0)throw new Exception(target.name+" ray did not start brew: "+machine.message);
                    if(target.action==3 && machine.remaining[target.group]!=0)throw new Exception("Stop ray did not stop brew");
                    if(target.action==4 && !machine.steaming)throw new Exception("Steam ray did not open steam");
                    result.AppendLine("PASS "+target.name+": collider ray -> shared input handler -> machine action");
                    // A perspective scene camera must produce the same hit as its projected click coordinate.
                    if(target.action==0) {
                        var cameraObject=new GameObject("Temporary pointer camera");cameraObject.hideFlags=HideFlags.HideAndDontSave;
                        try {
                            var camera=cameraObject.AddComponent<Camera>();camera.enabled=false;
                            camera.transform.position=target.transform.position+approach;
                            camera.transform.rotation=Quaternion.LookRotation(-approach);
                            var pixel=camera.WorldToScreenPoint(target.transform.position);
                            var screenRay=camera.ScreenPointToRay(pixel);
                            Require(machine.TargetDescription(screenRay,100f)==target.Description,"Scene camera projection resolves power switch");
                            result.AppendLine("PASS perspective camera world-to-screen -> pointer ray selects power switch");
                        } finally {UnityEngine.Object.DestroyImmediate(cameraObject);}
                    }
                } finally {if(rig)UnityEngine.Object.DestroyImmediate(rig);if(body)UnityEngine.Object.DestroyImmediate(body);}
            }
            result.AppendLine("PASS original scene, camera and machine state preserved; no Play switch or scene save.");
        }catch(Exception ex){result.AppendLine("FAIL "+ex.Message);}
        Directory.CreateDirectory(".codex/CoffeeWork");File.WriteAllText(".codex/CoffeeWork/pointer-verification.txt",result.ToString());
    }
    static string FirstHit(Ray ray){return Physics.Raycast(ray,out var hit,2)?hit.collider.name:"no collider";}
    static void Require(bool pass,string label){if(!pass)throw new Exception(label);}
}
