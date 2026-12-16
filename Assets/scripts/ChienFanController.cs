using UnityEngine;
using System.Linq;

public class ChienFanController : MonoBehaviour
{
    public Transform fanRoot;
    public bool powered;
    [Range(1, 3)] public int speedLevel = 1;
    public bool oscillating;
    public float[] speeds = { 360f, 720f, 1200f };
    public float acceleration = 600f;
    [Header("Dao dau trai - phai")]
    public float sweepAngle = 40f;
    public float sweepSpeed = 25f;
    [Tooltip("Horizontal hinge axis, relative to the room containing this fan.")]
    public Vector3 oscillationAxis = Vector3.forward;
    public TextMesh statusLabel;
    public Renderer[] buttonFaces;
    public float CurrentSpeed { get; private set; }
    public float RotorAngle { get; private set; }
    public float HeadYaw { get; private set; }
    public Vector3 RotorCenter => center;
    public int BladeCount => parts == null ? 0 : parts.Count(p => p.blade);

    struct Part { public Transform transform; public Vector3 position; public Quaternion rotation; public bool blade; }
    Part[] parts;
    Vector3 center, hinge, spinAxis, swingAxis;
    float phase;

    void Awake()
    {
        if (!fanRoot) { enabled = false; return; }
        var meshes = fanRoot.GetComponentsInChildren<MeshFilter>(true);
        var hub = meshes.FirstOrDefault(m => m.name.StartsWith("Fan_hub"));
        center = hub ? hub.transform.TransformPoint(hub.sharedMesh.bounds.center) : fanRoot.position;
        var mount = meshes.FirstOrDefault(m => m.name.StartsWith("Fan_mount"));
        hinge = mount ? mount.transform.TransformPoint(mount.sharedMesh.bounds.center) - Vector3.up * .035f : fanRoot.position;
        spinAxis = fanRoot.TransformDirection(Vector3.forward).normalized;
        var axis = fanRoot.parent ? fanRoot.parent.TransformDirection(oscillationAxis) : oscillationAxis;
        swingAxis = Vector3.ProjectOnPlane(axis, Vector3.up).normalized;
        if (swingAxis.sqrMagnitude < .1f) swingAxis = Vector3.forward;
        parts = meshes.Where(m => !m.name.StartsWith("Fan_mount")).Select(m => new Part {
            transform=m.transform, position=m.transform.position, rotation=m.transform.rotation,
            blade=m.name.StartsWith("Fan_blade_")
        }).ToArray();
        foreach(var p in parts) p.transform.gameObject.isStatic=false;
        RefreshLabels();
    }

    void Update()
    {
        if (parts == null) return;
        float target=powered ? speeds[Mathf.Clamp(speedLevel-1,0,2)] : 0f;
        CurrentSpeed=Mathf.MoveTowards(CurrentSpeed,target,acceleration*Time.deltaTime);
        RotorAngle=Mathf.Repeat(RotorAngle+CurrentSpeed*Time.deltaTime,360f);
        if(powered && oscillating) phase+=sweepSpeed*Time.deltaTime/Mathf.Max(1f,sweepAngle);
        float desiredYaw=powered && oscillating ? Mathf.Sin(phase)*sweepAngle : 0f;
        HeadYaw=Mathf.MoveTowards(HeadYaw,desiredYaw,sweepSpeed*Time.deltaTime);
        // The ceiling fan points down: swivel about its horizontal mounting hinge,
        // so the whole head visibly turns toward the left and right of the room.
        var head=Quaternion.AngleAxis(HeadYaw,swingAxis);
        var spin=Quaternion.AngleAxis(RotorAngle,spinAxis);
        foreach(var p in parts)
        {
            if(!p.transform)continue;
            var rotation=p.blade ? spin : Quaternion.identity;
            var position=p.blade ? center+rotation*(p.position-center) : p.position;
            p.transform.SetPositionAndRotation(hinge+head*(position-hinge),head*rotation*p.rotation);
        }
    }

    [ContextMenu("Test - Power (Play Mode)")] public void TogglePower(){powered=!powered;RefreshLabels();}
    public void SetSpeed(int level){speedLevel=Mathf.Clamp(level,1,3);powered=true;RefreshLabels();}
    public void Speed1()=>SetSpeed(1);
    public void Speed2()=>SetSpeed(2);
    public void Speed3()=>SetSpeed(3);
    public void CycleSpeed(){if(!powered)SetSpeed(1);else if(speedLevel<3)SetSpeed(speedLevel+1);else TogglePower();}
    [ContextMenu("Test - Swing (Play Mode)")]
    public void ToggleOscillation(){oscillating=!oscillating;if(oscillating)powered=true;RefreshLabels();}
    public void RefreshLabels()
    {
        if(statusLabel)statusLabel.text=name+" | "+(powered ? "SO "+speedLevel : "TAT")+(oscillating ? " | DAO" : "");
        if(buttonFaces==null)return;
        for(int i=0;i<buttonFaces.Length;i++)if(buttonFaces[i])
        {
            bool active=i==0 ? powered : i==4 ? oscillating : powered && i==speedLevel;
            var block=new MaterialPropertyBlock();buttonFaces[i].GetPropertyBlock(block);
            block.SetColor("_BaseColor",active ? new Color(.12f,.62f,.36f) : new Color(.09f,.14f,.18f));
            buttonFaces[i].SetPropertyBlock(block);
        }
    }
}
