using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>Desktop keyboard and mouse interactions for the VR room scene.</summary>
[DisallowMultipleComponent]
public sealed class DesktopRoomInteraction : MonoBehaviour
{
    [SerializeField] Camera playerCamera;
    [SerializeField, Min(0.5f)] float reach = 2.5f;
    [SerializeField, Min(1f)] float umbrellaReach = 60f;
    [SerializeField, Min(0.1f)] float holdDistance = 0.65f;

    Rigidbody heldBody;
    Transform originalParent;
    bool originalKinematic;
    bool originalGravity;
    Transform holdPoint;

    void Awake()
    {
        if (!playerCamera) playerCamera = GetComponent<Camera>();
        if (!playerCamera) playerCamera = Camera.main;
        if (playerCamera)
        {
            var point = new GameObject("Desktop Hold Point");
            holdPoint = point.transform;
            holdPoint.SetParent(playerCamera.transform, false);
            holdPoint.localPosition = new Vector3(0f, 0f, holdDistance);
        }
    }

    void Update()
    {
        if (!playerCamera) return;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.iKey.wasPressedThisFrame) TrySetCafeSignState(true);
            else if (Keyboard.current.oKey.wasPressedThisFrame) TrySetCafeSignState(false);
        }

        if (Keyboard.current != null && Keyboard.current.gKey.wasPressedThisFrame)
        {
            if (TryCloseUmbrellaInView()) return;
            if (heldBody) Drop();
            else TryGrab();
        }

        if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame)
            TryToggleTarget(Mouse.current.position.ReadValue());
    }


    void TrySetCafeSignState(bool turnOn)
    {
        // Prefer the controller ray currently used by the XR rig.
        var xrRays = FindObjectsByType<XRRayInteractor>(FindObjectsSortMode.None);
        foreach (var xrRay in xrRays)
        {
            if (!xrRay || !xrRay.TryGetCurrent3DRaycastHit(out var xrHit)) continue;
            var target = xrHit.collider.GetComponentInParent<Cafe21SignLightSwitch>();
            if (!target) continue;
            target.SetState(turnOn);
            return;
        }

        // Keyboard testing in desktop mode uses the centre of the camera view.
        if (!Physics.Raycast(playerCamera.transform.position, playerCamera.transform.forward,
                out var hit, Mathf.Max(reach, umbrellaReach), Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore)) return;
        var signSwitch = hit.collider.GetComponentInParent<Cafe21SignLightSwitch>();
        if (signSwitch) signSwitch.SetState(turnOn);
    }
    bool TryCloseUmbrellaInView()
    {
        // The cursor is the natural desktop aim point. Prefer it on G so each
        // umbrella can be selected directly without having to center the camera.
        if (Mouse.current != null && TryCloseUmbrella(
                playerCamera.ScreenPointToRay(Mouse.current.position.ReadValue())))
            return true;

        var ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f));
        return TryCloseUmbrella(ray);
    }

    bool TryCloseUmbrella(Ray ray)
    {
        var hits = Physics.RaycastAll(ray, umbrellaReach, Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (var hit in hits)
        {
            var umbrella = hit.collider.GetComponentInParent<VRScaleFoldInteractable>();
            if (!umbrella || !IsInTargetHierarchy(umbrella.transform)) continue;
            umbrella.CloseFold();
            return true;
        }
        return false;
    }

    void TryGrab()
    {
        if (!Physics.Raycast(playerCamera.transform.position, playerCamera.transform.forward,
                out var hit, reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return;

        var body = hit.rigidbody;
        if (!body || body.isKinematic || !holdPoint) return;

        heldBody = body;
        originalParent = body.transform.parent;
        originalKinematic = body.isKinematic;
        originalGravity = body.useGravity;
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        body.useGravity = false;
        body.isKinematic = true;
        body.transform.SetParent(holdPoint, true);
        body.transform.localPosition = Vector3.zero;
    }

    void Drop()
    {
        var body = heldBody;
        heldBody = null;
        if (!body) return;
        body.transform.SetParent(originalParent, true);
        body.isKinematic = originalKinematic;
        body.useGravity = originalGravity;
        originalParent = null;
    }

    void TryToggleTarget(Vector2 pointerPosition)
    {
        // Desktop users point with the cursor, so build the ray from the click position.
        if (TryToggleTarget(playerCamera.ScreenPointToRay(pointerPosition))) return;

        // Also accept the center of the view for users aiming with the camera/headset.
        TryToggleTarget(playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f)));
    }

    bool TryToggleTarget(Ray ray)
    {
        var hits = Physics.RaycastAll(ray, Mathf.Max(reach, umbrellaReach), Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (var hit in hits)
        {
            var umbrella = hit.collider.GetComponentInParent<VRScaleFoldInteractable>();
            if (umbrella && IsInTargetHierarchy(umbrella.transform))
            {
                if (hit.distance > umbrellaReach) continue;
                umbrella.ToggleFold();
                return true;
            }

            if (hit.distance > reach) continue;

            var cafeSignSwitch = hit.collider.GetComponentInParent<Cafe21SignLightSwitch>();
            if (cafeSignSwitch)
            {
                cafeSignSwitch.Toggle();
                return true;
            }

            var window = hit.collider.GetComponentInParent<OpenWindow>();
            if (window)
            {
                window.ToggleWindow();
                return true;
            }

            var door = hit.collider.GetComponentInParent<OpenDoor>();
            if (door)
            {
                door.ToggleDoor();
                return true;
            }
        }
        return false;
    }

    static bool IsInTargetHierarchy(Transform item)
    {
        const string targetRootName = "GianChinh_DaSua_Parterre_GheGap_DuGap";
        for (var current = item; current; current = current.parent)
            if (current.name == targetRootName) return true;
        return false;
    }

    void OnDisable()
    {
        if (heldBody) Drop();
    }
}


