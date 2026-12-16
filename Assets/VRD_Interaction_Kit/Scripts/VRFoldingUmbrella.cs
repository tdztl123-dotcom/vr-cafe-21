using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>Animates the umbrella canopy and ribs as one attached group.</summary>
[DisallowMultipleComponent]
public sealed class VRFoldingUmbrella : MonoBehaviour
{
    [SerializeField] private XRBaseInteractable interactable;
    [Tooltip("Shared pivot containing the canopy and every rib. The pole stays outside this group.")]
    [SerializeField] private Transform foldTarget;
    [SerializeField] private Vector3 foldedScale = new Vector3(0.12f, 0.12f, 1f);
    [SerializeField, Min(0.01f)] private float duration = 0.7f;

    private Vector3 openScale;
    private Vector3 fromScale;
    private Vector3 targetScale;
    private bool isOpen = true;
    private bool animating;
    private float elapsed;

    public bool IsOpen => isOpen;

    public void Configure(XRBaseInteractable target, Transform group, Vector3 closedScale, float animationDuration)
    {
        Unbind();
        interactable = target;
        foldTarget = group;
        foldedScale = closedScale;
        duration = Mathf.Max(0.01f, animationDuration);
        openScale = foldTarget ? foldTarget.localScale : Vector3.one;
        fromScale = openScale;
        targetScale = openScale;
        isOpen = true;
        animating = false;
        if (isActiveAndEnabled) Bind();
    }

    private void Awake()
    {
        if (!interactable) interactable = GetComponent<XRBaseInteractable>();
        if (!foldTarget) foldTarget = transform;
        openScale = foldTarget.localScale;
        targetScale = openScale;
    }

    private void OnEnable() => Bind();
    private void OnDisable() => Unbind();

    private void Bind()
    {
        if (interactable) interactable.selectEntered.AddListener(OnSelected);
    }

    private void Unbind()
    {
        if (interactable) interactable.selectEntered.RemoveListener(OnSelected);
    }

    private void OnSelected(SelectEnterEventArgs _) => ToggleOpenClose();

    /// <summary>Toggle open/closed from XR Select or a Unity Event.</summary>
    public void ToggleOpenClose() => SetOpen(!isOpen);

    public void Open() => SetOpen(true);
    public void Close() => SetOpen(false);

    public void SetOpen(bool open)
    {
        if (!foldTarget) return;
        isOpen = open;
        fromScale = foldTarget.localScale;
        targetScale = open ? openScale : Vector3.Scale(openScale, foldedScale);
        elapsed = 0f;
        animating = true;
    }

    private void Update()
    {
        if (!animating || !foldTarget) return;
        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / duration);
        t = t * t * (3f - 2f * t);
        foldTarget.localScale = Vector3.Lerp(fromScale, targetScale, t);
        if (elapsed >= duration) animating = false;
    }
}
