using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>Toggles a hinged shutter when selected through an XR Simple Interactable.</summary>
[DisallowMultipleComponent]
public sealed class VRShutter : MonoBehaviour
{
    [SerializeField] XRBaseInteractable interactable;
    [Tooltip("Local axis through the hinge. For a vertical hinge this is usually (0, 1, 0).")]
    [SerializeField] Vector3 localHingeAxis = Vector3.up;
    [SerializeField] float openAngle = 75f;
    [SerializeField] float closedAngle = 0f;
    [SerializeField, Min(0.01f)] float animationDuration = 0.45f;

    Quaternion closedRotation;
    Quaternion openRotation;
    Quaternion fromRotation;
    Quaternion targetRotation;
    float animationTime;
    bool isOpen;

    public void Configure(XRBaseInteractable target, Vector3 axis, float open, float closed, float duration)
    {
        Unbind();
        interactable = target;
        localHingeAxis = axis;
        openAngle = open;
        closedAngle = closed;
        animationDuration = Mathf.Max(0.01f, duration);
        if (isActiveAndEnabled) Bind();
    }

    void Awake()
    {
        if (!interactable) interactable = GetComponent<XRBaseInteractable>();
        Vector3 axis = localHingeAxis.sqrMagnitude > 0.0001f ? localHingeAxis.normalized : Vector3.up;
        Quaternion initial = transform.localRotation;
        closedRotation = initial * Quaternion.AngleAxis(closedAngle, axis);
        openRotation = initial * Quaternion.AngleAxis(openAngle, axis);
        targetRotation = closedRotation;
        transform.localRotation = closedRotation;
    }

    void OnEnable() => Bind();
    void OnDisable() => Unbind();

    void Bind()
    {
        if (interactable) interactable.selectEntered.AddListener(Toggle);
    }

    void Unbind()
    {
        if (interactable) interactable.selectEntered.RemoveListener(Toggle);
    }

    void Toggle(SelectEnterEventArgs _)
    {
        isOpen = !isOpen;
        fromRotation = transform.localRotation;
        targetRotation = isOpen ? openRotation : closedRotation;
        animationTime = 0f;
    }

    void Update()
    {
        if (Quaternion.Angle(transform.localRotation, targetRotation) < 0.05f) return;
        animationTime += Time.deltaTime;
        float t = Mathf.Clamp01(animationTime / animationDuration);
        t = t * t * (3f - 2f * t);
        transform.localRotation = Quaternion.Slerp(fromRotation, targetRotation, t);
    }
}
