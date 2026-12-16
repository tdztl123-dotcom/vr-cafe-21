using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>Animates an interactable prop between its authored and folded/scaled states.</summary>
[DisallowMultipleComponent]
public sealed class VRScaleFoldInteractable : MonoBehaviour
{
    [SerializeField] XRBaseInteractable interactable;
    [SerializeField] Transform scaleTarget;
    [SerializeField] Vector3 foldedScale = new Vector3(0.12f, 0.12f, 1f);
    [SerializeField, Min(0.05f)] float animationDuration = 0.65f;

    Vector3 openScale;
    Vector3 fromScale;
    Vector3 targetScale;
    float animationTime;
    bool isFolded;

    public Transform FoldTarget => scaleTarget;
    public XRBaseInteractable Interactable => interactable;

    public void Configure(XRBaseInteractable targetInteractable, Transform target, Vector3 closedScale, float duration)
    {
        Unbind();
        interactable = targetInteractable;
        scaleTarget = target;
        foldedScale = closedScale;
        animationDuration = Mathf.Max(0.05f, duration);
        openScale = scaleTarget ? scaleTarget.localScale : Vector3.one;
        targetScale = openScale;
        isFolded = false;
        if (isActiveAndEnabled) Bind();
    }

    void Awake()
    {
        if (!interactable) interactable = GetComponent<XRBaseInteractable>();
        if (!scaleTarget) scaleTarget = transform;
        openScale = scaleTarget.localScale;
        targetScale = openScale;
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

    void Toggle(SelectEnterEventArgs _) => ToggleFold();

    /// <summary>Toggle the folding animation from VR select or a desktop input.</summary>
    public void ToggleFold()
    {
        SetFolded(!isFolded);
    }

    /// <summary>Close the umbrella. Repeated calls keep it closed.</summary>
    public void CloseFold()
    {
        SetFolded(true);
    }

    public void OpenFold()
    {
        SetFolded(false);
    }

    void SetFolded(bool folded)
    {
        if (!scaleTarget) return;
        isFolded = folded;
        fromScale = scaleTarget.localScale;
        targetScale = isFolded ? Vector3.Scale(openScale, foldedScale) : openScale;
        animationTime = 0f;
    }

    void Update()
    {
        if (!scaleTarget || (scaleTarget.localScale - targetScale).sqrMagnitude < 0.000001f) return;
        animationTime += Time.deltaTime;
        float t = Mathf.Clamp01(animationTime / animationDuration);
        t = t * t * (3f - 2f * t);
        scaleTarget.localScale = Vector3.Lerp(fromScale, targetScale, t);
    }
}
