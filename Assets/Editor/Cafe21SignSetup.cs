using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[InitializeOnLoad]
public static class Cafe21SignSetup
{
    const string RootName = "Cafe21_SignLighting";
    const string MaterialFolder = "Assets/Materials";

    static Cafe21SignSetup()
    {
        EditorApplication.delayCall += AutoRefreshNeonAndLever;
    }

    static void AutoRefreshNeonAndLever()
    {
        const string doneKey = "Cafe21SeparateSignButtonAndPathLever20261129C";
        if (SessionState.GetBool(doneKey, false)) return;
        const string targetPath = "Assets/GianChinh_DaSua/Dat.unity";
        var previousScene = EditorSceneManager.GetActiveScene();
        var targetScene = SceneManager.GetSceneByPath(targetPath);
        var openedAdditively = !targetScene.IsValid() || !targetScene.isLoaded;
        if (openedAdditively)
            targetScene = EditorSceneManager.OpenScene(targetPath, OpenSceneMode.Additive);

        EditorSceneManager.SetActiveScene(targetScene);
        var signSwitch = Object.FindObjectsByType<Cafe21SignLightSwitch>(FindObjectsSortMode.None)
            .FirstOrDefault(item => item.gameObject.scene == targetScene);
        if (signSwitch)
        {
            RefreshNeonAndPushButton();
            RemoveOutdoorPanelAndBuildPathLever(signSwitch);
            SessionState.SetBool(doneKey, true);
        }
        if (openedAdditively) EditorSceneManager.CloseScene(targetScene, true);
        if (previousScene.IsValid() && previousScene.isLoaded)
            EditorSceneManager.SetActiveScene(previousScene);
    }

    static void RemoveOutdoorPanelAndBuildPathLever(Cafe21SignLightSwitch signSwitch)
    {
        if (!signSwitch) return;
        var scene = signSwitch.gameObject.scene;
        var transforms = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)
            .Where(t => t.gameObject.scene == scene).ToArray();

        foreach (var transform in transforms.Where(t => t && t.name == "SwitchPanel").ToArray())
            Undo.DestroyObjectImmediate(transform.gameObject);
        foreach (var oldController in Object.FindObjectsByType<VRLightControl>(FindObjectsSortMode.None)
                     .Where(c => c && c.gameObject.scene == scene).ToArray())
            Undo.DestroyObjectImmediate(oldController);
        foreach (var existing in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)
                     .Where(t => t && t.gameObject.scene == scene
                         && t.name == "Cafe21_PathLights_Lever_Plate").ToArray())
            Undo.DestroyObjectImmediate(existing.gameObject);

        EnsureAssetFolder(MaterialFolder);
        var plateMaterial = GetOrCreateMaterial("Cafe21_SwitchPlate.mat", new Color(0.12f, 0.085f, 0.045f), 0.15f);
        var leverMaterial = GetOrCreateMaterial("Cafe21_SwitchButton.mat", new Color(1f, 0.64f, 0.12f), 0.2f);

        var lightA = EnsureRoadsideLight("Cafe21_PathLight_Left", "GatePost", scene);
        var lightB = EnsureRoadsideLight("Cafe21_PathLight_Right", "GatePost.001", scene);

        var switchRoot = new GameObject("Cafe21_PathLights_Lever_Plate");
        Undo.RegisterCreatedObjectUndo(switchRoot, "Create entrance lights lever switch");
        switchRoot.transform.SetPositionAndRotation(
            signSwitch.transform.position - Vector3.up * 0.52f + signSwitch.transform.forward * 0.025f,
            signSwitch.transform.rotation);
        var plate = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Undo.RegisterCreatedObjectUndo(plate, "Create entrance lights lever plate");
        plate.name = "Cafe21_PathLights_Lever_Body";
        plate.transform.SetParent(switchRoot.transform, false);
        plate.transform.localScale = new Vector3(0.2f, 0.26f, 0.055f);
        plate.GetComponent<Renderer>().sharedMaterial = plateMaterial;
        var interactable = plate.AddComponent<XRSimpleInteractable>();

        var pivotObject = new GameObject("Cafe21_PathLights_Lever_Pivot");
        Undo.RegisterCreatedObjectUndo(pivotObject, "Create entrance lights lever");
        var pivot = pivotObject.transform;
        pivot.SetParent(plate.transform, false);
        pivot.localPosition = new Vector3(0f, 0f, 0.59f);
        pivot.localRotation = Quaternion.identity;

        var rod = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Undo.RegisterCreatedObjectUndo(rod, "Create entrance lights lever handle");
        rod.name = "Cafe21_PathLights_Lever_Handle";
        rod.transform.SetParent(pivot, false);
        rod.transform.localPosition = new Vector3(0f, 0.25f, 0.25f);
        rod.transform.localScale = new Vector3(0.14f, 0.55f, 0.18f);
        var rodCollider = rod.GetComponent<Collider>();
        if (rodCollider) Undo.DestroyObjectImmediate(rodCollider);
        rod.GetComponent<Renderer>().sharedMaterial = leverMaterial;

        var knob = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Undo.RegisterCreatedObjectUndo(knob, "Create entrance lights lever knob");
        knob.name = "Cafe21_PathLights_Lever_Knob";
        knob.transform.SetParent(pivot, false);
        knob.transform.localPosition = new Vector3(0f, 0.47f, 0.29f);
        knob.transform.localScale = new Vector3(0.28f, 0.22f, 0.28f);
        var knobCollider = knob.GetComponent<Collider>();
        if (knobCollider) Undo.DestroyObjectImmediate(knobCollider);
        var knobRenderer = knob.GetComponent<Renderer>();
        knobRenderer.sharedMaterial = leverMaterial;

        var controller = plate.AddComponent<VRLightControl>();
        var serialized = new SerializedObject(controller);
        serialized.FindProperty("targetLight").objectReferenceValue = null;
        serialized.FindProperty("pathLights").arraySize = 2;
        serialized.FindProperty("pathLights").GetArrayElementAtIndex(0).objectReferenceValue = lightA;
        serialized.FindProperty("pathLights").GetArrayElementAtIndex(1).objectReferenceValue = lightB;
        serialized.FindProperty("isOn").boolValue = true;
        serialized.FindProperty("lever").objectReferenceValue = pivot;
        serialized.FindProperty("leverHandle").objectReferenceValue = knobRenderer;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(controller);
        EditorUtility.SetDirty(interactable);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Outdoor Light panel removed. The Cafe 21 push button remains, with a separate I/O lever below it for both entrance light rows.", switchRoot);
    }

    static Light EnsureRoadsideLight(string name, string postName, Scene scene)
    {
        var existing = Object.FindObjectsByType<Light>(FindObjectsSortMode.None)
            .FirstOrDefault(l => l && l.gameObject.scene == scene && l.name == name);
        if (existing) return existing;

        var post = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)
            .FirstOrDefault(t => t && t.gameObject.scene == scene && t.name == postName);
        var go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, "Add entrance row light");
        var lamp = go.AddComponent<Light>();
        if (post)
        {
            var renderers = post.GetComponentsInChildren<Renderer>(true);
            var bounds = renderers.Length > 0 ? renderers[0].bounds : new Bounds(post.position, Vector3.one);
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            go.transform.position = bounds.center + Vector3.up * Mathf.Max(0.25f, bounds.extents.y - 0.3f);
            go.transform.SetParent(post, true);
        }
        lamp.type = LightType.Point;
        lamp.color = new Color(1f, .72f, .42f);
        lamp.intensity = 5f;
        lamp.range = 9f;
        lamp.shadows = LightShadows.None;
        lamp.renderMode = LightRenderMode.ForcePixel;
        lamp.enabled = true;
        return lamp;
    }

    [MenuItem("Tools/Cafe 21/Build Sign Lighting and Switch")]
    static void Build()
    {
        var label = Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None)
            .FirstOrDefault(t => t.text.Trim() == "Cafe 21");
        if (!label)
        {
            Debug.LogError("Cafe 21 sign was not found in the open scene. Open VRD_Interaction_Integration first.");
            return;
        }
        var existing = label.transform.parent ? label.transform.parent.Find(RootName) : null;
        if (existing)
        {
            Debug.Log("Cafe 21 sign lighting already exists; no duplicate was created.", existing);
            Selection.activeGameObject = existing.gameObject;
            return;
        }

        EnsureAssetFolder(MaterialFolder);
        var plateMaterial = GetOrCreateMaterial("Cafe21_SwitchPlate.mat", new Color(0.12f, 0.085f, 0.045f), 0.15f);
        var buttonMaterial = GetOrCreateMaterial("Cafe21_SwitchButton.mat", new Color(1f, 0.64f, 0.12f), 0.2f);

        label.ForceMeshUpdate();
        var group = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(group, "Add Cafe 21 sign lighting");
        if (label.transform.parent) group.transform.SetParent(label.transform.parent, true);
        group.transform.position = label.bounds.center;
        group.transform.rotation = label.transform.rotation;

        var lampObject = new GameObject("Cafe21_Warm_Spotlight");
        Undo.RegisterCreatedObjectUndo(lampObject, "Add Cafe 21 sign light");
        lampObject.transform.SetParent(group.transform, true);
        lampObject.transform.position = label.bounds.center + label.transform.up * 0.9f + label.transform.forward * 0.65f;
        lampObject.transform.rotation = Quaternion.LookRotation(label.bounds.center - lampObject.transform.position, label.transform.up);
        var lamp = lampObject.AddComponent<Light>();
        lamp.type = LightType.Spot;
        lamp.color = new Color(1f, 0.73f, 0.43f);
        lamp.intensity = 9f;
        lamp.range = 4.5f;
        lamp.spotAngle = 100f;
        lamp.innerSpotAngle = 70f;
        lamp.shadows = LightShadows.Soft;
        lamp.renderMode = LightRenderMode.ForcePixel;

        var plate = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Undo.RegisterCreatedObjectUndo(plate, "Add Cafe 21 sign switch");
        plate.name = "Cafe21_Wall_Switch";
        plate.transform.SetParent(group.transform, true);
        plate.transform.position = label.bounds.center
            + label.transform.right * (label.bounds.extents.x + 0.22f)
            - label.transform.up * 0.42f
            + label.transform.forward * 0.08f;
        plate.transform.rotation = label.transform.rotation;
        plate.transform.localScale = new Vector3(0.22f, 0.34f, 0.055f);
        plate.GetComponent<Renderer>().sharedMaterial = plateMaterial;

        var button = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Undo.RegisterCreatedObjectUndo(button, "Add Cafe 21 switch button");
        button.name = "Cafe21_Switch_Button";
        button.transform.SetParent(plate.transform, false);
        button.transform.localPosition = new Vector3(0f, 0f, -0.9f);
        button.transform.localScale = new Vector3(0.58f, 0.58f, 0.48f);
        var buttonCollider = button.GetComponent<Collider>();
        if (buttonCollider) Object.DestroyImmediate(buttonCollider);
        var buttonRenderer = button.GetComponent<Renderer>();
        buttonRenderer.sharedMaterial = buttonMaterial;

        var simpleInteractable = plate.AddComponent<XRSimpleInteractable>();
        var signSwitch = plate.AddComponent<Cafe21SignLightSwitch>();
        var serialized = new SerializedObject(signSwitch);
        serialized.FindProperty("signLight").objectReferenceValue = lamp;
        serialized.FindProperty("signText").objectReferenceValue = label;
        serialized.FindProperty("buttonRenderer").objectReferenceValue = buttonRenderer;
        serialized.FindProperty("pushButton").objectReferenceValue = button.transform;
        serialized.FindProperty("startsOn").boolValue = true;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        // Keep XR's component on the plate, whose box collider is the only click target.
        EditorUtility.SetDirty(simpleInteractable);
        EditorUtility.SetDirty(signSwitch);
        EditorUtility.SetDirty(label);
        EditorSceneManager.MarkSceneDirty(label.gameObject.scene);
        EditorSceneManager.SaveScene(label.gameObject.scene);
        Selection.activeGameObject = plate;
        Debug.Log("Cafe 21 sign lighting and VR/desktop switch created.", plate);
    }


    [MenuItem("Tools/Cafe 21/Face Switch Button Outward")]
    static void FaceSwitchButtonOutward()
    {
        var button = GameObject.Find("Cafe21_Switch_Button");
        if (!button)
        {
            Debug.LogError("Cafe 21 switch button was not found in the open scene.");
            return;
        }
        Undo.RecordObject(button.transform, "Face Cafe 21 push button outward");
        var plate = button.transform.parent;
        if (plate && plate.name == "Cafe21_Lever_Pivot") plate = plate.parent;
        if (plate)
        {
            if (button.transform.parent != plate)
                Undo.SetTransformParent(button.transform, plate, "Mount Cafe 21 push button");
            button.transform.localPosition = new Vector3(0f, 0f, 0.62f);
            button.transform.localRotation = Quaternion.identity;
            button.transform.localScale = new Vector3(0.55f, 0.55f, 0.3f);
        }
        EditorUtility.SetDirty(button.transform);
        EditorSceneManager.MarkSceneDirty(button.scene);
        EditorSceneManager.SaveScene(button.scene);
        Debug.Log("Cafe 21 push button now faces outward.", button);
    }

    [MenuItem("Tools/Cafe 21/Refresh Neon and Push Button")]
    static void RefreshNeonAndPushButton()
    {
        var signSwitch = Object.FindObjectsByType<Cafe21SignLightSwitch>(FindObjectsSortMode.None)
            .FirstOrDefault(item => item.gameObject.scene.path == "Assets/GianChinh_DaSua/Dat.unity");
        var label = signSwitch
            ? Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None)
                .FirstOrDefault(t => t.gameObject.scene == signSwitch.gameObject.scene && t.text.Trim() == "Cafe 21")
            : null;
        if (!label || !signSwitch)
        {
            Debug.LogError("Open the scene containing Cafe 21 and its sign switch first.");
            return;
        }

        CenterCafe21OnGate(label, signSwitch);
        EnsureSwitchStatusLabel(signSwitch, label);

        EnsureAssetFolder(MaterialFolder);
        var neonPath = MaterialFolder + "/Cafe21_Neon.mat";
        var neon = AssetDatabase.LoadAssetAtPath<Material>(neonPath);
        if (!neon)
        {
            neon = new Material(label.fontSharedMaterial);
            neon.name = "Cafe21_Neon";
            AssetDatabase.CreateAsset(neon, neonPath);
        }
        if (neon.HasProperty("_GlowColor"))
        {
            neon.EnableKeyword("GLOW_ON");
            neon.SetFloat("_GlowOffset", 0f);
            neon.SetFloat("_GlowInner", 0.12f);
            neon.SetFloat("_GlowOuter", 0.38f);
            neon.SetFloat("_GlowPower", 0.8f);
            neon.SetColor("_GlowColor", new Color(2.4f, 0.38f, 0.08f, 0.95f));
        }
        label.fontSharedMaterial = neon;
        label.color = Color.white;

        var plate = signSwitch.transform;
        var oldPivot = plate.Find("Cafe21_Lever_Pivot");
        Transform button = plate.Find("Cafe21_Switch_Button");
        if (!button && oldPivot) button = oldPivot.Find("Cafe21_Switch_Button");
        if (!button)
        {
            var buttonObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Undo.RegisterCreatedObjectUndo(buttonObject, "Add Cafe 21 push button");
            buttonObject.name = "Cafe21_Switch_Button";
            button = buttonObject.transform;
        }

        Undo.RecordObject(button, "Convert Cafe 21 switch to push button");
        if (button.parent != plate) Undo.SetTransformParent(button, plate, "Mount Cafe 21 push button");
        button.localPosition = new Vector3(0f, 0f, 0.62f);
        button.localRotation = Quaternion.identity;
        button.localScale = new Vector3(0.55f, 0.55f, 0.3f);
        var buttonCollider = button.GetComponent<Collider>();
        if (buttonCollider) Undo.DestroyObjectImmediate(buttonCollider);
        var buttonRenderer = button.GetComponent<Renderer>();
        if (buttonRenderer)
            buttonRenderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(MaterialFolder + "/Cafe21_SwitchButton.mat");

        var plateCollider = plate.GetComponent<BoxCollider>();
        if (plateCollider)
        {
            Undo.RecordObject(plateCollider, "Limit Cafe 21 interaction to push button");
            plateCollider.center = button.localPosition;
            plateCollider.size = button.localScale;
            EditorUtility.SetDirty(plateCollider);
        }

        if (oldPivot) Undo.DestroyObjectImmediate(oldPivot.gameObject);

        var serializedSwitch = new SerializedObject(signSwitch);
        serializedSwitch.FindProperty("pushButton").objectReferenceValue = button;
        serializedSwitch.FindProperty("buttonRenderer").objectReferenceValue = buttonRenderer;
        serializedSwitch.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(neon);
        EditorUtility.SetDirty(label);
        EditorUtility.SetDirty(signSwitch);
        EditorSceneManager.MarkSceneDirty(label.gameObject.scene);
        EditorSceneManager.SaveScene(label.gameObject.scene);
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = signSwitch.gameObject;
        Debug.Log("Cafe 21 sign perimeter neon and push-button switch updated.", signSwitch);
    }

    static void CenterCafe21OnGate(TMP_Text label, Cafe21SignLightSwitch signSwitch)
    {
        var renderers = label.transform.root.GetComponentsInChildren<Renderer>(true);
        var plaque = renderers.FirstOrDefault(renderer => renderer
            && renderer.gameObject.name.Equals("GateSign", System.StringComparison.OrdinalIgnoreCase));
        if (!plaque) return;

        var gatePostA = renderers.FirstOrDefault(renderer => renderer
            && renderer.gameObject.name.Equals("GatePost", System.StringComparison.OrdinalIgnoreCase));
        var gatePostB = renderers.FirstOrDefault(renderer => renderer
            && renderer.gameObject.name.Equals("GatePost.001", System.StringComparison.OrdinalIgnoreCase));

        var gateRight = gatePostA && gatePostB
            ? gatePostB.bounds.center - gatePostA.bounds.center
            : plaque.transform.right;
        gateRight.y = 0f;
        if (gateRight.sqrMagnitude < 0.001f) gateRight = Vector3.right;
        gateRight.Normalize();

        var spotlight = Object.FindObjectsByType<Light>(FindObjectsSortMode.None)
            .FirstOrDefault(light => light && light.gameObject.scene == signSwitch.gameObject.scene
                && light.gameObject.name == "Cafe21_Warm_Spotlight");
        var gateForward = label.transform.forward;
        gateForward.y = 0f;
        var sceneView = SceneView.lastActiveSceneView;
        if (sceneView && sceneView.camera)
        {
            var viewSide = sceneView.camera.transform.position - plaque.bounds.center;
            viewSide.y = 0f;
            if (viewSide.sqrMagnitude > 0.001f) gateForward = viewSide;
        }
        if (gateForward.sqrMagnitude < 0.001f) gateForward = plaque.transform.forward;
        gateForward.y = 0f;
        if (gateForward.sqrMagnitude < 0.001f && gatePostA && gatePostB)
            gateForward = Vector3.Cross(gateRight, Vector3.up);
        if (gateForward.sqrMagnitude < 0.001f) gateForward = Vector3.forward;
        gateForward = -gateForward.normalized;

        var center = plaque.bounds.center;
        if (gatePostA && gatePostB)
        {
            var openingCenter = (gatePostA.bounds.center + gatePostB.bounds.center) * 0.5f;
            var horizontalOffset = gateRight * Vector3.Dot(openingCenter - center, gateRight);
            plaque.transform.position += horizontalOffset;
            center += horizontalOffset;
            EditorUtility.SetDirty(plaque.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(plaque.transform);
        }

        var depth = Mathf.Abs(gateForward.x) * plaque.bounds.extents.x
                    + Mathf.Abs(gateForward.y) * plaque.bounds.extents.y
                    + Mathf.Abs(gateForward.z) * plaque.bounds.extents.z;
        // A TMP 3D text mesh has its readable face along local -Z. Place it on
        // the exterior face, but turn its transform toward the plaque.
        label.transform.SetPositionAndRotation(center + gateForward * (depth + 0.12f),
            Quaternion.LookRotation(-gateForward, Vector3.up));

        if (spotlight)
        {
            var lampPosition = center + Vector3.up * 0.75f + gateForward * 0.55f;
            spotlight.transform.SetPositionAndRotation(lampPosition,
                Quaternion.LookRotation(center - lampPosition, Vector3.up));
            EditorUtility.SetDirty(spotlight.transform);
        }

        label.alignment = TextAlignmentOptions.Center;
        EditorUtility.SetDirty(label.transform);
        EditorUtility.SetDirty(label);
    }

    static void EnsureSwitchStatusLabel(Cafe21SignLightSwitch signSwitch, TMP_Text signText)
    {
        var serialized = new SerializedObject(signSwitch);
        var statusProperty = serialized.FindProperty("switchStateText");
        var statusText = statusProperty.objectReferenceValue as TMP_Text;
        if (!statusText)
        {
            var statusObject = new GameObject("Cafe21_Switch_State");
            Undo.RegisterCreatedObjectUndo(statusObject, "Add Cafe 21 switch state label");
            statusText = statusObject.AddComponent<TextMeshPro>();
        }

        statusText.font = signText.font;
        statusText.fontSize = 0.8f;
        statusText.fontSizeMin = 0.5f;
        statusText.fontSizeMax = 1f;
        statusText.rectTransform.sizeDelta = new Vector2(0.14f, 0.05f);
        statusText.alignment = TextAlignmentOptions.Center;
        statusText.fontStyle = FontStyles.Bold;
        statusText.text = "ON";
        statusText.color = new Color(0.12f, 1f, 0.28f, 1f);
        var plateRenderer = signSwitch.GetComponent<Renderer>();
        var plateBounds = plateRenderer ? plateRenderer.bounds
            : new Bounds(signSwitch.transform.position, signSwitch.transform.lossyScale);
        var statusPosition = plateBounds.center
            + Vector3.down * (plateBounds.extents.y * 0.52f)
            + signSwitch.transform.forward * (plateBounds.extents.z + 0.008f);
        statusText.transform.SetPositionAndRotation(
            statusPosition,
            signSwitch.transform.rotation * Quaternion.Euler(0f, 180f, 0f));
        statusText.transform.localScale = Vector3.one;

        statusProperty.objectReferenceValue = statusText;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(statusText);
        EditorUtility.SetDirty(signSwitch);
    }

    static void EnsureAssetFolder(string folder)
    {
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets", "Materials");
    }

    static Material GetOrCreateMaterial(string fileName, Color color, float metallic)
    {
        var path = MaterialFolder + "/" + fileName;
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material) return material;
        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        material = new Material(shader) { color = color };
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }
}





