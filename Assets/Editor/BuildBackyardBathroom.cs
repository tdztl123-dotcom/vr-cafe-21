using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.IO;
using System.Collections.Generic;
using System.Linq;

public static class BuildBackyardBathroom {
 const string Folder="Assets/BackyardBathroom";
 static Transform room; static Material ceramic,stone,wall,metal,dark,partition,glass,glow,grout;
 static int meshId;
 static void Auto(){ if(!SessionState.GetBool("BackyardBathroomBuiltV1",false) && !EditorApplication.isPlayingOrWillChangePlaymode) Build(); }
 static Material Mat(string n,Color c,float metallic=0,float smooth=.35f){
 var m=new Material(Shader.Find("Universal Render Pipeline/Lit")); m.name=n;m.color=c;m.SetFloat("_Metallic",metallic);m.SetFloat("_Smoothness",smooth); AssetDatabase.CreateAsset(m,Folder+"/"+n+".mat");return m; }
 static GameObject Group(string n,Transform p,Vector3 pos){var g=new GameObject(n);g.transform.SetParent(p,false);g.transform.localPosition=pos;return g;}
 static GameObject Shape(string n,PrimitiveType type,Transform p,Vector3 pos,Vector3 scale,Material m){
 var g=GameObject.CreatePrimitive(type);g.name=n;g.transform.SetParent(p,false);g.transform.localPosition=pos;g.transform.localScale=scale;g.GetComponent<Renderer>().sharedMaterial=m;return g; }
 static GameObject Box(string n,Transform p,float x,float y,float z,float sx,float sy,float sz,Material m){return Shape(n,PrimitiveType.Cube,p,new Vector3(x,y,z),new Vector3(sx,sy,sz),m);}
 static void Label(string text,Transform p,Vector3 pos,float size,Color color,Vector3 rot){
 var g=Group("Label "+text,p,pos);g.transform.localEulerAngles=rot;var t=g.AddComponent<TextMesh>();t.text=text;t.fontSize=64;t.characterSize=size;t.anchor=TextAnchor.MiddleCenter;t.color=color;
 }
 // Closed elliptical surface of revolution. Profile traverses the outside and returns down the inside.
 static GameObject Bowl(string n,Transform p,Vector3 pos,float rx,float rz,Vector2[] profile,Material m){
 int count=64;var v=new List<Vector3>();var tri=new List<int>();
 for(int j=0;j<profile.Length;j++)for(int i=0;i<count;i++){float a=i*Mathf.PI*2/count;v.Add(new Vector3(Mathf.Cos(a)*rx*profile[j].x,profile[j].y,Mathf.Sin(a)*rz*profile[j].x));}
 for(int j=0;j<profile.Length-1;j++)for(int i=0;i<count;i++){int a=j*count+i,b=j*count+(i+1)%count,c=b+count,d=a+count;tri.AddRange(new[]{a,d,b,b,d,c});}
 var mesh=new Mesh();mesh.name=n;mesh.SetVertices(v);mesh.SetTriangles(tri,0);mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,Folder+"/Mesh_"+(meshId++)+".asset");
 var g=Group(n,p,pos);g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=m;return g;
 }
 static void Cylinder(string n,Transform p,Vector3 pos,Vector3 scale,Material m,Vector3 rot){var g=Shape(n,PrimitiveType.Cylinder,p,pos,scale,m);g.transform.localEulerAngles=rot;}
 static void Toilet(Transform p){
 Shape("Pedestal",PrimitiveType.Capsule,p,new Vector3(0,.24f,-.01f),new Vector3(.30f,.19f,.42f),ceramic);
 Bowl("Porcelain open bowl",p,new Vector3(0,0,.08f),.205f,.285f,new[]{new Vector2(.35f,.20f),new Vector2(.74f,.28f),new Vector2(1,.42f),new Vector2(1,.445f),new Vector2(.82f,.445f),new Vector2(.74f,.37f),new Vector2(.3f,.27f),new Vector2(0,.27f)},ceramic);
 Bowl("Oval toilet seat",p,new Vector3(0,0,.08f),.214f,.294f,new[]{new Vector2(.83f,.447f),new Vector2(1,.447f),new Vector2(1,.475f),new Vector2(.83f,.475f),new Vector2(.83f,.447f)},ceramic);
 Box("Cistern",p,0,.64f,-.22f,.38f,.44f,.17f,ceramic);Box("Cistern lid",p,0,.871f,-.22f,.40f,.035f,.19f,ceramic);
 Cylinder("Dual flush button",p,new Vector3(0,.893f,-.22f),new Vector3(.055f,.006f,.055f),metal,Vector3.zero);
 Box("Upright seat lid",p,0,.66f,-.115f,.36f,.36f,.026f,ceramic);
 Cylinder("Paper roll",p,new Vector3(.43f,.68f,.03f),new Vector3(.11f,.065f,.11f),ceramic,new Vector3(0,0,90));
 Box("Paper holder",p,.43f,.68f,-.025f,.16f,.025f,.12f,metal);
 }
 static void Sink(Transform p){
 Bowl("Inset wash basin",p,new Vector3(0,0,0),.23f,.19f,new[]{new Vector2(.4f,.65f),new Vector2(.8f,.74f),new Vector2(1,.88f),new Vector2(1,.91f),new Vector2(.87f,.91f),new Vector2(.75f,.80f),new Vector2(.25f,.725f),new Vector2(0,.725f)},ceramic);
 Cylinder("Drain",p,new Vector3(0,.732f,0),new Vector3(.042f,.003f,.042f),metal,Vector3.zero);
 Cylinder("Faucet stem",p,new Vector3(0,1.015f,-.215f),new Vector3(.035f,.11f,.035f),metal,Vector3.zero);
 Cylinder("Faucet spout",p,new Vector3(0,1.108f,-.15f),new Vector3(.035f,.07f,.035f),metal,new Vector3(90,0,0));
 Box("Mixer lever",p,.03f,1.12f,-.215f,.09f,.018f,.035f,metal);
 Cylinder("Soap dispenser",p,new Vector3(.19f,1.005f,-.17f),new Vector3(.055f,.075f,.055f),wall,Vector3.zero);Box("Soap pump",p,.19f,1.09f,-.16f,.06f,.02f,.03f,metal);
 Box("Mirror frame",p,0,1.65f,-.268f,.51f,.76f,.035f,dark);Box("Mirror glass",p,0,1.65f,-.243f,.475f,.725f,.012f,glass);
 Box("Mirror top light",p,0,2.085f,-.21f,.45f,.035f,.06f,glow);
 Cylinder("Waste pipe",p,new Vector3(0,.52f,0),new Vector3(.04f,.20f,.04f),metal,Vector3.zero);
 }
 static void Fan(Transform p,float x){
 var f=Group("Exhaust fan",p,new Vector3(x,2.38f,-3.965f));Box("Housing",f.transform,0,0,0,.35f,.35f,.07f,ceramic);
 Cylinder("Dark vent",f.transform,new Vector3(0,0,.045f),new Vector3(.29f,.012f,.29f),dark,new Vector3(90,0,0));
 var rotor=Group("Fan rotor",f.transform,new Vector3(0,0,.065f));
 for(int i=0;i<4;i++){var b=Box("Blade",rotor.transform,0,.075f,0,.065f,.13f,.015f,metal);b.transform.RotateAround(rotor.transform.position,rotor.transform.forward,i*90);}
 Cylinder("Hub",f.transform,new Vector3(0,0,.08f),new Vector3(.06f,.018f,.06f),ceramic,new Vector3(90,0,0));
 for(int i=-3;i<=3;i++)Box("Safety grille",f.transform,i*.037f,0,.10f,.008f,.29f,.008f,ceramic);
 }
 static void LightAt(float x,float z){
 Cylinder("Ceiling LED housing",room,new Vector3(x,2.70f,z),new Vector3(.32f,.025f,.32f),dark,Vector3.zero);
 Cylinder("LED diffuser",room,new Vector3(x,2.668f,z),new Vector3(.29f,.008f,.29f),glow,Vector3.zero);
 var go=Group("Warm interior light",room,new Vector3(x,2.5f,z));var l=go.AddComponent<Light>();l.type=LightType.Point;l.color=new Color(1,.91f,.78f);l.intensity=1.8f;l.range=3.5f;l.shadows=LightShadows.None;
 }
 [MenuItem("Tools/Backyard/Build bathroom")]
 static void Build(){
 if(GameObject.Find("Backyard Bathroom - 2 cubicles")){SessionState.SetBool("BackyardBathroomBuiltV1",true);return;}
 var roots=SceneManager.GetActiveScene().GetRootGameObjects();var yard=roots.FirstOrDefault(g=>g.name=="chiến");if(!yard)return;
 var core=yard.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="Hut_core");if(!core)return;
 Directory.CreateDirectory(Folder);AssetDatabase.Refresh();
 File.Copy(SceneManager.GetActiveScene().path,Folder+"/SampleScene_before_bathroom.backup",false);
 ceramic=Mat("WC Porcelain",new Color(.91f,.93f,.91f),0,.8f);stone=Mat("WC Charcoal stone",new Color(.065f,.075f,.075f),.1f,.62f);wall=Mat("WC Warm grey tile",new Color(.67f,.67f,.62f));metal=Mat("WC Brushed chrome",new Color(.65f,.71f,.72f),.9f,.8f);dark=Mat("WC Graphite",new Color(.055f,.067f,.066f));partition=Mat("WC Sage partition",new Color(.42f,.51f,.47f),.05f,.45f);glass=Mat("WC Mirror",new Color(.83f,.91f,.94f),1,.99f);grout=Mat("WC Grout",new Color(.38f,.39f,.37f));glow=Mat("WC LED",new Color(1,.94f,.8f));glow.EnableKeyword("_EMISSION");glow.SetColor("_EmissionColor",new Color(1,.86f,.62f)*2);
 var group=new GameObject("Backyard Bathroom - 2 cubicles");room=group.transform;room.SetParent(yard.transform,false);
 Undo.RegisterCreatedObjectUndo(group,"Add backyard bathroom");
 Undo.RecordObject(core.gameObject,"Hollow hut");core.gameObject.SetActive(false);
 foreach(var t in yard.GetComponentsInChildren<Transform>(true)) if(t.name=="Door_panel"||t.name=="Door_handle"||t.name=="Door_frame.001"){Undo.RecordObject(t.gameObject,"Open entrance");t.gameObject.SetActive(false);}
 Box("Tiled floor",room,-3.15f,.06f,-2.75f,2.58f,.10f,2.68f,wall);
 Box("Back tiled wall",room,-3.15f,1.45f,-4.04f,2.6f,2.9f,.1f,wall);
 Box("Left tiled wall",room,-4.40f,1.45f,-2.75f,.1f,2.9f,2.65f,wall);
 Box("Right tiled wall",room,-1.90f,1.45f,-2.75f,.1f,2.9f,2.65f,wall);
 Box("Front left wall",room,-3.95f,1.45f,-1.44f,.9f,2.9f,.1f,wall);Box("Front right wall",room,-2.15f,1.45f,-1.44f,.5f,2.9f,.1f,wall);Box("Entrance lintel",room,-2.9f,2.69f,-1.44f,1.1f,.42f,.1f,wall);
 Box("Ceiling",room,-3.15f,2.78f,-2.75f,2.5f,.06f,2.55f,ceramic);
 for(float x=-4.35f;x<-1.9f;x+=.5f)Box("Floor grout",room,x,.112f,-2.75f,.008f,.002f,2.55f,grout);
 for(float z=-4;z<-1.45f;z+=.5f)Box("Floor grout",room,-3.15f,.113f,z,2.5f,.002f,.008f,grout);
 for(float y=.6f;y<2.8f;y+=.5f){Box("Back tile joint",room,-3.15f,y,-3.984f,2.45f,.008f,.003f,grout);Box("Side tile joint",room,-4.344f,y,-2.75f,.003f,.008f,2.5f,grout);}
 Box("Centre cubicle divider",room,-3.15f,1.22f,-3.37f,.055f,2.10f,1.23f,partition);
 for(int i=0;i<2;i++){
 float x=-3.75f+i*1.2f;var stall=Group("Cubicle "+(i+1),room,new Vector3(x,.11f,-3.62f));Toilet(stall.transform);
 Box("Door jamb left",room,x-.52f,1.22f,-2.73f,.11f,2.1f,.055f,partition);Box("Door jamb right",room,x+.52f,1.22f,-2.73f,.11f,2.1f,.055f,partition);
 Box("Cubicle top rail",room,x,2.30f,-2.73f,1.19f,.045f,.06f,metal);
 var hinge=Group("Cubicle door hinge "+(i+1),room,new Vector3(x-.46f,0,-2.73f));
 Box("Cubicle door",hinge.transform,.43f,1.22f,0,.85f,2.04f,.045f,partition);Box("Chrome latch",hinge.transform,.76f,1.18f,.037f,.07f,.035f,.025f,metal);
 Label("0"+(i+1),hinge.transform,new Vector3(.43f,1.95f,.028f),.055f,Color.white,new Vector3(0,180,0));hinge.transform.localEulerAngles=new Vector3(0,i==0?48:32,0);
 for(int j=0;j<2;j++)Cylinder("Adjustable metal foot",room,new Vector3(x+(j==0?-.52f:.52f),.14f,-2.73f),new Vector3(.035f,.08f,.035f),metal,Vector3.zero);
 Fan(room,x);LightAt(x,-3.35f);
 }
 Box("Floating charcoal vanity",room,-4.06f,.90f,-2.05f,.55f,.065f,1.18f,stone);
 for(int i=0;i<2;i++){var sink=Group("Washbasin and mirror "+(i+1),room,new Vector3(-4.04f,0,-2.36f+i*.60f));sink.transform.localEulerAngles=new Vector3(0,90,0);Sink(sink.transform);}
 LightAt(-2.8f,-2.05f);
 Box("Switch plate",room,-2.12f,1.28f,-1.507f,.22f,.13f,.025f,ceramic);
 for(int i=0;i<3;i++)Box(i==2?"Fan switch":"Light switch "+(i+1),room,-2.19f+i*.07f,1.28f,-1.526f,.048f,.09f,.02f,dark);
 Label("LIGHT  /  FAN",room,new Vector3(-2.12f,1.40f,-1.515f),.018f,Color.black,Vector3.zero);
 var entry=Group("Entrance open door hinge",room,new Vector3(-3.43f,0,-1.37f));Box("Cedar entrance door",entry.transform,.50f,1.24f,0,.98f,2.30f,.045f,partition);Box("Entrance handle",entry.transform,.87f,1.14f,.05f,.025f,.16f,.04f,metal);entry.transform.localEulerAngles=new Vector3(0,-105,0);
 Box("WC sign",room,-2.9f,2.65f,-1.33f,.9f,.20f,.035f,dark);Label("WC  |  01 - 02",room,new Vector3(-2.9f,2.65f,-1.305f),.045f,Color.white,new Vector3(0,180,0));
 var probe=Group("Interior reflection probe",room,new Vector3(-3.15f,1.5f,-2.75f)).AddComponent<ReflectionProbe>();probe.mode=UnityEngine.Rendering.ReflectionProbeMode.Realtime;probe.refreshMode=UnityEngine.Rendering.ReflectionProbeRefreshMode.OnAwake;probe.size=new Vector3(2.5f,2.7f,2.6f);probe.resolution=128;probe.boxProjection=true;
 AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());SessionState.SetBool("BackyardBathroomBuiltV1",true);
 Selection.activeGameObject=group;
 var view=SceneView.lastActiveSceneView;if(view){view.LookAt(room.TransformPoint(new Vector3(-3.1f,1.3f,-3.0f)),Quaternion.LookRotation(room.TransformDirection(new Vector3(-.35f,-.16f,-1))),2.1f);}
 File.WriteAllText(@"C:\Users\ADMIN\Documents\ChatGPT\Duan\bathroom-build-result.txt","Built and saved "+SceneManager.GetActiveScene().path+"\n2 cubicles, 2 toilets, 2 sinks, 2 mirrors, 2 exhaust fans, 3 ceiling lights, 3 switches. Backup: "+Folder+"/SampleScene_before_bathroom.backup");
 }
}

