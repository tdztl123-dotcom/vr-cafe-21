using System.IO;
using System.Text;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class EspressoInputDiagnostic
{
    static EspressoInputDiagnostic(){EditorApplication.delayCall+=Dump;}
    [MenuItem("Tools/Coffee/Check Input")]
    public static void Dump(){
        var b=new StringBuilder();
        b.AppendLine("Playing="+EditorApplication.isPlaying+" paused="+EditorApplication.isPaused+" focused="+(EditorWindow.focusedWindow?EditorWindow.focusedWindow.GetType().Name:"none"));
        for(int i=0;i<SceneManager.sceneCount;i++){var s=SceneManager.GetSceneAt(i);b.AppendLine("SCENE "+s.path+" loaded="+s.isLoaded+" dirty="+s.isDirty);}
        Physics.SyncTransforms();
        var cameras=Object.FindObjectsByType<Camera>(FindObjectsInactive.Include,FindObjectsSortMode.None);
        foreach(var c in cameras)b.AppendLine("CAM "+c.name+" tag="+c.tag+" active="+c.isActiveAndEnabled+" pos="+c.transform.position+" display="+c.targetDisplay+" main="+(c==Camera.main)+" depth="+c.depth+" rect="+c.pixelRect+" targetTexture="+(c.targetTexture?c.targetTexture.name:"none"));
        foreach(var m in Object.FindObjectsByType<EspressoMachine>(FindObjectsInactive.Include,FindObjectsSortMode.None)) {
            b.AppendLine("MACHINE "+m.gameObject.scene.path+" active="+m.isActiveAndEnabled+" pos="+m.transform.position+" state="+m.message);
            foreach(var c in m.GetComponentsInChildren<EspressoControl>(true)) {
                b.AppendLine("CONTROL "+c.name+" active="+c.isActiveAndEnabled+" pos="+c.transform.position+" action="+c.action);
                TestRay(b,"front",c.transform.position+m.transform.forward*.4f,c.transform.position);
                foreach(var cam in cameras.Where(v=>v.isActiveAndEnabled && v.gameObject.scene.IsValid()))TestRay(b,cam.name,cam.transform.position,c.transform.position);
            }
        }
        Directory.CreateDirectory(".codex/CoffeeWork");File.WriteAllText(".codex/CoffeeWork/input-diagnostic.txt",b.ToString());
    }
    static void TestRay(StringBuilder b,string source,Vector3 start,Vector3 end) {
        var hits=Physics.RaycastAll(start,(end-start).normalized,Vector3.Distance(start,end)+.05f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).OrderBy(h=>h.distance).Take(4);
        b.AppendLine("  RAY "+source+" len="+Vector3.Distance(start,end).ToString("F2")+" "+string.Join(" | ",hits.Select(h=>h.collider.name+" @"+h.distance.ToString("F3")+" target="+(h.collider.GetComponentInParent<EspressoControl>()?h.collider.GetComponentInParent<EspressoControl>().name:"none"))));
    }
}

