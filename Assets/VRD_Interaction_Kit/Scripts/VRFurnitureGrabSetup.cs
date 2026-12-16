using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>Optional runtime safety defaults for a furniture XR grab root.</summary>
[DisallowMultipleComponent]
public sealed class VRFurnitureGrabSetup : MonoBehaviour
{
    [SerializeField] XRGrabInteractable grab;
    [SerializeField] Rigidbody body;
    [Tooltip("A convex MeshCollider is added only when the object has no collider. Prefer authoring simple colliders in the Editor for large tables/chairs.")]
    [SerializeField] bool addConvexColliderIfMissing = true;

    void Awake()
    {
        if (!grab) grab = GetComponent<XRGrabInteractable>();
        if (!grab) grab = gameObject.AddComponent<XRGrabInteractable>();
        if (!body) body = GetComponent<Rigidbody>();
        if (!body) body = gameObject.AddComponent<Rigidbody>();
        body.isKinematic = false;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        if (!GetComponentInChildren<Collider>() && addConvexColliderIfMissing)
        {
            var mesh = GetComponentInChildren<MeshFilter>();
            if (mesh && mesh.sharedMesh)
            {
                var collider = mesh.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = mesh.sharedMesh;
                collider.convex = true;
            }
        }
    }
}
