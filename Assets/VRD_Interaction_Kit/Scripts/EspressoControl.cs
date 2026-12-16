using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

public sealed class EspressoControl : MonoBehaviour
{
    public EspressoMachine machine;
    public int action;
    public int group;
    public Transform visual;
    XRSimpleInteractable interaction;
    Vector3 rest;
    float pressed;
    float lastUse = -1;
    Quaternion restRotation;
    Renderer visualRenderer;
    MaterialPropertyBlock visualBlock;
    public string LastXRSource { get; private set; }
    public string Description { get {
        switch(action) {
            case 0: return machine && machine.powered?"Tat nguon may":"Bat nguon may (lam nong 8 giay)";
            case 1: return "Pha 1 shot / 30 ml - voi "+(group+1);
            case 2: return "Pha 2 shot / 60 ml - voi "+(group+1);
            case 3: return "Dung pha - voi "+(group+1);
            case 4: return machine && !machine.Ready?"Voi hoi: bat nguon va cho may nong truoc":machine && machine.steaming?"Dong voi hoi":"Mo voi hoi";
            default: return "Cham nuoc va hat ca phe";
        }
    } }
    void Awake() { if(visual){rest=visual.localPosition;restRotation=visual.localRotation;visualRenderer=visual.GetComponent<Renderer>();visualBlock=new MaterialPropertyBlock();} interaction = GetComponent<XRSimpleInteractable>(); if (interaction){interaction.selectEntered.AddListener(Selected);interaction.activated.AddListener(Activated);} }
    void Selected(SelectEnterEventArgs args) { UseFromXR(args.interactorObject as XRBaseInputInteractor); }
    void Activated(ActivateEventArgs args) { UseFromXR(args.interactorObject as XRBaseInputInteractor); }
    public void UseFromXR(XRBaseInputInteractor hand){if(hand)LastXRSource=hand.name;Use();}
    public void Use() { float now=Application.isPlaying?Time.unscaledTime:Time.realtimeSinceStartup;if (!machine || now - lastUse < .2f) return; lastUse = now; machine.Operate(action, group); pressed = .16f; }
    void Update(){TickVisual(Time.deltaTime);}
    public void TickVisual(float dt) {
        pressed=Mathf.Max(0,pressed-dt);
        if(!visual)return;
        if(action==4)visual.localRotation=restRotation*Quaternion.AngleAxis(machine.steaming?70:0,Vector3.forward);
        else visual.localPosition=rest+(pressed>0?visual.parent.InverseTransformVector(-machine.transform.forward*.002f):Vector3.zero);
        if(action>=1 && action<=3 && visualRenderer){
            bool brewing=machine.remaining[group]>0;
            visualBlock.SetColor("_BaseColor",pressed>0?Color.white:brewing?new Color(1,.55f,.12f):machine.Ready?new Color(.35f,1,.55f):new Color(.65f,.68f,.7f));
            visualRenderer.SetPropertyBlock(visualBlock);
        }
    }
#if UNITY_EDITOR
    public void BeginEditorPreview(){if(visual){rest=visual.localPosition;restRotation=visual.localRotation;visualRenderer=visual.GetComponent<Renderer>();visualBlock=new MaterialPropertyBlock();}lastUse=-1;}
#endif
    void OnDestroy() { if (interaction){interaction.selectEntered.RemoveListener(Selected);interaction.activated.RemoveListener(Activated);} }
}

