using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>Two independent metered brew groups with a shared boiler and steam supply.</summary>
public sealed class EspressoMachine : MonoBehaviour
{
    public Transform[] outlets;
    public Transform[] docks;
    public Transform steamTip;
    public EspressoCup[] cups;
    public Transform[] servingPositions;
    public Renderer powerLamp;
    public TextMesh stateLabel;
    MaterialPropertyBlock lampBlock;
    public float heatSeconds = 8;
    public float water = 2000;
    public float beans = 250;
    public bool powered;
    public float temperature = 20;
    public bool steaming;
    public string message = "Bat cong tac nguon de lam nong may";
    public EspressoCup[] docked = new EspressoCup[2];
    public float[] remaining = new float[2];
    LineRenderer[] streams = new LineRenderer[2];
    LineRenderer[] ripples = new LineRenderer[2];
    LineRenderer[] fullRings = new LineRenderer[2];
    EspressoCup[] fullCups = new EspressoCup[2];
    float[] fullFlash = new float[2];
    TextMesh[] fillLabels = new TextMesh[2];
    ParticleSystem steam;
    AudioSource pump;
    AudioClip hum;
    Texture2D vaporTexture;
    readonly List<Material> ownedMaterials = new List<Material>();
    Camera view;
    float nextInput;
    [Min(.5f)] public float desktopReach = 3f;
    public string hoveredAction;
    bool initialized;
    static float InputTime { get { return Application.isPlaying?Time.unscaledTime:Time.realtimeSinceStartup; } }
    public bool Ready { get { return powered && temperature >= 90; } }
    void Awake()
    {
        if(initialized)return;
        initialized=true;
        view = Camera.main;
        for (int i=0;i<2;i++) {
            streams[i]=MakeLine("Coffee stream "+i,new Color(.46f,.17f,.035f),.007f,12);
            streams[i].endWidth=.0045f;
            ripples[i]=MakeLine("Coffee impact ripples "+i,new Color(.72f,.43f,.17f),.0015f,33);
            fullRings[i]=MakeLine("90 percent auto-stop ring "+i,new Color(.25f,1,.4f),.003f,33);
            var labelObject=new GameObject("Cup fill indicator "+i);labelObject.transform.SetParent(transform,false);
            fillLabels[i]=labelObject.AddComponent<TextMesh>();fillLabels[i].fontSize=44;fillLabels[i].characterSize=.0024f;fillLabels[i].anchor=TextAnchor.MiddleCenter;fillLabels[i].color=new Color(.8f,1,.85f);labelObject.SetActive(false);
        }
        var vapor = new GameObject("Steam vapor"); vapor.transform.SetParent(steamTip,false); vapor.transform.localRotation=Quaternion.Euler(90,0,0);
        steam=vapor.AddComponent<ParticleSystem>(); var main=steam.main; main.playOnAwake=false; main.simulationSpace=ParticleSystemSimulationSpace.World;main.startLifetime=new ParticleSystem.MinMaxCurve(1.1f,1.6f); main.startSpeed=new ParticleSystem.MinMaxCurve(.10f,.17f); main.startSize=new ParticleSystem.MinMaxCurve(.045f,.075f); main.startColor=new Color(1,1,1,.8f); main.maxParticles=180;
        var emission=steam.emission; emission.rateOverTime=60; var shape=steam.shape; shape.shapeType=ParticleSystemShapeType.Cone; shape.angle=18; shape.radius=.006f;
        var sm=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); sm.SetFloat("_Surface",1); sm.SetFloat("_Blend",0); sm.SetInt("_SrcBlend",5); sm.SetInt("_DstBlend",10); sm.SetInt("_ZWrite",0); sm.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); sm.renderQueue=3000; ownedMaterials.Add(sm); steam.GetComponent<ParticleSystemRenderer>().sharedMaterial=sm; steam.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        vaporTexture=new Texture2D(32,32,TextureFormat.RGBA32,false);vaporTexture.wrapMode=TextureWrapMode.Clamp;
        for(int y=0;y<32;y++)for(int x=0;x<32;x++){float r=new Vector2((x-15.5f)/15.5f,(y-15.5f)/15.5f).magnitude;vaporTexture.SetPixel(x,y,new Color(1,1,1,Mathf.Pow(Mathf.Clamp01(1-r),1.2f)));}
        vaporTexture.Apply();sm.SetTexture("_BaseMap",vaporTexture);sm.SetColor("_BaseColor",Color.white);sm.SetOverrideTag("RenderType","Transparent");main.gravityModifier=-.04f;
        var fade=steam.colorOverLifetime;fade.enabled=true;var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(.9f,.12f),new GradientAlphaKey(0,1)});fade.color=gradient;
        var growth=steam.sizeOverLifetime;growth.enabled=true;growth.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.55f),new Keyframe(1,1.8f)));
        pump=gameObject.AddComponent<AudioSource>(); pump.spatialBlend=1; pump.minDistance=.5f; pump.maxDistance=5; pump.loop=true; pump.volume=.08f;
        float[] samples=new float[22050]; for(int i=0;i<samples.Length;i++) samples[i]=Mathf.Sin(i*2*Mathf.PI*70/22050)*.5f+Mathf.Sin(i*2*Mathf.PI*140/22050)*.15f;
        hum=AudioClip.Create("Espresso pump",samples.Length,1,22050,false); hum.SetData(samples,0); pump.clip=hum;
    }
    public void Operate(int action,int group)
    {
        if(action==0) { powered=!powered; if(!powered) StopAll(); message=powered?"Dang lam nong...":"Da tat may"; return; }
        if(action==4) { if(!Ready){message="May chua du nong";return;} steaming=!steaming; message=steaming?"Voi hoi dang mo":"Da dong voi hoi"; return; }
        if(action==5) { if(steaming || remaining[0]>0 || remaining[1]>0){message="Dung may truoc khi cham nuoc";return;} water=2000; beans=250; message="Da cham nuoc va hat ca phe";return; }
        if(group<0 || group>1)return;
        if(action==3){remaining[group]=0;message="Da dung pha";return;}
        if(!Ready){message=powered?"Cho may nong den 90 C":"Hay bat nguon may";return;}
        if(remaining[group]>0){message="Nhom nay dang pha";return;}
        var cup=FindCup(group);
        float dose=action==2?60:30;
        if(!cup){message="Dat coc ngay duoi voi truoc khi pha";return;}
        if(cup.AtLimit){StopAtNinety(group,cup);return;}
        float volume=Mathf.Min(dose,cup.StopVolume-cup.amount);
        if(water<volume || beans<(action==2?18:9)){message="Het nuoc / hat: cham lai tren nap may";return;}
        fullCups[group]=null;beans-=action==2?18:9; remaining[group]=volume; message=action==2?"Dang pha double espresso":"Dang pha espresso";
    }
    public EspressoCup FindCup(int group)
    {
        foreach(var c in cups) if(c && !c.IsHeld && c.Upright && Vector3.Distance(c.Rim,docks[group].position)<.085f)return c;
        return null;
    }
    public void Release(EspressoCup cup) { for(int i=0;i<2;i++)if(docked[i]==cup)docked[i]=null;cup.dock=-1; }
    public void UseCup(EspressoCup cup)
    {
        if(cup.MovingToCounter)return;
        if(cup.IsHeld){message="Tha coc truoc khi dat vao may";return;}
        if(cup.AtLimit){
            if(cup.servingSlot>=0 && servingPositions!=null && cup.servingSlot<servingPositions.Length && Vector3.Distance(cup.transform.position,servingPositions[cup.servingSlot].position)<.08f){message="Coc da o khu vuc nhan ca phe tren quay";return;}
            int slot=FreeServingSlot(cup);if(slot<0){message="Quay dang day coc, hay lay bot coc ra";return;}
            for(int i=0;i<2;i++)if(FindCup(i)==cup)remaining[i]=0;
            Release(cup);cup.MoveToCounter(servingPositions[slot],slot);
            message="Dang dua coc day sang phan quay trong - giu nguyen "+cup.amount.ToString("0")+" ml";return;
        }
        for(int i=0;i<2;i++)if(FindCup(i)==cup) {
            remaining[i]=0;
            Release(cup);
            if(servingPositions!=null && servingPositions.Length>i && servingPositions[i])
                cup.transform.SetPositionAndRotation(servingPositions[i].position,servingPositions[i].rotation);
            else {
                var p=cup.transform.position+transform.forward*.15f;p.y=transform.position.y+.002f;cup.transform.position=p;
            }
            RestCup(cup);
            message="Da lay coc ra quay - "+cup.amount.ToString("0")+" ml. Click coc de dat lai vao may";
            return;
        }
        Release(cup);
        for(int i=0;i<2;i++)if(!FindCup(i)) {
            cup.transform.rotation=docks[i].rotation;
            cup.transform.position+=docks[i].position-cup.Rim;
            RestCup(cup);
            docked[i]=cup;cup.dock=i;message="Da dat coc duoi voi "+(i+1);return;
        }
        message="Ca hai vi tri da co coc";
    }
    int FreeServingSlot(EspressoCup cup){
        if(servingPositions==null)return -1;
        for(int i=0;i<servingPositions.Length;i++){
            if(!servingPositions[i])continue;bool occupied=false;
            foreach(var other in cups)if(other && other!=cup && (other.MovingToCounter&&other.servingSlot==i || Vector3.Distance(other.transform.position,servingPositions[i].position)<.09f)){occupied=true;break;}
            if(!occupied)return i;
        }
        return -1;
    }
    static void RestCup(EspressoCup cup){var body=cup.GetComponent<Rigidbody>();if(body){body.linearVelocity=Vector3.zero;body.angularVelocity=Vector3.zero;body.Sleep();}}
    void Update()
    {
        Tick(Time.deltaTime);
#if UNITY_EDITOR
        // Scene-view events have their own camera ray; do not also process stale Game-view coordinates.
        if(UnityEditor.EditorWindow.focusedWindow is UnityEditor.SceneView)return;
#endif
        Vector2 pointer=Mouse.current!=null?Mouse.current.position.ReadValue():new Vector2(Screen.width/2f,Screen.height/2f);
        view=InputCamera(pointer);
        if(!view || InputTime<nextInput)return;
        Ray ray=Cursor.lockState!=CursorLockMode.Locked ? view.ScreenPointToRay(pointer):view.ViewportPointToRay(new Vector3(.5f,.5f));
        hoveredAction=TargetDescription(ray,desktopReach);
        bool use=Keyboard.current!=null && Keyboard.current.eKey.wasPressedThisFrame;
        bool click=Mouse.current!=null && (Mouse.current.leftButton.wasPressedThisFrame || Mouse.current.rightButton.wasPressedThisFrame);
        if(!use&&!click)return;
        if(TryUseRay(ray,desktopReach))return;
        if(use && TryUseRay(view.ViewportPointToRay(new Vector3(.5f,.5f)),desktopReach))return;
        if(use)foreach(var xrRay in FindObjectsByType<XRRayInteractor>(FindObjectsSortMode.None)) {
            if(!xrRay.isActiveAndEnabled || !xrRay.TryGetCurrent3DRaycastHit(out var hit))continue;
            if(UseHit(hit.collider)){nextInput=InputTime+.2f;return;}
        }
    }
    public static Camera InputCamera(Vector2 pointer)
    {
        if(UnityEngine.XR.XRSettings.isDeviceActive && Camera.main)return Camera.main;
        Camera selected=null;
        foreach(var camera in Camera.allCameras) {
            if(!camera.isActiveAndEnabled || camera.cameraType!=CameraType.Game || camera.targetTexture || camera.targetDisplay!=0 || !camera.pixelRect.Contains(pointer))continue;
            if(!selected || camera.depth>selected.depth || (camera.depth==selected.depth && camera==Camera.main))selected=camera;
        }
        return selected?selected:Camera.main;
    }
    public bool TryUseRay(Ray ray,float reach)
    {
        if(InputTime<nextInput)return false;
        if(!Physics.Raycast(ray,out var hit,reach,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))return false;
        if(!UseHit(hit.collider))return false;
        nextInput=InputTime+.2f;
        return true;
    }
    bool UseHit(Collider collider)
    {
        var control=collider.GetComponentInParent<EspressoControl>();
        if(control && control.machine==this){control.Use();return true;}
        var cup=collider.GetComponentInParent<EspressoCup>();
        if(cup && cup.machine==this){cup.Use();return true;}
        return false;
    }
    public string TargetDescription(Ray ray,float reach)
    {
        if(!Physics.Raycast(ray,out var hit,reach,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))return null;
        var control=hit.collider.GetComponentInParent<EspressoControl>();
        if(control && control.machine==this)return control.Description;
        var cup=hit.collider.GetComponentInParent<EspressoCup>();
        if(cup && cup.machine==this)return cup.AtLimit?"Dua coc day sang phan quay trong":(FindCup(0)==cup || FindCup(1)==cup)?"Lay coc ra quay (giu nguyen ca phe)":"Dat coc duoi voi pha";
        return null;
    }
    public void Tick(float dt)
    {
        temperature=Mathf.MoveTowards(temperature,powered?94:20,dt*(powered?74/heatSeconds:2));
        for(int i=0;i<2;i++) {
            if(streams[i]) streams[i].enabled=false;
            if(ripples[i])ripples[i].enabled=false;
            fullFlash[i]=Mathf.Max(0,fullFlash[i]-dt);
            var displayed=FindCup(i);
            DrawFillFeedback(i,displayed);
            if(remaining[i]<=0)continue;
            var c=displayed;
            if(!Ready || !c || water<=0){remaining[i]=0;message="Da dung: kiem tra coc, nuoc va nhiet do";continue;}
            if(c.AtLimit){StopAtNinety(i,c);continue;}
            float added=c.Fill(Mathf.Min(remaining[i],Mathf.Min(dt*6,water)));remaining[i]-=added;water-=added;
            c.RefreshLiquid();
            if(c.AtLimit){StopAtNinety(i,c);DrawFillFeedback(i,c);continue;}
            if(remaining[i]<=.001f){remaining[i]=0;message="Pha xong - moi lay coc";continue;}
            DrawFlow(i,c);
        }
        if(steaming && (!Ready || water<=0))steaming=false;
        if(steaming)water=Mathf.Max(0,water-dt*4);
        if(steam){if(steaming&&!steam.isPlaying)steam.Play();else if(!steaming&&steam.isPlaying)steam.Stop();}
        if(pump && Application.isPlaying){bool run=remaining[0]>0||remaining[1]>0||steaming;if(run&&!pump.isPlaying)pump.Play();else if(!run&&pump.isPlaying)pump.Stop();}
        if(stateLabel) stateLabel.text=(powered?(Ready?"SAN SANG":"LAM NONG")+"  "+temperature.ToString("0")+" C":"TAT NGUON")+"\n"+water.ToString("0")+" ml | "+beans.ToString("0")+" g";
        if(powerLamp){var block=lampBlock ?? (lampBlock=new MaterialPropertyBlock());block.SetColor("_BaseColor",!powered?Color.gray:Ready?Color.green:new Color(1,.45f,0));powerLamp.SetPropertyBlock(block);}
    }
    LineRenderer MakeLine(string name,Color color,float width,int count){
        var go=new GameObject(name);go.transform.SetParent(transform,false);var line=go.AddComponent<LineRenderer>();
        line.useWorldSpace=true;line.positionCount=count;line.startWidth=line.endWidth=width;line.numCapVertices=4;
        line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;line.receiveShadows=false;
        var mat=new Material(Shader.Find("Universal Render Pipeline/Unlit"));mat.SetColor("_BaseColor",color);ownedMaterials.Add(mat);line.sharedMaterial=mat;line.enabled=false;return line;
    }
    void DrawFlow(int group,EspressoCup cup){
        var line=streams[group];if(!line)return;
        Vector3 start=outlets[group].position,end=cup.LiquidSurface;
        for(int p=0;p<line.positionCount;p++){float t=p/(float)(line.positionCount-1);var wobble=transform.right*(Mathf.Sin(InputTime*23+t*15)*.0006f*Mathf.Sin(t*Mathf.PI));line.SetPosition(p,Vector3.Lerp(start,end,t)+wobble);}
        line.enabled=true;
        DrawRing(ripples[group],end+Vector3.up*.0005f,.004f+.014f*Mathf.Repeat(InputTime*3,1));
    }
    static void DrawRing(LineRenderer line,Vector3 center,float radius){
        if(!line)return;line.enabled=true;for(int p=0;p<line.positionCount;p++){float a=p*2*Mathf.PI/(line.positionCount-1);line.SetPosition(p,center+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*radius);}
    }
    void StopAtNinety(int group,EspressoCup cup){
        remaining[group]=0;fullCups[group]=cup;fullFlash[group]=3f;
        if(streams[group])streams[group].enabled=false;if(ripples[group])ripples[group].enabled=false;
        message="COC "+(group+1)+" DAT 90% - DA TU NGAT BOM";
    }
    void DrawFillFeedback(int group,EspressoCup cup){
        var full=fullCups[group];if(fullRings[group])fullRings[group].enabled=false;
        if(full && full.AtLimit){
            bool flash=fullFlash[group]<=0 || Mathf.Repeat(fullFlash[group],.4f)<.25f;
            if(flash)DrawRing(fullRings[group],full.Rim+Vector3.up*.004f,full.radius*1.1f);
        }
        var label=fillLabels[group];if(!label)return;
        label.gameObject.SetActive(cup);if(!cup)return;
        label.text=(cup.amount/Mathf.Max(.01f,cup.capacity)*100).ToString("0")+"%"+(cup.AtLimit?" - TU NGAT":"");label.color=cup.AtLimit?new Color(.25f,1,.4f):new Color(.8f,1,.85f);
        label.transform.position=cup.Rim+transform.right*.052f+Vector3.up*.018f;
        Camera labelCamera=Camera.main;
#if UNITY_EDITOR
        if((!Application.isPlaying || UnityEditor.EditorWindow.focusedWindow is UnityEditor.SceneView) && UnityEditor.SceneView.lastActiveSceneView)labelCamera=UnityEditor.SceneView.lastActiveSceneView.camera;
#endif
        if(labelCamera)label.transform.rotation=labelCamera.transform.rotation;
    }
    void StopAll(){remaining[0]=remaining[1]=0;steaming=false;}
    void OnDisable(){StopAll();if(pump)pump.Stop();if(steam)steam.Stop();foreach(var s in streams)if(s)s.enabled=false;foreach(var s in ripples)if(s)s.enabled=false;foreach(var s in fullRings)if(s)s.enabled=false;foreach(var label in fillLabels)if(label)label.gameObject.SetActive(false);}
    static void DisposeObject(Object obj){if(!obj)return;if(Application.isPlaying)Destroy(obj);else DestroyImmediate(obj);}
    void OnDestroy(){foreach(var m in ownedMaterials)DisposeObject(m);DisposeObject(hum);DisposeObject(vaporTexture);}
#if UNITY_EDITOR
    public void BeginEditorPreview(){Awake();foreach(var c in GetComponentsInChildren<EspressoControl>())c.BeginEditorPreview();}
    public void TickEditorPreview(float dt){
        Tick(dt);foreach(var c in cups)if(c){c.TickTransfer(dt);c.RefreshLiquid();}foreach(var c in GetComponentsInChildren<EspressoControl>())c.TickVisual(dt);
        if(steam){
            if(steaming){steam.Play();steam.Simulate(dt,true,false,false);}
            else {steam.Stop(true,ParticleSystemStopBehavior.StopEmitting);if(steam.particleCount>0)steam.Simulate(dt,true,false,false);}
        }
    }
    public void EndEditorPreview(){
        OnDisable();foreach(var line in streams)if(line)DisposeObject(line.gameObject);
        foreach(var line in ripples)if(line)DisposeObject(line.gameObject);foreach(var line in fullRings)if(line)DisposeObject(line.gameObject);foreach(var label in fillLabels)if(label)DisposeObject(label.gameObject);
        if(steam)DisposeObject(steam.gameObject);if(pump)DisposeObject(pump);
        foreach(var m in ownedMaterials)DisposeObject(m);ownedMaterials.Clear();DisposeObject(hum);DisposeObject(vaporTexture);
        hum=null;vaporTexture=null;steam=null;pump=null;streams=new LineRenderer[2];ripples=new LineRenderer[2];fullRings=new LineRenderer[2];fillLabels=new TextMesh[2];fullCups=new EspressoCup[2];fullFlash=new float[2];initialized=false;nextInput=0;
    }
#endif
    void OnGUI()
    {
        if(!view || (string.IsNullOrEmpty(hoveredAction) && Vector3.Distance(view.transform.position,transform.position)>3))return;
        GUI.Box(new Rect(20,20,480,135),"MAY ESPRESSO  |  "+(powered?temperature.ToString("0")+" C":"OFF"));
        GUI.Label(new Rect(35,48,450,25),"Nuoc: "+water.ToString("0")+" ml   |   Hat: "+beans.ToString("0")+" g");
        GUI.Label(new Rect(35,73,450,25),message);
        GUI.Label(new Rect(35,99,450,48),(string.IsNullOrEmpty(hoveredAction)?"Tro vao nut / coc":hoveredAction)+"\nClick trai/phai hoac E | VR: trigger / grab coc");
    }
}


