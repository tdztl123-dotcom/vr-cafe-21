using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public sealed class EspressoCup : MonoBehaviour
{
    public EspressoMachine machine;
    public Transform liquid;
    public float capacity = 180;
    public float amount;
    public float bottom;
    public float top;
    public float radius;
    public int dock = -1;
    public int servingSlot = -1;
    bool movingToCounter;
    Vector3 moveStart,moveEnd;
    Quaternion moveRotation;
    float moveTime;
    bool oldKinematic,oldGrabEnabled;
    public bool MovingToCounter {get{return movingToCounter;}}
    public Vector3 homePosition;
    public Quaternion homeRotation = Quaternion.identity;
    public bool IsHeld { get { var grab = GetComponent<XRGrabInteractable>(); return grab && grab.isSelected; } }
    public Vector3 Rim { get { return transform.TransformPoint(new Vector3(0, top, 0)); } }
    public bool Upright { get { return Vector3.Dot(transform.up, Vector3.up) > .9f; } }
    public float StopVolume { get { return Mathf.Max(0,capacity)*.9f; } }
    public bool AtLimit { get { return amount>=StopVolume-.001f; } }
    public Vector3 LiquidSurface { get { return transform.TransformPoint(new Vector3(0,Mathf.Lerp(bottom,top-.008f,Mathf.Clamp01(amount/capacity))+.001f,0)); } }
    void Update()
    {
        TickTransfer(Time.deltaTime);
        if (IsHeld && dock >= 0) machine.Release(this);
        if(IsHeld)servingSlot=-1;
        if(transform.position.y < machine.transform.position.y - 1f && !IsHeld) {
            transform.SetPositionAndRotation(homePosition,homeRotation);
            var body=GetComponent<Rigidbody>();if(body){body.linearVelocity=Vector3.zero;body.angularVelocity=Vector3.zero;}
        }
        if (Vector3.Dot(transform.up, Vector3.up) < .65f) amount = Mathf.Max(0, amount - Time.deltaTime * 90);
        RefreshLiquid();
    }
    public void RefreshLiquid(){if(liquid){liquid.gameObject.SetActive(amount>.1f);var p=liquid.localPosition;p.y=Mathf.Lerp(bottom,top-.008f,Mathf.Clamp01(amount/capacity));liquid.localPosition=p;}}
    public float Fill(float ml) { float added=Mathf.Clamp(ml,0,Mathf.Max(0,StopVolume-amount));amount+=added;return added; }
    public void Use() { machine.UseCup(this); }
    public void MoveToCounter(Transform destination,int slot){
        if(movingToCounter || IsHeld)return;
        servingSlot=slot;moveStart=transform.position;moveEnd=destination.position;moveRotation=destination.rotation;moveTime=0;movingToCounter=true;
        var body=GetComponent<Rigidbody>();oldKinematic=body.isKinematic;if(!body.isKinematic){body.linearVelocity=Vector3.zero;body.angularVelocity=Vector3.zero;}body.isKinematic=true;
        var grab=GetComponent<XRGrabInteractable>();oldGrabEnabled=grab.enabled;grab.enabled=false;
    }
    public void TickTransfer(float dt){
        if(!movingToCounter)return;
        moveTime+=dt;float t=Mathf.Clamp01(moveTime/.65f);float smooth=t*t*(3-2*t);
        transform.SetPositionAndRotation(Vector3.Lerp(moveStart,moveEnd,smooth)+Vector3.up*(Mathf.Sin(t*Mathf.PI)*.13f),moveRotation);
        if(t>=1){CancelTransfer();var body=GetComponent<Rigidbody>();body.Sleep();}
    }
    public void CancelTransfer(){if(!movingToCounter)return;movingToCounter=false;var body=GetComponent<Rigidbody>();if(body)body.isKinematic=oldKinematic;var grab=GetComponent<XRGrabInteractable>();if(grab)grab.enabled=oldGrabEnabled;}
    void OnDisable(){CancelTransfer();}
}
