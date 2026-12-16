using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>Plays a particle stream while the watering can is held and activated.</summary>
[DisallowMultipleComponent]
public sealed class VRWatering : MonoBehaviour
{
    [SerializeField] XRBaseInteractable interactable;
    [SerializeField] ParticleSystem waterStream;
    [Tooltip("Require the can to be selected (held) before activation can emit water.")]
    [SerializeField] bool requireSelect = true;

    bool selected;
    bool activated;

    public void Configure(XRBaseInteractable target, ParticleSystem stream)
    {
        Unbind();
        interactable = target;
        waterStream = stream;
        if (isActiveAndEnabled) Bind();
        if (waterStream) waterStream.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    void Awake()
    {
        if (!interactable) interactable = GetComponent<XRBaseInteractable>();
        if (waterStream) waterStream.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    void OnEnable() => Bind();
    void OnDisable()
    {
        Unbind();
        selected = false;
        activated = false;
        if (waterStream) waterStream.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }

    void Bind()
    {
        if (!interactable) return;
        interactable.selectEntered.AddListener(OnSelectEntered);
        interactable.selectExited.AddListener(OnSelectExited);
        interactable.activated.AddListener(OnActivated);
        interactable.deactivated.AddListener(OnDeactivated);
    }

    void Unbind()
    {
        if (!interactable) return;
        interactable.selectEntered.RemoveListener(OnSelectEntered);
        interactable.selectExited.RemoveListener(OnSelectExited);
        interactable.activated.RemoveListener(OnActivated);
        interactable.deactivated.RemoveListener(OnDeactivated);
    }

    void OnSelectEntered(SelectEnterEventArgs _) { selected = true; Refresh(); }
    void OnSelectExited(SelectExitEventArgs _) { selected = false; activated = false; Refresh(); }
    void OnActivated(ActivateEventArgs _) { activated = true; Refresh(); }
    void OnDeactivated(DeactivateEventArgs _) { activated = false; Refresh(); }

    void Refresh()
    {
        if (!waterStream) return;
        bool shouldPlay = activated && (!requireSelect || selected);
        if (shouldPlay && !waterStream.isPlaying) waterStream.Play();
        else if (!shouldPlay && waterStream.isPlaying)
            waterStream.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }
}
