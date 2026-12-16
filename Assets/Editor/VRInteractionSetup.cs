using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>Explicit, additive helpers for wiring VR interactions into the open scene.</summary>
public static class VRInteractionSetup
{
    [MenuItem("Tools/VR Interactions/Setup Garden Watering, Umbrellas and Folding Chairs")]
    static void SetupGardenProps()
    {
        var scene = SceneManager.GetActiveScene();
        var transforms = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToList();
        var origin = transforms.FirstOrDefault(t => t.name == "XR Origin (VR)");
        var can = transforms.FirstOrDefault(t => t.name.StartsWith("WateringCan_"));
        var umbrellaRigs = transforms.Where(t => t.name.StartsWith("Umbrella") && t.name.EndsWith("_OpenClose_Rig")).ToList();
        var chairs = transforms.Where(t => t.name.StartsWith("CampChair_") &&
            (t.name.EndsWith("_N") || t.name.EndsWith("_S") || t.name.EndsWith("_E") || t.name.EndsWith("_W")) &&
            t.GetComponentsInChildren<Transform>(true).Any(child => child.name.EndsWith("_Silver_Tube_Frame"))).ToList();

        if (!origin || !can)
        {
            EditorUtility.DisplayDialog("VR garden interactions", "Could not find both XR Origin (VR) and WateringCan_... in the open scene. No changes were made.", "OK");
            return;
        }
        if (umbrellaRigs.Count == 0 || chairs.Count == 0)
        {
            EditorUtility.DisplayDialog("VR garden interactions", $"Found {umbrellaRigs.Count} umbrella rigs and {chairs.Count} folding chairs. Expected both; no changes were made.", "OK");
            return;
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Set up garden VR interactions");
        SetupWateringCan(can, origin);
        foreach (var rig in umbrellaRigs) SetupUmbrella(rig);
        foreach (var chair in chairs) SetupChair(chair);
        Undo.CollapseUndoOperations(undoGroup);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = can.gameObject;
        EditorUtility.DisplayDialog("VR garden interactions", $"Saved scene {scene.name}. Watering can placed by XR Origin; set up {umbrellaRigs.Count} umbrellas and {chairs.Count} foldable chairs. Use Grip/Select on props; use Activate/Trigger while holding the can to pour.", "OK");
    }

    static void SetupWateringCan(Transform can, Transform origin)
    {
        Undo.RecordObject(can, "Move watering can into reach");
        var camera = origin.GetComponentInChildren<Camera>(true);
        Vector3 forward = camera ? Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up).normalized : Vector3.ProjectOnPlane(origin.forward, Vector3.up).normalized;
        if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
        Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;

        Bounds visualBounds = GetWorldRendererBounds(can, true);
        Vector3 targetCenter = origin.position + forward * 0.85f + right * 0.40f;
        targetCenter.y = origin.position.y - 0.5f + visualBounds.extents.y + 0.04f;
        can.position += targetCenter - visualBounds.center;

        var rigidbody = can.GetComponent<Rigidbody>();
        if (!rigidbody) rigidbody = Undo.AddComponent<Rigidbody>(can.gameObject);
        Undo.RecordObject(rigidbody, "Configure watering can physics");
        rigidbody.mass = 0.8f;
        rigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rigidbody.interpolation = RigidbodyInterpolation.Interpolate;

        foreach (var capsule in can.GetComponents<CapsuleCollider>())
        {
            Undo.RecordObject(capsule, "Replace narrow watering can collider");
            capsule.enabled = false;
        }
        var box = can.GetComponent<BoxCollider>();
        if (!box) box = Undo.AddComponent<BoxCollider>(can.gameObject);
        Undo.RecordObject(box, "Fit watering can collider");
        var localBounds = GetLocalRendererBounds(can, true);
        box.center = localBounds.center;
        box.size = Vector3.Max(localBounds.size * 1.05f, new Vector3(0.12f, 0.20f, 0.12f));
        box.enabled = true;

        var grab = can.GetComponent<XRGrabInteractable>();
        if (!grab) grab = Undo.AddComponent<XRGrabInteractable>(can.gameObject);
        Undo.RecordObject(grab, "Configure watering can grab");
        grab.movementType = XRBaseInteractable.MovementType.Kinematic;
        var attach = can.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Attach");
        if (attach) grab.attachTransform = attach;
        SetInteractableColliders(grab, box);

        var stream = can.GetComponentsInChildren<ParticleSystem>(true).FirstOrDefault(ps => ps.name.Contains("WaterStream"));
        if (!stream)
        {
            var streamObject = new GameObject("WaterStream");
            Undo.RegisterCreatedObjectUndo(streamObject, "Create watering stream");
            streamObject.transform.SetParent(can, false);
            stream = Undo.AddComponent<ParticleSystem>(streamObject);
        }
        var spout = can.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Spout");
        if (spout)
        {
            var spoutRenderer = spout.GetComponentsInChildren<Renderer>(true).FirstOrDefault(r => !(r is ParticleSystemRenderer));
            stream.transform.position = spoutRenderer ? spoutRenderer.bounds.center : spout.position;
        }
        stream.transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
        stream.transform.localScale = Vector3.one;
        var main = stream.main;
        main.playOnAwake = false;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Local;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2.0f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.035f);
        main.startColor = new Color(0.45f, 0.82f, 1f, 0.82f);
        var emission = stream.emission;
        emission.enabled = true;
        emission.rateOverTime = 120f;
        var shape = stream.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 8f;
        shape.radius = 0.012f;
        stream.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var watering = can.GetComponent<VRWatering>();
        if (!watering) watering = Undo.AddComponent<VRWatering>(can.gameObject);
        watering.Configure(grab, stream);
        PrefabUtility.RecordPrefabInstancePropertyModifications(can);
        PrefabUtility.RecordPrefabInstancePropertyModifications(grab);
        PrefabUtility.RecordPrefabInstancePropertyModifications(watering);
        PrefabUtility.RecordPrefabInstancePropertyModifications(rigidbody);
        PrefabUtility.RecordPrefabInstancePropertyModifications(box);
    }

    static void SetupUmbrella(Transform rig)
    {
        string prefix = rig.name.Replace("_OpenClose_Rig", "");
        var canopy = rig.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == prefix + "_Canopy");
        if (!canopy) return;

        var pivot = rig.Find("VR_Fold_Pivot");
        if (!pivot)
        {
            var go = new GameObject("VR_Fold_Pivot");
            Undo.RegisterCreatedObjectUndo(go, "Create umbrella fold pivot");
            pivot = go.transform;
            pivot.SetParent(rig, false);
            pivot.position = canopy.position;
            pivot.rotation = rig.rotation;
            pivot.localScale = Vector3.one;
        }
        Undo.RecordObject(pivot, "Set umbrella fold pivot");
        pivot.localScale = Vector3.one;
        var parts = rig.GetComponentsInChildren<Transform>(true).Where(t =>
            t == canopy || (t.parent == rig && t.name.StartsWith(prefix + "_Rib"))).ToList();
        foreach (var part in parts)
        {
            if (part.parent == pivot) continue;
            Undo.SetTransformParent(part, pivot, "Parent umbrella canopy parts to fold pivot");
        }

        var interactable = rig.GetComponent<XRSimpleInteractable>();
        if (!interactable) interactable = Undo.AddComponent<XRSimpleInteractable>(rig.gameObject);
        var box = EnsureBoundsCollider(rig);
        SetInteractableColliders(interactable, box);
        var fold = rig.GetComponent<VRScaleFoldInteractable>();
        if (!fold) fold = Undo.AddComponent<VRScaleFoldInteractable>(rig.gameObject);
        fold.Configure(interactable, pivot, new Vector3(0.10f, 0.10f, 1f), 0.7f);
        PrefabUtility.RecordPrefabInstancePropertyModifications(rig);
        PrefabUtility.RecordPrefabInstancePropertyModifications(interactable);
        PrefabUtility.RecordPrefabInstancePropertyModifications(fold);
    }

    static void SetupChair(Transform chair)
    {
        var pivot = chair.Find("VR_Fold_Pivot");
        if (!pivot)
        {
            var go = new GameObject("VR_Fold_Pivot");
            Undo.RegisterCreatedObjectUndo(go, "Create chair fold pivot");
            pivot = go.transform;
            pivot.SetParent(chair, false);
            pivot.localPosition = Vector3.zero;
            pivot.localRotation = Quaternion.identity;
            pivot.localScale = Vector3.one;
            var parts = chair.Cast<Transform>().Where(t => t != pivot).ToArray();
            foreach (var part in parts) Undo.SetTransformParent(part, pivot, "Parent chair parts to fold pivot");
        }
        Undo.RecordObject(pivot, "Set chair fold pivot");
        pivot.localScale = Vector3.one;
        var interactable = chair.GetComponent<XRSimpleInteractable>();
        if (!interactable) interactable = Undo.AddComponent<XRSimpleInteractable>(chair.gameObject);
        var box = EnsureBoundsCollider(chair);
        SetInteractableColliders(interactable, box);
        var fold = chair.GetComponent<VRScaleFoldInteractable>();
        if (!fold) fold = Undo.AddComponent<VRScaleFoldInteractable>(chair.gameObject);
        fold.Configure(interactable, pivot, new Vector3(1f, 0.16f, 1f), 0.65f);
        PrefabUtility.RecordPrefabInstancePropertyModifications(chair);
        PrefabUtility.RecordPrefabInstancePropertyModifications(interactable);
        PrefabUtility.RecordPrefabInstancePropertyModifications(fold);
    }

    static BoxCollider EnsureBoundsCollider(Transform target)
    {
        var box = target.GetComponent<BoxCollider>();
        if (!box) box = Undo.AddComponent<BoxCollider>(target.gameObject);
        Undo.RecordObject(box, "Fit VR prop collider");
        var bounds = GetLocalRendererBounds(target, true);
        box.center = bounds.center;
        box.size = Vector3.Max(bounds.size * 1.04f, new Vector3(0.08f, 0.08f, 0.08f));
        box.isTrigger = false;
        box.enabled = true;
        return box;
    }

    static void SetInteractableColliders(XRBaseInteractable interactable, Collider collider)
    {
        var serialized = new SerializedObject(interactable);
        var list = serialized.FindProperty("m_Colliders");
        if (list != null && list.isArray)
        {
            list.arraySize = 1;
            list.GetArrayElementAtIndex(0).objectReferenceValue = collider;
            serialized.ApplyModifiedProperties();
            PrefabUtility.RecordPrefabInstancePropertyModifications(interactable);
        }
    }

    static Bounds GetWorldRendererBounds(Transform root, bool excludeParticles)
    {
        var renderers = root.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled &&
            (!excludeParticles || !(r is ParticleSystemRenderer)) && r.gameObject.name != "WaterStream").ToArray();
        if (renderers.Length == 0) return new Bounds(root.position, new Vector3(0.3f, 0.3f, 0.3f));
        Bounds bounds = renderers[0].bounds;
        foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
        return bounds;
    }

    static Bounds GetLocalRendererBounds(Transform root, bool excludeParticles)
    {
        var renderers = root.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled &&
            (!excludeParticles || !(r is ParticleSystemRenderer)) && r.gameObject.name != "WaterStream").ToArray();
        if (renderers.Length == 0) return new Bounds(Vector3.zero, new Vector3(0.3f, 0.3f, 0.3f));
        Bounds bounds = new Bounds(root.InverseTransformPoint(renderers[0].bounds.center), Vector3.zero);
        foreach (var renderer in renderers)
        {
            var b = renderer.bounds;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = new Vector3((i & 1) == 0 ? b.min.x : b.max.x,
                    (i & 2) == 0 ? b.min.y : b.max.y,
                    (i & 4) == 0 ? b.min.z : b.max.z);
                bounds.Encapsulate(root.InverseTransformPoint(corner));
            }
        }
        return bounds;
    }

    [MenuItem("Tools/VR Interactions/Create Visible Watering Can")]
    static void CreateVisibleWateringCan()
    {
        Camera camera = Camera.main;
        if (!camera)
        {
            EditorUtility.DisplayDialog("VR Interactions", "No Main Camera was found. Add or tag the VR headset camera as MainCamera, then try again.", "OK");
            return;
        }
        EditorUtility.DisplayDialog("VR Interactions", "This scene already has WateringCan_... . Use Setup Garden Watering, Umbrellas and Folding Chairs so the existing model is positioned and configured.", "OK");
    }

    [MenuItem("Tools/VR Interactions/Add Toggle Interaction to Selected Window Pivot")]
    static void AddWindowInteraction()
    {
        GameObject target = Selection.activeGameObject;
        if (!target)
        {
            EditorUtility.DisplayDialog("VR Interactions", "Select the window/shutter hinge pivot in the Hierarchy first.", "OK");
            return;
        }
        Undo.RecordObject(target, "Add VR window interaction");
        var simple = target.GetComponent<XRSimpleInteractable>();
        if (!simple) simple = Undo.AddComponent<XRSimpleInteractable>(target);
        if (!target.GetComponent<Collider>())
        {
            var bounds = GetLocalRendererBounds(target.transform, true);
            var box = Undo.AddComponent<BoxCollider>(target);
            box.center = bounds.center;
            box.size = bounds.size;
        }
        var shutter = target.GetComponent<VRShutter>();
        if (!shutter) shutter = Undo.AddComponent<VRShutter>(target);
        shutter.Configure(simple, Vector3.up, 75f, 0f, 0.45f);
        Selection.activeGameObject = target;
        EditorSceneManager.MarkSceneDirty(target.scene);
    }
}
