using UnityEngine;
using System;

/// <summary>Moves the imported koi as complete hierarchies inside the actual pond surface.</summary>
public class KoiPondSwimmer : MonoBehaviour
{
    [Serializable] public class Fish
    {
        public Transform root, tail;
        public Vector3 localForward, tailPivot, localUp;
        [NonSerialized] public Vector3 target, tailPosition;
        [NonSerialized] public Quaternion tailRotation;
        [NonSerialized] public float speed, timer, phase, depth;
    }
    public MeshFilter waterSurface;
    [HideInInspector] public Vector3[] pondVertices;
    [HideInInspector] public int[] pondTriangles;
    public Fish[] fish;
    [Min(0.01f)] public float minSpeed = .13f, maxSpeed = .24f;
    [Min(1)] public float turnSpeed = 65f;
    [Min(.01f)] public float shoreClearance = .46f;
    public float tailSwing = 18f, tailFrequency = 2.4f;
    Vector3[] vertices;
    int[] triangles;
    Bounds bounds;
    bool ready;

    void Start() { Initialize(); }
    public void Initialize()
    {
        ready = false;
        RefreshFishList();
        if (!waterSurface || fish == null || pondVertices == null || pondVertices.Length == 0 || pondTriangles == null || pondTriangles.Length == 0) return;
        vertices = (Vector3[])pondVertices.Clone();
        for (int i=0;i<vertices.Length;i++) vertices[i]=waterSurface.transform.TransformPoint(vertices[i]);
        triangles=pondTriangles;
        bounds=new Bounds(vertices[0],Vector3.zero);
        foreach(var v in vertices) bounds.Encapsulate(v);
        foreach(var f in fish) {
            if (f == null || !f.root) continue;
            f.depth=f.root.position.y; f.phase=UnityEngine.Random.Range(0f,6.28f);
            if(f.tail){f.tailPosition=f.tail.localPosition;f.tailRotation=f.tail.localRotation;}
            PickTarget(f);
        }
        ready=true;
    }
    // Rebuild from this pond, so deleting a fish or shrinking the Inspector array
    // cannot leave missing references or accidentally omit a surviving fish.
    [ContextMenu("Refresh Fish List")]
    public void RefreshFishList()
    {
        var previous = fish ?? Array.Empty<Fish>();
        if (!waterSurface || !waterSurface.transform.parent)
        {
            fish = Array.FindAll(previous, f => f != null && f.root);
            return;
        }

        var found = new System.Collections.Generic.List<Fish>();
        foreach (var root in waterSurface.transform.parent.GetComponentsInChildren<Transform>(true))
        {
            if (!root.name.StartsWith("Koi_", StringComparison.Ordinal) ||
                !int.TryParse(root.name.Substring(4), out _)) continue;

            Transform head = null, tail = null;
            foreach (var part in root.GetComponentsInChildren<Transform>(true))
            {
                if (part.name.StartsWith("Koi_head", StringComparison.Ordinal)) head = part;
                if (part.name.StartsWith("Koi_tail", StringComparison.Ordinal)) tail = part;
            }
            if (!head) continue;

            var entry = Array.Find(previous, f => f != null && f.root == root);
            if (entry == null)
            {
                Vector3 forward = head.position - root.position;
                forward.y = 0;
                if (forward.sqrMagnitude < .000001f) continue;
                forward.Normalize();
                entry = new Fish {
                    root = root,
                    localForward = root.InverseTransformDirection(forward),
                    localUp = root.InverseTransformDirection(Vector3.up),
                    // Imported koi have their tail hinge 0.22 world units behind the body.
                    tailPivot = root.InverseTransformPoint(root.position - forward * .22f)
                };
            }
            entry.tail = tail;
            found.Add(entry);
        }
        found.Sort((a,b) => string.CompareOrdinal(a.root.name, b.root.name));
        fish = found.ToArray();
    }
    static float Cross(Vector3 a,Vector3 b,Vector3 p) {return (b.x-a.x)*(p.z-a.z)-(b.z-a.z)*(p.x-a.x);}
    bool Inside(Vector3 p)
    {
        for(int i=0;i<triangles.Length;i+=3){
            var a=vertices[triangles[i]];var b=vertices[triangles[i+1]];var c=vertices[triangles[i+2]];
            if(Mathf.Abs(Cross(a,b,c))<.0000001f)continue;
            float x=Cross(a,b,p),y=Cross(b,c,p),z=Cross(c,a,p);
            if((x>=-.000001f&&y>=-.000001f&&z>=-.000001f)||(x<=.000001f&&y<=.000001f&&z<=.000001f))return true;
        }
        return false;
    }
    public bool SafePosition(Vector3 p)
    {
        if(vertices==null||!Inside(p))return false;
        // Sample a safety ring large enough for the entire fish while it turns.
        for(int i=0;i<16;i++){float a=i*Mathf.PI/8f;if(!Inside(p+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*shoreClearance))return false;}
        return true;
    }
    void PickTarget(Fish f)
    {
        f.timer=UnityEngine.Random.Range(5f,12f); f.speed=UnityEngine.Random.Range(minSpeed,maxSpeed);
        for(int i=0;i<250;i++){
            var p=new Vector3(UnityEngine.Random.Range(bounds.min.x,bounds.max.x),f.depth,UnityEngine.Random.Range(bounds.min.z,bounds.max.z));
            if(SafePosition(p)&&(p-f.root.position).sqrMagnitude>.25f){f.target=p;return;}
        }
        f.target=f.root.position;
    }
    void Update(){Step(Time.deltaTime);}
    public void Step(float dt)
    {
        if(!ready)return;
        foreach(var f in fish){
            if(f == null || !f.root)continue;
            f.timer-=dt;
            Vector3 delta=f.target-f.root.position;delta.y=0;
            if(f.timer<=0||delta.sqrMagnitude<.08f){PickTarget(f);delta=f.target-f.root.position;delta.y=0;}
            Vector3 forward=f.root.TransformDirection(f.localForward);forward.y=0;forward.Normalize();
            if(delta.sqrMagnitude>.0001f){
                float angle=Vector3.SignedAngle(forward,delta,Vector3.up);
                f.root.rotation=Quaternion.AngleAxis(Mathf.Clamp(angle,-turnSpeed*dt,turnSpeed*dt),Vector3.up)*f.root.rotation;
                forward=f.root.TransformDirection(f.localForward);forward.y=0;forward.Normalize();
                Vector3 next=f.root.position+forward*f.speed*dt;
                if(SafePosition(next))f.root.position=next;else PickTarget(f);
            }
            if(f.tail){
                f.phase+=dt*tailFrequency*Mathf.PI*2;
                f.tail.localPosition=f.tailPosition;f.tail.localRotation=f.tailRotation;
                f.tail.RotateAround(f.root.TransformPoint(f.tailPivot),f.root.TransformDirection(f.localUp),Mathf.Sin(f.phase)*tailSwing);
            }
        }
    }
    void OnDrawGizmosSelected(){
        if(fish==null)return; Gizmos.color=Color.cyan;
        foreach(var f in fish)if(f != null && f.root){Gizmos.DrawWireSphere(f.root.position,shoreClearance);if(Application.isPlaying)Gizmos.DrawLine(f.root.position,f.target);}
    }
}


