using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[DisallowMultipleComponent]
public sealed class Cafe21SignLightSwitch : MonoBehaviour
{
    [SerializeField] Light signLight;
    [SerializeField] TMP_Text signText;
    [SerializeField] Renderer buttonRenderer;
    [SerializeField] Transform pushButton;
    [SerializeField] TMP_Text switchStateText;
    [SerializeField] bool startsOn = true;
    [SerializeField, Min(0.25f)] float secondsPerColor = 3f;
    [SerializeField, Min(0.05f)] float blinkInterval = 0.4f;
    [SerializeField, Min(0.001f)] float buttonPressDepth = 0.035f;
    [SerializeField, Min(0.03f)] float buttonPressDuration = 0.12f;
    [SerializeField] Color unlitTextColor = new Color(0.25f, 0.16f, 0.04f, 1f);
    [SerializeField] Color buttonOnColor = new Color(1f, 0.64f, 0.12f, 1f);
    [SerializeField] Color buttonOffColor = new Color(0.22f, 0.18f, 0.12f, 1f);

    static readonly Color[] NeonPalette =
    {
        new Color(1f, 0.16f, 0.035f, 1f),
        new Color(1f, 0.42f, 0.035f, 1f),
        new Color(1f, 0.88f, 0.04f, 1f),
        new Color(0.08f, 1f, 0.24f, 1f),
        new Color(0.04f, 0.72f, 1f, 1f),
        new Color(0.62f, 0.12f, 1f, 1f),
        new Color(1f, 0.12f, 0.56f, 1f),
    };

    XRSimpleInteractable xrInteractable;
    Material textMaterial;
    Material borderMaterial;
    Material fenceLightMaterial;
    Material switchStateMaterial;
    LineRenderer borderRenderer;
    LineRenderer borderGlowRenderer;
    Transform fenceLightsRoot;
    readonly System.Collections.Generic.List<LineRenderer> fenceLightLines =
        new System.Collections.Generic.List<LineRenderer>();
    readonly System.Collections.Generic.List<Renderer> fenceLightBulbs =
        new System.Collections.Generic.List<Renderer>();
    MaterialPropertyBlock fenceLightPropertyBlock;
    bool isOn;
    bool blinkOn = true;
    int colorIndex;
    float nextColorChange;
    float nextBlink;
    Color activeNeonColor;
    Vector3 buttonRestPosition;
    float buttonPressTimer;

    void Awake()
    {
        fenceLightPropertyBlock = new MaterialPropertyBlock();
        xrInteractable = GetComponent<XRSimpleInteractable>();
        if (xrInteractable) xrInteractable.selectEntered.AddListener(OnXRSelected);
        if (pushButton) buttonRestPosition = pushButton.localPosition;
        if (signText)
        {
            CenterCafe21OnGate();
            textMaterial = signText.fontMaterial;
            ConfigureGlowMaterial();
            CreateNeonBorder();
            CreateFenceRailLights();
            CreateSwitchStateLabel();
        }
        SetState(startsOn);
    }

    void CenterCafe21OnGate()
    {
        var renderers = signText.transform.root.GetComponentsInChildren<Renderer>(true);
        Renderer plaque = null;
        Renderer fallback = null;
        foreach (var renderer in renderers)
        {
            if (!renderer || renderer.transform == signText.transform) continue;
            if (renderer.gameObject.name.Equals("GateSign", System.StringComparison.OrdinalIgnoreCase))
            {
                plaque = renderer;
                break;
            }
            if (fallback == null && renderer.gameObject.name.IndexOf(
                    "GateSign", System.StringComparison.OrdinalIgnoreCase) >= 0)
                fallback = renderer;
        }
        if (!plaque) plaque = fallback;
        if (!plaque) return;

        Renderer postA = null;
        Renderer postB = null;
        foreach (var renderer in renderers)
        {
            if (!renderer) continue;
            if (renderer.gameObject.name.Equals("GatePost", System.StringComparison.OrdinalIgnoreCase))
                postA = renderer;
            else if (renderer.gameObject.name.Equals("GatePost.001", System.StringComparison.OrdinalIgnoreCase))
                postB = renderer;
        }

        var gateRight = postA && postB
            ? postB.bounds.center - postA.bounds.center
            : plaque.transform.right;
        gateRight.y = 0f;
        if (gateRight.sqrMagnitude < 0.001f) gateRight = Vector3.right;
        gateRight.Normalize();

        // TMP's front face points opposite its transform.forward. Keep the
        // text on the camera-facing side of the plaque, with its front normal
        // aimed back toward that side.
        var gateForward = -signText.transform.forward;
        gateForward.y = 0f;
        if (gateForward.sqrMagnitude < 0.001f) gateForward = plaque.transform.forward;
        gateForward.y = 0f;
        if (gateForward.sqrMagnitude < 0.001f && postA && postB)
            gateForward = Vector3.Cross(gateRight, Vector3.up);
        if (gateForward.sqrMagnitude < 0.001f) gateForward = Vector3.forward;
        gateForward.Normalize();
        var textRotation = Quaternion.LookRotation(-gateForward, Vector3.up);

        var center = plaque.bounds.center;
        if (postA && postB)
        {
            var gateCenter = (postA.bounds.center + postB.bounds.center) * 0.5f;
            var horizontalOffset = gateRight * Vector3.Dot(gateCenter - center, gateRight);
            plaque.transform.position += horizontalOffset;
            center += horizontalOffset;
        }

        var depth = Mathf.Abs(gateForward.x) * plaque.bounds.extents.x
                    + Mathf.Abs(gateForward.y) * plaque.bounds.extents.y
                    + Mathf.Abs(gateForward.z) * plaque.bounds.extents.z;
        var targetPosition = center + gateForward * (depth + 0.12f);
        signText.transform.SetPositionAndRotation(targetPosition, textRotation);
        signText.alignment = TextAlignmentOptions.Center;

        if (signLight)
        {
            var lampPosition = center + Vector3.up * 0.75f + gateForward * 0.55f;
            signLight.transform.SetPositionAndRotation(lampPosition,
                Quaternion.LookRotation(center - lampPosition, Vector3.up));
        }

        // Keep the existing switch mount on its current side of the gate.
    }

    void CreateSwitchStateLabel()
    {
        if (!switchStateText)
        {
            var stateObject = new GameObject("Cafe21_Switch_State");
            switchStateText = stateObject.AddComponent<TextMeshPro>();
        }

        switchStateText.font = signText.font;
        switchStateText.fontSize = 0.8f;
        switchStateText.fontSizeMin = 0.5f;
        switchStateText.fontSizeMax = 1f;
        switchStateText.rectTransform.sizeDelta = new Vector2(0.14f, 0.05f);
        switchStateText.alignment = TextAlignmentOptions.Center;
        switchStateText.fontStyle = FontStyles.Bold;

        if (signText.fontSharedMaterial)
        {
            switchStateMaterial = new Material(signText.fontSharedMaterial)
                { name = "Cafe21_Switch_State_Glow_Runtime" };
            switchStateText.fontSharedMaterial = switchStateMaterial;
            if (switchStateMaterial.HasProperty("_GlowColor"))
            {
                switchStateMaterial.EnableKeyword("GLOW_ON");
                switchStateMaterial.SetFloat("_GlowOffset", 0f);
                switchStateMaterial.SetFloat("_GlowInner", 0.12f);
                switchStateMaterial.SetFloat("_GlowOuter", 0.3f);
                switchStateMaterial.SetFloat("_GlowPower", 0.8f);
            }
        }

        var stateTransform = switchStateText.transform;
        if (stateTransform.parent) stateTransform.SetParent(null, true);
        var plateRenderer = GetComponent<Renderer>();
        var plateBounds = plateRenderer ? plateRenderer.bounds
            : new Bounds(transform.position, transform.lossyScale);
        var statusPosition = plateBounds.center
            + Vector3.down * (plateBounds.extents.y * 0.52f)
            + transform.forward * (plateBounds.extents.z + 0.008f);
        stateTransform.SetPositionAndRotation(
            statusPosition,
            transform.rotation * Quaternion.Euler(0f, 180f, 0f));
        stateTransform.localScale = Vector3.one;
        UpdateSwitchStateLabel(isOn);
    }

    void UpdateSwitchStateLabel(bool on)
    {
        if (!switchStateText) return;
        var stateColor = on
            ? new Color(0.12f, 1f, 0.28f, 1f)
            : new Color(1f, 0.12f, 0.08f, 1f);
        switchStateText.text = on ? "ON" : "OFF";
        switchStateText.color = stateColor;
        if (switchStateMaterial && switchStateMaterial.HasProperty("_GlowColor"))
            switchStateMaterial.SetColor("_GlowColor", new Color(
                stateColor.r * 1.8f, stateColor.g * 1.8f, stateColor.b * 1.8f, 0.95f));
    }

    void Update()
    {
        var keyboard = Keyboard.current;
        if (pushButton)
        {
            buttonPressTimer = Mathf.Max(0f, buttonPressTimer - Time.deltaTime);
            var pressedPosition = buttonRestPosition + Vector3.back * buttonPressDepth;
            var targetPosition = buttonPressTimer > 0f ? pressedPosition : buttonRestPosition;
            pushButton.localPosition = Vector3.Lerp(pushButton.localPosition, targetPosition,
                1f - Mathf.Exp(-24f * Time.deltaTime));
        }

        if (!isOn) return;

        if (Time.time >= nextColorChange)
        {
            colorIndex = (colorIndex + 1) % NeonPalette.Length;
            ApplyNeonColor();
            nextColorChange = Time.time + Mathf.Max(0.25f, secondsPerColor);
        }

        if (Time.time >= nextBlink)
        {
            blinkOn = !blinkOn;
            ApplyBlinkState();
            nextBlink = Time.time + Mathf.Max(0.05f, blinkInterval);
        }
    }

    void OnDestroy()
    {
        if (xrInteractable) xrInteractable.selectEntered.RemoveListener(OnXRSelected);
        if (textMaterial) Destroy(textMaterial);
        if (borderMaterial) Destroy(borderMaterial);
        if (fenceLightMaterial) Destroy(fenceLightMaterial);
        if (switchStateMaterial) Destroy(switchStateMaterial);
        if (fenceLightsRoot) Destroy(fenceLightsRoot.gameObject);
        if (switchStateText && switchStateText.name == "Cafe21_Switch_State")
            Destroy(switchStateText.gameObject);
    }

    void OnXRSelected(SelectEnterEventArgs _) => Toggle();

    void ConfigureGlowMaterial()
    {
        if (!textMaterial) return;
        if (textMaterial.HasProperty("_GlowColor"))
        {
            textMaterial.EnableKeyword("GLOW_ON");
            textMaterial.SetFloat("_GlowOffset", 0f);
            textMaterial.SetFloat("_GlowInner", 0.12f);
            textMaterial.SetFloat("_GlowOuter", 0.38f);
            textMaterial.SetFloat("_GlowPower", 0.8f);
        }
    }

    void CreateNeonBorder()
    {
        var borderObject = new GameObject("Cafe21_Neon_Border");
        borderObject.transform.SetParent(signText.transform, false);

        borderRenderer = borderObject.AddComponent<LineRenderer>();
        borderRenderer.useWorldSpace = false;
        borderRenderer.loop = true;
        borderRenderer.positionCount = 4;
        borderRenderer.widthMultiplier = 0.035f;
        borderRenderer.numCornerVertices = 1;
        borderRenderer.numCapVertices = 2;
        borderRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        borderRenderer.receiveShadows = false;

        var rect = signText.rectTransform.rect;
        var left = rect.xMin;
        var right = rect.xMax;
        var bottom = rect.yMin;
        var top = rect.yMax;
        var forwardOffset = 0.06f;

        // The FBX contains a separate GateSign mesh for the wooden plaque.
        // Use its bounds so the neon follows the board perimeter, not the text box.
        var rootRenderers = signText.transform.root.GetComponentsInChildren<Renderer>(true);
        Renderer plaqueRenderer = null;
        Renderer namedPlaqueFallback = null;
        foreach (var candidate in rootRenderers)
        {
            if (!candidate || candidate.transform == signText.transform) continue;
            if (candidate.gameObject.name.Equals("GateSign", System.StringComparison.OrdinalIgnoreCase))
            {
                plaqueRenderer = candidate;
                break;
            }
            if (namedPlaqueFallback == null && candidate.gameObject.name.IndexOf(
                    "GateSign", System.StringComparison.OrdinalIgnoreCase) >= 0)
                namedPlaqueFallback = candidate;
        }
        if (!plaqueRenderer) plaqueRenderer = namedPlaqueFallback;

        if (plaqueRenderer)
        {
            var bounds = plaqueRenderer.localBounds;
            var localMin = new Vector3(float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity);
            var localMax = new Vector3(float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity);
            for (var corner = 0; corner < 8; corner++)
            {
                var plaqueLocalPoint = new Vector3(
                    (corner & 1) == 0 ? bounds.min.x : bounds.max.x,
                    (corner & 2) == 0 ? bounds.min.y : bounds.max.y,
                    (corner & 4) == 0 ? bounds.min.z : bounds.max.z);
                var worldPoint = plaqueRenderer.transform.TransformPoint(plaqueLocalPoint);
                var localPoint = signText.transform.InverseTransformPoint(worldPoint);
                localMin = Vector3.Min(localMin, localPoint);
                localMax = Vector3.Max(localMax, localPoint);
            }

            var scale = signText.transform.lossyScale;
            var localPadding = 0.035f / Mathf.Max(0.001f, (Mathf.Abs(scale.x) + Mathf.Abs(scale.y)) * 0.5f);
            left = localMin.x - localPadding;
            right = localMax.x + localPadding;
            bottom = localMin.y - localPadding;
            top = localMax.y + localPadding;
            forwardOffset = localMin.z - 0.015f / Mathf.Max(0.001f, Mathf.Abs(scale.z));
        }
        var points = new[]
        {
            new Vector3(left, bottom, forwardOffset),
            new Vector3(left, top, forwardOffset),
            new Vector3(right, top, forwardOffset),
            new Vector3(right, bottom, forwardOffset),
        };
        borderRenderer.SetPositions(points);

        var glowObject = new GameObject("Cafe21_Neon_Border_Glow");
        glowObject.transform.SetParent(signText.transform, false);
        borderGlowRenderer = glowObject.AddComponent<LineRenderer>();
        borderGlowRenderer.useWorldSpace = false;
        borderGlowRenderer.loop = true;
        borderGlowRenderer.positionCount = points.Length;
        borderGlowRenderer.widthMultiplier = 0.12f;
        borderGlowRenderer.numCornerVertices = 2;
        borderGlowRenderer.numCapVertices = 2;
        borderGlowRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        borderGlowRenderer.receiveShadows = false;
        var glowScale = Mathf.Max(0.001f, Mathf.Abs(signText.transform.lossyScale.z));
        for (var i = 0; i < points.Length; i++)
            points[i].z -= 0.02f / glowScale;
        borderGlowRenderer.SetPositions(points);

        var shader = Shader.Find("Universal Render Pipeline/Lit")
                     ?? Shader.Find("Standard")
                     ?? Shader.Find("Sprites/Default");
        if (shader)
        {
            borderMaterial = new Material(shader) { name = "Cafe21_Border_Neon_Runtime" };
            borderRenderer.material = borderMaterial;
            borderGlowRenderer.material = borderMaterial;
            if (borderMaterial.HasProperty("_EmissionColor"))
            {
                borderMaterial.EnableKeyword("_EMISSION");
                borderMaterial.SetColor("_EmissionColor", Color.white * 2.5f);
            }
        }
    }

    void CreateFenceRailLights()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit")
                     ?? Shader.Find("Standard")
                     ?? Shader.Find("Sprites/Default");
        if (!shader) return;

        fenceLightMaterial = new Material(shader) { name = "Cafe21_Fence_Rail_Lights_Runtime" };
        if (fenceLightMaterial.HasProperty("_BaseColor"))
            fenceLightMaterial.SetColor("_BaseColor", Color.white);
        if (fenceLightMaterial.HasProperty("_Color"))
            fenceLightMaterial.SetColor("_Color", Color.white);
        if (fenceLightMaterial.HasProperty("_EmissionColor"))
        {
            fenceLightMaterial.EnableKeyword("_EMISSION");
            fenceLightMaterial.SetColor("_EmissionColor", Color.black);
        }

        fenceLightsRoot = new GameObject("Cafe21_Fence_Rail_Lights").transform;
        var rails = signText.transform.root.GetComponentsInChildren<Renderer>(true);
        var facing = signText.transform.forward.normalized;

        foreach (var rail in rails)
        {
            if (!rail || !rail.enabled || !rail.gameObject.activeInHierarchy
                || !rail.gameObject.name.StartsWith("FenceRail", System.StringComparison.OrdinalIgnoreCase))
                continue;

            var bounds = rail.bounds;
            var size = bounds.size;
            var axis = size.x >= size.y && size.x >= size.z ? Vector3.right
                : size.y >= size.z ? Vector3.up : Vector3.forward;
            var length = Vector3.Dot(size, new Vector3(Mathf.Abs(axis.x), Mathf.Abs(axis.y), Mathf.Abs(axis.z)));
            if (length < 0.75f) continue;

            var frontDepth = Mathf.Abs(facing.x) * bounds.extents.x
                             + Mathf.Abs(facing.y) * bounds.extents.y
                             + Mathf.Abs(facing.z) * bounds.extents.z;
            var lineCenter = bounds.center + facing * (frontDepth + 0.018f);
            var halfLength = Mathf.Max(0.1f, length * 0.5f - 0.06f);
            var start = lineCenter - axis * halfLength;
            var end = lineCenter + axis * halfLength;

            var wireObject = new GameObject(rail.gameObject.name + "_Neon_Wire");
            wireObject.transform.SetParent(fenceLightsRoot, false);
            var wire = wireObject.AddComponent<LineRenderer>();
            wire.useWorldSpace = true;
            wire.positionCount = 2;
            wire.SetPosition(0, start);
            wire.SetPosition(1, end);
            wire.widthMultiplier = 0.016f;
            wire.numCapVertices = 4;
            wire.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            wire.receiveShadows = false;
            wire.sharedMaterial = fenceLightMaterial;
            fenceLightLines.Add(wire);

            var bulbCount = Mathf.Clamp(Mathf.CeilToInt(length / 0.55f) + 1, 3, 20);
            for (var i = 0; i < bulbCount; i++)
            {
                var t = bulbCount == 1 ? 0.5f : i / (float)(bulbCount - 1);
                var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                bulb.name = rail.gameObject.name + "_Neon_Bulb_" + i;
                bulb.transform.SetParent(fenceLightsRoot, true);
                bulb.transform.position = Vector3.Lerp(start, end, t);
                bulb.transform.localScale = Vector3.one * 0.055f;
                var collider = bulb.GetComponent<Collider>();
                if (collider) Destroy(collider);
                var bulbRenderer = bulb.GetComponent<Renderer>();
                bulbRenderer.sharedMaterial = fenceLightMaterial;
                fenceLightBulbs.Add(bulbRenderer);
            }
        }
    }

    public void Toggle() => SetState(!isOn);

    public void SetState(bool on)
    {
        isOn = on;
        if (signLight) signLight.enabled = on;
        buttonPressTimer = Mathf.Max(buttonPressTimer, buttonPressDuration);
        UpdateSwitchStateLabel(on);

        if (buttonRenderer) buttonRenderer.material.color = on ? buttonOnColor : buttonOffColor;
        if (!signText) return;

        if (on)
        {
            colorIndex = 0;
            blinkOn = true;
            ApplyNeonColor();
            nextColorChange = Time.time + Mathf.Max(0.25f, secondsPerColor);
            nextBlink = Time.time + Mathf.Max(0.05f, blinkInterval);
            ApplyBlinkState();
        }
        else
        {
            blinkOn = false;
            signText.color = unlitTextColor;
            if (textMaterial && textMaterial.HasProperty("_GlowColor"))
                textMaterial.SetColor("_GlowColor", Color.clear);
            if (borderRenderer)
            {
                borderRenderer.startColor = Color.clear;
                borderRenderer.endColor = Color.clear;
            }
            if (borderGlowRenderer)
            {
                borderGlowRenderer.startColor = Color.clear;
                borderGlowRenderer.endColor = Color.clear;
            }
            if (borderMaterial && borderMaterial.HasProperty("_EmissionColor"))
                borderMaterial.SetColor("_EmissionColor", Color.black);
            ApplyFenceLightState(false);
        }
    }

    void ApplyNeonColor()
    {
        if (!signText) return;
        var color = NeonPalette[colorIndex];
        signText.color = color;

        if (textMaterial && textMaterial.HasProperty("_GlowColor"))
            textMaterial.SetColor("_GlowColor", new Color(color.r * 2.4f, color.g * 2.4f,
                color.b * 2.4f, 0.95f));
        if (signLight) signLight.color = color;
        activeNeonColor = color;
        ApplyBlinkState();
    }

    void ApplyBlinkState()
    {
        if (switchStateText)
        {
            var statusColor = isOn
                ? new Color(0.12f, 1f, 0.28f, blinkOn ? 1f : 0.14f)
                : new Color(1f, 0.12f, 0.08f, 1f);
            switchStateText.color = statusColor;
            if (switchStateMaterial && switchStateMaterial.HasProperty("_GlowColor"))
                switchStateMaterial.SetColor("_GlowColor", isOn && blinkOn
                    ? new Color(statusColor.r * 1.8f, statusColor.g * 1.8f,
                        statusColor.b * 1.8f, 0.95f)
                    : isOn ? Color.clear
                    : new Color(statusColor.r, statusColor.g, statusColor.b, 0.7f));
        }

        if (!isOn) return;

        var brightness = blinkOn ? 1f : 0.08f;
        if (signText) signText.color = activeNeonColor * brightness;
        if (textMaterial && textMaterial.HasProperty("_GlowColor"))
            textMaterial.SetColor("_GlowColor", blinkOn
                ? new Color(activeNeonColor.r * 2.4f, activeNeonColor.g * 2.4f,
                    activeNeonColor.b * 2.4f, 0.95f)
                : Color.clear);

        if (borderRenderer)
        {
            var borderColor = activeNeonColor * (blinkOn ? 2.5f : 0.06f);
            borderRenderer.startColor = borderColor;
            borderRenderer.endColor = borderColor;
            if (borderGlowRenderer)
            {
                var glowColor = activeNeonColor * (blinkOn ? 0.45f : 0.01f);
                borderGlowRenderer.startColor = glowColor;
                borderGlowRenderer.endColor = glowColor;
            }
            if (borderMaterial && borderMaterial.HasProperty("_EmissionColor"))
                borderMaterial.SetColor("_EmissionColor", activeNeonColor * (blinkOn ? 4f : 0.02f));
        }

        ApplyFenceLightState(blinkOn);
    }

    void ApplyFenceLightState(bool bright)
    {
        var surfaceColor = isOn && bright ? activeNeonColor : Color.black;
        if (fenceLightMaterial && fenceLightMaterial.HasProperty("_EmissionColor"))
            fenceLightMaterial.SetColor("_EmissionColor", surfaceColor * (bright ? 3.5f : 0f));

        var wireColor = isOn && bright ? activeNeonColor * 2.2f : Color.clear;
        foreach (var wire in fenceLightLines)
        {
            if (!wire) continue;
            wire.startColor = wireColor;
            wire.endColor = wireColor;
        }

        fenceLightPropertyBlock.Clear();
        fenceLightPropertyBlock.SetColor("_EmissionColor", surfaceColor * (bright ? 3.5f : 0f));
        fenceLightPropertyBlock.SetColor("_BaseColor", wireColor);
        fenceLightPropertyBlock.SetColor("_Color", wireColor);
        foreach (var bulb in fenceLightBulbs)
            if (bulb) bulb.SetPropertyBlock(fenceLightPropertyBlock);
    }
}
