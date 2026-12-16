using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>Builds a single shared folding group so canopy and ribs remain attached to each other.</summary>
public static class UmbrellaOpenCloseSetup
{
    private static readonly Vector3 ClosedScale = new Vector3(0.12f, 0.12f, 1f);
    private const float AnimationDuration = 0.7f;

    [MenuItem("Tools/VR Interactions/Setup Umbrella Hinged Open Close")]
    private static void SetupUmbrellas()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Umbrella setup", "Stop Play mode, then run this setup again so the scene changes are saved.", "OK");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        var rigs = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
            .Where(t => t && Regex.IsMatch(t.name, @"^Umbrella.*_OpenClose_Rig(?:\s+\(\d+\))?$"))
            .ToArray();

        if (rigs.Length == 0)
        {
            EditorUtility.DisplayDialog("Umbrella setup", "No Umbrella*_OpenClose_Rig objects were found in the active scene.", "OK");
            return;
        }

        int configured = 0;
        foreach (Transform rig in rigs)
            if (ConfigureRig(rig)) configured++;

        if (configured > 0)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        EditorUtility.DisplayDialog("Umbrella setup",
            $"Configured {configured} of {rigs.Length} umbrella(s) in '{scene.name}'. Select/Grip toggles the canopy and ribs together; the pole stays attached.", "OK");
    }

    private static bool ConfigureRig(Transform rig)
    {
        string cleanName = Regex.Replace(rig.name, @"\s+\(\d+\)$", "");
        string prefix = cleanName.Replace("_OpenClose_Rig", "");
        Transform canopy = rig.GetComponentsInChildren<Transform>(true)
            .FirstOrDefault(t => t != rig && t.name == prefix + "_Canopy");
        if (!canopy)
        {
            Debug.LogWarning($"Umbrella setup skipped '{rig.name}': canopy '{prefix}_Canopy' was not found.", rig);
            return false;
        }

        var foldParts = rig.GetComponentsInChildren<Transform>(true)
            .Where(t => t != rig && (t == canopy || t.name.StartsWith(prefix + "_Rib")))
            .Where(t => !HasRibAncestor(t, rig, prefix))
            .ToArray();
        if (!foldParts.Any(t => t.name.StartsWith(prefix + "_Rib")))
        {
            Debug.LogWarning($"Umbrella setup skipped '{rig.name}': no '{prefix}_Rib*' objects were found.", rig);
            return false;
        }

        Vector3[] worldPositions = foldParts.Select(part => part.position).ToArray();
        Quaternion[] worldRotations = foldParts.Select(part => part.rotation).ToArray();
        Vector3[] worldScales = foldParts.Select(part => part.lossyScale).ToArray();
        Vector3 groupPosition = canopy.position;
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Keep umbrella canopy and ribs together");
        Transform group = rig.Find("VR_Fold_Pivot");
        if (!group)
        {
            var groupObject = new GameObject("VR_Fold_Pivot");
            Undo.RegisterCreatedObjectUndo(groupObject, "Create umbrella folding group");
            group = groupObject.transform;
            group.SetParent(rig, false);
        }
        Undo.RecordObject(group, "Position umbrella folding group");
        group.SetParent(rig, false);
        group.position = groupPosition;
        group.rotation = rig.rotation;
        group.localScale = Vector3.one;

        for (int i = 0; i < foldParts.Length; i++)
        {
            Transform part = foldParts[i];
            if (part == group) continue;
            if (part.parent != group) Undo.SetTransformParent(part, group, "Attach umbrella canopy and ribs to shared fold group");
            part.SetPositionAndRotation(worldPositions[i], worldRotations[i]);
            SetWorldScale(part, worldScales[i]);
        }

        Transform oldHub = rig.Find("VR_Fold_Hub");
        if (oldHub && oldHub != group && !oldHub.IsChildOf(group))
            Undo.DestroyObjectImmediate(oldHub);

        XRBaseInteractable interactable = rig.GetComponent<XRSimpleInteractable>();
        if (!interactable) interactable = Undo.AddComponent<XRSimpleInteractable>(rig.gameObject);
        BoxCollider box = rig.GetComponent<BoxCollider>();
        if (!box) box = Undo.AddComponent<BoxCollider>(rig.gameObject);
        SetBounds(box, rig);
        SetInteractableColliders(interactable, box);

        VRScaleFoldInteractable oldScaleFold = rig.GetComponent<VRScaleFoldInteractable>();
        if (oldScaleFold) Undo.DestroyObjectImmediate(oldScaleFold);
        VRFoldingUmbrella folding = rig.GetComponent<VRFoldingUmbrella>();
        if (!folding) folding = Undo.AddComponent<VRFoldingUmbrella>(rig.gameObject);
        folding.Configure(interactable, group, ClosedScale, AnimationDuration);
        EditorUtility.SetDirty(rig.gameObject);
        EditorUtility.SetDirty(folding);
        PrefabUtility.RecordPrefabInstancePropertyModifications(rig.gameObject);
        PrefabUtility.RecordPrefabInstancePropertyModifications(folding);
        Undo.CollapseUndoOperations(Undo.GetCurrentGroup());
        return true;
    }

    private static bool HasRibAncestor(Transform transform, Transform root, string prefix)
    {
        for (Transform parent = transform.parent; parent && parent != root; parent = parent.parent)
            if (parent.name.StartsWith(prefix + "_Rib")) return true;
        return false;
    }

    private static void SetWorldScale(Transform target, Vector3 worldScale)
    {
        Vector3 parentScale = target.parent ? target.parent.lossyScale : Vector3.one;
        target.localScale = new Vector3(
            parentScale.x == 0f ? worldScale.x : worldScale.x / parentScale.x,
            parentScale.y == 0f ? worldScale.y : worldScale.y / parentScale.y,
            parentScale.z == 0f ? worldScale.z : worldScale.z / parentScale.z);
    }

    private static void SetBounds(BoxCollider collider, Transform root)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return;
        Bounds world = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) world.Encapsulate(renderers[i].bounds);
        Bounds local = new Bounds(root.InverseTransformPoint(world.center), Vector3.zero);
        for (int i = 0; i < 8; i++)
        {
            Vector3 corner = new Vector3((i & 1) == 0 ? world.min.x : world.max.x,
                (i & 2) == 0 ? world.min.y : world.max.y,
                (i & 4) == 0 ? world.min.z : world.max.z);
            local.Encapsulate(root.InverseTransformPoint(corner));
        }
        Undo.RecordObject(collider, "Fit umbrella interaction collider");
        collider.center = local.center;
        collider.size = Vector3.Max(local.size * 1.05f, new Vector3(0.1f, 0.1f, 0.1f));
        collider.isTrigger = false;
    }

    private static void SetInteractableColliders(XRBaseInteractable interactable, Collider collider)
    {
        var serialized = new SerializedObject(interactable);
        SerializedProperty list = serialized.FindProperty("m_Colliders");
        if (list == null || !list.isArray) return;
        list.arraySize = 1;
        list.GetArrayElementAtIndex(0).objectReferenceValue = collider;
        serialized.ApplyModifiedProperties();
    }
}


