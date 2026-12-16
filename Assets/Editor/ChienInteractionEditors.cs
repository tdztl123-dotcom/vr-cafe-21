using UnityEngine;
using UnityEditor;
using System.Linq;

public static class ChienInteractionViews
{
    [MenuItem("Tools/Chien Interactions/View Fan 1 %&F7")]
    static void Fan1()=>Fan("Quat 1");
    [MenuItem("Tools/Chien Interactions/View Fan 2")]
    static void Fan2()=>Fan("Quat 2");
    static void Fan(string name)
    {
        var fan=Object.FindObjectsByType<ChienFanController>(FindObjectsSortMode.None).FirstOrDefault(f=>f.name==name);if(!fan)return;
        Selection.activeObject=fan.gameObject;var view=SceneView.lastActiveSceneView;
        if(view){view.LookAtDirect(fan.fanRoot.position+Vector3.down*.20f,Quaternion.LookRotation(new Vector3(0,1,.25f),Vector3.forward),.65f);view.Focus();}
    }
    [MenuItem("Tools/Chien Interactions/View Lavabo 1 %&F6")]
    static void Tap1()=>Tap("Lavabo 1");
    [MenuItem("Tools/Chien Interactions/View Lavabo 2")]
    static void Tap2()=>Tap("Lavabo 2");
    static void Tap(string name)
    {
        var tap=Object.FindObjectsByType<ChienTapController>(FindObjectsSortMode.None).FirstOrDefault(t=>t.name==name);if(!tap)return;
        Selection.activeObject=tap.gameObject;var view=SceneView.lastActiveSceneView;
        if(view){view.LookAtDirect(tap.lever.position+Vector3.down*.19f,Quaternion.LookRotation(-tap.lever.parent.forward+Vector3.down*.3f,Vector3.up),.55f);view.Focus();}
    }
}

[CustomEditor(typeof(ChienFanController))]
public class ChienFanControllerEditor : Editor
{
    public override void OnInspectorGUI(){DrawDefaultInspector();var fan=(ChienFanController)target;EditorGUILayout.Space();EditorGUILayout.HelpBox("Play Mode: test below. VR Simulator: point at control and press G.",MessageType.Info);using(new EditorGUI.DisabledScope(!Application.isPlaying)){if(GUILayout.Button("BAT / TAT"))fan.TogglePower();EditorGUILayout.BeginHorizontal();if(GUILayout.Button("SO 1"))fan.Speed1();if(GUILayout.Button("SO 2"))fan.Speed2();if(GUILayout.Button("SO 3"))fan.Speed3();EditorGUILayout.EndHorizontal();if(GUILayout.Button("DAO DAU TRAI - PHAI"))fan.ToggleOscillation();EditorGUILayout.LabelField("Current speed",fan.CurrentSpeed.ToString("F0")+" deg/s");}}
}
[CustomEditor(typeof(ChienTapController))]
public class ChienTapControllerEditor : Editor
{
    public override void OnInspectorGUI(){DrawDefaultInspector();using(new EditorGUI.DisabledScope(!Application.isPlaying)){if(GUILayout.Button("BAT / TAT NUOC"))((ChienTapController)target).ToggleFlow();}}
}


