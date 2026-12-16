using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>On/off and color control for the two entrance light rows.</summary>
public class VRLightControl : MonoBehaviour
{
    [SerializeField] private Light targetLight;
    [SerializeField] private Light[] pathLights = new Light[0];
    [SerializeField] private bool isOn = true;
    [SerializeField, Range(0.1f, 1f)] private float brightness = 0.8f;
    [SerializeField, Range(0.05f, 0.5f)] private float step = 0.2f;
    [SerializeField] private Transform lever;
    [SerializeField] private Renderer leverHandle;
    [SerializeField] private Color[] colors =
    {
        new Color(1f, .72f, .42f), new Color(.38f, .78f, 1f),
        new Color(.55f, 1f, .48f), new Color(1f, .38f, .72f), Color.white
    };

    private XRSimpleInteractable interactable;
    private float[] maxIntensities;
    private int colorIndex;
    private Quaternion onRotation;
    private Quaternion offRotation;

    private void Awake()
    {
        if ((pathLights == null || pathLights.Length == 0) && targetLight)
            pathLights = new[] { targetLight };
        maxIntensities = new float[pathLights != null ? pathLights.Length : 0];
        for (var i = 0; i < maxIntensities.Length; i++)
            if (pathLights[i]) maxIntensities[i] = pathLights[i].intensity;

        onRotation = Quaternion.identity;
        offRotation = Quaternion.Euler(0f, 0f, 180f);
        interactable = GetComponent<XRSimpleInteractable>();
        if (interactable) interactable.selectEntered.AddListener(OnXRSelected);
        ApplyLights();
    }

    private void OnDestroy()
    {
        if (interactable) interactable.selectEntered.RemoveListener(OnXRSelected);
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.iKey.wasPressedThisFrame) SetState(true);
            if (keyboard.oKey.wasPressedThisFrame) SetState(false);
        }

        if (lever)
        {
            var target = isOn ? onRotation : offRotation;
            lever.localRotation = Quaternion.Slerp(lever.localRotation, target,
                1f - Mathf.Exp(-14f * Time.deltaTime));
        }
    }

    private void OnXRSelected(SelectEnterEventArgs _) => Toggle();

    public void Toggle() => SetState(!isOn);

    public void SetState(bool on)
    {
        if (isOn == on) return;
        isOn = on;
        if (on && colors != null && colors.Length > 0)
            colorIndex = (colorIndex + 1) % colors.Length;
        ApplyLights();
    }

    public void CycleColor()
    {
        if (colors == null || colors.Length == 0) return;
        colorIndex = (colorIndex + 1) % colors.Length;
        ApplyLights();
    }

    public void IncreaseBrightness()
    {
        brightness = Mathf.Clamp(brightness + step, .1f, 1f);
        ApplyLights();
    }

    public void DecreaseBrightness()
    {
        brightness = Mathf.Clamp(brightness - step, .1f, 1f);
        ApplyLights();
    }

    private void ApplyLights()
    {
        if (maxIntensities == null || pathLights == null) return;
        var color = colors != null && colors.Length > 0 ? colors[colorIndex] : Color.white;
        for (var i = 0; i < pathLights.Length; i++)
        {
            var lamp = pathLights[i];
            if (!lamp) continue;
            lamp.color = color;
            lamp.intensity = maxIntensities[i] * brightness;
            lamp.enabled = isOn;
        }
        if (leverHandle) leverHandle.material.color = isOn
            ? new Color(1f, .72f, .2f, 1f)
            : new Color(.24f, .2f, .16f, 1f);
    }
}
