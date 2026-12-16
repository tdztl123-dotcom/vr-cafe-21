using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>Toggle folding when the chair is activated (controller Activate/trigger).</summary>
[DisallowMultipleComponent]
public sealed class VRFoldableChair : MonoBehaviour
{
    [SerializeField] XRBaseInteractable interactable;
    [Tooltip("Assign leg/backrest pivots with their real hinge positions. Each pivot rotates from its current local rotation by its fold angle.")]
    [SerializeField] Transform[] foldingPivots;
    [SerializeField] Vector3 localFoldAxis = Vector3.right;
    [SerializeField] float[] foldAngles;
    [SerializeField, Min(0.01f)] float duration = 0.65f;

    Quaternion[] openRotations, closedRotations;
    bool folded, animating;
    float time;
    Quaternion[] from, to;

    void Awake()
    {
        if (!interactable) interactable = GetComponent<XRBaseInteractable>();
        int count = foldingPivots == null ? 0 : foldingPivots.Length;
        openRotations = new Quaternion[count]; closedRotations = new Quaternion[count];
        for (int i = 0; i < count; i++)
        {
            if (!foldingPivots[i]) continue;
            openRotations[i] = foldingPivots[i].localRotation;
            float angle = foldAngles != null && i < foldAngles.Length ? foldAngles[i] : 90f;
            closedRotations[i] = openRotations[i] * Quaternion.AngleAxis(angle, localFoldAxis.normalized);
        }
    }
    void OnEnable() { if (interactable) interactable.activated.AddListener(OnActivated); }
    void OnDisable() { if (interactable) interactable.activated.RemoveListener(OnActivated); }
    void OnActivated(ActivateEventArgs _) => SetFolded(!folded);

    public void SetFolded(bool value)
    {
        if (foldingPivots == null || foldingPivots.Length == 0) return;
        folded = value; time = 0f; animating = true;
        from = new Quaternion[foldingPivots.Length]; to = new Quaternion[foldingPivots.Length];
        for (int i = 0; i < foldingPivots.Length; i++)
        {
            if (!foldingPivots[i]) continue;
            from[i] = foldingPivots[i].localRotation;
            to[i] = folded ? closedRotations[i] : openRotations[i];
        }
    }
    void Update()
    {
        if (!animating) return;
        time += Time.deltaTime;
        float t = Mathf.Clamp01(time / duration); t = t * t * (3f - 2f * t);
        for (int i = 0; i < foldingPivots.Length; i++)
            if (foldingPivots[i]) foldingPivots[i].localRotation = Quaternion.Slerp(from[i], to[i], t);
        if (time >= duration) animating = false;
    }
}
