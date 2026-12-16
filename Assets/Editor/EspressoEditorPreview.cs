using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Snapshots values and poses directly; never serializes scene object references through JSON.</summary>
[InitializeOnLoad]
public static class EspressoEditorPreview
{
    sealed class Pose {public Transform t;public Vector3 p,s;public Quaternion q;public bool active;}
    sealed class CupState {public float amount;public int dock,servingSlot;}
    static EspressoMachine machine;
    static string label,message;
    static bool powered,steaming;
    static float temperature,water,beans;
    static float[] remaining;
    static EspressoCup[] docked;
    static readonly Dictionary<EspressoCup,CupState> cups=new Dictionary<EspressoCup,CupState>();
    static readonly List<Pose> poses=new List<Pose>();
    static readonly Dictionary<Renderer,MaterialPropertyBlock> blocks=new Dictionary<Renderer,MaterialPropertyBlock>();
    static double last;
    public static bool Active {get{return machine;}}
    static EspressoEditorPreview(){
        EditorApplication.update+=Update;AssemblyReloadEvents.beforeAssemblyReload+=Stop;EditorApplication.quitting+=Stop;
        EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.ExitingEditMode)Stop();};
        EditorSceneManager.sceneSaving+=(scene,path)=>Stop();
    }
    public static void Begin(EspressoMachine target){
        if(Application.isPlaying || machine==target)return;
        Stop();machine=target;label=machine.stateLabel?machine.stateLabel.text:null;
        powered=machine.powered;steaming=machine.steaming;temperature=machine.temperature;water=machine.water;beans=machine.beans;message=machine.message;
        remaining=(float[])machine.remaining.Clone();docked=(EspressoCup[])machine.docked.Clone();
        foreach(var c in machine.cups)if(c)cups[c]=new CupState{amount=c.amount,dock=c.dock,servingSlot=c.servingSlot};
        var transforms=machine.GetComponentsInChildren<Transform>(true).Concat(machine.GetComponentsInChildren<EspressoControl>().Where(c=>c.visual).Select(c=>c.visual)).Distinct();
        foreach(var t in transforms)poses.Add(new Pose{t=t,p=t.localPosition,q=t.localRotation,s=t.localScale,active=t.gameObject.activeSelf});
        var renderers=machine.GetComponentsInChildren<Renderer>(true).Concat(machine.GetComponentsInChildren<EspressoControl>().Where(c=>c.visual).Select(c=>c.visual.GetComponent<Renderer>())).Where(r=>r).Distinct();
        foreach(var r in renderers){var b=new MaterialPropertyBlock();r.GetPropertyBlock(b);blocks[r]=b;}
        machine.BeginEditorPreview();last=EditorApplication.timeSinceStartup;
    }
    static void Update(){
        if(!machine || Application.isPlaying)return;
        double now=EditorApplication.timeSinceStartup;float dt=Mathf.Min(.05f,(float)(now-last));last=now;
        machine.TickEditorPreview(dt);Physics.SyncTransforms();SceneView.RepaintAll();
    }
    [MenuItem("Tools/Coffee/Stop Scene Preview")]
    public static void Stop(){
        if(machine){
            machine.EndEditorPreview();machine.powered=powered;machine.steaming=steaming;machine.temperature=temperature;machine.water=water;machine.beans=beans;machine.message=message;machine.remaining=remaining;machine.docked=docked;
            foreach(var c in cups)if(c.Key){c.Key.CancelTransfer();c.Key.amount=c.Value.amount;c.Key.dock=c.Value.dock;c.Key.servingSlot=c.Value.servingSlot;}
            foreach(var p in poses)if(p.t){p.t.localPosition=p.p;p.t.localRotation=p.q;p.t.localScale=p.s;p.t.gameObject.SetActive(p.active);}
            foreach(var b in blocks)if(b.Key)b.Key.SetPropertyBlock(b.Value);
            if(machine.stateLabel && label!=null)machine.stateLabel.text=label;
        }
        machine=null;cups.Clear();poses.Clear();blocks.Clear();Physics.SyncTransforms();SceneView.RepaintAll();
    }
}
