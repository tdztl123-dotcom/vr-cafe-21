using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using System.Linq;
using System.IO;
using System.Collections.Generic;

public static class CoffeeMachineWork
{
    const string Folder=".codex/CoffeeWork";
    public static void Apply()
    {
        Directory.CreateDirectory(Folder);
        foreach(var path in new[]{"Assets/Scenes/Nhóm 4.unity","Assets/Scenes/VRD_Interaction_Integration.unity"}) {
            string backup=Folder+"/"+Path.GetFileName(path)+".before";
            if(!File.Exists(backup))File.Copy(path,backup);
            var scene=EditorSceneManager.OpenScene(path);
            var root=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).First(t=>t.name=="ESPRESSO_MACHINE_ROOT");
            if(scene.GetRootGameObjects().Any(r=>r.name=="Espresso_Interaction"))continue;
            var prefab=PrefabUtility.GetOutermostPrefabInstanceRoot(root.gameObject);
            if(prefab)PrefabUtility.UnpackPrefabInstance(prefab,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
            Transform bar=root.parent;
            var host=new GameObject("Espresso_Interaction");host.transform.position=root.position;
            Vector3 front=(root.Find("Black_front_panel").GetComponent<Renderer>().bounds.center-root.Find("Machine_case").GetComponent<Renderer>().bounds.center);front.y=0;
            host.transform.rotation=Quaternion.LookRotation(front.normalized,Vector3.up);
            var m=host.AddComponent<EspressoMachine>();m.outlets=new Transform[2];m.docks=new Transform[2];
            var tray=root.Find("Drip_tray").GetComponent<Renderer>().bounds;
            for(int i=0;i<2;i++) {
                var pf=root.Find(i==0?"Portafilter":"Portafilter.001").GetComponent<Renderer>().bounds;
                m.outlets[i]=Point(host.transform,"Outlet "+i,new Vector3(pf.center.x,pf.min.y,pf.center.z));
                m.docks[i]=Point(host.transform,"Cup position "+i,new Vector3(pf.center.x,tray.max.y+.077f,pf.center.z)+front.normalized*.025f);
                m.docks[i].rotation=host.transform.rotation;
            }
            for(int i=0;i<6;i++) {
                var t=root.Find(i==0?"Brew_button":"Brew_button."+i.ToString("000"));
                var control=Control(m,t.GetComponent<Renderer>().bounds.center,new Vector3(.026f,.028f,.018f),(i%3)+1,i/3,"Brew "+i);
                Label(control.transform,(i%3==0?"1":i%3==1?"2":"STOP"),new Vector3(0,.024f,.001f),.009f);
            }
            var panel=root.Find("Black_front_panel").GetComponent<Renderer>().bounds;
            var power=Control(m,panel.center+front.normalized*.025f+Vector3.up*.02f,new Vector3(.035f,.035f,.014f),0,0,"Power switch");
            var rocker=GameObject.CreatePrimitive(PrimitiveType.Cube);rocker.name="Power indicator";rocker.transform.SetParent(power.transform,false);rocker.transform.localScale=new Vector3(.028f,.028f,.012f);Object.DestroyImmediate(rocker.GetComponent<Collider>());m.powerLamp=rocker.GetComponent<Renderer>();
            Label(power.transform,"I / O",new Vector3(0,-.033f,.01f),.012f);
            var knob=root.Find("Steam_knob");Control(m,knob.GetComponent<Renderer>().bounds.center,new Vector3(.05f,.05f,.045f),4,0,"Steam valve");
            var wand=root.Find("Steam_wand").GetComponent<Renderer>().bounds;
            m.steamTip=Point(host.transform,"Steam nozzle",new Vector3(wand.center.x,wand.min.y,wand.center.z));
            var body=root.Find("Machine_case").GetComponent<Renderer>().bounds;
            var refill=Control(m,new Vector3(body.center.x,body.max.y+.012f,body.center.z),new Vector3(.10f,.028f,.10f),5,0,"Refill lid");
            var cap=GameObject.CreatePrimitive(PrimitiveType.Cylinder);cap.name="Water tank cap";cap.transform.SetParent(refill.transform,false);cap.transform.localScale=new Vector3(.06f,.008f,.06f);Object.DestroyImmediate(cap.GetComponent<Collider>());
            Label(refill.transform,"NUOC / HAT",new Vector3(0,.025f,.025f),.01f);
            foreach(var t in root.GetComponentsInChildren<MeshFilter>()) {
                if(t.name.StartsWith("Brew_button") || t.name=="Steam_knob")continue;
                if(!t.GetComponent<Collider>()) {var c=t.gameObject.AddComponent<MeshCollider>();c.sharedMesh=t.sharedMesh;}
            }
            var cupRoot=bar.Find("BARISTA_CUPS_AND_TOOLS_ROOT");
            var cups=new List<EspressoCup>();
            for(int i=0;i<6;i++) {
                string suffix=i==0?"":"."+i.ToString("000");
                var ceramic=cupRoot.Find("Ceramic_cup"+suffix);var cb=ceramic.GetComponent<Renderer>().bounds;
                var cupGO=new GameObject("Interactive cup "+(i+1));cupGO.transform.position=new Vector3(cb.center.x,cb.min.y,cb.center.z);cupGO.transform.rotation=host.transform.rotation;
                cupGO.transform.SetParent(host.transform,true);
                ceramic.SetParent(cupGO.transform,true);cupRoot.Find("Cup_handle"+suffix).SetParent(cupGO.transform,true);
                foreach(var c in cupGO.GetComponentsInChildren<Collider>())Object.DestroyImmediate(c);
                var box=cupGO.AddComponent<BoxCollider>();box.center=new Vector3(0,cb.size.y/2,0);box.size=new Vector3(.073f,cb.size.y,.073f);
                var rb=cupGO.AddComponent<Rigidbody>();rb.mass=.22f;rb.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;rb.interpolation=RigidbodyInterpolation.Interpolate;
                var grab=cupGO.AddComponent<XRGrabInteractable>();grab.throwOnDetach=true;
                var cpt=cupGO.AddComponent<EspressoCup>();cpt.machine=m;cpt.bottom=.008f;cpt.top=cb.size.y;cpt.radius=.03f;
                var liquid=GameObject.CreatePrimitive(PrimitiveType.Cylinder);liquid.name="Coffee fill";liquid.transform.SetParent(cupGO.transform,false);liquid.transform.localScale=new Vector3(.058f,.001f,.058f);Object.DestroyImmediate(liquid.GetComponent<Collider>());
                liquid.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Scenes/Mphache/Coffee_dark.mat");cpt.liquid=liquid.transform;liquid.SetActive(false);cups.Add(cpt);
            }
            foreach(var t in cupRoot.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Coffee_surface")).ToArray())t.gameObject.SetActive(false);
            m.cups=cups.ToArray();
            // Start with an empty cup under each group; the other four remain on the warming tray.
            for(int i=0;i<2;i++){var c=m.cups[i+4];c.transform.position+=m.docks[i].position-c.Rim;m.docked[i]=c;c.dock=i;}
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            File.AppendAllText(Folder+"/setup.txt",scene.path+": 6 brew buttons, power, steam, refill, 6 XR cups\n");
        }
        Verify();
    }
    static Transform Point(Transform parent,string name,Vector3 world){var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.position=world;return go.transform;}
    static EspressoControl Control(EspressoMachine machine,Vector3 position,Vector3 size,int action,int group,string name) {
        var t=Point(machine.transform,name,position);t.rotation=machine.transform.rotation;var col=t.gameObject.AddComponent<BoxCollider>();col.size=size;
        t.gameObject.AddComponent<XRSimpleInteractable>();var c=t.gameObject.AddComponent<EspressoControl>();c.machine=machine;c.action=action;c.group=group;return c;
    }
    static void Label(Transform parent,string text,Vector3 local,float height){var go=new GameObject("Label "+text);go.transform.SetParent(parent,false);go.transform.localPosition=local;go.transform.localRotation=Quaternion.Euler(0,180,0);var tm=go.AddComponent<TextMesh>();tm.text=text;tm.fontSize=40;tm.characterSize=height/4;tm.anchor=TextAnchor.MiddleCenter;tm.color=new Color(.94f,.88f,.7f);}
    public static void Verify(){
        var results=new List<string>();
        foreach(var path in new[]{"Assets/Scenes/Nhóm 4.unity","Assets/Scenes/VRD_Interaction_Integration.unity"}) {
            var scene=EditorSceneManager.OpenScene(path);
            var m=Object.FindFirstObjectByType<EspressoMachine>();
            Require(m && m.cups.Length==6,"machine and six cups");
            Require(m.GetComponentsInChildren<EspressoControl>().Length==9,"nine controls");
            Require(m.FindCup(0) && m.FindCup(1),"both starting cups aligned");
            Require(m.cups.All(c=>c.GetComponent<XRGrabInteractable>() && c.liquid),"XR grab and liquid on every cup");
            // Exercise the actual runtime state transitions without entering or saving play state.
            m.Operate(1,0);Require(m.remaining[0]==0,"off interlock");
            m.Operate(0,0);m.Operate(1,0);Require(m.remaining[0]==0,"cold interlock");
            m.Tick(9);Require(m.Ready,"boiler heating");
            var a=m.FindCup(0);var b=m.FindCup(1);
            m.Operate(1,0);m.Operate(2,1);m.Tick(11);
            Require(Mathf.Abs(a.amount-30)<.01f && Mathf.Abs(b.amount-60)<.01f,"30/60 ml metering in parallel");
            a.amount=0;m.Operate(1,0);m.Tick(1);m.Operate(3,0);m.Tick(10);Require(Mathf.Abs(a.amount-6)<.01f,"stop preserves partial dose");
            a.amount=0;m.Operate(1,0);a.transform.position+=Vector3.right;m.Tick(1);Require(m.remaining[0]==0,"removed cup stops pump");
            m.water=0;m.Operate(4,0);m.Tick(1);Require(!m.steaming,"empty tank stops steam");
            m.Operate(0,0);Require(!m.powered && !m.steaming && m.remaining.All(v=>v==0),"power off stops all");
            results.Add(path+": PASS - wiring, cup alignment, off/cold checks, heating, parallel single/double shots, stop, missing cup, empty water, shutdown");
        }
        File.WriteAllLines(Folder+"/verification.txt",results);
        // Reload the saved scene to discard verification-only state.
        EditorSceneManager.OpenScene("Assets/Scenes/Nhóm 4.unity");
    }
    static void Require(bool condition,string label){if(!condition)throw new System.Exception("Espresso verification failed: "+label);}
}
