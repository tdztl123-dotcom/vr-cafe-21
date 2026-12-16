using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class EspressoSceneInteraction
{
    static EspressoSceneInteraction(){SceneView.duringSceneGui+=OnSceneGUI;}
    static void OnSceneGUI(SceneView sceneView)
    {
        sceneView.wantsMouseMove=true;
        var e=Event.current;if(e==null || e.alt)return;
        var ray=HandleUtility.GUIPointToWorldRay(e.mousePosition);
        EspressoMachine target=null,visible=null;string description=null;
        foreach(var machine in Object.FindObjectsByType<EspressoMachine>(FindObjectsSortMode.None)) {
            var vp=sceneView.camera.WorldToViewportPoint(machine.transform.position+Vector3.up*.25f);
            if(vp.z>0 && vp.x>0 && vp.x<1 && vp.y>0 && vp.y<1)visible=machine;
            var text=machine.TargetDescription(ray,100f);
            if(!string.IsNullOrEmpty(text)){target=machine;description=text;break;}
        }
        var shown=target?target:visible;if(!shown)return;
        if(target && e.type==EventType.Layout)HandleUtility.AddDefaultControl(GUIUtility.GetControlID(FocusType.Passive));
        if(target && Physics.Raycast(ray,out var hit,100f)) {
            var bounds=hit.collider.bounds;
            Handles.color=new Color(.3f,1,.65f,.9f);Handles.DrawWireCube(bounds.center,bounds.size*1.08f);
        }
        Handles.BeginGUI();
        var width=Mathf.Min(480,sceneView.position.width-60);
        GUILayout.BeginArea(new Rect(42,45,width,126),GUI.skin.box);
        GUILayout.Label("MAY PHA CA PHE  |  "+(shown.powered?(shown.Ready?"SAN SANG":"DANG LAM NONG")+" "+shown.temperature.ToString("0")+" C":"TAT NGUON"),EditorStyles.boldLabel);
        GUILayout.Label("Click I/O de bat/tat -> cho nong -> click 1 / 2 de pha. STOP de dung.",EditorStyles.wordWrappedLabel);
        GUILayout.Label(string.IsNullOrEmpty(description)?"Click coc: lay ra quay / dat lai duoi voi.":"> "+description,EditorStyles.wordWrappedLabel);
        GUILayout.Label(shown.message,EditorStyles.wordWrappedLabel);
        if(!EditorApplication.isPlaying && EspressoEditorPreview.Active && GUILayout.Button("Dung thu - khoi phuc trang thai scene"))EspressoEditorPreview.Stop();
        GUILayout.EndArea();Handles.EndGUI();
        bool click=e.type==EventType.MouseDown && (e.button==0 || e.button==1);
        bool key=e.type==EventType.KeyDown && e.keyCode==KeyCode.E;
        if(target && (click||key)){
            if(!EditorApplication.isPlaying)EspressoEditorPreview.Begin(target);
            if(target.TryUseRay(ray,100f)){e.Use();sceneView.Repaint();}
        }
        if(e.type==EventType.MouseMove)sceneView.Repaint();
    }
}
