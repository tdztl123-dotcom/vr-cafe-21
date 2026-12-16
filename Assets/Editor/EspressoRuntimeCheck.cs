using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.IO;
using System.Linq;

[InitializeOnLoad]
public static class EspressoRuntimeCheck
{
    static double started;
    static EspressoRuntimeCheck(){EditorApplication.update+=Check;}
    public static void Prepare(){
        foreach(var path in new[]{"Assets/Scenes/Nhóm 4.unity","Assets/Scenes/VRD_Interaction_Integration.unity"}) {
            var scene=EditorSceneManager.OpenScene(path);var m=Object.FindFirstObjectByType<EspressoMachine>();
            if(!m.stateLabel) {
                var go=new GameObject("Boiler status display");go.transform.SetParent(m.transform,false);
                var power=m.GetComponentsInChildren<EspressoControl>().First(c=>c.action==0);
                go.transform.position=power.transform.position+Vector3.down*.085f+m.transform.forward*.008f;
                go.transform.localRotation=Quaternion.Euler(0,180,0);
                var label=go.AddComponent<TextMesh>();label.anchor=TextAnchor.MiddleCenter;label.fontSize=40;label.characterSize=.003f;label.color=new Color(.5f,1,.65f);label.text="TAT NGUON\n2000 ml | 250 g";m.stateLabel=label;
                EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            }
        }
        EditorSceneManager.OpenScene("Assets/Scenes/Nhóm 4.unity");
    }
    public static void Run(){EditorSceneManager.OpenScene("Assets/Scenes/Nhóm 4.unity");SessionState.SetBool("EspressoRuntimeCheck",true);EditorApplication.isPlaying=true;}
    static void Check(){
        if(!SessionState.GetBool("EspressoRuntimeCheck",false)||!EditorApplication.isPlaying)return;
        if(started==0){started=EditorApplication.timeSinceStartup;return;}
        if(EditorApplication.timeSinceStartup-started<3)return;
        SessionState.SetBool("EspressoRuntimeCheck",false);
        try {
            var m=Object.FindFirstObjectByType<EspressoMachine>();
            Require(m,"machine exists");
            Require(m.GetComponentsInChildren<LineRenderer>().Length==2,"stream renderers created");
            Require(m.GetComponentInChildren<ParticleSystem>(),"steam created");
            Require(m.GetComponent<AudioSource>() && m.GetComponent<AudioSource>().clip,"pump sound created");
            Require(m.FindCup(0) && m.FindCup(1),"cups remain aligned after physics settles");
            m.Operate(0,0);m.Tick(9);m.Operate(1,0);m.Tick(1);
            Require(m.FindCup(0).amount>5.9f,"runtime brew fills cup");
            Require(m.GetComponentsInChildren<LineRenderer>().Any(s=>s.enabled),"visible coffee stream");
            m.Operate(4,0);m.Tick(.1f);Require(m.GetComponentInChildren<ParticleSystem>().isPlaying,"steam emission");
            m.Operate(0,0);m.Tick(.1f);Require(!m.GetComponent<AudioSource>().isPlaying,"pump stops on shutdown");
            File.WriteAllText(".codex/CoffeeWork/runtime-verification.txt","PASS: Play Mode initialization, physics cup alignment, streams, pump audio, brewing, steam, power-off cleanup.");
            EditorApplication.Exit(0);
        }catch(System.Exception ex){File.WriteAllText(".codex/CoffeeWork/runtime-verification.txt",ex.ToString());Debug.LogException(ex);EditorApplication.Exit(1);}
    }
    static void Require(bool value,string message){if(!value)throw new System.Exception(message);}
}

