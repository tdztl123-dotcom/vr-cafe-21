using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Linq;
using System.IO;

[InitializeOnLoad]
public static class EspressoRebuildV3
{
    const string Marker=".codex/CoffeeWork/rebuild-v3.request";
    static EspressoRebuildV3(){EditorApplication.delayCall+=Apply;}
    [MenuItem("Tools/Coffee/Rebuild Usable Coffee Machine")]
    static void Apply(){
        if(!File.Exists(Marker) || EditorApplication.isPlayingOrWillChangePlaymode)return;
        File.Delete(Marker);
        try {
            var active=SceneManager.GetActiveScene();
            foreach(var path in new[]{"Assets/Scenes/Nhóm 4.unity","Assets/Scenes/VRD_Interaction_Integration.unity"}) {
                var scene=SceneManager.GetSceneByPath(path);bool opened=!scene.IsValid()||!scene.isLoaded;
                if(opened)scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
                var backup=".codex/CoffeeWork/"+Path.GetFileName(path)+".pre-v3";if(!File.Exists(backup))File.Copy(path,backup);
                var m=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<EspressoMachine>(true)).First();
                var model=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).First(t=>t.name=="ESPRESSO_MACHINE_ROOT");
                var caseBounds=model.Find("Machine_case").GetComponent<Renderer>().bounds;
                var warmingY=Mathf.Max(caseBounds.max.y,model.Find("Cup_warming_rail").GetComponent<Renderer>().bounds.max.y);
                var worktop=model.parent.Find("BAR_WORK_COUNTER_ROOT/Worktop");
                if(worktop && !worktop.GetComponent<Collider>()){var col=worktop.gameObject.AddComponent<MeshCollider>();col.sharedMesh=worktop.GetComponent<MeshFilter>().sharedMesh;}
                var support=m.transform.Find("Cup warming support");
                if(!support){support=new GameObject("Cup warming support").transform;support.SetParent(m.transform,false);support.gameObject.AddComponent<BoxCollider>();}
                support.position=new Vector3(caseBounds.center.x,warmingY-.004f,caseBounds.center.z);
                var bc=support.GetComponent<BoxCollider>();bc.size=new Vector3(.5f,.008f,.23f);
                m.servingPositions=new Transform[2];
                for(int i=0;i<2;i++) {
                    var t=m.transform.Find("Serving spot "+i);if(!t){t=new GameObject("Serving spot "+i).transform;t.SetParent(m.transform,false);}
                    var side=Mathf.Sign(Vector3.Dot(m.docks[i].position-m.transform.position,m.transform.right));
                    var pos=m.transform.position+m.transform.right*(side*.4f)+m.transform.forward*.08f;pos.y=worktop.GetComponent<Renderer>().bounds.max.y+.002f;t.SetPositionAndRotation(pos,m.transform.rotation);m.servingPositions[i]=t;
                }
                for(int i=0;i<m.cups.Length;i++) {
                    if(!m.cups[i]){var template=m.cups.First(cup=>cup);var copy=Object.Instantiate(template.gameObject,m.transform);copy.name="Interactive cup "+(i+1);m.cups[i]=copy.GetComponent<EspressoCup>();m.cups[i].machine=m;}
                    var c=m.cups[i];c.gameObject.SetActive(true);c.amount=0;c.dock=-1;c.transform.rotation=m.transform.rotation;
                    if(i<4)c.transform.position=new Vector3(caseBounds.center.x,warmingY+.003f,caseBounds.center.z)+m.transform.right*((i-1.5f)*.112f);
                    else {int group=i-4;c.transform.position+=m.docks[group].position-c.Rim;c.dock=group;m.docked[group]=c;}
                    c.homePosition=c.transform.position;c.homeRotation=c.transform.rotation;
                    var rb=c.GetComponent<Rigidbody>();rb.useGravity=true;rb.isKinematic=false;
                    if(c.liquid)c.liquid.gameObject.SetActive(false);
                    EditorUtility.SetDirty(c);
                }
                foreach(var c in m.GetComponentsInChildren<EspressoControl>()) {
                    if(c.action>=1&&c.action<=3){int index=c.group*3+c.action-1;var name=index==0?"Brew_button":"Brew_button."+index.ToString("000");c.visual=model.Find(name);}
                    if(c.action==0)c.visual=c.transform.Find("Power indicator");
                    if(c.action==5){
                        c.transform.position=new Vector3(caseBounds.center.x,warmingY+.014f,caseBounds.center.z)+m.transform.forward*.095f;
                        c.GetComponent<BoxCollider>().size=new Vector3(.065f,.025f,.065f);
                    }
                    if(c.action==4){
                        c.visual=model.Find("Steam_knob");
                        var panel=model.Find("Black_front_panel").GetComponent<Renderer>().bounds;
                        c.transform.position=panel.center+m.transform.right*.236f+m.transform.forward*.026f;
                        c.visual.position=c.transform.position;
                        var text=c.transform.Find("Steam label");if(!text){text=new GameObject("Steam label").transform;text.SetParent(c.transform,false);var tm=text.gameObject.AddComponent<TextMesh>();tm.text="HOI";tm.anchor=TextAnchor.MiddleCenter;tm.fontSize=40;tm.characterSize=.0025f;tm.color=Color.white;}
                        text.localPosition=new Vector3(0,-.035f,.01f);text.localRotation=Quaternion.Euler(0,180,0);
                    }
                    EditorUtility.SetDirty(c);
                }
                m.powered=false;m.temperature=20;m.remaining=new float[2];m.message="Click I/O de bat may. Cho nong, sau do click 1 / 2 de pha.";
                EditorUtility.SetDirty(m);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
                if(opened)EditorSceneManager.CloseScene(scene,true);
            }
            if(active.IsValid()&&active.isLoaded)SceneManager.SetActiveScene(active);
            File.WriteAllText(".codex/CoffeeWork/rebuild-v3.result","PASS: both scenes saved; four supported warming cups, two brew cups, serving spots, counter collider, visible steam knob, animated controls.");
        }catch(System.Exception ex){File.WriteAllText(".codex/CoffeeWork/rebuild-v3.result",ex.ToString());Debug.LogException(ex);}
    }
}

