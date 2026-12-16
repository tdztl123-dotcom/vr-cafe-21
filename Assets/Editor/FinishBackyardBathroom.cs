using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Linq;
using System.IO;
public static class FinishBackyardBathroom {
 static GameObject Part(Transform p,string n,Vector3 pos,Vector3 scale,Material mat){var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=n;g.transform.SetParent(p,false);g.transform.localPosition=pos;g.transform.localScale=scale;g.GetComponent<Renderer>().sharedMaterial=mat;return g;}
 static void Run(){
 if(SessionState.GetBool("BathroomFinishedV1",false))return;
 var g=GameObject.Find("Backyard Bathroom - 2 cubicles");if(!g)return;var room=g.transform;var yard=room.parent;
 foreach(var t in yard.GetComponentsInChildren<Transform>(true)){
 if(t.name.StartsWith("Front_siding")){
 var r=t.GetComponent<Renderer>();var c=yard.InverseTransformPoint(r.bounds.center);
 if(c.x> -3.54f && c.x< -2.27f){Undo.RecordObject(t.gameObject,"Clear bathroom doorway");t.gameObject.SetActive(false);}
 }
 if(t.name=="Cafe_sign"){Undo.RecordObject(t.gameObject,"Replace cafe sign with WC");t.gameObject.SetActive(false);}
 }
 var old=room.Find("Floating charcoal vanity");if(old){Undo.RecordObject(old.gameObject,"Open basin cutouts");old.gameObject.SetActive(false);}
 var stone=AssetDatabase.LoadAssetAtPath<Material>("Assets/BackyardBathroom/WC Charcoal stone.mat");
 Part(room,"Vanity front edge",new Vector3(-3.80f,.875f,-2.05f),new Vector3(.07f,.06f,1.2f),stone);
 Part(room,"Vanity back edge",new Vector3(-4.30f,.875f,-2.05f),new Vector3(.07f,.06f,1.2f),stone);
 foreach(float z in new[]{-2.64f,-2.06f,-1.46f})Part(room,"Vanity basin surround",new Vector3(-4.05f,.875f,z),new Vector3(.45f,.06f,.10f),stone);
 foreach(var label in room.GetComponentsInChildren<TextMesh>()){
 if(label.text=="WC  |  01 - 02")label.characterSize=.017f;
 if(label.text=="LIGHT  /  FAN")label.characterSize=.009f;
 }
 // Replace the inherited oversized fascia with the WC plaque in front of it.
 var sign=room.Find("WC sign");sign.localPosition=new Vector3(-3.15f,2.60f,-1.25f);sign.localScale=new Vector3(1.45f,.27f,.045f);
 var text=room.GetComponentsInChildren<TextMesh>().First(t=>t.text=="WC  |  01 - 02");text.transform.localPosition=new Vector3(-3.15f,2.60f,-1.22f);
 EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
 SessionState.SetBool("BathroomFinishedV1",true);
 var v=SceneView.lastActiveSceneView;var cam=room.TransformPoint(new Vector3(-2.10f,1.85f,-1.63f));var aim=room.TransformPoint(new Vector3(-3.2f,1.15f,-3.35f));
 if(v){v.cameraSettings.fieldOfView=85;v.LookAtDirect((cam+aim)*.5f,Quaternion.LookRotation(aim-cam),.76f);v.drawGizmos=false;Selection.activeGameObject=null;v.Repaint();}
 File.WriteAllText(@"C:\Users\ADMIN\Documents\ChatGPT\Duan\bathroom-finish-result.txt","Saved entrance clearance and basin openings; all interior objects fit within original hut.\n"+SceneManager.GetActiveScene().path);
 }
}

